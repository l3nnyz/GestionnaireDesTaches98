using System.Windows;
using System.Windows.Controls;

namespace GestionnaireDesTaches98;

public partial class MessageDialog : RetroWindow
{
    private MessageDialog(Window owner, string title)
    {
        InitializeComponent();
        Owner = owner;
        Title = title;
    }

    public static void ShowDetail(Window owner, string title, string detail)
    {
        MessageDialog dialog = new(owner, title);
        dialog.DetailText.Text = detail;
        dialog.DetailText.Visibility = Visibility.Visible;
        dialog.AddButton("OK", accepts: true, isDefault: true, isCancel: true);
        dialog.ShowDialog();
    }

    public static void ShowError(Window owner, string title, string message)
    {
        MessageDialog dialog = new(owner, title);
        dialog.ShowMessage(message);
        dialog.AddButton("OK", accepts: true, isDefault: true, isCancel: true);
        dialog.ShowDialog();
    }

    public static bool Confirm(Window owner, string title, string question)
    {
        MessageDialog dialog = new(owner, title);
        dialog.ShowMessage(question);
        dialog.AddButton("Oui", accepts: true, isDefault: true, isCancel: false);
        dialog.AddButton("Non", accepts: false, isDefault: false, isCancel: true);
        return dialog.ShowDialog() == true;
    }

    private void ShowMessage(string message)
    {
        MessageText.Text = message;
        MessageText.Visibility = Visibility.Visible;
    }

    private void AddButton(string label, bool accepts, bool isDefault, bool isCancel)
    {
        Button button = new()
        {
            Content = label,
            MinWidth = 75,
            Margin = new Thickness(3, 0, 3, 0),
            IsDefault = isDefault,
            IsCancel = isCancel,
        };
        button.Click += (_, _) => DialogResult = accepts;
        ButtonRow.Children.Add(button);
    }
}
