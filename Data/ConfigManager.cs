using System;
using System.Configuration;
using System.IO;
using System.Linq;

namespace TesthousApp.Data
{
    public static class ConfigManager
    {
        // SMTP Settings
        public static string GetSmtpServer() => GetConfigValue("SMTP:Server", "smtp.gmail.com");
        public static int GetSmtpPort() => int.Parse(GetConfigValue("SMTP:Port", "587"));
        public static bool GetSmtpEnableSSL() => bool.Parse(GetConfigValue("SMTP:EnableSSL", "true"));
        public static string GetSmtpFromEmail() => GetConfigValue("SMTP:FromEmail", "");
        public static string GetSmtpFromName() => GetConfigValue("SMTP:FromName", "Testhouse App");
        public static string GetSmtpUsername() => GetConfigValue("SMTP:Username", "");
        public static string GetSmtpPassword() => GetConfigValue("SMTP:Password", "");

        // Email Recipients
        public static string GetDefaultRecipient() => GetConfigValue("Email:DefaultRecipient", "");
        public static string GetCCEmails() => GetConfigValue("Email:CCEmails", "");
        public static string GetBCCEmails() => GetConfigValue("Email:BCCEmails", "");
        public static bool GetEnableEmailNotifications() => bool.Parse(GetConfigValue("Email:EnableEmailNotifications", "true"));

        // Email Report Settings
        public static string GetReportSubjectPrefix() => GetConfigValue("Email:ReportSubjectPrefix", "Transfer Report");
        public static bool GetIncludePDFAttachment() => bool.Parse(GetConfigValue("Email:IncludePDFAttachment", "true"));
        public static bool GetSendErrorNotifications() => bool.Parse(GetConfigValue("Email:SendErrorNotifications", "true"));
        public static string GetErrorNotificationEmail() => GetConfigValue("Email:ErrorNotificationEmail", "");

        // Database Settings
        public static string GetDatabaseServer() => GetConfigValue("Database:Server", ".\\SQLEXPRESS");
        public static string GetDatabaseName() => GetConfigValue("Database:Name", "WeighCapture");
        public static bool GetDatabaseIntegratedSecurity() => bool.Parse(GetConfigValue("Database:IntegratedSecurity", "true"));

        // Application Settings
        public static bool GetAllowDebugMode() => bool.Parse(GetConfigValue("App:AllowDebugMode", "false"));
        public static string GetLogLevel() => GetConfigValue("App:LogLevel", "Information");
        public static int GetMaxTransfersPerReport() => int.Parse(GetConfigValue("App:MaxTransfersPerReport", "100"));

        // Printer Settings
        public static string GetZebraPrinterName() => GetConfigValue("Printer:ZebraPrinterName", "");
        public static bool GetEnablePrinting() => bool.Parse(GetConfigValue("Printer:EnablePrinting", "true"));

        // Serial Port Settings
        public static string GetPortName() => GetConfigValue("Port:Name", "COM5");
        public static int GetPortBaudRate() => int.Parse(GetConfigValue("Port:BaudRate", "9600"));
        public static bool GetPortEnabled() => bool.Parse(GetConfigValue("Port:Enabled", "true"));

        // Helper method to get config value
        private static string GetConfigValue(string key, string defaultValue)
        {
            try
            {
                ConfigurationManager.RefreshSection("appSettings");

                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var value = config.AppSettings.Settings[key]?.Value;

                if (string.IsNullOrWhiteSpace(value))
                {
                    foreach (var runtimeConfigPath in GetCandidateConfigPaths())
                    {
                        if (!File.Exists(runtimeConfigPath))
                            continue;

                        var fileMap = new ExeConfigurationFileMap { ExeConfigFilename = runtimeConfigPath };
                        var runtimeConfig = ConfigurationManager.OpenMappedExeConfiguration(fileMap, ConfigurationUserLevel.None);
                        value = runtimeConfig.AppSettings.Settings[key]?.Value;

                        if (!string.IsNullOrWhiteSpace(value))
                            break;
                    }
                }

                if (string.IsNullOrWhiteSpace(value))
                {
                    value = ConfigurationManager.AppSettings[key];
                }

                return string.IsNullOrEmpty(value) ? defaultValue : value;
            }
            catch
            {
                return defaultValue;
            }
        }

        private static string[] GetCandidateConfigPaths()
        {
            var paths = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "TesthousApp.exe.config"),
                Path.Combine(AppContext.BaseDirectory, $"{AppDomain.CurrentDomain.FriendlyName}.config"),
                Path.Combine(Environment.CurrentDirectory, "TesthousApp.exe.config"),
                Path.Combine(Directory.GetCurrentDirectory(), "TesthousApp.exe.config")
            };

            return paths
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }
}
