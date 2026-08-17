using System.Windows;

namespace TesthousApp
{
    public enum SendOption { None, Print, Email }

    public partial class SendOptionsDialog : Window
    {
        public SendOption SelectedOption { get; private set; } = SendOption.None;

        public SendOptionsDialog()
        {
            InitializeComponent();
        }

        private void PrintOption_Click(object sender, RoutedEventArgs e)
        {
            SelectedOption = SendOption.Print;
            DialogResult = true;
        }

        private void EmailOption_Click(object sender, RoutedEventArgs e)
        {
            SelectedOption = SendOption.Email;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}