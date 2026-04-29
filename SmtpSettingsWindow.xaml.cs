using System;
using System.Windows;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using TesthousApp.Data;

namespace TesthousApp
{
    public partial class SmtpSettingsWindow : Window
    {
        public SmtpSettingsWindow()
        {
            InitializeComponent();
            LoadSettings();
        }

        private void LoadSettings()
        {
            try
            {
                SmtpServerBox.Text = ConfigManager.GetSmtpServer();
                SmtpPortBox.Text = ConfigManager.GetSmtpPort().ToString();
                SenderEmailBox.Text = ConfigManager.GetSmtpFromEmail();
                SenderPasswordBox.Password = ConfigManager.GetSmtpPassword();
                SenderNameBox.Text = ConfigManager.GetSmtpFromName();
                EnableSslCheckBox.IsChecked = ConfigManager.GetSmtpEnableSSL();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveSettings()
        {
            try
            {
                // Update app.config file
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                config.AppSettings.Settings["SMTP:Server"].Value = SmtpServerBox.Text;
                config.AppSettings.Settings["SMTP:Port"].Value = SmtpPortBox.Text;
                config.AppSettings.Settings["SMTP:FromEmail"].Value = SenderEmailBox.Text;
                config.AppSettings.Settings["SMTP:Username"].Value = SenderEmailBox.Text;
                config.AppSettings.Settings["SMTP:Password"].Value = SenderPasswordBox.Password;
                config.AppSettings.Settings["SMTP:FromName"].Value = SenderNameBox.Text;
                config.AppSettings.Settings["SMTP:EnableSSL"].Value = (EnableSslCheckBox.IsChecked ?? true).ToString();
                
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static SmtpSettings GetSettings()
        {
            try
            {
                return new SmtpSettings
                {
                    SmtpServer = ConfigManager.GetSmtpServer(),
                    SmtpPort = ConfigManager.GetSmtpPort(),
                    SenderEmail = ConfigManager.GetSmtpFromEmail(),
                    Username = ConfigManager.GetSmtpUsername(),
                    SenderPassword = ConfigManager.GetSmtpPassword(),
                    SenderName = ConfigManager.GetSmtpFromName(),
                    EnableSsl = ConfigManager.GetSmtpEnableSSL()
                };
            }
            catch
            {
                return new SmtpSettings();
            }
        }

        private void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string smtpServer = SmtpServerBox.Text;
                if (!int.TryParse(SmtpPortBox.Text, out int smtpPort))
                {
                    MessageBox.Show("Invalid port number.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                string senderEmail = SenderEmailBox.Text;
                string senderPassword = SenderPasswordBox.Password;

                if (string.IsNullOrWhiteSpace(smtpServer) || string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(senderPassword))
                {
                    MessageBox.Show("Please fill in all fields.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Test connection
                using (SmtpClient smtp = new SmtpClient(smtpServer, smtpPort))
                {
                    smtp.EnableSsl = EnableSslCheckBox.IsChecked ?? true;
                    smtp.Credentials = new NetworkCredential(senderEmail, senderPassword);
                    smtp.Timeout = 10000;
                    smtp.Send(senderEmail, senderEmail, "Test Email", "This is a test email from Testhaus System.");
                }

                MessageBox.Show("Connection successful! Settings are correct.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Connection failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SmtpServerBox.Text) || 
                string.IsNullOrWhiteSpace(SenderEmailBox.Text) || 
                string.IsNullOrWhiteSpace(SenderPasswordBox.Password))
            {
                MessageBox.Show("Please fill in all required fields.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveSettings();
            MessageBox.Show("Settings saved successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            this.DialogResult = true;
            this.Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }

    public class SmtpSettings
    {
        public string SmtpServer { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 587;
        public string SenderEmail { get; set; } = "";
        public string Username { get; set; } = "";
        public string SenderPassword { get; set; } = "";
        public string SenderName { get; set; } = "Testhaus System";
        public bool EnableSsl { get; set; } = true;
    }
}
