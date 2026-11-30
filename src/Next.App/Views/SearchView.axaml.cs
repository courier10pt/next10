using Avalonia.Controls;
using Avalonia.Input;
using Next.App.ViewModels;

namespace Next.App.Views;

public partial class SearchView : UserControl
{
    public SearchView()
    {
        InitializeComponent();
        ResultsGrid.DoubleTapped += (_, _) => OpenSelected();
        ResultsGrid.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                OpenSelected();
                e.Handled = true;
            }
        };
        SearchBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Down && ResultsGrid.ItemsSource is not null)
            {
                ResultsGrid.Focus();
                if (ResultsGrid.SelectedIndex < 0)
                    ResultsGrid.SelectedIndex = 0;
                e.Handled = true;
            }
        };
        AttachedToVisualTree += (_, _) => SearchBox.Focus();
    }

    private void OpenSelected()
    {
        if (DataContext is SearchViewModel vm && vm.OpenSelectedCommand.CanExecute(null))
            vm.OpenSelectedCommand.Execute(null);
    }
}
