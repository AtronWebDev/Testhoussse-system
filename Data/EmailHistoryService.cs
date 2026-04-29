using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TesthousApp.Models;

namespace TesthousApp.Data
{
    public class EmailHistoryService
    {
        private readonly WeighCaptureContext _context;

        public EmailHistoryService(WeighCaptureContext context)
        {
            _context = context;
        }

        public async Task<List<EmailHistory>> GetAllEmailHistoriesAsync()
        {
            return await _context.EmailHistories.OrderByDescending(e => e.SentAt).ToListAsync();
        }

        public async Task<List<EmailHistory>> GetSuccessfulEmailsAsync()
        {
            return await _context.EmailHistories
                .Where(e => e.SentSuccessfully)
                .OrderByDescending(e => e.SentAt)
                .ToListAsync();
        }

        public async Task<EmailHistory> AddEmailHistoryAsync(EmailHistory emailHistory)
        {
            Normalize(emailHistory);
            _context.EmailHistories.Add(emailHistory);
            await _context.SaveChangesAsync();
            return emailHistory;
        }

        public async Task<List<EmailHistory>> GetEmailsByRecipientAsync(string email)
        {
            return await _context.EmailHistories
                .Where(e => e.RecipientEmail == email)
                .OrderByDescending(e => e.SentAt)
                .ToListAsync();
        }

        private static void Normalize(EmailHistory emailHistory)
        {
            if (emailHistory == null)
                return;

            emailHistory.RecipientEmail = Truncate(emailHistory.RecipientEmail, 255);
            emailHistory.Subject = Truncate(emailHistory.Subject, 255);
            emailHistory.Body = Truncate(emailHistory.Body, 1000);
            emailHistory.AttachmentPath = Truncate(emailHistory.AttachmentPath, 500);
            emailHistory.ErrorMessage = Truncate(emailHistory.ErrorMessage, 500);
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value;

            return value.Substring(0, maxLength);
        }
    }
}
