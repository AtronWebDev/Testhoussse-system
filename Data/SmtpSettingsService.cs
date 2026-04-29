using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TesthousApp.Models;

namespace TesthousApp.Data
{
    public class SmtpSettingsService
    {
        private readonly WeighCaptureContext _context;

        public SmtpSettingsService(WeighCaptureContext context)
        {
            _context = context;
        }

        public async Task<SmtpSetting> GetSmtpSettingsAsync()
        {
            return await _context.SmtpSettings.FirstOrDefaultAsync();
        }

        public async Task<SmtpSetting> UpdateSmtpSettingsAsync(SmtpSetting settings)
        {
            var existing = await _context.SmtpSettings.FirstOrDefaultAsync();
            if (existing != null)
            {
                _context.SmtpSettings.Remove(existing);
            }

            _context.SmtpSettings.Add(settings);
            await _context.SaveChangesAsync();
            return settings;
        }

        public async Task<bool> SmtpSettingsExistAsync()
        {
            return await _context.SmtpSettings.AnyAsync();
        }
    }
}
