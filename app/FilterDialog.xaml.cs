using System.Windows;
using Wpf.Ui.Controls;

namespace XtraSync;

public partial class FilterDialog : FluentWindow
{
    public FilterDialog(FilterSettings settings)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        DataContext = new FilterDialogViewModel(settings);
    }

    public FilterSettings Settings => ((FilterDialogViewModel)DataContext).ToSettings();

    private void SaveFilters(object sender, RoutedEventArgs e) => DialogResult = true;
}
