using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace HumanIntelligence {
    internal static class Design {
        internal static Brush Paint(string hex) { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex); }
        internal const string Ink = "#173a32", Muted = "#52645a", Teal = "#205946", Paper = "#f8f7f0", Dark = "#1d493c";
        internal static TextBlock Text(string value, double size, string color, bool bold = false) {
            return new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, FontSize = size,
                Foreground = Paint(color), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                FontFamily = new FontFamily("Segoe UI"), Margin = new Thickness(0, 0, 0, 9) };
        }
        internal static TextBlock Title(string value, double size, string color) {
            var t = Text(value,size,color); t.FontFamily = new FontFamily("Georgia"); return t;
        }
        internal static Button Button(string label, Action action, bool primary = false) {
            var b = new Button { Content = label, FontSize = 15, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 9, 8), Padding = new Thickness(16,8,16,9),
                Background = Paint(primary ? Teal : "#ffffff"), Foreground = Paint(primary ? "#ffffff" : Ink),
                BorderBrush = Paint(primary ? Teal : "#abc1ba"), BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left };
            var frame = new FrameworkElementFactory(typeof(Border)); frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            frame.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background"){ RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            frame.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush"){ RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            frame.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            frame.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding"){ RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            var content = new FrameworkElementFactory(typeof(ContentPresenter)); frame.AppendChild(content);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = frame };
            foreach (var prop in new DependencyProperty[]{ UIElement.IsMouseOverProperty, UIElement.IsKeyboardFocusedProperty }) {
                var trig = new Trigger { Property = prop, Value = true };
                trig.Setters.Add(new Setter(Control.BorderBrushProperty, Paint("#b16a13")));
                template.Triggers.Add(trig);
            }
            var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.5)); template.Triggers.Add(disabled);
            b.Template = template;
            b.Click += delegate { action(); }; return b;
        }
        internal static Border Card(UIElement child, string color, double padding = 20) {
            return new Border { Background = Paint(color), CornerRadius = new CornerRadius(10), Padding = new Thickness(padding),
                Margin = new Thickness(0,0,0,14), Child = child };
        }
        internal static void Label(FrameworkElement control, string name) { System.Windows.Automation.AutomationProperties.SetName(control, name); }
    }
    internal sealed class TankDrawing : FrameworkElement {
        private readonly int level, capacity;
        internal TankDrawing(int amount, int maximum) {
            level=amount; capacity=maximum; Height=148; MinWidth=150;
            Design.Label(this, "Tank holds " + level + " of " + capacity + " litres");
        }
        protected override void OnRender(DrawingContext d) {
            double w = ActualWidth, x = w*.15, y=15, tw=w*.69, h=106;
            var wall=new Pen(Design.Paint("#a0d5c8"), 2);
            var line=new Pen(Design.Paint("#51807b"), 1);
            double water=h*level/capacity;
            d.DrawRectangle(Design.Paint("#204b4d"),null,new Rect(x,y,tw,h));
            if(water>0) d.DrawRectangle(Design.Paint("#47a89a"),null,new Rect(x,y+h-water,tw,water));
            for(int i=1;i<5;i++) d.DrawLine(line,new Point(x,y+i*h/5),new Point(x+tw,y+i*h/5));
            d.DrawLine(wall,new Point(x,y-5),new Point(x,y+h));
            d.DrawLine(wall,new Point(x,y+h),new Point(x+tw,y+h));
            d.DrawLine(wall,new Point(x+tw,y+h),new Point(x+tw,y-5));
            d.DrawLine(wall,new Point(x-15,y+5),new Point(x+8,y+5));
            d.DrawLine(wall,new Point(x+tw,y+h-9),new Point(x+tw+16,y+h-9));
            var label=new FormattedText(level+" L",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface("Georgia"),22,Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawRectangle(Design.Paint("#153d3f"),null,new Rect(x+7,y+7,label.Width+12,label.Height+2));
            d.DrawText(label,new Point(x+13,y+7));
        }
    }
}
