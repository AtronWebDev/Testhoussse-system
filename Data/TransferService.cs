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
        private readonly IDbContextFactory<WeighCaptureContext> _contextFactory;

        public TransferService(IDbContextFactory<WeighCaptureContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<Product>> GetProductOptionsAsync()
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                var products = await context.Products
                    .AsNoTracking()
                    .Select(product => new Product
                    {
                        ProductCode = product.ProductCode,
                        Size = product.Size
                    })
                    .ToListAsync();

                return products
                    .Select(product => new Product
                    {
                        ProductCode = product.ProductCode?.Trim(),
                        Size = product.Size?.Trim()
                    })
                    .Where(product =>
                        !string.IsNullOrWhiteSpace(product.ProductCode) ||
                        !string.IsNullOrWhiteSpace(product.Size))
                    .GroupBy(product =>
                        $"{product.ProductCode}|{product.Size}",
                        StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .OrderBy(product => product.ProductCode)
                    .ThenBy(product => product.Size)
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Error loading product options: {ex.Message}\n{ex.StackTrace}");
                return new List<Product>();
            }
        }

        public async Task<List<Transfer>> GetAllTransfersAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);
            return await context.Transfers.OrderByDescending(t => t.CreatedAt).ToListAsync();
        }

        public async Task<Transfer> GetTransferByIdAsync(Guid id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);
            return await context.Transfers.FindAsync(id);
        }

        public async Task<List<Transfer>> GetTransfersByOrderNameAsync(string orderName)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);
            return await context.Transfers
                .Where(t => t.OrderName.Contains(orderName))
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Transfer>> GetTransfersByDateAsync(string transferDate)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);
            return await context.Transfers
                .Where(t => t.TransferDate.StartsWith(transferDate))
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Transfer>> GetTransferItemsBySummaryAsync(Guid transferId)
        {
            if (transferId == Guid.Empty)
                return new List<Transfer>();

            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);

            var summary = await context.Transfers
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
                var query = context.TestHouses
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
                        Id = Guid.Empty,
                        TestHouseId = th.Id,
                        OrderName = th.OrderNumber,
                        TransactionNumber = th.TransactionNumber,
                        Shift = th.ShiftName,
                        ProdCode = th.ProductCode,
                        ProductSize = th.Size,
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

            var items = await context.TestHouses
                .AsNoTracking()
                .Where(t => t.IsTransfered && t.TransferId == transferId)
                .OrderByDescending(t => t.UpdatedAt)
                .ThenByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.Id)
                .Select(th => new Transfer
                {
                    Id = transferId,
                    TestHouseId = th.Id,
                    OrderName = th.OrderNumber,
                    TransactionNumber = th.TransactionNumber,
                    Shift = th.ShiftName,
                    ProdCode = th.ProductCode,
                    ProductSize = th.Size,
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

            if (items.Count > 0)
                return items;

            // Fallback for historical rows created before TransferId existed.
            items = await QueryItemsAsync(applyTimeWindow: true);
            if (items.Count == 0)
            {
                // Fallback for historical rows where CreatedAt/TransferDate precision differs.
                items = await QueryItemsAsync(applyTimeWindow: false);
            }

            return items;
        }

        public async Task<Transfer> AddTransferAsync(Transfer transfer)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);

            context.Transfers.Add(transfer);
            await context.SaveChangesAsync();
            return transfer;
        }

        public async Task<Transfer> UpdateTransferAsync(Transfer transfer)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);

            context.Transfers.Update(transfer);
            await context.SaveChangesAsync();
            return transfer;
        }

        public async Task<bool> DeleteTransferAsync(Guid id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureTransferSummaryColumnsAsync(context);
            var transfer = await context.Transfers.FindAsync(id);
            if (transfer == null)
                return false;

            var linkedItems = await context.TestHouses
                .Where(t => t.TransferId == id)
                .ToListAsync();

            foreach (var item in linkedItems)
            {
                item.TransferId = null;
            }

            context.Transfers.Remove(transfer);
            await context.SaveChangesAsync();
            return true;
        }

        public async Task<List<Transfer>> GetSecondReadingsNotInTransfersAsync(DateTime? at = null)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                   await EnsureTransferSummaryColumnsAsync(context);
                
                var pointInTime = at ?? DateTime.Now;
                var currentShift = await GetCurrentShiftAsync(context, pointInTime);
                if (currentShift == null)
                {
                    return new List<Transfer>();
                }

                var (windowStart, windowEnd) = GetShiftWindow(pointInTime, currentShift.StartTime, currentShift.EndTime);

                var cutoffDate = DateTime.Now.AddYears(-2);

var reportRows = await context.TestHouses
    .AsNoTracking()
    .Where(t =>
        !t.IsTransfered &&
        t.TransactionDate < windowEnd &&
        t.CreatedAt >= cutoffDate)
    .OrderByDescending(t => t.TransactionDate)
                    .Select(th => new
                    {
                        th.Id,
                        OrderName = th.OrderNumber,
                        th.ProductCode,
                        th.Size,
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
                    Id = Guid.Empty,
                    TestHouseId = th.Id,
                    OrderName = th.OrderName,
                    ProdCode = th.ProductCode,
                    ProductSize = th.Size,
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
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.TestHouses.OrderByDescending(t => t.TransactionDate).ToListAsync();
        }

        public async Task<List<Transfer>> GetTransferredItemsForCurrentShiftAsync(string userId, DateTime? at = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            
            var pointInTime = at ?? DateTime.Now;
            var currentShift = await GetCurrentShiftAsync(context, pointInTime);
            if (currentShift == null)
                return new List<Transfer>();

            var (windowStart, windowEnd) = GetShiftWindow(pointInTime, currentShift.StartTime, currentShift.EndTime);

            return await context.TestHouses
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
                    Id = Guid.Empty,
                    TestHouseId = th.Id,
                    OrderName = th.OrderNumber,
                    ProdCode = th.ProductCode,
                    ProductSize = th.Size,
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
            
            await using var context = await _contextFactory.CreateDbContextAsync();
            
            var currentShift = await GetCurrentShiftAsync(context, now);
            var fallbackShift = currentShift?.ShiftName ?? GetFallbackShiftName(now);

            var testHouses = new List<TestHouse>(ids.Count);
            foreach (var id in ids)
            {
                var testHouse = await context.TestHouses.FindAsync(id);
                if (testHouse != null)
                {
                    testHouses.Add(testHouse);
                }
            }

            if (testHouses.Count == 0)
                return new List<Transfer>();

            await EnsureTransferSummaryColumnsAsync(context);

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
                testHouse.TransferId = null;
                testHouse.UpdatedAt = now;
            }

            var transferDate = now.ToString("yyyy-MM-dd HH:mm:ss");
            var summaryId = Guid.NewGuid();
            var distinctOrderNames = testHouses
                .Select(th => string.IsNullOrWhiteSpace(th.OrderNumber) ? "UNKNOWN" : th.OrderNumber.Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var summaryOrderName = distinctOrderNames.Count == 1
                ? distinctOrderNames[0]
                : "MULTI-ORDER BATCH";

            var distinctTxnNumbers = testHouses
                .Select(th => (th.TransactionNumber ?? string.Empty).Trim())
                .Where(txn => !string.IsNullOrWhiteSpace(txn))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var summaryTransactionNumber = distinctTxnNumbers.Count == 1
                ? distinctTxnNumbers[0]
                : $"BATCH-{now:yyyyMMddHHmmss}";

            var summaryShift = currentShift?.ShiftName ?? fallbackShift;

            var summary = new Transfer
            {
                Id = summaryId,
                OrderName = Truncate(summaryOrderName, 100),
                TransactionNumber = Truncate(summaryTransactionNumber, 50),
                Shift = Truncate(summaryShift, 100),
                TransferDate = transferDate,
                CreatedAt = now
            };

            context.Transfers.Add(summary);
            await context.SaveChangesAsync();

            foreach (var testHouse in testHouses)
            {
                testHouse.TransferId = summaryId;
            }

            await context.SaveChangesAsync();
            return new List<Transfer> { summary };
        }

        public async Task<Shift> GetCurrentShiftAsync(DateTime? at = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await GetCurrentShiftAsync(context, at);
        }

        private async Task<Shift> GetCurrentShiftAsync(WeighCaptureContext context, DateTime? at = null)
        {
            var pointInTime = at ?? DateTime.Now;
            var currentTime = pointInTime.TimeOfDay;

            var shifts = await context.Shifts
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
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.TestHouses
                .Where(t => t.OrderNumber.Contains(orderNumber))
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();
        }

        public async Task<List<TestHouse>> GetTestHousesByDateAsync(DateTime transactionDate)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.TestHouses
                .Where(t => t.TransactionDate.Date == transactionDate.Date)
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();
        }

        // ShiftLog methods
        public async Task<ShiftLog> AddShiftLogAsync(ShiftLog shiftLog)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            context.ShiftLogs.Add(shiftLog);
            await context.SaveChangesAsync();
            return shiftLog;
        }

        public async Task<ShiftLog> GetActiveShiftLogAsync(string userId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ShiftLogs
                .Where(sl => sl.UserId == userId && sl.EndTime == null)
                .FirstOrDefaultAsync();
        }

        public async Task<List<ShiftLog>> GetAllActiveShiftLogsAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            return await context.ShiftLogs
                .AsNoTracking()
                .Where(sl => sl.EndTime == null)
                .ToListAsync();
        }

        public async Task<ShiftLog> UpdateShiftLogAsync(ShiftLog shiftLog)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            context.ShiftLogs.Update(shiftLog);
            await context.SaveChangesAsync();
            return shiftLog;
        }

        // TestHouse update method
        public async Task<TestHouse> UpdateTestHouseAsync(int testHouseId, TestHouse updatedData, string currentUserId = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            
            var existingTestHouse = await context.TestHouses.FindAsync(testHouseId);
            if (existingTestHouse == null)
                return null;

            var effectiveUserId = await ResolveUserIdAsync(context, currentUserId, updatedData.UserId, existingTestHouse.UserId);
            var currentShift = await GetCurrentShiftAsync(context);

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

            context.TestHouses.Update(existingTestHouse);
            await context.SaveChangesAsync();
            return existingTestHouse;
        }

        private async Task<string> ResolveUserIdAsync(WeighCaptureContext context, string currentUserId, string updatedUserId, string existingUserId)
        {
            var preferredUserId = currentUserId ?? updatedUserId ?? existingUserId;
            if (string.IsNullOrWhiteSpace(preferredUserId))
                return existingUserId;

            var user = await context.Users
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

        private async Task EnsureTransferSummaryColumnsAsync(WeighCaptureContext context)
        {
            await context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH('Transfers', 'TransactionNumber') IS NULL
BEGIN
    ALTER TABLE [Transfers] ADD [TransactionNumber] NVARCHAR(50) NULL;
END;

IF COL_LENGTH('Transfers', 'Shift') IS NULL
BEGIN
    ALTER TABLE [Transfers] ADD [Shift] NVARCHAR(100) NULL;
END;

IF COL_LENGTH('TestHouses', 'TransferSummaryId') IS NOT NULL
   AND COL_LENGTH('TestHouses', 'TransferId') IS NULL
BEGIN
    EXEC sp_rename 'TestHouses.TransferSummaryId', 'TransferId', 'COLUMN';
END;

IF COL_LENGTH('TestHouses', 'TransferId') IS NULL
BEGIN
    ALTER TABLE [TestHouses] ADD [TransferId] UNIQUEIDENTIFIER NULL;
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('TestHouses')
      AND name = 'IX_TestHouses_TransferId'
)
BEGIN
    CREATE INDEX [IX_TestHouses_TransferId]
    ON [TestHouses]([TransferId]);
END;

IF COL_LENGTH('Transfers', 'Id') IS NOT NULL
   AND COL_LENGTH('Transfers', 'TransfreId') IS NULL
BEGIN
    EXEC sp_rename 'Transfers.Id', 'TransfreId', 'COLUMN';
END;

DECLARE @transfreType SYSNAME;
SELECT @transfreType = t.name
FROM sys.columns c
JOIN sys.types t ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID('Transfers')
  AND c.name = 'TransfreId';

IF @transfreType = 'uniqueidentifier'
BEGIN
    IF EXISTS (
        SELECT 1
        FROM sys.foreign_keys
        WHERE parent_object_id = OBJECT_ID('TestHouses')
          AND name = 'FK_TestHouses_Transfers_TransferSummaryId'
    )
    BEGIN
        ALTER TABLE [TestHouses]
            DROP CONSTRAINT [FK_TestHouses_Transfers_TransferSummaryId];
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.foreign_keys
        WHERE parent_object_id = OBJECT_ID('TestHouses')
          AND name = 'FK_TestHouses_Transfers_TransferId'
    )
    BEGIN
        ALTER TABLE [TestHouses] WITH CHECK
        ADD CONSTRAINT [FK_TestHouses_Transfers_TransferId]
            FOREIGN KEY([TransferId]) REFERENCES [Transfers]([TransfreId])
            ON DELETE SET NULL;
    END;
END;

-- NOTE: We intentionally do not mutate TransfreId here.
-- Key conversion (int identity -> uniqueidentifier) must be executed
-- via an explicit one-time migration script to avoid runtime failures.
");
        }
    }
}
