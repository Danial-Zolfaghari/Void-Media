using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VoidAudio.Services;
namespace VoidAudio;
public partial class MainWindow
{
    private void PrepareArtworkDraft(){
        if(settingsDraft==null)return;
        if(settingsDraft.ArtworkIntervalSeconds==0){
            foreach(string section in ArtworkSections)if(string.IsNullOrEmpty(settingsDraft.SectionImages.GetValueOrDefault(section))){
                if(SectionArtwork(section).Source is BitmapImage image){
                    string uri=image.UriSource.ToString();
                    int start=uri.LastIndexOf("scene-",StringComparison.Ordinal);
                    settingsDraft.SectionImages[section]=start>=0&&int.TryParse(uri.Substring(start+6,2),out int index)?"builtin:"+index:uri;
                }
            }
        }
        string folder=Path.Combine(DataPaths.Root,"Backgrounds");
        for(int i=0;i<settingsDraft.CustomArtwork.Count;i++){
            string source=settingsDraft.CustomArtwork[i];
            if(Path.GetDirectoryName(source)==folder)continue;
            try{
                Directory.CreateDirectory(folder);string destination=Path.Combine(folder,Guid.NewGuid().ToString("N")+Path.GetExtension(source));File.Copy(source,destination);
                settingsDraft.CustomArtwork[i]=destination;
                foreach(string section in ArtworkSections)if(settingsDraft.SectionImages.GetValueOrDefault(section)==source)settingsDraft.SectionImages[section]=destination;
            }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){MessageBox.Show(this,"Could not copy background image: "+ex.Message,"Background image");}
        }
    }
    private void ConfigureArtworkRotation(){
        dashboardArtworkTimer.Stop();
        if(preferences.ArtworkIntervalSeconds>0){dashboardArtworkTimer.Interval=TimeSpan.FromSeconds(Math.Clamp(preferences.ArtworkIntervalSeconds,5,86400));if(IsLoaded)dashboardArtworkTimer.Start();}
        if(sectionArtwork.Count>0)UpdateAllArtwork();
    }
    private static ImageSource LoadChosenArtwork(string choice,int fallback=0){
        try{
            if(choice.StartsWith("builtin:")&&int.TryParse(choice[8..],out int index))return LoadArtwork(Math.Clamp(index,1,ArtworkCount));
            var image=new BitmapImage();image.BeginInit();image.UriSource=new Uri(choice,UriKind.Absolute);image.DecodePixelWidth=1600;image.CacheOption=BitmapCacheOption.OnLoad;image.EndInit();image.Freeze();return image;
        }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.IO.FileFormatException){return LoadArtwork(fallback%ArtworkCount+1);}
    }
    private void BuildArtworkSettings(StackPanel body){
        if(settingsDraft==null)return;
        var panel=new StackPanel();panel.Children.Add(SectionTitle("Background artwork"));
        var rotate=new CheckBox{IsChecked=settingsDraft.ArtworkIntervalSeconds>0,Style=(Style)FindResource("SettingSwitch")};
        var seconds=new TextBox{Text=Math.Max(5,settingsDraft.ArtworkIntervalSeconds==0?60:settingsDraft.ArtworkIntervalSeconds).ToString(),Width=90,Background=Ink("#0D1F2C"),Foreground=Ink("#DCEBFA"),BorderBrush=Ink("#28485C"),Padding=new Thickness(8,5,8,5),VerticalContentAlignment=VerticalAlignment.Center};
        seconds.IsEnabled=rotate.IsChecked==true;
        rotate.Checked+=(_,_)=>{seconds.IsEnabled=true;settingsDraft.ArtworkIntervalSeconds=int.TryParse(seconds.Text,out int n)?Math.Clamp(n,5,86400):60;};
        rotate.Unchecked+=(_,_)=>{seconds.IsEnabled=false;settingsDraft.ArtworkIntervalSeconds=0;};
        seconds.LostFocus+=(_,_)=>{int n=int.TryParse(seconds.Text,out int parsed)?Math.Clamp(parsed,5,86400):60;seconds.Text=n.ToString();if(rotate.IsChecked==true)settingsDraft.ArtworkIntervalSeconds=n;};
        panel.Children.Add(SettingRow("Rotate images","Turn off to keep the current images still",rotate));
        panel.Children.Add(SettingRow("Change every (seconds)","5–86400 seconds; selected section images stay fixed",seconds));
        panel.Children.Add(Act("Add your images…",()=>{
            var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Images|*.png;*.jpg;*.jpeg;*.bmp;*.webp"};if(dialog.ShowDialog(this)!=true)return;
            foreach(string file in dialog.FileNames){
                try{
                    // Decode before retaining the file in the draft.
                    var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.UriSource=new Uri(file);bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.DecodePixelWidth=320;bitmap.EndInit();
                    if(!settingsDraft.CustomArtwork.Contains(file,StringComparer.OrdinalIgnoreCase))settingsDraft.CustomArtwork.Add(file);
                }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException){MessageBox.Show(this,"Could not load "+Path.GetFileName(file)+": "+ex.Message,"Background image");}
            }
            BuildRichPage();
        }));
        foreach(string section in ArtworkSections){
            var options=new List<KeyValuePair<string,string>>{new("","Automatic")};
            options.AddRange(Enumerable.Range(1,ArtworkCount).Select(i=>new KeyValuePair<string,string>("builtin:"+i,$"Included image {i:00}")));
            options.AddRange(settingsDraft.CustomArtwork.Select(p=>new KeyValuePair<string,string>(p,Path.GetFileName(p))));
            var combo=new ComboBox{ItemsSource=options,DisplayMemberPath="Value",SelectedValuePath="Key",SelectedValue=settingsDraft.SectionImages.GetValueOrDefault(section,""),Width=175};
            var preview=new Image{Width=100,Height=55,Stretch=Stretch.UniformToFill,Margin=new Thickness(0,0,8,0)};
            void Preview(){string choice=combo.SelectedValue as string??"";preview.Source=choice.Length==0?SectionArtwork(section).Source:LoadChosenArtwork(choice);}
            Preview();combo.SelectionChanged+=(_,_)=>{settingsDraft.SectionImages[section]=combo.SelectedValue as string??"";Preview();};
            var selection=new StackPanel{Orientation=Orientation.Horizontal};selection.Children.Add(preview);selection.Children.Add(combo);
            panel.Children.Add(SettingRow(char.ToUpperInvariant(section[0])+section[1..],"Choose an image, or follow rotation",selection));
        }
        body.Children.Add(Box(panel));
    }
}
