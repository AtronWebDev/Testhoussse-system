using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using TesthousApp.Data;
using TesthousApp.Models;

namespace TesthousApp
{
    public partial class AdminPanel : UserControl
    {
        private readonly UserAdminService _userAdminService;
        private string _currentUserId;
        private bool _isInitialized;
        private bool _passwordVisible;
        private User _selectedUser;
        private List<User> _allUsers = new();
        private List<UserLogEntry> _allLogs = new();
        private int _usersCurrentPage = 1;
        private int _logsCurrentPage = 1;
        private int _usersTotalPages = 1;
        private int _logsTotalPages = 1;
        private int _usersPageSize = 20;
        private int _logsPageSize = 20;

        public AdminPanel()
        {
            InitializeComponent();
            _userAdminService = App.ServiceProvider.GetService(typeof(UserAdminService)) as UserAdminService;
        }

        public void SetCurrentUser(string userId)
        {
            _currentUserId = userId;
        }

        public async Task RefreshDataAsync()
        {
            if (!_isInitialized || _userAdminService == null)
                return;

            await LoadUsersAsync();
            await LoadLogsAsync();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (_isInitialized)
                return;

            _isInitialized = true;
            await RefreshDataAsync();
        }

        private async Task LoadUsersAsync(string selectedUserId = null)
        {
            _allUsers = await _userAdminService.GetUsersAsync(includeInactive: false);

            var previousFilter = LogUserFilterComboBox.SelectedItem as LogUserFilterItem;
            var filterItems = new List<LogUserFilterItem>
            {
                new LogUserFilterItem { DisplayText = "All users", UserId = null }
            };
            filterItems.AddRange(_allUsers.Select(u => new LogUserFilterItem
            {
                DisplayText = $"{u.Username} ({u.UserId})",
                UserId = u.UserId
            }));

            LogUserFilterComboBox.ItemsSource = filterItems;

            if (!string.IsNullOrWhiteSpace(previousFilter?.UserId))
            {
                LogUserFilterComboBox.SelectedItem = filterItems
                    .FirstOrDefault(f => f.UserId == previousFilter.UserId);
            }

            if (LogUserFilterComboBox.SelectedItem == null)
            {
                LogUserFilterComboBox.SelectedIndex = 0;
            }

            if (!string.IsNullOrWhiteSpace(selectedUserId))
            {
                SelectUser(selectedUserId);
            }
            else
            {
                RenderUsersPage();
            }
        }

        private async Task LoadLogsAsync()
        {
            var selectedFilter = LogUserFilterComboBox.SelectedItem as LogUserFilterItem;
            _allLogs = await _userAdminService.GetUserLogsAsync(selectedFilter?.UserId);
            RenderLogsPage();
        }

        private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedUser = UsersGrid.SelectedItem as User;
            if (_selectedUser == null)
                return;

            UsernameTextBox.Text = _selectedUser.Username;
            FullNameTextBox.Text = _selectedUser.FullName;
            ClearPasswordInput();
            IsAdminCheckBox.IsChecked = _selectedUser.IsAdmin;
            IsActiveCheckBox.IsChecked = _selectedUser.IsActive;
        }

        private void NewButton_Click(object sender, RoutedEventArgs e)
        {
            _selectedUser = null;
            UsersGrid.SelectedItem = null;
            UsernameTextBox.Text = string.Empty;
            FullNameTextBox.Text = string.Empty;
            ClearPasswordInput();
            IsAdminCheckBox.IsChecked = false;
            IsActiveCheckBox.IsChecked = true;
            UsernameTextBox.Focus();
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_userAdminService == null)
            {
                MessageBox.Show("Admin service is unavailable.", "Service Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                (bool Success, string Message) result;
                string selectedUserId;
                var username = UsernameTextBox.Text.Trim();
                var fullName = FullNameTextBox.Text.Trim();
                var isAdmin = IsAdminCheckBox.IsChecked == true;
                var isActive = IsActiveCheckBox.IsChecked == true;
                var password = GetPasswordInput();

                if (_selectedUser == null)
                {
                    var createResult = await _userAdminService.CreateUserAsync(
                        username,
                        fullName,
                        password,
                        isAdmin);
                    result = (createResult.Success, createResult.Message);
                    selectedUserId = createResult.UserId;
                }
                else
                {
                    result = await _userAdminService.UpdateUserAsync(
                        _selectedUser.UserId,
                        username,
                        fullName,
                        isAdmin,
                        isActive,
                        string.IsNullOrWhiteSpace(password) ? null : password);
                    selectedUserId = _selectedUser.UserId;
                }

                MessageBox.Show(result.Message, result.Success ? "Success" : "Validation", MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);

                if (!result.Success)
                    return;

                ClearPasswordInput();
                await LoadUsersAsync(selectedUserId);
                await LoadLogsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save user: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null)
            {
                MessageBox.Show("Select a user first.", "Delete User", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Delete user '{_selectedUser.Username}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
                return;

            try
            {
                var result = await _userAdminService.DeleteUserAsync(_selectedUser.UserId, _currentUserId);
                MessageBox.Show(result.Message, result.Success ? "Success" : "Validation", MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);

                if (!result.Success)
                    return;

                NewButton_Click(sender, e);
                await LoadUsersAsync();
                await LoadLogsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to delete user: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await RefreshDataAsync();
        }

        private async void RefreshLogsButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadLogsAsync();
        }

        private async void LogUserFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized)
                return;

            _logsCurrentPage = 1;
            await LoadLogsAsync();
        }

        private void SelectUser(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return;

            var user = _allUsers.FirstOrDefault(u => u.UserId == userId);
            if (user != null)
            {
                var userIndex = _allUsers.FindIndex(u => u.UserId == userId);
                _usersCurrentPage = (userIndex / _usersPageSize) + 1;
                RenderUsersPage();

                if (UsersGrid.ItemsSource is IEnumerable<User> pageUsers)
                {
                    var pageUser = pageUsers.FirstOrDefault(u => u.UserId == userId);
                    if (pageUser != null)
                    {
                        UsersGrid.SelectedItem = pageUser;
                        UsersGrid.ScrollIntoView(pageUser);
                    }
                }
            }
        }

        private void RenderUsersPage()
        {
            _usersTotalPages = Math.Max(1, (int)Math.Ceiling(_allUsers.Count / (double)_usersPageSize));
            _usersCurrentPage = Math.Clamp(_usersCurrentPage, 1, _usersTotalPages);

            var pageUsers = _allUsers
                .Skip((_usersCurrentPage - 1) * _usersPageSize)
                .Take(_usersPageSize)
                .ToList();

            UsersGrid.ItemsSource = pageUsers;
            UsersCurrentPageTextBox.Text = _usersCurrentPage.ToString();
            UsersTotalPagesTextBlock.Text = $"/ {_usersTotalPages}";
            UsersCountText.Text = $"{_allUsers.Count} total users";

            if (_allUsers.Count == 0)
            {
                UsersPageInfoText.Text = "No users to display";
            }
            else
            {
                var start = (_usersCurrentPage - 1) * _usersPageSize + 1;
                var end = Math.Min(_usersCurrentPage * _usersPageSize, _allUsers.Count);
                UsersPageInfoText.Text = $"Showing {start}-{end} of {_allUsers.Count} users";
            }

            UsersFirstPageButton.IsEnabled = _usersCurrentPage > 1;
            UsersPreviousPageButton.IsEnabled = _usersCurrentPage > 1;
            UsersNextPageButton.IsEnabled = _usersCurrentPage < _usersTotalPages;
            UsersLastPageButton.IsEnabled = _usersCurrentPage < _usersTotalPages;
        }

        private void RenderLogsPage()
        {
            _logsTotalPages = Math.Max(1, (int)Math.Ceiling(_allLogs.Count / (double)_logsPageSize));
            _logsCurrentPage = Math.Clamp(_logsCurrentPage, 1, _logsTotalPages);

            var pageLogs = _allLogs
                .Skip((_logsCurrentPage - 1) * _logsPageSize)
                .Take(_logsPageSize)
                .ToList();

            LogsGrid.ItemsSource = pageLogs;
            LogsCurrentPageTextBox.Text = _logsCurrentPage.ToString();
            LogsTotalPagesTextBlock.Text = $"/ {_logsTotalPages}";

            if (_allLogs.Count == 0)
            {
                LogsPageInfoText.Text = "No logs to display";
            }
            else
            {
                var start = (_logsCurrentPage - 1) * _logsPageSize + 1;
                var end = Math.Min(_logsCurrentPage * _logsPageSize, _allLogs.Count);
                LogsPageInfoText.Text = $"Showing {start}-{end} of {_allLogs.Count} logs";
            }

            LogsFirstPageButton.IsEnabled = _logsCurrentPage > 1;
            LogsPreviousPageButton.IsEnabled = _logsCurrentPage > 1;
            LogsNextPageButton.IsEnabled = _logsCurrentPage < _logsTotalPages;
            LogsLastPageButton.IsEnabled = _logsCurrentPage < _logsTotalPages;
        }

        private void GoToUsersPage(int page)
        {
            if (page < 1 || page > _usersTotalPages || page == _usersCurrentPage)
            {
                UsersCurrentPageTextBox.Text = _usersCurrentPage.ToString();
                return;
            }

            _usersCurrentPage = page;
            RenderUsersPage();
        }

        private void GoToLogsPage(int page)
        {
            if (page < 1 || page > _logsTotalPages || page == _logsCurrentPage)
            {
                LogsCurrentPageTextBox.Text = _logsCurrentPage.ToString();
                return;
            }

            _logsCurrentPage = page;
            RenderLogsPage();
        }

        private void UsersPaginationButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string action)
                return;

            switch (action)
            {
                case "First":
                    GoToUsersPage(1);
                    break;
                case "Previous":
                    GoToUsersPage(_usersCurrentPage - 1);
                    break;
                case "Next":
                    GoToUsersPage(_usersCurrentPage + 1);
                    break;
                case "Last":
                    GoToUsersPage(_usersTotalPages);
                    break;
            }
        }

        private void LogsPaginationButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string action)
                return;

            switch (action)
            {
                case "First":
                    GoToLogsPage(1);
                    break;
                case "Previous":
                    GoToLogsPage(_logsCurrentPage - 1);
                    break;
                case "Next":
                    GoToLogsPage(_logsCurrentPage + 1);
                    break;
                case "Last":
                    GoToLogsPage(_logsTotalPages);
                    break;
            }
        }

        private void UsersCurrentPageTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                if (int.TryParse(UsersCurrentPageTextBox.Text, out var page))
                    GoToUsersPage(page);
                else
                    UsersCurrentPageTextBox.Text = _usersCurrentPage.ToString();
            }
        }

        private void UsersCurrentPageTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(UsersCurrentPageTextBox.Text, out var page))
                GoToUsersPage(page);
            else
                UsersCurrentPageTextBox.Text = _usersCurrentPage.ToString();
        }

        private void LogsCurrentPageTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                if (int.TryParse(LogsCurrentPageTextBox.Text, out var page))
                    GoToLogsPage(page);
                else
                    LogsCurrentPageTextBox.Text = _logsCurrentPage.ToString();
            }
        }

        private void LogsCurrentPageTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(LogsCurrentPageTextBox.Text, out var page))
                GoToLogsPage(page);
            else
                LogsCurrentPageTextBox.Text = _logsCurrentPage.ToString();
        }

        private void UsersPageSizeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || UsersCurrentPageTextBox == null || UsersTotalPagesTextBlock == null)
                return;

            if (UsersPageSizeComboBox.SelectedItem is not ComboBoxItem selectedItem)
                return;

            if (!int.TryParse(selectedItem.Content?.ToString(), out var pageSize) || pageSize <= 0)
                return;

            _usersPageSize = pageSize;
            _usersCurrentPage = 1;
            RenderUsersPage();
        }

        private void LogsPageSizeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || LogsCurrentPageTextBox == null || LogsTotalPagesTextBlock == null)
                return;

            if (LogsPageSizeComboBox.SelectedItem is not ComboBoxItem selectedItem)
                return;

            if (!int.TryParse(selectedItem.Content?.ToString(), out var pageSize) || pageSize <= 0)
                return;

            _logsPageSize = pageSize;
            _logsCurrentPage = 1;
            RenderLogsPage();
        }

        private void ToggleUserPasswordBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_passwordVisible)
            {
                PasswordTextBox.Password = VisiblePasswordTextBox.Text;
                SetPasswordVisibility(false);
            }
            else
            {
                VisiblePasswordTextBox.Text = PasswordTextBox.Password;
                SetPasswordVisibility(true);
            }
        }

        private string GetPasswordInput()
        {
            return _passwordVisible ? VisiblePasswordTextBox.Text : PasswordTextBox.Password;
        }

        private void ClearPasswordInput()
        {
            PasswordTextBox.Password = string.Empty;
            VisiblePasswordTextBox.Text = string.Empty;
            SetPasswordVisibility(false);
        }

        private void SetPasswordVisibility(bool visible)
        {
            _passwordVisible = visible;
            PasswordTextBox.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
            VisiblePasswordTextBox.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            PasswordToggleText.Text = visible ? "Hide" : "Show";
        }
    }

}
