using System.Windows.Controls;
using System.Windows.Media;
using VoidAudio.Models;
namespace VoidAudio;
public partial class MainWindow
{
    private readonly List<(Track track,Button button,TextBlock status)> detailQueueRows=[];
    private void UpdateDetailQueueMarkers()
    {
        foreach(var (track,button,status) in detailQueueRows){
            bool active=ReferenceEquals(track,current);
            button.Background=active?Ink("#A0203D50"):Brushes.Transparent;
            button.BorderBrush=active?Ink("#6858D6E4"):Brushes.Transparent;
            button.Foreground=active?Ink("#E3F9FF"):Ink("#AFC9DE");
            status.Text=active?(playing?"▶ Playing":"Ⅱ Paused"):"";
            button.ToolTip=active?(playing?"Currently playing":"Current media · paused"):"Play this media";
        }
    }
}
