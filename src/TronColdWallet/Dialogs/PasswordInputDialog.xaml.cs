using System.Windows;

namespace TronColdWallet.Dialogs
{
    public partial class PasswordInputDialog : Window
    {
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public bool IsConfirmation { get; set; } = false;
        public string Password { get; private set; } = "";
        public string ConfirmPassword { get; private set; } = "";
        public bool Success { get; private set; } = false;

        public PasswordInputDialog(string title, string message, bool isConfirmation = false)
        {
            InitializeComponent();
            
            Title = title;
            Message = message;
            IsConfirmation = isConfirmation;
            
            DataContext = this;
            
            // Focus on password input when dialog opens
            Loaded += (s, e) => PasswordInput.Focus();
        }

        private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            Password = PasswordInput.Password;
        }

        private void ConfirmPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ConfirmPassword = ConfirmPasswordInput.Password;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(Password))
            {
                MessageBox.Show("Password cannot be empty.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (IsConfirmation && Password != ConfirmPassword)
            {
                MessageBox.Show("Passwords do not match.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                ConfirmPasswordInput.Clear();
                ConfirmPasswordInput.Focus();
                return;
            }

            Success = true;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Success = false;
            DialogResult = false;
            Close();
        }
    }
}