using System.Windows.Controls;
using TronColdWallet.ViewModels;

namespace TronColdWallet.Views
{
    /// <summary>
    /// Interaction logic for DataImportView.xaml
    /// </summary>
    public partial class DataImportView : UserControl
    {
        public DataImportView()
        {
            InitializeComponent();
        }

        public DataImportView(DataImportViewModel viewModel) : this()
        {
            DataContext = viewModel;
        }
    }
}
