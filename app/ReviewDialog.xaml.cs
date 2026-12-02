using System.Windows;
using Wpf.Ui.Controls;

namespace XtraSync;

public partial class ReviewDialog : FluentWindow
{
    public ReviewDialog(MirrorPlan plan)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        DataContext = new ReviewDialogViewModel(plan);
    }

    private void Apply(object sender, RoutedEventArgs e) => DialogResult = true;
}
