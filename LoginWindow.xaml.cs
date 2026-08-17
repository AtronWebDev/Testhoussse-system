using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using TesthousApp.Data;

namespace TesthousApp
{
    public partial class LoginWindow : Window
    {
        private bool _passwordVisible = false;
        private TransferService _transferService;
        private AuthenticationService _authenticationService;

        public LoginWindow()
        {
            InitializeComponent();
            ApplyWindowIcon();
            try
            {
                _transferService = App.ServiceProvider.GetService(typeof(TransferService)) as TransferService;
                _authenticationService = App.ServiceProvider.GetService(typeof(AuthenticationService)) as AuthenticationService;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing services: {ex.Message}");
            }

              HiddenPassword.KeyDown += PasswordField_KeyDown;
              VisiblePassword.KeyDown += PasswordField_KeyDown;
              EmailTextBox.KeyDown += PasswordField_KeyDown;
        }


        private void PasswordField_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
{
    if (e.Key == System.Windows.Input.Key.Enter)
    {
        LoginButton_Click(sender, e);
    }
}
           private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ApplyWindowIcon()
        {
            try
            {
                string[] candidatePaths =
                {
                    Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico"),
                    Path.Combine(AppContext.BaseDirectory, "Assets", "logo.ico")
                };

                string iconPath = candidatePaths.FirstOrDefault(File.Exists);
                if (string.IsNullOrWhiteSpace(iconPath))
                {
                    return;
                }

                Icon = BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Unable to apply window icon: {ex.Message}");
            }
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            if (!App.DatabaseInitializationSucceeded)
            {
                string details = string.IsNullOrWhiteSpace(App.StartupErrorLogPath)
                    ? "See startup warning details for diagnostics."
                    : $"See: {App.StartupErrorLogPath}";

                MessageBox.Show(
                    "Database connection is not available, so sign-in cannot proceed.\n\n" + details,
                    "Database Unavailable",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string username = EmailTextBox.Text.Trim();
            string password = GetPassword();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Authenticate user
                var user = await _authenticationService.AuthenticateUserAsync(username, password);

                if (user != null)
                {
                    // Record shift start for the user
                    await RecordShiftStartAsync(user.UserId);

                    // Login successful - open MainWindow and pass the userId
                    MainWindow mainWindow = new MainWindow(user.UserId);
                    Application.Current.MainWindow = mainWindow;
                    mainWindow.Show();
                    
                    // Close login window
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Invalid username or password.", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during login: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetPassword()
        {
            if (_passwordVisible)
            {
                return VisiblePassword.Text;
            }
            else
            {
                return HiddenPassword.Password;
            }
        }

        private void TogglePasswordBtn_Click(object sender, RoutedEventArgs e)
        {
            _passwordVisible = !_passwordVisible;
            
            if (_passwordVisible)
            {
                // Show password
                string currentPassword = HiddenPassword.Password;
                VisiblePassword.Text = currentPassword;
                VisiblePassword.Visibility = Visibility.Visible;
                HiddenPassword.Visibility = Visibility.Collapsed;
                // Change eye icon to "open eye" or crossed eye
                var textBlock = EyeIcon as System.Windows.Controls.TextBlock;
                if (textBlock != null)
                    textBlock.Text = "🙈"; // or "👁️‍🗨️" for crossed eye
            }
            else
            {
                // Hide password
                string currentPassword = VisiblePassword.Text;
                HiddenPassword.Password = currentPassword;
                HiddenPassword.Visibility = Visibility.Visible;
                VisiblePassword.Visibility = Visibility.Collapsed;
                // Change eye icon back to normal
                var textBlock = EyeIcon as System.Windows.Controls.TextBlock;
                if (textBlock != null)
                    textBlock.Text = "👁️";
            }
        }
        
        // Add this method to your LoginWindow class
private void Border_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
{
    this.DragMove();
}
        private async Task RecordShiftStartAsync(string userId)
        {
            try
            {
                if (_transferService == null)
                    return;

                var currentShiftDefinition = await _transferService.GetCurrentShiftAsync();
                string currentShift = currentShiftDefinition?.ShiftName ?? GetCurrentShift();

                // Check if there's an active shift for a different user or different shift
                var allActiveShifts = await _transferService.GetAllActiveShiftLogsAsync();

                // Update shifts one at a time to avoid concurrent DbContext issues
                foreach (var activeShift in allActiveShifts)
                {
                    if (activeShift.UserId != userId || activeShift.ShiftName != currentShift)
                    {
                        // Fetch the tracked entity to update it
                        var shiftToUpdate = await _transferService.GetActiveShiftLogAsync(activeShift.UserId);
                        if (shiftToUpdate != null)
                        {
                            // Either different user or different shift - end the old shift
                            shiftToUpdate.EndTime = DateTime.Now;
                            await _transferService.UpdateShiftLogAsync(shiftToUpdate);
                        }
                    }
                }

                // Check if user already has an active shift for the current shift
                var existingShift = await _transferService.GetActiveShiftLogAsync(userId);
                if (existingShift == null || existingShift.ShiftName != currentShift)
                {
                    // Create new shift log entry
                    var newShiftLog = new Models.ShiftLog
                    {
                        UserId = userId,
                        ShiftName = currentShift,
                        StartTime = DateTime.Now,
                        EndTime = null
                    };

                    await _transferService.AddShiftLogAsync(newShiftLog);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error recording shift start: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private string GetCurrentShift()
        {
            int hour = DateTime.Now.Hour;

            if (hour >= 6 && hour < 12)
                return "Morning";
            else if (hour >= 12 && hour < 18)
                return "Afternoon";
            else
                return "Night";
        }
    }
}
