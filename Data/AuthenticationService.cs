using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TesthousApp.Models;
using System.Security.Cryptography;
using System.Text;

namespace TesthousApp.Data
{
    public class AuthenticationService
    {
        private readonly WeighCaptureContext _context;

        public AuthenticationService(WeighCaptureContext context)
        {
            _context = context;
        }

        // Hash password using SHA256
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBuffer = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBuffer);
            }
        }

        // Verify password
        private bool VerifyPassword(string password, string hash)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hash;
        }

        // Authenticate user by username and password
        public async Task<User> AuthenticateUserAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return null;

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);

            if (user == null)
                return null;

            return VerifyPassword(password, user.PasswordHash) ? user : null;
        }

        // Get user by UserId
        public async Task<User> GetUserByIdAsync(string userId)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);
        }

        // Register new user
        public async Task<(bool Success, string Message)> RegisterUserAsync(string username, string password, string fullName, string userId, bool isAdmin = false)
        {
            // Check if username already exists
            var exists = await _context.Users.AnyAsync(u => u.Username == username);
            if (exists)
                return (false, "Username already registered");

            // Check if UserId already exists
            var userIdExists = await _context.Users.AnyAsync(u => u.UserId == userId);
            if (userIdExists)
                return (false, "UserId already exists");

            if (password.Length < 6)
                return (false, "Password must be at least 6 characters");

            var newUser = new User
            {
                UserId = userId,
                Username = username,
                PasswordHash = HashPassword(password),
                FullName = fullName,
                UserRole = isAdmin ? "Admin" : "User",
                IsAdmin = isAdmin,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            return (true, "User registered successfully");
        }

        // Update user password
        public async Task<(bool Success, string Message)> UpdatePasswordAsync(string userId, string currentPassword, string newPassword)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return (false, "User not found");

            if (!VerifyPassword(currentPassword, user.PasswordHash))
                return (false, "Current password is incorrect");

            if (newPassword.Length < 6)
                return (false, "New password must be at least 6 characters");

            user.PasswordHash = HashPassword(newPassword);
            await _context.SaveChangesAsync();
            return (true, "Password updated successfully");
        }
    }
}
