using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Configuration;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Data.SqlClient;
using TesthousApp.Data;
using System.Windows.Threading;
using System.Text;

namespace TesthousApp
{
    public partial class App : Application
    {
        public static IServiceProvider ServiceProvider { get; private set; }
        public static bool DatabaseInitializationSucceeded { get; private set; } = true;
        public static string StartupErrorLogPath { get; private set; } = string.Empty;
        private static string _connectionAttemptLog = string.Empty;

        protected override void OnStartup(StartupEventArgs e)
        {
            // IMMEDIATE LOGGING - write to file right now
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup-trace.log");
                File.WriteAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] App.OnStartup() STARTED\n");
                File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] BaseDirectory: {AppDomain.CurrentDomain.BaseDirectory}\n");
            }
            catch { }

            // Add global exception handling
            AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
            {
                LogCriticalError($"AppDomain.UnhandledException: {ex.ExceptionObject}", "AppDomain");
            };

            this.DispatcherUnhandledException += (s, ex) =>
            {
                LogCriticalError($"DispatcherUnhandledException: {ex.Exception}", "Dispatcher");
                ex.Handled = true; // Prevent app from closing
            };

            try
            {
                LogToTrace("Calling base.OnStartup()");
                base.OnStartup(e);
                LogToTrace("base.OnStartup() completed");

                // Load connection string from app.config
                var rawConnectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString
                    ?? @"Data Source=.\SQLEXPRESS;Initial Catalog=WeighCapture;Integrated Security=true;TrustServerCertificate=true;MultipleActiveResultSets=true;";

                LogToTrace($"Raw connection string loaded");
                var connectionString = ResolveBestConnectionString(rawConnectionString);
                LogToTrace($"Connection string resolved");

                // Set up dependency injection
                var services = new ServiceCollection();
                LogToTrace("ServiceCollection created");

                // Add DbContext with Scoped lifetime (not Singleton)
                services.AddDbContext<WeighCaptureContext>(options =>
                    options.UseSqlServer(connectionString), 
                    ServiceLifetime.Scoped);  // Important: Use Scoped
                
                // ADD THIS: Register DbContextFactory for thread-safe operations
                services.AddDbContextFactory<WeighCaptureContext>(options =>
                    options.UseSqlServer(connectionString));

                // Add services as Scoped (not Singleton)
                services.AddScoped<TransferService>();
                services.AddScoped<EmailHistoryService>();
                services.AddScoped<SmtpSettingsService>();
                services.AddScoped<AuthenticationService>();
                services.AddScoped<UserAdminService>();

                LogToTrace("Services registered");
                ServiceProvider = services.BuildServiceProvider();
                LogToTrace("ServiceProvider built");

            // Initialize database and seed data
            try
            {
                LogToTrace("Starting database initialization");
                using (var scope = ServiceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<WeighCaptureContext>();
                    LogToTrace("DbContext obtained");

                    bool enableMigrations = IsMigrationEnabled();
                    LogToTrace($"Database:EnableMigrations = {enableMigrations}");
                    if (enableMigrations)
                    {
                        // Apply any pending migrations and create database if needed.
                        context.Database.Migrate();
                        LogToTrace("Database migrations applied");
                    }
                    else
                    {
                        LogToTrace("Database migrations skipped (Database:EnableMigrations=false)");
                    }

                    EnsureTransferSummaryColumns(context);
                    EnsureUserAdminColumns(context);
                    LogToTrace("Database schema columns ensured");
                    
                    // Seed initial data (create default TH user)
                    SeedData.EnsureSeedData(context);
                    LogToTrace("Seed data completed");

                    var userAdminService = scope.ServiceProvider.GetRequiredService<UserAdminService>();
                    Task.Run(() => userAdminService.EnsureAdminSchemaAsync()).GetAwaiter().GetResult();
                    LogToTrace("Admin schema ensured");
                }
                LogToTrace("Database initialization completed successfully");
            }
            catch (Exception ex)
            {
                DatabaseInitializationSucceeded = false;
                StartupErrorLogPath = WriteStartupErrorLog(ex, connectionString);
                LogToTrace($"Database initialization FAILED: {ex.Message}");

                string sspiHint = BuildSspiHint(ex);

                MessageBox.Show(
                    $"Database startup failed, so the app is running in limited mode.\n\n" +
                    $"Reason: {ex.Message}\n\n" +
                    $"{sspiHint}" +
                    $"Details were saved to:\n{StartupErrorLogPath}",
                    "Startup Warning",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            // Start the application with LoginWindow even if database initialization failed.
            try
            {
                LogToTrace("Creating LoginWindow");
                LoginWindow loginWindow = new LoginWindow();
                LogToTrace("LoginWindow created, setting as MainWindow");
                this.MainWindow = loginWindow;
                LogToTrace("MainWindow assigned, calling Show()");
                loginWindow.Show();
                LogToTrace("LoginWindow.Show() completed - window should be visible now");
            }
            catch (Exception ex)
            {
                LogCriticalError($"LoginWindow creation failed: {ex}", "LoginWindow");
                this.Shutdown();
            }
            }
            catch (Exception ex)
            {
                LogCriticalError($"Startup failed: {ex}", "OnStartup");
                this.Shutdown();
            }
        }

        private static void LogCriticalError(string message, string source)
        {
            LogToTrace($"CRITICAL ERROR [{source}]: {message}");
            
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "critical-error.log");
                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}] {message}\n\n";
                File.AppendAllText(logPath, logEntry);
                
                // Also show message box
                MessageBox.Show(
                    $"CRITICAL ERROR in {source}:\n\n{message}\n\nLog: {logPath}",
                    "Critical Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
                // If logging fails, at least try to show something
                try
                {
                    MessageBox.Show($"CRITICAL ERROR: {message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch { }
            }
        }

        private static void LogToTrace(string message)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup-trace.log");
                File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}\n");
            }
            catch { }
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

        private static void EnsureUserAdminColumns(WeighCaptureContext context)
        {
            context.Database.ExecuteSqlRaw(@"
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
END;");

            context.Database.ExecuteSqlRaw(@"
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
END;");
        }

        private static string WriteStartupErrorLog(Exception ex, string connectionString)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup-error.log");
                string logContent =
                    $"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
                    $"ConnectionString: {connectionString}\n\n" +
                    $"Exception:\n{ex}\n\n" +
                    $"ConnectionAttempts:\n{_connectionAttemptLog}\n";

                File.WriteAllText(logPath, logContent);
                return logPath;
            }
            catch
            {
                return "Unable to write startup-error.log";
            }
        }

        private static string ResolveBestConnectionString(string rawConnectionString)
        {
            string envOverride = Environment.GetEnvironmentVariable("TESTHOUSAPP_CONNECTION_STRING") ?? string.Empty;
            string envError = string.Empty;
            if (!string.IsNullOrWhiteSpace(envOverride) && CanOpenSqlConnection(envOverride, out envError))
            {
                _connectionAttemptLog = "ENV_OVERRIDE: SUCCESS";
                return envOverride;
            }
            else if (!string.IsNullOrWhiteSpace(envOverride))
            {
                _connectionAttemptLog = $"ENV_OVERRIDE: FAILED => {envError}\n";
            }

            var candidates = BuildConnectionCandidates(rawConnectionString);
            var attemptLines = new List<string>();

            foreach (var candidate in candidates)
            {
                if (CanOpenSqlConnection(candidate, out string error))
                {
                    attemptLines.Add($"SUCCESS => {candidate}");
                    _connectionAttemptLog += string.Join(Environment.NewLine, attemptLines);
                    return candidate;
                }

                attemptLines.Add($"FAILED => {candidate} => {error}");
            }

            _connectionAttemptLog += string.Join(Environment.NewLine, attemptLines);

            // Return the safest normalized candidate if none can be opened now.
            return candidates[0];
        }

        private static List<string> BuildConnectionCandidates(string rawConnectionString)
        {
            var builder = new SqlConnectionStringBuilder(rawConnectionString);

            if (string.IsNullOrWhiteSpace(builder.InitialCatalog))
            {
                builder.InitialCatalog = "WeighCapture";
            }

            // SqlClient 5+ defaults to mandatory encryption, which fails on some local setups.
            // For local SQL Express, optional/no encryption is often required.
            builder["Encrypt"] = "False";
            builder.TrustServerCertificate = true;
            builder.ConnectTimeout = 5;

            var candidates = new List<string>();
            bool usesIntegratedSecurity = builder.IntegratedSecurity;

            void AddCandidate(SqlConnectionStringBuilder sourceBuilder, string dataSource)
            {
                sourceBuilder.DataSource = dataSource;
                string connectionString = sourceBuilder.ConnectionString;

                if (!candidates.Any(c => c.Equals(connectionString, StringComparison.OrdinalIgnoreCase)))
                {
                    candidates.Add(connectionString);
                }
            }

            string originalDataSource = builder.DataSource;
            AddCandidate(builder, originalDataSource);
            AddLocalDbCandidate(candidates, builder);

            if (!string.IsNullOrWhiteSpace(originalDataSource) &&
                originalDataSource.Equals(@".\SQLEXPRESS", StringComparison.OrdinalIgnoreCase))
            {
                AddCandidate(builder, @"localhost\SQLEXPRESS");
                AddCandidate(builder, @"(local)\SQLEXPRESS");
                AddCandidate(builder, @"np:\\.\pipe\MSSQL$SQLEXPRESS\sql\query");
                AddCandidate(builder, @"lpc:.\SQLEXPRESS");
            }

            if (usesIntegratedSecurity && TryBuildSqlAuthBuilder(builder, out SqlConnectionStringBuilder sqlAuthBuilder))
            {
                AddCandidate(sqlAuthBuilder, originalDataSource);
                AddLocalDbCandidate(candidates, sqlAuthBuilder);

                if (!string.IsNullOrWhiteSpace(originalDataSource) &&
                    originalDataSource.Equals(@".\SQLEXPRESS", StringComparison.OrdinalIgnoreCase))
                {
                    AddCandidate(sqlAuthBuilder, @"localhost\SQLEXPRESS");
                    AddCandidate(sqlAuthBuilder, @"(local)\SQLEXPRESS");
                    AddCandidate(sqlAuthBuilder, @"np:\\.\pipe\MSSQL$SQLEXPRESS\sql\query");
                    AddCandidate(sqlAuthBuilder, @"lpc:.\SQLEXPRESS");
                }
            }

            return candidates;
        }

        private static bool TryBuildSqlAuthBuilder(SqlConnectionStringBuilder integratedBuilder, out SqlConnectionStringBuilder sqlAuthBuilder)
        {
            sqlAuthBuilder = new SqlConnectionStringBuilder(integratedBuilder.ConnectionString);

            string user = GetConfiguredSqlUser();
            string password = GetConfiguredSqlPassword();
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
            {
                return false;
            }

            sqlAuthBuilder.IntegratedSecurity = false;
            sqlAuthBuilder.UserID = user;
            sqlAuthBuilder.Password = password;

            return true;
        }

        private static string GetConfiguredSqlUser()
        {
            return Environment.GetEnvironmentVariable("TESTHOUSAPP_DB_USER")
                ?? ConfigurationManager.AppSettings["Database:SqlUser"]
                ?? string.Empty;
        }

        private static string GetConfiguredSqlPassword()
        {
            return Environment.GetEnvironmentVariable("TESTHOUSAPP_DB_PASSWORD")
                ?? ConfigurationManager.AppSettings["Database:SqlPassword"]
                ?? string.Empty;
        }

        private static void AddLocalDbCandidate(List<string> candidates, SqlConnectionStringBuilder baseBuilder)
        {
            var localDbBuilder = new SqlConnectionStringBuilder(baseBuilder.ConnectionString)
            {
                DataSource = @"(localdb)\MSSQLLocalDB"
            };

            string localDbConnectionString = localDbBuilder.ConnectionString;
            if (!candidates.Any(c => c.Equals(localDbConnectionString, StringComparison.OrdinalIgnoreCase)))
            {
                candidates.Add(localDbConnectionString);
            }
        }

        private static bool CanOpenSqlConnection(string connectionString, out string error)
        {
            try
            {
                using var connection = new SqlConnection(connectionString);
                connection.Open();
                error = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string BuildSspiHint(Exception ex)
        {
            string flattened = ex.ToString();
            if (!flattened.Contains("SSPI", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            builder.AppendLine("SSPI hint:");
            builder.AppendLine("- If SQL authentication is available, set TESTHOUSAPP_DB_USER and TESTHOUSAPP_DB_PASSWORD (or Database:SqlUser/Database:SqlPassword).");
            builder.AppendLine("- Or fix Windows-auth/SPN on the SQL Server host, then restart SQL Server.");
            builder.AppendLine();
            return builder.ToString();
        }

        private static bool IsMigrationEnabled()
        {
            var configuredValue = ConfigurationManager.AppSettings["Database:EnableMigrations"];
            return bool.TryParse(configuredValue, out bool enabled) && enabled;
        }
    }
}
