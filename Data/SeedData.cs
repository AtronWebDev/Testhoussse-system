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

                if (!context.Users.AsQueryable().Any(u => u.Username == "atron"))
                {
                    var password = "Password123!";
                    // compute SHA256 hash to match AuthenticationService hashing
                    using (var sha256 = SHA256.Create())
                    {
                        var hashed = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                        var passwordHash = Convert.ToBase64String(hashed);

                        var newUser = new User
                        {
                            UserId = "AM.a",
                            Username = "atron",
                            PasswordHash = passwordHash,
                            FullName = "Atron Milanzi",
                            IsActive = true,
                            CreatedAt = DateTime.Now
                        };

                        context.Users.Add(newUser);
                        context.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SeedData error: {ex.Message}");
            }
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
