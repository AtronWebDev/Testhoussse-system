using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TesthousApp.Data;

namespace TesthousApp
{
    public partial class LogsAndShiftsPanel : UserControl
    {
        private readonly UserAdminService _userAdminService;
        private bool _isInitialized;
        private string _currentUserId;
        private List<UserLogEntry> _allLogs = new();
        private List<ShiftScheduleItem> _allShifts = new();
        private ShiftScheduleItem _selectedShift;
        private int _logsCurrentPage = 1;
        private int _logsTotalPages = 1;
        private int _logsPageSize = 20;

        public LogsAndShiftsPanel()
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

            await LoadUsersForFilterAsync();
            await LoadLogsAsync();
            await LoadShiftsAsync(_selectedShift?.ShiftName);
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (_isInitialized)
                return;

            _isInitialized = true;
            await RefreshDataAsync();
        }

        private async Task LoadUsersForFilterAsync()
        {
            var users = await _userAdminService.GetUsersAsync(includeInactive: true);
            var previousFilter = LogUserFilterComboBox.SelectedItem as LogUserFilterItem;

            var filterItems = new List<LogUserFilterItem>
            {
                new LogUserFilterItem { DisplayText = "All users", UserId = null }
            };

            filterItems.AddRange(users.Select(u => new LogUserFilterItem
            {
                DisplayText = $"{u.Username} ({u.UserId})",
                UserId = u.UserId
            }));

            LogUserFilterComboBox.ItemsSource = filterItems;

            if (!string.IsNullOrWhiteSpace(previousFilter?.UserId))
            {
                LogUserFilterComboBox.SelectedItem =
                    filterItems.FirstOrDefault(item => item.UserId == previousFilter.UserId);
            }

            if (LogUserFilterComboBox.SelectedItem == null)
            {
                LogUserFilterComboBox.SelectedIndex = 0;
            }
        }

        private async Task LoadLogsAsync()
        {
            var selectedFilter = LogUserFilterComboBox.SelectedItem as LogUserFilterItem;
            _allLogs = await _userAdminService.GetUserLogsAsync(selectedFilter?.UserId);
            RenderLogsPage();
        }

        private async Task LoadShiftsAsync(string selectedShiftName = null)
        {
            var shifts = await _userAdminService.GetShiftsAsync();
            _allShifts = shifts
                .Select(shift => new ShiftScheduleItem
                {
                    ShiftName = shift.ShiftName,
                    StartTime = shift.StartTime,
                    EndTime = shift.EndTime
                })
                .ToList();

            ShiftsGrid.ItemsSource = _allShifts;

            if (_allShifts.Count == 0)
            {
                SetSelectedShift(null);
                return;
            }

            if (!string.IsNullOrWhiteSpace(selectedShiftName))
            {
                var selected = _allShifts.FirstOrDefault(s =>
                    string.Equals(s.ShiftName, selectedShiftName, StringComparison.OrdinalIgnoreCase));
                if (selected != null)
                {
                    ShiftsGrid.SelectedItem = selected;
                    ShiftsGrid.ScrollIntoView(selected);
                    return;
                }
            }

            SetSelectedShift(ShiftsGrid.SelectedItem as ShiftScheduleItem);
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await RefreshDataAsync();
        }

        private async void LogUserFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized)
                return;

            _logsCurrentPage = 1;
            await LoadLogsAsync();
        }

        private void ShiftsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SetSelectedShift(ShiftsGrid.SelectedItem as ShiftScheduleItem);
        }

        private async void SaveShiftButton_Click(object sender, RoutedEventArgs e)
        {
            if (_userAdminService == null)
            {
                MessageBox.Show("Admin service is unavailable.", "Service Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (_selectedShift == null)
            {
                MessageBox.Show("Select a shift first.", "Update Shift", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!TryParseShiftTime(ShiftStartTimeTextBox.Text, out var startTime))
            {
                MessageBox.Show("Invalid start time. Use HH:mm format, for example 06:00.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                ShiftStartTimeTextBox.Focus();
                return;
            }

            if (!TryParseShiftTime(ShiftEndTimeTextBox.Text, out var endTime))
            {
                MessageBox.Show("Invalid end time. Use HH:mm format, for example 18:00.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                ShiftEndTimeTextBox.Focus();
                return;
            }

            try
            {
                var result = await _userAdminService.UpdateShiftWindowAsync(
                    _selectedShift.ShiftName,
                    startTime,
                    endTime);

                MessageBox.Show(
                    result.Message,
                    result.Success ? "Success" : "Validation",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);

                if (!result.Success)
                    return;

                await LoadShiftsAsync(_selectedShift.ShiftName);
                await LoadLogsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to update shift: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearShiftSelectionButton_Click(object sender, RoutedEventArgs e)
        {
            ShiftsGrid.SelectedItem = null;
            SetSelectedShift(null);
        }

        private void SetSelectedShift(ShiftScheduleItem shift)
        {
            _selectedShift = shift;
            if (shift == null)
            {
                SelectedShiftTextBlock.Text = "Select a shift to edit.";
                ShiftStartTimeTextBox.Text = string.Empty;
                ShiftEndTimeTextBox.Text = string.Empty;
                return;
            }

            SelectedShiftTextBlock.Text = $"Editing shift: {shift.ShiftName}";
            ShiftStartTimeTextBox.Text = shift.StartTimeDisplay;
            ShiftEndTimeTextBox.Text = shift.EndTimeDisplay;
        }

        private static bool TryParseShiftTime(string input, out TimeSpan time)
        {
            input = (input ?? string.Empty).Trim();
            var formats = new[] { @"h\:mm", @"hh\:mm", @"h\:mm\:ss", @"hh\:mm\:ss" };

            if (TimeSpan.TryParseExact(input, formats, CultureInfo.InvariantCulture, out time))
            {
                return IsClockTime(time);
            }

            if (TimeSpan.TryParse(input, out time))
            {
                return IsClockTime(time);
            }

            return false;
        }

        private static bool IsClockTime(TimeSpan time)
        {
            return time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);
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

        private void LogsCurrentPageTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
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

        private class ShiftScheduleItem
        {
            public string ShiftName { get; set; }
            public TimeSpan StartTime { get; set; }
            public TimeSpan EndTime { get; set; }
            public string StartTimeDisplay => StartTime.ToString(@"hh\:mm");
            public string EndTimeDisplay => EndTime.ToString(@"hh\:mm");
        }
    }
}
