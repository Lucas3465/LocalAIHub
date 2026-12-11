
using System.Windows;
using System.Windows.Input;

namespace LocalAIHub.Windows;

public partial class RenameConversationWindow : Window
{
    public string NewTitle { get; private set; } = "";

    public RenameConversationWindow(string currentTitle)
    {
        InitializeComponent();

        ConversationTitleInput.Text = currentTitle;
        Loaded += (_, _) =>
        {
            ConversationTitleInput.Focus();
            ConversationTitleInput.SelectAll();
        };
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        string title = ConversationTitleInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            MessageBox.Show(
                "El nombre de la conversación no puede estar vacío.",
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );

            ConversationTitleInput.Focus();
            return;
        }

        NewTitle = title;
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void ConversationTitleInput_KeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            SaveButton_Click(sender, e);
        }
        else if (e.Key == Key.Escape)
        {
            DialogResult = false;
        }
    }
}
