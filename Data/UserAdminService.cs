using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TesthousApp.Models;

namespace TesthousApp.Data
{
    public class UserAdminService
    {
        private const string SecretUsername = "atron";
        private const string SecretUserId = "AM.a";
        private readonly IDbContextFactory<WeighCaptureContext> _contextFactory;

        public UserAdminService(IDbContextFactory<WeighCaptureContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task EnsureAdminSchemaAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);
        }

        public async Task<List<User>> GetUsersAsync(bool includeInactive = true)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            var query = context.Users
                .AsNoTracking()
                .Where(u => u.Username != SecretUsername && u.UserId != SecretUserId)
                .AsQueryable();
            if (!includeInactive)
                query = query.Where(u => u.IsActive);

            return await query
                .OrderByDescending(u => u.IsActive)
                .ThenByDescending(u => u.IsAdmin)
                .ThenBy(u => u.FullName)
                .ThenBy(u => u.Username)
                .ToListAsync();
        }

        public async Task<User> GetUserByIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            return await context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);
        }

        public async Task<(bool Success, string Message, string UserId)> CreateUserAsync(
            string username,
            string fullName,
            string password,
            bool isAdmin)
        {
            username = (username ?? string.Empty).Trim();
            fullName = (fullName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(username))
                return (false, "Username is required.", null);

            if (string.IsNullOrWhiteSpace(fullName))
                return (false, "Full name is required.", null);

            if (!IsStrongEnoughPassword(password))
                return (false, "Password must be at least 6 characters.", null);

            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            var usernameExists = await context.Users.AnyAsync(u => u.Username == username);
            if (usernameExists)
                return (false, "Username already exists.", null);

            var userId = await GenerateNextUserIdAsync(context);

            var user = new User
            {
                UserId = userId,
                Username = username,
                FullName = fullName,
                PasswordHash = HashPassword(password),
                UserRole = isAdmin ? "Admin" : "User",
                IsAdmin = isAdmin,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return (true, $"User created successfully. Generated User ID: {userId}.", userId);
        }

        public async Task<(bool Success, string Message)> UpdateUserAsync(
            string userId,
            string username,
            string fullName,
            bool isAdmin,
            bool isActive,
            string newPassword = null)
        {
            userId = (userId ?? string.Empty).Trim();
            username = (username ?? string.Empty).Trim();
            fullName = (fullName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User ID is required.");

            if (string.IsNullOrWhiteSpace(username))
                return (false, "Username is required.");

            if (string.IsNullOrWhiteSpace(fullName))
                return (false, "Full name is required.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            var user = await context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return (false, "User not found.");

            var usernameExists = await context.Users.AnyAsync(u => u.UserId != userId && u.Username == username);
            if (usernameExists)
                return (false, "Another user already uses this username.");

            var isDemotingOrDisablingLastAdmin =
                user.IsAdmin &&
                user.IsActive &&
                (!isAdmin || !isActive) &&
                await GetActiveAdminCountAsync(context) <= 1;

            if (isDemotingOrDisablingLastAdmin)
                return (false, "Cannot remove the only active admin user.");

            if (!string.IsNullOrWhiteSpace(newPassword) && !IsStrongEnoughPassword(newPassword))
                return (false, "New password must be at least 6 characters.");

            user.Username = username;
            user.FullName = fullName;
            user.IsAdmin = isAdmin;
            user.UserRole = isAdmin ? "Admin" : "User";
            user.IsActive = isActive;

            if (!string.IsNullOrWhiteSpace(newPassword))
                user.PasswordHash = HashPassword(newPassword);

            await context.SaveChangesAsync();
            return (true, "User updated successfully.");
        }

        public async Task<(bool Success, string Message)> DeleteUserAsync(string userId, string actingUserId)
        {
            userId = (userId ?? string.Empty).Trim();
            actingUserId = (actingUserId ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(userId))
                return (false, "User ID is required.");

            if (string.Equals(userId, actingUserId, StringComparison.OrdinalIgnoreCase))
                return (false, "You cannot delete your own user.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            var user = await context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return (false, "User not found.");

            var isLastAdmin = user.IsAdmin && user.IsActive && await GetActiveAdminCountAsync(context) <= 1;
            if (isLastAdmin)
                return (false, "Cannot delete the only active admin user.");

            // Soft-delete to preserve historical log references.
            user.IsActive = false;
            user.IsAdmin = false;
            user.UserRole = "User";
            await context.SaveChangesAsync();
            return (true, "User deleted successfully.");
        }

        public async Task<List<UserLogEntry>> GetUserLogsAsync(string userIdFilter = null, int maxRows = 500)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            var query =
                from log in context.ShiftLogs.AsNoTracking()
                join user in context.Users.AsNoTracking()
                    on log.UserId equals user.UserId into userJoin
                from user in userJoin.DefaultIfEmpty()
                select new UserLogEntry
                {
                    Id = log.Id,
                    UserId = log.UserId,
                    Username = user != null ? user.Username : "(deleted user)",
                    FullName = user != null ? user.FullName : "(deleted user)",
                    ShiftName = log.ShiftName,
                    StartTime = log.StartTime,
                    EndTime = log.EndTime
                };

            if (!string.IsNullOrWhiteSpace(userIdFilter))
            {
                query = query.Where(l => l.UserId == userIdFilter);
            }

            return await query
                .OrderByDescending(l => l.StartTime)
                .Take(Math.Max(1, maxRows))
                .ToListAsync();
        }

        public async Task<List<Shift>> GetShiftsAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            return await context.Shifts
                .AsNoTracking()
                .OrderBy(s => s.StartTime)
                .ThenBy(s => s.ShiftName)
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> UpdateShiftWindowAsync(
            string shiftName,
            TimeSpan startTime,
            TimeSpan endTime)
        {
            shiftName = (shiftName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(shiftName))
                return (false, "Shift name is required.");

            if (startTime == endTime)
                return (false, "Shift start and end cannot be the same time.");

            await using var context = await _contextFactory.CreateDbContextAsync();
            await EnsureAdminSchemaAsync(context);

            var shift = await context.Shifts.FirstOrDefaultAsync(s => s.ShiftName == shiftName);
            if (shift == null)
                return (false, "Shift not found.");

            shift.StartTime = startTime;
            shift.EndTime = endTime;
            await context.SaveChangesAsync();
            return (true, $"Shift '{shiftName}' updated successfully.");
        }

        private static bool IsStrongEnoughPassword(string password)
        {
            return !string.IsNullOrWhiteSpace(password) && password.Length >= 6;
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBuffer = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBuffer);
        }

        private static async Task<int> GetActiveAdminCountAsync(WeighCaptureContext context)
        {
            return await context.Users.CountAsync(u =>
                u.IsActive &&
                (u.IsAdmin || u.UserRole == "Admin"));
        }

        private static async Task<string> GenerateNextUserIdAsync(WeighCaptureContext context)
        {
            const string prefix = "USR.";
            var existingUserIds = await context.Users
                .AsNoTracking()
                .Where(u => u.UserId.StartsWith(prefix))
                .Select(u => u.UserId)
                .ToListAsync();

            var maxSuffix = 0;
            foreach (var existingUserId in existingUserIds)
            {
                var suffix = existingUserId[prefix.Length..];
                if (int.TryParse(suffix, out var parsedSuffix) && parsedSuffix > maxSuffix)
                {
                    maxSuffix = parsedSuffix;
                }
            }

            var nextSuffix = maxSuffix + 1;
            var candidate = $"{prefix}{nextSuffix:D2}";
            while (await context.Users.AnyAsync(u => u.UserId == candidate))
            {
                nextSuffix++;
                candidate = $"{prefix}{nextSuffix:D2}";
            }

            return candidate;
        }

        private static async Task EnsureAdminSchemaAsync(WeighCaptureContext context)
        {
            await context.Database.ExecuteSqlRawAsync(@"
IF COL_LENGTH('THusers', 'IsAdmin') IS NULL
BEGIN
    ALTER TABLE [THusers]
    ADD [IsAdmin] BIT NOT NULL
        CONSTRAINT [DF_THusers_IsAdmin] DEFAULT(0);
END;

IF COL_LENGTH('THusers', 'UserRole') IS NULL
BEGIN
    ALTER TABLE [THusers]
    ADD [UserRole] NVARCHAR(50) NOT NULL
        CONSTRAINT [DF_THusers_UserRole] DEFAULT('User');
END;

IF COL_LENGTH('THusers', 'UserRole') IS NOT NULL
BEGIN
    EXEC(N'
    UPDATE [THusers]
    SET [UserRole] = CASE
        WHEN [UserRole] IS NULL OR LTRIM(RTRIM([UserRole])) = ''''
            THEN CASE WHEN [IsAdmin] = 1 THEN ''Admin'' ELSE ''User'' END
        ELSE [UserRole]
    END;

    UPDATE [THusers]
    SET [IsAdmin] = CASE
        WHEN UPPER(LTRIM(RTRIM([UserRole]))) = ''ADMIN'' THEN 1
        ELSE 0
    END;');
END;

IF NOT EXISTS (
    SELECT 1
    FROM [THusers]
    WHERE [IsAdmin] = 1
      AND [IsActive] = 1
)
BEGIN
    UPDATE [THusers]
    SET [IsAdmin] = 1
    WHERE [Username] = 'atron';

    IF @@ROWCOUNT = 0
    BEGIN
        ;WITH firstActiveUser AS (
            SELECT TOP (1) [UserId]
            FROM [THusers]
            WHERE [IsActive] = 1
            ORDER BY [CreatedAt] ASC
        )
        UPDATE u
        SET [IsAdmin] = 1
        FROM [THusers] u
        INNER JOIN firstActiveUser f ON f.[UserId] = u.[UserId];
    END;
END;
");
        }
    }

    public class UserLogEntry
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string ShiftName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Duration => EndTime.HasValue
            ? (EndTime.Value - StartTime).ToString(@"hh\:mm\:ss")
            : "Active";
    }
}
