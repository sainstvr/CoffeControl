using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace CoffeeControl {
partial class Dashboard {
    static TimeSpan MotionTime(int milliseconds){
        return TimeSpan.FromMilliseconds(milliseconds * 1.4);
    }

    static bool MotionEnabled {
        get { return SystemParameters.ClientAreaAnimation && !(InputManager.Current.MostRecentInputDevice is KeyboardDevice); }
    }

    static DoubleAnimation Ease(double from, double to, int milliseconds){
        return new DoubleAnimation(from, to, MotionTime(milliseconds)){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},
            FillBehavior=FillBehavior.Stop
        };
    }

    static void Enter(FrameworkElement element){
        if(!MotionEnabled)return;
        var shift=new TranslateTransform();
        element.RenderTransform=shift;
        shift.BeginAnimation(TranslateTransform.YProperty,Ease(9,0,200));
        element.BeginAnimation(OpacityProperty,Ease(.35,1,160));
    }

    static void PressFeedback(Button button){
        button.PreviewMouseLeftButtonDown+=(sender,args)=>{
            if(!MotionEnabled || args.StylusDevice!=null)return;
            var scale=new ScaleTransform();
            button.RenderTransformOrigin=new Point(.5,.5);
            button.RenderTransform=scale;
            var press=Ease(1,.96,100);
            press.AutoReverse=true;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,press);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,press);
        };
    }

    static void RevealChart(Canvas layer){
        if(!MotionEnabled)return;
        var clip=new RectangleGeometry(new Rect(0,0,628,166));
        layer.Clip=clip;
        var reveal=new RectAnimation(new Rect(0,0,64,166),clip.Rect,MotionTime(280)){
            EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},
            FillBehavior=FillBehavior.Stop
        };
        clip.BeginAnimation(RectangleGeometry.RectProperty,reveal);
    }

    static void AddSteam(Border banner){
        var label=banner.Child;
        banner.Child=null;
        var overlay=new Grid{ClipToBounds=true,IsHitTestVisible=false};
        overlay.Children.Add(label);
        banner.Child=overlay;
        // The cup is centred at roughly 74% of the photograph's width.
        var steam=new Canvas{Width=94,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,0,119,0)};
        overlay.Children.Add(steam);
        for(int i=0;i<3;i++){
            var wisp=new Path{
                Data=Geometry.Parse("M 15,90 C -10,60 40,52 14,23 Q 2,10 18,-6"),
                Stroke=Brushes.FloralWhite,StrokeThickness=8,Opacity=0,
                Effect=new BlurEffect{Radius=14},RenderTransform=new TranslateTransform()
            };
            Canvas.SetLeft(wisp,i*30);
            steam.Children.Add(wisp);
        }
        Action breathe=()=>{
            if(!MotionEnabled)return;
            int index=0;
            foreach(Path wisp in steam.Children){
                var delay=MotionTime(220*index++);
                var rise=new DoubleAnimation(32,-62,MotionTime(2100)){BeginTime=delay,FillBehavior=FillBehavior.Stop};
                var fade=new DoubleAnimation(0,.42,MotionTime(1050)){AutoReverse=true,BeginTime=delay,FillBehavior=FillBehavior.Stop};
                wisp.RenderTransform.BeginAnimation(TranslateTransform.YProperty,rise);
                wisp.BeginAnimation(OpacityProperty,fade);
            }
        };
        banner.Loaded+=(sender,args)=>breathe();
        banner.MouseEnter+=(sender,args)=>{if(args.StylusDevice==null)breathe();};
    }
}
}
