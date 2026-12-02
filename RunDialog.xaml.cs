using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace GestionnaireDesTaches98;

public partial class RunDialog : RetroWindow
{
    public RunDialog(Window owner)
    {
        InitializeComponent();
        Owner = owner;
        Loaded += (_, _) => CommandText.Focus();
    }

    public string Command => CommandText.Text;

    private void AcceptCommand(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void UpdateOkButton(object sender, TextChangedEventArgs e)
    {
        OkButton.IsEnabled = !string.IsNullOrWhiteSpace(CommandText.Text);
    }

    private void BrowseForProgram(object sender, RoutedEventArgs e)
    {
        OpenFileDialog picker = new()
        {
            Title = "Parcourir",
            Filter = "Programmes (*.exe)|*.exe|Tous les fichiers (*.*)|*.*",
        };
        if (picker.ShowDialog(this) == true)
        {
            CommandText.Text = picker.FileName;
        }
    }
}
