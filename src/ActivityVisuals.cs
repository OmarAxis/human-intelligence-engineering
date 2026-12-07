using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HumanIntelligence {
    internal sealed partial class InteractiveBoard {
        private FrameworkElement LocationMap(){
            var grid=new Grid{Width=480,Height=260,FlowDirection=FlowDirection.LeftToRight};
            grid.Children.Add(new Image{Source=new BitmapImage(new Uri(Path.GetFullPath(map))),Stretch=Stretch.Fill});
            var pins=new Canvas();grid.Children.Add(pins);
            var x=new[]{112,95,345};var y=new[]{65,194,145};
            for(int i=0;i<3;i++){
                var text=Design.Text(rule.Groups[i]+" · "+N(work.Values[i]),15,"#ffffff",true);
                text.FlowDirection=ar?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
                text.Margin=new Thickness(0);text.MaxWidth=145;
                var pin=Design.Card(text,new[]{"#2d6650","#944d36","#3a6576"}[i],8);
                pin.Measure(new Size(170,120));
                Canvas.SetLeft(pin,x[i]-pin.DesiredSize.Width/2);Canvas.SetTop(pin,y[i]-15);pins.Children.Add(pin);
            }
            return Design.Card(new Viewbox{Child=grid,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Top},"#eceddd",6);
        }
        private FrameworkElement PredictionChart(){
            var panel=new StackPanel();
            panel.Children.Add(Design.Text(rule.Unit,16,Design.Teal,true));
            var chart=new WrapPanel();panel.Children.Add(chart);
            int value=rule.Start,largest=Math.Max(1,rule.Start);
            for(int i=0;i<Math.Min(work.Step,rule.Changes.Length);i++){value+=rule.Changes[i];largest=Math.Max(largest,value);}
            value=rule.Start;
            for(int i=0;i<=rule.Items.Length;i++){
                bool revealed=i<=work.Step;
                if(i>0&&revealed)value+=rule.Changes[i-1];
                var col=new StackPanel{Width=138,Margin=new Thickness(3,2,7,8)};
                var plot=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom};
                var number=Design.Title(revealed?N(value):"?",22,Design.Ink);number.HorizontalAlignment=HorizontalAlignment.Center;number.Margin=new Thickness(0);plot.Children.Add(number);
                plot.Children.Add(new Border{Width=46,Height=revealed?Math.Max(2,62.0*value/largest):5,Background=Design.Paint(revealed?Design.Teal:"#b2bda9")});
                var box=new Grid{Height=94};box.Children.Add(plot);col.Children.Add(box);
                var label=Design.Text(i==0?L("Start","البداية"):rule.Items[i-1],14,Design.Ink);
                label.TextAlignment=TextAlignment.Center;col.Children.Add(label);chart.Children.Add(col);
            }
            return Design.Card(panel,"#e9edde",14);
        }
    }
}
