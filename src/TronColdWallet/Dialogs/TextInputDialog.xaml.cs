using System.Windows;

namespace TronColdWallet.Dialogs
{
    public partial class TextInputDialog : Window
    {
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string DefaultValue { get; set; } = "";
        public string InputText { get; private set; } = "";
        public bool Success { get; private set; } = false;

        public TextInputDialog(string title, string message, string defaultValue = "")
        {
            InitializeComponent();
            
            Title = title;
            Message = message;
            DefaultValue = defaultValue;
            InputText = defaultValue;
            
            DataContext = this;
            
            // Focus on text input when dialog opens
            Loaded += (s, e) => 
            {
                TextInput.Focus();
                TextInput.SelectAll();
            };
        }

        private void TextInput_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            InputText = TextInput.Text;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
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