
using System.Windows;

namespace LocalAIHub.Windows;

public partial class DeleteModelWindow : Window
{
    public DeleteModelWindow(string modelName)
    {
        InitializeComponent();

        ModelNameText.Text = modelName;
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
