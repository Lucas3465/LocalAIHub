
using System.Windows;

namespace LocalAIHub.Windows;

public partial class DeleteConversationWindow : Window
{
    public DeleteConversationWindow(string conversationTitle)
    {
        InitializeComponent();

        ConversationTitleText.Text = conversationTitle;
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
