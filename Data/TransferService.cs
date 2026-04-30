using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TesthousApp.Models;

namespace TesthousApp.Data
{
    public class TransferService
    {
        private readonly WeighCaptureContext _context;

        public TransferService(WeighCaptureContext context)
        {
            _context = context;
        }

        public async Task<List<Transfer>> GetAllTransfersAsync()
        {
            return await _context.Transfers.OrderByDescending(t => t.CreatedAt).ToListAsync();
        }

        public async Task<Transfer> GetTransferByIdAsync(int id)
        {
            return await _context.Transfers.FindAsync(id);
        }

        public async Task<List<Transfer>> GetTransfersByOrderNameAsync(string orderName)
        {
            return await _context.Transfers
                .Where(t => t.OrderName.Contains(orderName))
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Transfer>> GetTransfersByDateAsync(string transferDate)
        {
            return await _context.Transfers
                .Where(t => t.TransferDate.StartsWith(transferDate))
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Transfer>> GetTransferItemsBySummaryAsync(int transferId)
        {
            if (transferId <= 0)
                return new List<Transfer>();

            var summary = await _context.Transfers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == transferId);

            if (summary == null)
                return new List<Transfer>();

            var orderName = (summary.OrderName ?? string.Empty).Trim();
            var transactionNumber = (summary.TransactionNumber ?? string.Empty).Trim();
            var shiftName = (summary.Shift ?? string.Empty).Trim();

            var transferMoment = summary.CreatedAt;
            if (transferMoment == default && DateTime.TryParse(summary.TransferDate, out var parsedTransferDate))
            {
                transferMoment = parsedTransferDate;
            }

            async Task<List<Transfer>> QueryItemsAsync(bool applyTimeWindow)
            {
                var query = _context.TestHouses
                    .AsNoTracking()
                    .Where(t =>
                        t.IsTransfered &&
                        (t.OrderNumber ?? string.Empty) == orderName &&
                        (t.TransactionNumber ?? string.Empty) == transactionNumber &&
                        (t.ShiftName ?? string.Empty) == shiftName);

                if (applyTimeWindow && transferMoment != default)
                {
                    var windowStart = transferMoment.AddMinutes(-2);
                    var windowEnd = transferMoment.AddMinutes(2);
                    query = query.Where(t => t.UpdatedAt >= windowStart && t.UpdatedAt <= windowEnd);
                }

                return await query
                    .OrderByDescending(t => t.UpdatedAt)
                    .ThenByDescending(t => t.TransactionDate)
                    .ThenByDescending(t => t.Id)
                    .Select(th => new Transfer
                    {
                        Id = th.Id,
                        OrderName = th.OrderNumber,
                        TransactionNumber = th.TransactionNumber,
                        Shift = th.ShiftName,
                        ProdCode = th.Size ?? th.ProductCode,
                        DrumNo = th.DrumNumber,
                        Qty = th.Qty ?? string.Empty,
                        Unit = th.Unit ?? string.Empty,
                        Gross = th.Mass.HasValue ? th.Mass.Value.ToString() : string.Empty,
                        Tare = th.FirstReadingMass.HasValue ? th.FirstReadingMass.Value.ToString() : string.Empty,
                        Nett = th.NetMass.HasValue ? th.NetMass.Value.ToString() : string.Empty,
                        ProdSpec = th.ProdSpec ?? string.Empty,
                        TransferDate = th.TransactionDate.ToString("yyyy-MM-dd"),
                        CreatedAt = th.UpdatedAt
                    })
                    .ToListAsync();
            }

            var items = await QueryItemsAsync(applyTimeWindow: true);
            if (items.Count == 0)
            {
                // Fallback for historical rows where CreatedAt/TransferDate precision differs.
                items = await QueryItemsAsync(applyTimeWindow: false);
            }

            return items;
        }

        public async Task<Transfer> AddTransferAsync(Transfer transfer)
        {
            _context.Transfers.Add(transfer);
            await _context.SaveChangesAsync();
            return transfer;
        }

        public async Task<Transfer> UpdateTransferAsync(Transfer transfer)
        {
            _context.Transfers.Update(transfer);
            await _context.SaveChangesAsync();
            return transfer;
        }

        public async Task<bool> DeleteTransferAsync(int id)
        {
            var transfer = await _context.Transfers.FindAsync(id);
            if (transfer == null)
                return false;

            _context.Transfers.Remove(transfer);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<Transfer>> GetSecondReadingsNotInTransfersAsync(DateTime? at = null)
        {
            try
            {
                var pointInTime = at ?? DateTime.Now;
                var currentShift = await GetCurrentShiftAsync(pointInTime);
                if (currentShift == null)
                {
                    return new List<Transfer>();
                }

                var (windowStart, windowEnd) = GetShiftWindow(pointInTime, currentShift.StartTime, currentShift.EndTime);

                var reportRows = await _context.TestHouses
                    .AsNoTracking()
                    .Where(t =>
                        !t.IsTransfered &&
                        t.TransactionDate < windowEnd)
                    .OrderByDescending(t => t.TransactionDate)
                    .Select(th => new
                    {
                        th.Id,
                        OrderName = th.OrderNumber,
                        ProdCode = th.Size,
                        DrumNo = th.DrumNumber,
                        th.Qty,
                        th.Unit,
                        th.Mass,
                        th.FirstReadingMass,
                        th.NetMass,
                        th.ProdSpec,
                        th.TransactionNumber,
                        th.ShiftName,
                        th.IsTransfered,
                        th.TransactionDate
                    })
                    .ToListAsync();
                
                System.Diagnostics.Debug.WriteLine($"Current shift: {currentShift.ShiftName}, Window: {windowStart:yyyy-MM-dd HH:mm:ss} to {windowEnd:yyyy-MM-dd HH:mm:ss}");
                System.Diagnostics.Debug.WriteLine($"Total untransferred TestHouse records up to current shift end: {reportRows.Count}");

                if (reportRows.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("No records in TestHouse table");
                    return new List<Transfer>();
                }

                return reportRows.Select(th => new Transfer
                {
                    Id = th.Id,
                    OrderName = th.OrderName,
                    ProdCode = th.ProdCode,
                    DrumNo = th.DrumNo,
                    Qty = th.Qty ?? "",
                    Unit = th.Unit ?? "",
                    Gross = th.Mass.HasValue ? th.Mass.Value.ToString() : string.Empty,
                    Tare = th.FirstReadingMass.HasValue ? th.FirstReadingMass.Value.ToString() : string.Empty,
                    Nett = th.NetMass.HasValue ? th.NetMass.Value.ToString() : string.Empty,
                    ProdSpec = th.ProdSpec ?? "",
                    TransactionNumber = th.TransactionNumber,
                    Shift = th.ShiftName,
                    TransferDate = th.TransactionDate.ToString("yyyy-MM-dd"),
                    CreatedAt = th.TransactionDate
                }).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetSecondReadingsNotInTransfersAsync: {ex.Message}\n{ex.StackTrace}");
                return new List<Transfer>();
            }
        }

        public async Task<List<TestHouse>> GetAllTestHousesAsync()
        {
            return await _context.TestHouses.OrderByDescending(t => t.TransactionDate).ToListAsync();
        }

        public async Task<List<Transfer>> GetTransferredItemsForCurrentShiftAsync(string userId, DateTime? at = null)
        {
            var pointInTime = at ?? DateTime.Now;
            var currentShift = await GetCurrentShiftAsync(pointInTime);
            if (currentShift == null)
                return new List<Transfer>();

            var (windowStart, windowEnd) = GetShiftWindow(pointInTime, currentShift.StartTime, currentShift.EndTime);

            return await _context.TestHouses
                .AsNoTracking()
                .Where(t =>
                    t.IsTransfered &&
                    t.ShiftName == currentShift.ShiftName &&
                    t.UpdatedAt >= windowStart &&
                    t.UpdatedAt < windowEnd &&
                    (string.IsNullOrWhiteSpace(userId) || t.UserId == userId))
                .OrderByDescending(t => t.UpdatedAt)
                .Select(th => new Transfer
                {
                    Id = th.Id,
                    OrderName = th.OrderNumber,
                    ProdCode = th.Size ?? th.ProductCode,
                    DrumNo = th.DrumNumber,
                    Qty = th.Qty ?? "",
                    Unit = th.Unit ?? "",
                    Gross = th.Mass.HasValue ? th.Mass.Value.ToString() : string.Empty,
                    Tare = th.FirstReadingMass.HasValue ? th.FirstReadingMass.Value.ToString() : string.Empty,
                    Nett = th.NetMass.HasValue ? th.NetMass.Value.ToString() : string.Empty,
                    ProdSpec = th.ProdSpec ?? "",
                    TransactionNumber = th.TransactionNumber,
                    Shift = th.ShiftName,
                    TransferDate = th.TransactionDate.ToString("yyyy-MM-dd"),
                    CreatedAt = th.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<List<Transfer>> MarkItemsAsTransferredAndCreateSummaryAsync(IEnumerable<int> testHouseIds, string currentUserId = null, DateTime? transferredAt = null)
        {
            var ids = testHouseIds?
                .Where(id => id > 0)
                .Distinct()
                .ToList() ?? new List<int>();

            if (ids.Count == 0)
                return new List<Transfer>();

            var now = transferredAt ?? DateTime.Now;
            var currentShift = await GetCurrentShiftAsync(now);
            var fallbackShift = currentShift?.ShiftName ?? GetFallbackShiftName(now);

            var testHouses = new List<TestHouse>(ids.Count);
            foreach (var id in ids)
            {
                var testHouse = await _context.TestHouses.FindAsync(id);
                if (testHouse != null)
                {
                    testHouses.Add(testHouse);
                }
            }

            if (testHouses.Count == 0)
                return new List<Transfer>();

            await EnsureTransferSummaryColumnsAsync();

            // Create a single unified TransactionNumber for all items in this transfer batch
            string batchTransactionNumber = null;

            foreach (var testHouse in testHouses)
            {
                if (!string.IsNullOrWhiteSpace(currentUserId))
                {
                    testHouse.UserId = currentUserId;
                }

                // Use the same transaction number for all items in this batch
                if (batchTransactionNumber == null)
                {
                    var transactionNumber = BuildTransactionNumber(testHouse.UserId, currentShift?.StartTime, null, testHouse.TransactionNumber);
                    if (string.IsNullOrWhiteSpace(transactionNumber))
                    {
                        transactionNumber = $"TXN{now:yyyyMMddHHmmss}";
                    }
                    batchTransactionNumber = Truncate(transactionNumber, 50);
                }

                testHouse.TransactionNumber = batchTransactionNumber;
                testHouse.ShiftName = Truncate(
                    string.IsNullOrWhiteSpace(testHouse.ShiftName) ? fallbackShift : testHouse.ShiftName,
                    100);
                testHouse.IsTransfered = true;
                testHouse.UpdatedAt = now;
            }

            var transferDate = now.ToString("yyyy-MM-dd HH:mm:ss");
            var groupedSummaries = testHouses
                .GroupBy(testHouse => new
                {
                    OrderName = string.IsNullOrWhiteSpace(testHouse.OrderNumber) ? "UNKNOWN" : testHouse.OrderNumber.Trim(),
                    TransactionNumber = testHouse.TransactionNumber?.Trim() ?? string.Empty,
                    Shift = string.IsNullOrWhiteSpace(testHouse.ShiftName) ? fallbackShift : testHouse.ShiftName.Trim()
                })
                .Select(group => new Transfer
                {
                    OrderName = Truncate(group.Key.OrderName, 100),
                    TransactionNumber = Truncate(group.Key.TransactionNumber, 50),
                    Shift = Truncate(group.Key.Shift, 100),
                    TransferDate = transferDate,
                    CreatedAt = now
                })
                .ToList();

            _context.Transfers.AddRange(groupedSummaries);
            await _context.SaveChangesAsync();
            return groupedSummaries;
        }

        public async Task<Shift> GetCurrentShiftAsync(DateTime? at = null)
        {
            var pointInTime = at ?? DateTime.Now;
            var currentTime = pointInTime.TimeOfDay;

            var shifts = await _context.Shifts
                .AsNoTracking()
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            if (shifts.Count == 0)
                return null;

            return shifts.FirstOrDefault(shift => IsWithinShift(currentTime, shift.StartTime, shift.EndTime))
                ?? shifts.FirstOrDefault(shift => string.Equals(shift.ShiftName, GetFallbackShiftName(pointInTime), StringComparison.OrdinalIgnoreCase))
                ?? shifts.FirstOrDefault();
        }

        public async Task<List<TestHouse>> GetTestHousesByOrderNumberAsync(string orderNumber)
        {
            return await _context.TestHouses
                .Where(t => t.OrderNumber.Contains(orderNumber))
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();
        }

        public async Task<List<TestHouse>> GetTestHousesByDateAsync(DateTime transactionDate)
        {
            return await _context.TestHouses
                .Where(t => t.TransactionDate.Date == transactionDate.Date)
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();
        }

        // ShiftLog methods
        public async Task<ShiftLog> AddShiftLogAsync(ShiftLog shiftLog)
        {
            _context.ShiftLogs.Add(shiftLog);
            await _context.SaveChangesAsync();
            return shiftLog;
        }

        public async Task<ShiftLog> GetActiveShiftLogAsync(string userId)
        {
            return await _context.ShiftLogs
                .Where(sl => sl.UserId == userId && sl.EndTime == null)
                .FirstOrDefaultAsync();
        }

        public async Task<List<ShiftLog>> GetAllActiveShiftLogsAsync()
        {
            return await _context.ShiftLogs
                .AsNoTracking()
                .Where(sl => sl.EndTime == null)
                .ToListAsync();
        }

        public async Task<ShiftLog> UpdateShiftLogAsync(ShiftLog shiftLog)
        {
            _context.ShiftLogs.Update(shiftLog);
            await _context.SaveChangesAsync();
            return shiftLog;
        }

        // TestHouse update method
        public async Task<TestHouse> UpdateTestHouseAsync(int testHouseId, TestHouse updatedData, string currentUserId = null)
        {
            var existingTestHouse = await _context.TestHouses.FindAsync(testHouseId);
            if (existingTestHouse == null)
                return null;

            var effectiveUserId = await ResolveUserIdAsync(currentUserId, updatedData.UserId, existingTestHouse.UserId);
            var currentShift = await GetCurrentShiftAsync();

            // Update only the fields that were modified
            existingTestHouse.OrderNumber = updatedData.OrderNumber ?? existingTestHouse.OrderNumber;
            existingTestHouse.ProductCode = updatedData.ProductCode ?? existingTestHouse.ProductCode;
            existingTestHouse.Size = updatedData.Size ?? existingTestHouse.Size;
            existingTestHouse.Length = updatedData.Length ?? existingTestHouse.Length;
            existingTestHouse.ProductReportNumber = updatedData.ProductReportNumber ?? existingTestHouse.ProductReportNumber;
            existingTestHouse.Location = updatedData.Location ?? existingTestHouse.Location;
            existingTestHouse.DrumNumber = updatedData.DrumNumber ?? existingTestHouse.DrumNumber;
            existingTestHouse.MrnNumber = updatedData.MrnNumber ?? existingTestHouse.MrnNumber;
            existingTestHouse.Mass = updatedData.Mass ?? existingTestHouse.Mass;
            existingTestHouse.FirstReadingMass = updatedData.FirstReadingMass ?? existingTestHouse.FirstReadingMass;
            existingTestHouse.NetMass = updatedData.NetMass ?? existingTestHouse.NetMass;
            existingTestHouse.TransactionTime = updatedData.TransactionTime ?? DateTime.Now.ToString("HH:mm:ss");
            existingTestHouse.UserId = effectiveUserId ?? existingTestHouse.UserId;
            existingTestHouse.WeighMode = updatedData.WeighMode ?? existingTestHouse.WeighMode;
            existingTestHouse.ShiftName = currentShift?.ShiftName ?? updatedData.ShiftName ?? existingTestHouse.ShiftName;
            existingTestHouse.TransactionNumber = BuildTransactionNumber(existingTestHouse.UserId, currentShift?.StartTime, updatedData.TransactionNumber, existingTestHouse.TransactionNumber);
            existingTestHouse.Qty = updatedData.Qty ?? existingTestHouse.Qty;
            existingTestHouse.Unit = updatedData.Unit ?? existingTestHouse.Unit;
            existingTestHouse.ProdSpec = updatedData.ProdSpec ?? existingTestHouse.ProdSpec;
            existingTestHouse.IsTransfered = updatedData.IsTransfered || existingTestHouse.IsTransfered;
            existingTestHouse.UpdatedAt = DateTime.Now;

            _context.TestHouses.Update(existingTestHouse);
            await _context.SaveChangesAsync();
            return existingTestHouse;
        }

        private async Task<string> ResolveUserIdAsync(string currentUserId, string updatedUserId, string existingUserId)
        {
            var preferredUserId = currentUserId ?? updatedUserId ?? existingUserId;
            if (string.IsNullOrWhiteSpace(preferredUserId))
                return existingUserId;

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == preferredUserId && u.IsActive);

            return user?.UserId ?? preferredUserId;
        }

        private static bool IsWithinShift(TimeSpan currentTime, TimeSpan startTime, TimeSpan endTime)
        {
            return startTime <= endTime
                ? currentTime >= startTime && currentTime < endTime
                : currentTime >= startTime || currentTime < endTime;
        }

        private static (DateTime Start, DateTime End) GetShiftWindow(DateTime pointInTime, TimeSpan startTime, TimeSpan endTime)
        {
            if (startTime <= endTime)
            {
                var start = pointInTime.Date.Add(startTime);
                var end = pointInTime.Date.Add(endTime);
                return (start, end);
            }

            if (pointInTime.TimeOfDay >= startTime)
            {
                var start = pointInTime.Date.Add(startTime);
                var end = pointInTime.Date.AddDays(1).Add(endTime);
                return (start, end);
            }

            return (pointInTime.Date.AddDays(-1).Add(startTime), pointInTime.Date.Add(endTime));
        }

        private static string GetFallbackShiftName(DateTime pointInTime)
        {
            var hour = pointInTime.Hour;

            if (hour >= 6 && hour < 12)
                return "Morning";
            if (hour >= 12 && hour < 18)
                return "Afternoon";

            return "Night";
        }

        private static string BuildTransactionNumber(string userId, TimeSpan? shiftStartTime, string updatedTransactionNumber, string existingTransactionNumber)
        {
            if (!string.IsNullOrWhiteSpace(userId) && shiftStartTime.HasValue)
            {
                var suffix = $"{shiftStartTime.Value.Hours:D2}{shiftStartTime.Value.Minutes:D2}";
                var safeUserId = Truncate(userId.Trim(), Math.Max(0, 50 - suffix.Length));
                return $"{safeUserId}{suffix}";
            }

            return Truncate(updatedTransactionNumber ?? existingTransactionNumber, 50);
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || maxLength <= 0)
                return value;

            return value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }

        private async Task EnsureTransferSummaryColumnsAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH('Transfers', 'TransactionNumber') IS NULL
BEGIN
    ALTER TABLE [Transfers] ADD [TransactionNumber] NVARCHAR(50) NULL;
END;

IF COL_LENGTH('Transfers', 'Shift') IS NULL
BEGIN
    ALTER TABLE [Transfers] ADD [Shift] NVARCHAR(100) NULL;
END;");
        }
    }
}
