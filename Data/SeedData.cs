using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using TesthousApp.Models;

namespace TesthousApp.Data
{
    public static class SeedData
    {
        // Synchronous seeding to avoid blocking/async deadlocks during startup
        public static void EnsureSeedData(WeighCaptureContext context)
        {
            try
            {
                EnsureShifts(context);
                EnsureUser(
                    context,
                    userId: "AM.a",
                    username: "atron",
                    fullName: "Atron Milanzi",
                    password: "Password123!",
                    isAdmin: true);

                EnsureUser(
                    context,
                    userId: "ADM.01",
                    username: "admin",
                    fullName: "System Administrator",
                    password: "Admin@123",
                    isAdmin: true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SeedData error: {ex.Message}");
            }
        }

        private static void EnsureUser(
            WeighCaptureContext context,
            string userId,
            string username,
            string fullName,
            string password,
            bool isAdmin)
        {
            var existingUser = context.Users.AsQueryable().FirstOrDefault(u => u.Username == username);

            if (existingUser != null)
            {
                // Preserve operator-managed user settings for existing accounts.
                return;
            }

            using var sha256 = SHA256.Create();
            var hashed = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            var passwordHash = Convert.ToBase64String(hashed);

            var newUser = new User
            {
                UserId = userId,
                Username = username,
                PasswordHash = passwordHash,
                FullName = fullName,
                UserRole = isAdmin ? "Admin" : "User",
                IsAdmin = isAdmin,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            context.Users.Add(newUser);
            context.SaveChanges();
        }

        private static void EnsureShifts(WeighCaptureContext context)
        {
            if (context.Shifts.Any())
                return;

            context.Shifts.AddRange(
                new Shift
                {
                    ShiftName = "Morning",
                    StartTime = new TimeSpan(6, 0, 0),
                    EndTime = new TimeSpan(12, 0, 0),
                    CreatedAt = DateTime.Now
                },
                new Shift
                {
                    ShiftName = "Afternoon",
                    StartTime = new TimeSpan(12, 0, 0),
                    EndTime = new TimeSpan(18, 0, 0),
                    CreatedAt = DateTime.Now
                },
                new Shift
                {
                    ShiftName = "Night",
                    StartTime = new TimeSpan(18, 0, 0),
                    EndTime = new TimeSpan(6, 0, 0),
                    CreatedAt = DateTime.Now
                });

            context.SaveChanges();
        }
    }
}
