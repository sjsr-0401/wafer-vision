using System.Windows;
using WaferVision.ViewModels;

namespace WaferVision.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
