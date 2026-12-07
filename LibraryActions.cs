using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace VoidAudio;
public partial class MainWindow
{
    private Button IconAct(string text,string glyph,Action action,bool primary=false)
    {
        var button=Act(text,action,primary);
        var content=new StackPanel{Orientation=Orientation.Horizontal};
        content.Children.Add(new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=15,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center});
        content.Children.Add(new TextBlock{Text=text,VerticalAlignment=VerticalAlignment.Center});
        button.Content=content;System.Windows.Automation.AutomationProperties.SetName(button,text);return button;
    }
}
