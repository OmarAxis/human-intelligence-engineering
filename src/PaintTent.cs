using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace HumanIntelligence {
    public sealed class BrushWork {
        public int Sun, Moon, Round=1;
        public bool Checked, Complete;
        public int Tray {get{return 6-Sun-Moon;}}
        public int SunPainters {get{return Round==1?2:3;}}
        public int MoonPainters {get{return 6-SunPainters;}}
    }

    internal sealed class PaintTent : NarratedBoard {
        internal static readonly string[] Stages={"paint-start","paint-tray","paint-extra","paint-switch","paint-again","paint-done"};
        private readonly BrushWork game;
        private readonly Action save,changed;
        private readonly System.Collections.Generic.List<Button> actions=new System.Collections.Generic.List<Button>();

        internal PaintTent(Pack pack,LessonWork response,Action save,Action changed) : base(pack){
            this.save=save;this.changed=changed;
            game=response.Brushes??(response.Brushes=new BrushWork());
            Draw();
        }
        private string Stage(){
            if(game.Complete)return "paint-done";
            if(game.Checked)return game.Sun>game.SunPainters||game.Moon>game.MoonPainters?"paint-extra":"paint-tray";
            if(game.Round==2&&game.Sun==2&&game.Moon==4)return "paint-switch";
            return game.Round==1&&game.Tray==6?"paint-start":"paint-again";
        }
        private void Check(){
            game.Checked=true;
            if(game.Sun==game.SunPainters&&game.Moon==game.MoonPainters){
                if(game.Round==1)game.Round=2;
                else game.Complete=true;
                game.Checked=false;
            }
            Refresh(true);
        }
        private void Move(bool sun,int by){
            if(game.Complete||(by>0?game.Tray==0:(sun?game.Sun:game.Moon)==0))return;
            if(sun)game.Sun+=by;else game.Moon+=by;
            game.Checked=false;Refresh(false);
        }
        private void Refresh(bool announce){
            var focused=actions.FirstOrDefault(b=>b.IsKeyboardFocusWithin);
            string name=focused==null?null:AutomationProperties.GetName(focused);
            save();Draw();changed();
            if(name!=null){
                var next=actions.FirstOrDefault(b=>b.IsEnabled&&AutomationProperties.GetName(b)==name)??actions.FirstOrDefault(b=>b.IsEnabled);
                if(next!=null)next.Focus();
            }
            if(announce)NarrateIfEnabled();
        }
        private Button ActionButton(string label,string name,Action action,bool enabled,bool primary=false){
            var button=BigButton(label,action,primary);
            Design.Label(button,name);button.IsEnabled=enabled;
            actions.Add(button);return button;
        }
        private void Draw(){
            Children.Clear();actions.Clear();DrawNarration(Stage());
            var tray=new WrapPanel();
            tray.Children.Add(Design.Text(L("Brushes in the tray","الفُرَش في الصينيّة")+"   "+Languages.Number(game.Tray,ar)+"   ",19,Design.Ink,true));
            for(int i=0;i<game.Tray;i++)tray.Children.Add(BrushIcon());
            Children.Add(Design.Card(tray,"#f2e4d5",9));
            var tables=new Grid();
            tables.ColumnDefinitions.Add(new ColumnDefinition());
            tables.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(10)});
            tables.ColumnDefinitions.Add(new ColumnDefinition());
            var sun=Table(true);var moon=Table(false);
            tables.Children.Add(sun);Grid.SetColumn(moon,2);tables.Children.Add(moon);Children.Add(tables);
            if(game.Complete){
                string replay=L("Play again","العب من جديد");
                Children.Add(ActionButton(replay,replay,delegate{game.Sun=0;game.Moon=0;game.Round=1;game.Complete=false;game.Checked=false;Refresh(true);},true));
            }else{
                string check=L("Check","تحقّق");
                Children.Add(ActionButton(check,check,Check,true,true));
            }
        }
        private Border Table(bool sun){
            string name=sun?L("Sun table","طاولة الشمس"):L("Moon table","طاولة القمر");
            int count=sun?game.Sun:game.Moon, painters=sun?game.SunPainters:game.MoonPainters;
            var panel=new StackPanel();
            panel.Children.Add(Design.Text((sun?"☀  ":"☾  ")+name,20,Design.Ink,true));
            panel.Children.Add(Design.Text(L("Painters","الرسّامون")+" "+Languages.Number(painters,ar)+"   ·   "+L("Brushes","الفُرَش")+" "+Languages.Number(count,ar),15,Design.Muted));
            var seats=new WrapPanel{Margin=new Thickness(0,1,0,8)};
            for(int i=0;i<Math.Max(count,painters);i++){
                var seat=new Grid{Width=41,Height=49,FlowDirection=FlowDirection.LeftToRight,Margin=new Thickness(0,0,2,3)};
                var background=new Border{Background=Design.Paint("#fffaf1"),CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),BorderBrush=Design.Paint("#b4a895")};
                seat.Children.Add(background);
                if(i<painters)seat.Children.Add(Painter(i+(sun?0:painters==4?2:3)));
                if(i<count){var brush=BrushIcon();brush.HorizontalAlignment=HorizontalAlignment.Right;brush.VerticalAlignment=VerticalAlignment.Center;seat.Children.Add(brush);}
                seats.Children.Add(seat);
            }
            panel.Children.Add(seats);
            if(!game.Complete){
                string give=L("Give a brush","أعطِ فرشاة"),back=L("Put one back","أعِدْ فرشاة");
                var buttons=new WrapPanel();
                buttons.Children.Add(ActionButton(give,name+" · "+give,()=>Move(sun,1),game.Tray>0));
                buttons.Children.Add(ActionButton(back,name+" · "+back,()=>Move(sun,-1),count>0));
                panel.Children.Add(buttons);
            }
            return Design.Card(panel,sun?"#fff0ce":"#e0ecec",12);
        }
        private static Canvas BrushIcon(){
            var canvas=new Canvas{Width=18,Height=30,FlowDirection=FlowDirection.LeftToRight};
            var stick=new Rectangle{Width=4,Height=17,RadiusX=2,RadiusY=2,Fill=Design.Paint("#875224")};
            Canvas.SetLeft(stick,7);Canvas.SetTop(stick,10);canvas.Children.Add(stick);
            var tip=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 9,1 Q 18,12 9,14 Q 3,13 6,8 Z"),Fill=Design.Paint("#235b8a")};
            canvas.Children.Add(tip);canvas.RenderTransformOrigin=new Point(.5,.5);canvas.RenderTransform=new RotateTransform(17);
            return canvas;
        }
        private static Canvas Painter(int i){
            var canvas=new Canvas{Width=24,Height=38,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
            string[] skin={"#a06a48","#e8ad80","#b87e5a","#ce9672","#8e593f","#e3b48e"};
            string[] coats={"#167e77","#9b544c","#946619","#5f6899","#795283","#337788"};
            var shirt=new Rectangle{Width=21,Height=15,RadiusX=5,RadiusY=5,Fill=Design.Paint(coats[i])};
            Canvas.SetLeft(shirt,2);Canvas.SetTop(shirt,21);canvas.Children.Add(shirt);
            var head=new Ellipse{Width=16,Height=18,Fill=Design.Paint(skin[i])};
            Canvas.SetLeft(head,5);Canvas.SetTop(head,5);canvas.Children.Add(head);
            var cap=new Ellipse{Width=19,Height=8,Fill=Design.Paint("#433d42")};
            Canvas.SetLeft(cap,3);Canvas.SetTop(cap,3);canvas.Children.Add(cap);
            return canvas;
        }
    }
}
