using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace VoidAudio.Services;
public static class NameDialog
{
    public static string? Ask(Window owner, string title, string initial = "")
    {
        var win = new Window { Title = title, Owner = owner, Width = 420, Height = 235, WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize, Background = new SolidColorBrush(Color.FromRgb(10,20,30)), Foreground = Brushes.White };
        win.Resources.MergedDictionaries.Add(owner.Resources);
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 17, Margin = new Thickness(0,0,0,12) });
        var input = new TextBox { Text = initial, MaxLength = 70, Padding=new Thickness(10), Background=new SolidColorBrush(Color.FromRgb(22,38,53)), Foreground=Brushes.White }; panel.Children.Add(input);
        var confirm = new Button { Content = "Save chapter", IsDefault=true, Margin = new Thickness(0,18,0,0), HorizontalAlignment = HorizontalAlignment.Right, Style=(Style)owner.FindResource("PrimaryAction") };
        confirm.Click += (_,_) => { if (!string.IsNullOrWhiteSpace(input.Text)) win.DialogResult = true; };
        panel.Children.Add(confirm); win.Content = panel;
        win.Loaded += (_,_) => { input.Focus(); input.SelectAll(); };
        return win.ShowDialog() == true ? input.Text.Trim() : null;
    }
}
