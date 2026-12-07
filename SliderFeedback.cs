using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
namespace VoidAudio;
public partial class MainWindow
{
    private void ApplyGlobalVolume() { double v=Math.Clamp(VolumeSlider.Value,0,1); player.Volume=v; VideoSurface.Volume=v; }
    private void InitializeSliderFeedback()
    {
        AttachSliderFeedback(HeroVolumeSlider,true); AttachSliderFeedback(NowVolumeSlider,true); AttachSliderFeedback(SeekSlider,false); AttachSliderFeedback(HeroSeekSlider,false);
        HeroVolumeSlider.ValueChanged+=(_,_)=>UpdateVolumeLabel(); UpdateVolumeLabel();
    }
    private void UpdateVolumeLabel() {
        if(VolumePercent!=null)VolumePercent.Text=$"{VolumeSlider.Value*100:0}%";
        if(HeroMuteButton!=null)HeroMuteButton.Content=VolumeSlider.Value<=0?"\uE74F":VolumeSlider.Value<.34?"\uE993":VolumeSlider.Value<.67?"\uE994":"\uE995";
    }
    private void AttachSliderFeedback(Slider slider,bool volume)
    {
        // Timeline clicks are committed below; WPF's built-in handler marks them handled
        // before ordinary instance handlers and only moves the visual thumb.
        slider.IsMoveToPointEnabled=volume;
        var tip=new ToolTip { PlacementTarget=slider,Placement=PlacementMode.Top,StaysOpen=true }; slider.ToolTip=tip;
        if(!volume){
            tip.Placement=PlacementMode.Custom;
            tip.CustomPopupPlacementCallback=(popupSize,targetSize,offset)=>new[]{new CustomPopupPlacement(new Point(-popupSize.Width/2,-popupSize.Height-10),PopupPrimaryAxis.Horizontal)};
        }
        string Label(double v)=>volume?$"{v*100:0}%":$"{Format(TimeSpan.FromSeconds(Math.Max(0,v)))} / {Format(TimeSpan.FromSeconds(slider.Maximum))}";
        void Show(bool pointer) {
            double v=slider.Value;
            if(pointer&&!volume&&!slider.IsMouseCaptureWithin&&!seeking) v=slider.Minimum+Math.Clamp((Mouse.GetPosition(slider).X-5.5)/Math.Max(1,slider.ActualWidth-11),0,1)*(slider.Maximum-slider.Minimum);
            tip.Content=Label(v);
            if(!volume){double x=Math.Clamp(Mouse.GetPosition(slider).X,0,Math.Max(0,slider.ActualWidth));tip.PlacementRectangle=new Rect(x,0,1,slider.ActualHeight);}
            tip.IsOpen=slider.IsEnabled&&slider.IsVisible;
        }
        slider.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(volume||!durationKnown||current==null)return;
            slider.ApplyTemplate();
            if(slider.Template.FindName("PART_Track",slider) is Track track && track.Thumb.IsMouseOver)return;
            seeking=true;slider.CaptureMouse();SeekToPoint(slider,e.GetPosition(slider));Show(false);e.Handled=true;
        };
        slider.MouseMove+=(_,e)=>{if(!volume&&slider.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)SeekToPoint(slider,e.GetPosition(slider));Show(true);};
        slider.PreviewMouseLeftButtonUp+=(_,e)=>{if(!volume&&slider.IsMouseCaptured){SeekToPoint(slider,e.GetPosition(slider));slider.ReleaseMouseCapture();seeking=false;tip.IsOpen=false;e.Handled=true;}};
        slider.LostMouseCapture+=(_,_)=>{if(!volume)seeking=false;};
        slider.MouseLeave+=(_,_)=>{if(!slider.IsMouseCaptureWithin)tip.IsOpen=false;};
        slider.ValueChanged+=(_,_)=>{tip.Content=Label(slider.Value);if(slider.IsMouseOver||slider.IsMouseCaptureWithin)Show(false);if(!volume&&seeking)PositionText.Text=Format(TimeSpan.FromSeconds(slider.Value));};
        slider.AddHandler(Thumb.DragStartedEvent,new DragStartedEventHandler((_,_)=>{if(!volume)seeking=true;Show(false);}),true);
        slider.AddHandler(Thumb.DragCompletedEvent,new DragCompletedEventHandler((_,_)=>{if(!volume){if(durationKnown)SetPosition(TimeSpan.FromSeconds(slider.Value));seeking=false;}tip.IsOpen=false;}),true);
        slider.PreviewKeyUp+=(_,e)=>{if(!volume&&e.Key is Key.Left or Key.Right or Key.Home or Key.End or Key.PageDown or Key.PageUp){SetPosition(TimeSpan.FromSeconds(slider.Value));e.Handled=true;}};
        slider.Unloaded+=(_,_)=>tip.IsOpen=false;
    }
    private void SeekToPoint(Slider slider,Point point)
    {
        if(!durationKnown||current==null)return;
        slider.ApplyTemplate();
        if(slider.Template.FindName("PART_Track",slider) is not Track track)return;
        double value=Math.Clamp(track.ValueFromPoint(slider.TranslatePoint(point,track)),slider.Minimum,slider.Maximum);
        if(!double.IsFinite(value))return;
        slider.SetCurrentValue(Slider.ValueProperty,value);
        SetPosition(TimeSpan.FromSeconds(value));
        PositionText.Text=Format(TimeSpan.FromSeconds(value));
    }
}

