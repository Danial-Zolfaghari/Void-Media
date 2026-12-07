using System.Windows;
namespace VoidAudio;
public partial class MainWindow
{
    private void RightPanelViewport_SizeChanged(object sender,SizeChangedEventArgs e)=>UpdateRightPanelHeights();
    private void UpdateRightPanelHeights()
    {
        if(RightPanelViewport==null||QueuePanelCard==null||NowPanelCard==null)return;
        double reserved=0;
        if(relatedRail!=null){relatedRail.Measure(new Size(Math.Max(1,RightPanelViewport.ActualWidth),double.PositiveInfinity));reserved=relatedRail.DesiredSize.Height;}
        double extra=Math.Max(0,RightPanelViewport.ActualHeight-reserved-775);
        QueuePanelCard.Height=304+extra*.6;
        NowPanelCard.Height=462+extra*.4;
    }
}
