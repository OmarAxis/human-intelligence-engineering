using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace HumanIntelligence {
    public sealed class TicketWork {
        public int Pick=-1, Turn, Reason=-1;
        public bool Complete { get { return Turn==3 && Reason==1; } }
    }

    internal sealed class TicketLines : NarratedBoard {
        internal static readonly string[] Stages={"intro","ready","one","two","why","retry","done"};
        private readonly TicketWork game;
        private readonly Action save,changed;
        private WrapPanel choices;

        internal TicketLines(Pack p,LessonWork response,Action persist,Action onChange) : base(p) {
            save=persist;changed=onChange;
            if(response.Tickets==null)response.Tickets=new TicketWork();
            game=response.Tickets;
            Draw(false);
        }
        private string Stage(){
            if(game.Pick<0)return "intro";
            if(game.Turn==0)return "ready";
            if(game.Turn==1)return "one";
            if(game.Turn==2)return "two";
            return game.Reason<0?"why":game.Reason==0?"retry":"done";
        }
        private void Refresh(bool moved=false) {
            bool focusAction=IsKeyboardFocusWithin;
            save();Draw(moved);changed();
            if(focusAction&&choices.Children.Count>0)((Button)choices.Children[0]).Focus();
            NarrateIfEnabled();
        }
        private void Draw(bool moved) {
            Children.Clear();DrawNarration(Stage());
            DrawLane(true,moved);DrawLane(false,moved);
            choices=new WrapPanel();Children.Add(choices);
            if(game.Pick<0){
                choices.Children.Add(BigButton(L("★ Star line","★ طابور النجمة"),delegate{game.Pick=0;Refresh();}));
                choices.Children.Add(BigButton(L("☾ Moon line","☾ طابور القمر"),delegate{game.Pick=1;Refresh();}));
                return;
            }
            Children.Add(Design.Text(L("My guess: ","توقّعي: ")+(game.Pick==0?L("Star line","طابور النجمة"):L("Moon line","طابور القمر")),15,Design.Muted));
            if(game.Turn<3){
                choices.Children.Add(BigButton(L("Move the visitors","تحريك الزوّار"),delegate{game.Turn++;Refresh(true);},true));
            }else if(!game.Complete){
                choices.Children.Add(BigButton(L("It started shorter","كان أقصر في البداية"),delegate{game.Reason=0;Refresh();}));
                choices.Children.Add(BigButton(L("Two went in each turn","دخل اثنان في كل دور"),delegate{game.Reason=1;Refresh();}));
            }else{
                choices.Children.Add(BigButton(L("Play again","العب من جديد"),delegate{game.Pick=-1;game.Turn=0;game.Reason=-1;Refresh();}));
            }
        }
        private void DrawLane(bool star,bool moved){
            int total=star?3:4, rate=star?1:2, inside=Math.Min(total,game.Turn*rate);
            var panel=new StackPanel();
            var name=star?L("★ Star","★ النجمة"):L("☾ Moon","☾ القمر");
            panel.Children.Add(Design.Text(name+"   ·   "+(star?L("1 per turn","١ في كل دور"):L("2 per turn","٢ في كل دور")),18,Design.Ink,true));
            var row=new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            row.ColumnDefinitions.Add(new ColumnDefinition());
            var waiting=new StackPanel();var through=new StackPanel();
            waiting.Children.Add(Design.Text(L("Waiting","ينتظرون")+"  "+Languages.Number(total-inside,ar),15,Design.Muted));
            through.Children.Add(Design.Text(L("Inside","في الداخل")+"  "+Languages.Number(inside,ar),15,Design.Muted));
            var left=new WrapPanel{MinHeight=39};var right=new WrapPanel{MinHeight=39};
            waiting.Children.Add(left);through.Children.Add(right);
            for(int i=0;i<total;i++){
                var figure=Visitor(i+(star?0:3));
                if(i<inside){
                    right.Children.Add(figure);
                    if(moved && i>=Math.Min(total,(game.Turn-1)*rate) && SystemParameters.ClientAreaAnimation){
                        var slide=new TranslateTransform();figure.RenderTransform=slide;
                        slide.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(-28,0,TimeSpan.FromMilliseconds(270)));
                    }
                }else left.Children.Add(figure);
            }
            row.Children.Add(waiting);
            var gate=new Border{Width=3,Margin=new Thickness(12,0,14,0),Background=Design.Paint(star?"#b26b23":"#49817e")};
            Grid.SetColumn(gate,1);row.Children.Add(gate);Grid.SetColumn(through,2);row.Children.Add(through);
            panel.Children.Add(row);Children.Add(Design.Card(panel,star?"#fff0d1":"#deefec",12));
        }
        private static Canvas Visitor(int i){
            string[] coats={"#3c7492","#b3563d","#714e87","#38786e","#b87527","#586294","#8e4b69"};
            string[] skin={"#975e42","#e5aa79","#be8260","#e9be91","#955936","#d69a6f","#aa7050"};
            var c=new Canvas{Width=30,Height=36,Margin=new Thickness(0,0,3,0),FlowDirection=FlowDirection.LeftToRight};
            var coat=new Rectangle{Width=24,Height=16,RadiusX=6,RadiusY=6,Fill=Design.Paint(coats[i])};Canvas.SetLeft(coat,3);Canvas.SetTop(coat,19);c.Children.Add(coat);
            var head=new Ellipse{Width=16,Height=17,Fill=Design.Paint(skin[i])};Canvas.SetLeft(head,7);Canvas.SetTop(head,3);c.Children.Add(head);
            var hair=new Rectangle{Width=16,Height=6,RadiusX=3,RadiusY=3,Fill=Design.Paint("#493c35")};Canvas.SetLeft(hair,7);Canvas.SetTop(hair,2);c.Children.Add(hair);
            return c;
        }
    }
}

