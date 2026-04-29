using System;
using System.Windows;
using System.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TesthousApp.Data;

namespace TesthousApp
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Load connection string from app.config
            var connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString 
                ?? "Data Source=.\\SQLEXPRESS;Initial Catalog=WeighCapture;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true;";

            // Set up dependency injection
            var services = new ServiceCollection();

            // Add DbContext
            services.AddDbContext<WeighCaptureContext>(options =>
                options.UseSqlServer(connectionString));

            // Add services
            services.AddScoped<TransferService>();
            services.AddScoped<EmailHistoryService>();
            services.AddScoped<SmtpSettingsService>();
            services.AddScoped<AuthenticationService>();

            ServiceProvider = services.BuildServiceProvider();

            // Initialize database and seed data
            try
            {
                using (var scope = ServiceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<WeighCaptureContext>();
                    
                    // Apply any pending migrations and create database if needed
                    context.Database.Migrate();

                    EnsureTransferSummaryColumns(context);
                    
                    // Seed initial data (create default TH user)
                    SeedData.EnsureSeedData(context);
                }

                // Start the application with LoginWindow
                LoginWindow loginWindow = new LoginWindow();
                this.MainWindow = loginWindow;
                loginWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize application: {ex.Message}\n\nPlease ensure SQL Server is running and the WeighCapture database can be created.", 
                    "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Shutdown(1);
            }
        }

        private static void EnsureTransferSummaryColumns(WeighCaptureContext context)
        {
            context.Database.ExecuteSqlRaw(@"
IF COL_LENGTH('Transfers', 'TransactionNumber') IS NULL
BEGIN
    ALTER TABLE [Transfers] ADD [TransactionNumber] NVARCHAR(50) NULL;
END;

IF COL_LENGTH('Transfers', 'Shift') IS NULL
BEGIN
    ALTER TABLE [Transfers] ADD [Shift] NVARCHAR(100) NULL;
END;");
        }
    }
}
