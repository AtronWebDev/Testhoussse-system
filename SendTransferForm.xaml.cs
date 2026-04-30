using System;
using System.Windows.Controls;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Net;
using System.Net.Mail;
using TesthousApp.Data;
using TesthousApp.Models;

namespace TesthousApp
{
    public partial class SendTransferForm : UserControl
    {
        private EmailHistoryService _emailHistoryService;

        public SendTransferForm()
        {
            InitializeComponent();
            _emailHistoryService = App.ServiceProvider.GetService(typeof(EmailHistoryService)) as EmailHistoryService;
            ApplyConfiguredDefaults();
        }

        public async void LoadEmailHistory()
        {
            try
            {
                ApplyConfiguredDefaults();

                if (_emailHistoryService != null)
                {
                    var emailHistories = await _emailHistoryService.GetAllEmailHistoriesAsync();
                    var uniqueEmails = emailHistories
                        .Where(e => !string.IsNullOrWhiteSpace(e.RecipientEmail))
                        .Select(e => e.RecipientEmail)
                        .Distinct()
                        .OrderByDescending(e => e);
                    
                    foreach (var email in uniqueEmails)
                    {
                        if (!SendToComboBox.Items.Contains(email))
                        {
                            SendToComboBox.Items.Add(email);
                        }
                    }
                }
            }
            catch
            {
                // Handle database read errors silently
            }
        }

        public async void SaveEmailAddress(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return;

            try
            {
                if (_emailHistoryService != null)
                {
                    var emailHistory = new EmailHistory
                    {
                        RecipientEmail = email,
                        Subject = "Transfer Report",
                        Body = "",
                        SentSuccessfully = true,
                        SentAt = DateTime.Now
                    };

                    await _emailHistoryService.AddEmailHistoryAsync(emailHistory);

                    // Update combobox if not already present
                    if (!SendToComboBox.Items.Contains(email))
                    {
                        SendToComboBox.Items.Insert(0, email);
                    }
                }
            }
            catch
            {
                // Handle database write errors silently
            }
        }

        private void ApplyConfiguredDefaults()
        {
            SubjectBox.Text = "Please find attached the latest transfer report.";

            var defaultRecipient = ConfigManager.GetDefaultRecipient();
            var hasConfiguredRecipient = !string.IsNullOrWhiteSpace(defaultRecipient);
            var hasConfiguredSmtp =
                !string.IsNullOrWhiteSpace(ConfigManager.GetSmtpServer()) &&
                !string.IsNullOrWhiteSpace(ConfigManager.GetSmtpFromEmail()) &&
                !string.IsNullOrWhiteSpace(ConfigManager.GetSmtpPassword());

            if (hasConfiguredRecipient)
            {
                SendToComboBox.Text = defaultRecipient;
                RecipientRow.Visibility = Visibility.Collapsed;
            }
            else
            {
                RecipientRow.Visibility = Visibility.Visible;
            }

            SettingsButton.Visibility = hasConfiguredSmtp ? Visibility.Collapsed : Visibility.Visible;
        }

        public void SetPreview(string message)
        {
            MessageBodyBox.Text = message ?? string.Empty;

            MessageBodyBox.CaretIndex = MessageBodyBox.Text.Length;
            MessageBodyBox.ScrollToEnd();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            // Find the main window and show tables panel
            MainWindow mainWindow = System.Windows.Application.Current.MainWindow as MainWindow;
            if (mainWindow != null)
            {
                mainWindow.ShowTables();
            }
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            SmtpSettingsWindow settingsWindow = new SmtpSettingsWindow();
            settingsWindow.Owner = Window.GetWindow(this);
            settingsWindow.ShowDialog();
        }

        private async void Send_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate inputs
                string recipientEmail = ConfigManager.GetDefaultRecipient();
                if (string.IsNullOrWhiteSpace(recipientEmail))
                    recipientEmail = SendToComboBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(recipientEmail))
                {
                    MessageBox.Show("Please enter a recipient email address.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!recipientEmail.Contains("@"))
                {
                    MessageBox.Show("Please enter a valid email address.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string messageBody = SubjectBox.Text.Trim();

                string subject = ConfigManager.GetReportSubjectPrefix();
                if (string.IsNullOrWhiteSpace(subject))
                {
                    subject = "Transfer Report";
                }

                // Get report data from MainWindow
                MainWindow mainWindow = System.Windows.Application.Current.MainWindow as MainWindow;
                if (mainWindow == null)
                {
                    MessageBox.Show("Unable to access report data.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Keep preview text in UI for verification only; do not send it in the email body.
                string emailBody = BuildEmailBody(messageBody);

                // Generate PDF report and attach
                string pdfPath = null;
                try
                {
                    var includeAttachment = ConfigManager.GetIncludePDFAttachment();
                    if (includeAttachment)
                    {
                        pdfPath = await mainWindow.GeneratePdfReportAsync();
                    }

                    // Send email with PDF attachment
                    await SendEmailAsync(recipientEmail, subject, emailBody, pdfPath);

                    // Mark current report items as transferred and create transfer summary entries
                    await mainWindow.CompleteCurrentTransfersAsync();

                    // Save the email address to history
                    SaveEmailAddress(recipientEmail);

                    // Clear preview for the next transfer batch
                    SetPreview(string.Empty);

                    MessageBox.Show("Transfer report sent successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Return to tables view
                    mainWindow.ShowTables();
                }
                finally
                {
                    // Clean up temp PDF
                    try { if (!string.IsNullOrEmpty(pdfPath) && File.Exists(pdfPath)) File.Delete(pdfPath); } catch { }
                }
            }
            catch (Exception ex)
            {
                var details = ex.InnerException?.Message;
                if (ex.InnerException?.InnerException != null)
                {
                    details = ex.InnerException.InnerException.Message;
                }

                var finalMessage = string.IsNullOrWhiteSpace(details)
                    ? ex.Message
                    : $"{ex.Message}\n\nDetails: {details}";

                MessageBox.Show($"Error sending email: {finalMessage}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string BuildEmailBody(string messageBody)
        {
            if (string.IsNullOrWhiteSpace(messageBody))
            {
                return "Please find attached the latest transfer report.";
            }

            return messageBody;
        }

        private async System.Threading.Tasks.Task SendEmailAsync(string recipientEmail, string subject, string body, string attachmentPath = null)
        {
            try
            {
                // Load SMTP settings from configuration
                SmtpSettings settings = SmtpSettingsWindow.GetSettings();

                if (string.IsNullOrWhiteSpace(settings.SenderEmail) || string.IsNullOrWhiteSpace(settings.SenderPassword))
                {
                    MessageBox.Show("SMTP settings are not configured. Please click 'Settings' to configure email.", "Settings Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    throw new Exception("SMTP settings not configured");
                }

                // Create email message
                using (MailMessage mail = new MailMessage())
                {
                    mail.From = new MailAddress(settings.SenderEmail, settings.SenderName);
                    mail.To.Add(new MailAddress(recipientEmail));
                    mail.Subject = subject;
                    mail.Body = body;
                    mail.IsBodyHtml = false;

                    // Attach PDF if provided
                    if (!string.IsNullOrEmpty(attachmentPath) && File.Exists(attachmentPath))
                    {
                        var attachment = new Attachment(attachmentPath);
                        mail.Attachments.Add(attachment);
                    }

                    // Configure SMTP client
                    using (SmtpClient smtp = new SmtpClient(settings.SmtpServer, settings.SmtpPort))
                    {
                        smtp.EnableSsl = settings.EnableSsl;
                        smtp.Credentials = new NetworkCredential(
                            string.IsNullOrWhiteSpace(settings.Username) ? settings.SenderEmail : settings.Username,
                            settings.SenderPassword);
                        smtp.Timeout = 20000;

                        // Send email
                        smtp.Send(mail);

                        // Log email to database
                        if (_emailHistoryService != null)
                        {
                            var emailHistory = new EmailHistory
                            {
                                RecipientEmail = recipientEmail,
                                Subject = subject,
                                Body = body,
                                AttachmentPath = attachmentPath,
                                SentSuccessfully = true,
                                SentAt = DateTime.Now
                            };

                            await _emailHistoryService.AddEmailHistoryAsync(emailHistory);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log failed email to database
                if (_emailHistoryService != null)
                {
                    var emailHistory = new EmailHistory
                    {
                        RecipientEmail = recipientEmail,
                        Subject = subject,
                        Body = body,
                        SentSuccessfully = false,
                        ErrorMessage = ex.Message,
                        SentAt = DateTime.Now
                    };

                    await _emailHistoryService.AddEmailHistoryAsync(emailHistory);
                }

                throw new Exception($"Failed to send email: {ex.Message}");
            }
        }
    }
}
