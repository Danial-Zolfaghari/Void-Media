using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using VoidAudio.Models;
namespace VoidAudio.Services;
public static class PlaylistDialog
{
    private static Brush Ink(string hex)=>(Brush)new BrushConverter().ConvertFromString(hex)!;
    private static TextBlock Text(string text,double size=13,string color="#DCEBFA")=>new(){Text=text,FontSize=size,Foreground=Ink(color),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    private static Button Action(Window owner,string text,bool primary=false)=>new(){Content=text,MinWidth=105,Height=38,Margin=new Thickness(5,0,0,0),Style=(Style)owner.FindResource(primary?"PrimaryAction":"TextAction"),BorderThickness=new Thickness(primary?0:1),Background=Ink(primary?"#12CFE0":"#0C1B28"),Foreground=Ink(primary?"#04121D":"#B8D4E8")};
    private static TextBox Field(string text="")=>new(){Text=text,Padding=new Thickness(12),Background=Ink("#0A1823"),Foreground=Ink("#E2F3FF"),BorderBrush=Ink("#24495D"),BorderThickness=new Thickness(1),FontSize=14,CaretBrush=Ink("#24DDEA")};
    private static (Window Window,Grid Body) Shell(Window owner,string title,string subtitle,int height)
    {
        var w=new Window{Owner=owner,Title=title,Icon=owner.Icon,Width=640,Height=height,MinHeight=height,ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.None,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Ink("#07111B"),Foreground=Ink("#DCEBFA")};
        WindowChrome.SetWindowChrome(w,new WindowChrome{CaptionHeight=45,GlassFrameThickness=new Thickness(0),ResizeBorderThickness=new Thickness(0),UseAeroCaptionButtons=false});
        w.Resources.MergedDictionaries.Add(owner.Resources);
        var root=new Grid{Margin=new Thickness(24)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());
        w.Content=new Border{BorderBrush=Ink("#236079"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(16),Child=root};
        var header=new DockPanel{Margin=new Thickness(0,0,0,22)};
        var close=Action(owner,"×");close.MinWidth=32;close.Width=32;close.Height=32;close.VerticalAlignment=VerticalAlignment.Top;close.Click+=(_,_)=>w.DialogResult=false;WindowChrome.SetIsHitTestVisibleInChrome(close,true);DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
        var icon=new Border{Width=44,Height=44,CornerRadius=new CornerRadius(12),Background=Ink("#123441"),Margin=new Thickness(0,0,14,0),Child=new TextBlock{Text="\uE8F1",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=23,Foreground=Ink("#28E3EF"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};header.Children.Add(icon);
        var copy=new StackPanel();var heading=Text(title,23);heading.FontWeight=FontWeights.SemiBold;copy.Children.Add(heading);var sub=Text(subtitle,12,"#81A8C2");sub.Margin=new Thickness(0,7,0,0);copy.Children.Add(sub);header.Children.Add(copy);root.Children.Add(header);
        var body=new Grid();Grid.SetRow(body,1);root.Children.Add(body);return(w,body);
    }
    public static (string Name,string Description)? Edit(Window owner,string name="",string description="")
    {
        var (w,body)=Shell(owner,name.Length==0?"Create playlist":"Edit playlist","A space for your favorite sounds and stories.",460);
        var form=new StackPanel();body.Children.Add(form);
        form.Children.Add(Text("PLAYLIST NAME",10,"#45DAE6"));var title=Field(name);title.MaxLength=70;title.Margin=new Thickness(0,9,0,20);form.Children.Add(title);
        form.Children.Add(Text("DESCRIPTION  ·  OPTIONAL",10,"#81A8C2"));var desc=Field(description);desc.MaxLength=350;desc.Height=100;desc.AcceptsReturn=true;desc.TextWrapping=TextWrapping.Wrap;desc.Margin=new Thickness(0,9,0,10);form.Children.Add(desc);
        var hint=Text("Give your collection a name. You can add music and videos next.",11,"#729AB6");hint.TextWrapping=TextWrapping.Wrap;form.Children.Add(hint);
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};body.Children.Add(footer);
        var cancel=Action(owner,"Cancel");cancel.IsCancel=true;footer.Children.Add(cancel);var save=Action(owner,name.Length==0?"Create playlist":"Save changes",true);save.IsDefault=true;save.IsEnabled=!string.IsNullOrWhiteSpace(name);footer.Children.Add(save);
        title.TextChanged+=(_,_)=>save.IsEnabled=!string.IsNullOrWhiteSpace(title.Text);save.Click+=(_,_)=>w.DialogResult=true;w.Loaded+=(_,_)=>{title.Focus();title.SelectAll();};
        return w.ShowDialog()==true?(title.Text.Trim(),desc.Text.Trim()):null;
    }
    public static IReadOnlyList<Track>? Pick(Window owner,IEnumerable<Track> source,IEnumerable<string> existing)
    {
        var all=source.ToArray();var have=existing.ToHashSet(StringComparer.OrdinalIgnoreCase);var picked=new HashSet<Track>();string filter="All media";
        var (w,body)=Shell(owner,"Add media to playlist","Choose music and videos from your library.",660);
        var dock=new DockPanel();body.Children.Add(dock);var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);dock.Children.Add(head);
        var search=Field();search.ToolTip="Search title, artist or collection";search.SetValue(System.Windows.Automation.AutomationProperties.NameProperty,"Search media");var searchLabel=Text("SEARCH YOUR LIBRARY",10,"#81A8C2");searchLabel.Margin=new Thickness(0,0,0,8);head.Children.Add(searchLabel);head.Children.Add(search);
        var tabs=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,12)};head.Children.Add(tabs);
        var footer=new DockPanel{Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(footer,Dock.Bottom);dock.Children.Add(footer);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(buttons,Dock.Right);footer.Children.Add(buttons);var cancel=Action(owner,"Cancel");cancel.IsCancel=true;buttons.Children.Add(cancel);var add=Action(owner,"Add selected",true);add.IsEnabled=false;buttons.Children.Add(add);var count=Text("0 selected",12,"#81A8C2");footer.Children.Add(count);
        var selectionTemplate=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
<DockPanel><Border x:Name="box" Width="18" Height="18" CornerRadius="5" Background="#081822" BorderBrush="#466277" BorderThickness="1" Margin="0,0,12,0" VerticalAlignment="Center"><TextBlock x:Name="tick" Text="✓" Foreground="#05131D" HorizontalAlignment="Center" VerticalAlignment="Center" Visibility="Collapsed"/></Border><ContentPresenter VerticalAlignment="Center"/></DockPanel>
<ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="box" Property="Background" Value="#20D7E6"/><Setter TargetName="box" Property="BorderBrush" Value="#20D7E6"/><Setter TargetName="tick" Property="Visibility" Value="Visible"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.5"/></Trigger></ControlTemplate.Triggers></ControlTemplate>
""");
        var panel=new StackPanel();dock.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden});
        void Update(){count.Text=$"{picked.Count} selected";add.IsEnabled=picked.Count>0;add.Content=picked.Count==0?"Add selected":$"Add {picked.Count} items";}
        void Refresh(){
            panel.Children.Clear();string q=search.Text.Trim();
            foreach(var t in all.Where(t=>(filter=="All media"||(filter=="Videos")==t.IsVideo)&&(t.DisplayTitle.Contains(q,StringComparison.OrdinalIgnoreCase)||t.ArtistLabel.Contains(q,StringComparison.OrdinalIgnoreCase)||t.Collection.Contains(q,StringComparison.OrdinalIgnoreCase)))) {
                var row=new DockPanel();var duration=Text(have.Contains(t.Path)?"Already added":t.LengthLabel,11,"#7097B1");duration.Margin=new Thickness(10,0,4,0);DockPanel.SetDock(duration,Dock.Right);row.Children.Add(duration);
                row.Children.Add(new Image{Source=MainWindow.TrackArt(t),Width=44,Height=44,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,12,0)});
                var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};var title=Text(t.DisplayTitle,13);title.TextWrapping=TextWrapping.NoWrap;info.Children.Add(title);var meta=Text($"{t.Kind}  ·  {t.ArtistLabel}  ·  {t.Format}",11,"#81A8C2");meta.Margin=new Thickness(0,5,0,0);info.Children.Add(meta);row.Children.Add(info);
                var check=new CheckBox{Template=selectionTemplate,Content=row,HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center,IsEnabled=!have.Contains(t.Path),IsChecked=have.Contains(t.Path)||picked.Contains(t),Margin=new Thickness(10),Foreground=Ink("#30DFEA")};
                var card=new Border{Child=check,Background=Ink("#0D202D"),BorderBrush=Ink(picked.Contains(t)?"#24DDEA":"#1B394B"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Margin=new Thickness(0,0,0,8)};
                check.Checked+=(_,_)=>{picked.Add(t);card.BorderBrush=Ink("#24DDEA");Update();};check.Unchecked+=(_,_)=>{picked.Remove(t);card.BorderBrush=Ink("#1B394B");Update();};panel.Children.Add(card);
            }
            if(panel.Children.Count==0)panel.Children.Add(Text(all.Length==0?"Import media into your library to get started.":"No matching media in this tab.",14,"#81A8C2"));
            foreach(Button tab in tabs.Children)tab.Background=Ink(Equals(tab.Content,filter)?"#164354":"#0C1B28");
        }
        foreach(string value in new[]{"All media","Music","Videos"}){var tab=Action(owner,value);tab.MinWidth=90;tab.Click+=(_,_)=>{filter=value;Refresh();};tabs.Children.Add(tab);}
        search.TextChanged+=(_,_)=>Refresh();Refresh();add.Click+=(_,_)=>w.DialogResult=true;
        return w.ShowDialog()==true?all.Where(picked.Contains).ToArray():null;
    }
}
