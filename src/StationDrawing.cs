using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace HumanIntelligence {
    internal sealed class StationDrawing : FrameworkElement {
        private readonly string art;
        private readonly int count,side,round;
        private readonly bool seen;
        private static readonly Brush Ink=Brushes.DarkSlateGray, Paper=Brushes.FloralWhite;
        private static readonly DependencyProperty TravelProperty=DependencyProperty.Register("Travel",typeof(double),typeof(StationDrawing),
            new FrameworkPropertyMetadata(1.0,FrameworkPropertyMetadataOptions.AffectsRender));
        internal static bool Supports(string art,int count){
            switch(art){
                case "roll":return count>=1&&count<=5;
                case "stars":case "moons":case "sign-star":case "sign-cup":case "sign-hidden":case "sign-clear":return count>=1&&count<=3;
                case "seat":case "quiet":case "draw":case "ball":return count==1;
                default:return false;
            }
        }
        internal StationDrawing(string art,int count,bool seen,bool animate,int side,int round){
            this.art=art;this.count=count;this.seen=seen;this.side=side;this.round=round;
            Width=184;Height=70;FlowDirection=FlowDirection.LeftToRight;
            if(animate&&art=="roll"&&SystemParameters.ClientAreaAnimation)
                BeginAnimation(TravelProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(650)){DecelerationRatio=.65});
        }
        private static void Line(DrawingContext d,Brush color,double width,double x1,double y1,double x2,double y2){
            d.DrawLine(new Pen(color,width),new Point(x1,y1),new Point(x2,y2));
        }
        private static void Disc(DrawingContext d,Brush color,double x,double y,double radius){
            d.DrawEllipse(color,null,new Point(x,y),radius,radius);
        }
        private static void Star(DrawingContext d,Brush fill,double x,double y,double r){
            var shape=new StreamGeometry();
            using(var g=shape.Open()){
                for(int i=0;i<10;i++){double a=i*Math.PI/5-Math.PI/2,dist=i%2==0?r:r*.43;
                    var p=new Point(x+Math.Cos(a)*dist,y+Math.Sin(a)*dist);
                    if(i==0)g.BeginFigure(p,true,true);else g.LineTo(p,true,false);
                }
            }
            d.DrawGeometry(fill,null,shape);
        }
        private void Pocket(DrawingContext d){
            Brush color=art=="stars"?(side==0?Brushes.IndianRed:Brushes.SteelBlue):(side==0?Brushes.Goldenrod:Brushes.SeaGreen);
            d.DrawRoundedRectangle(null,new Pen(Ink,4),new Rect(75,6,33,18),8,8);
            d.DrawRoundedRectangle(color,new Pen(Ink,1.5),new Rect(46,16,92,50),9,9);
            if(!seen){Line(d,Paper,3,56,34,127,34);Disc(d,Paper,123,37,3);return;}
            d.DrawRoundedRectangle(Paper,null,new Rect(55,26,74,29),6,6);
            for(int i=0;i<count;i++){
                double x=92+(i-(count-1)/2.0)*22;
                if(art=="stars")Star(d,Ink,x,41,10);
                else {Disc(d,Ink,x,41,10);Disc(d,Paper,x+5,37,9);}
            }
        }
        private void Track(DrawingContext d){
            const double top=19;
            double start=round==1&&side==0?21:6;
            Line(d,Ink,4,5,top,35,50);
            double mark=top+(start-5)*(50-top)/30;
            Line(d,Brushes.Sienna,2,start-3,mark+3,start+3,mark-3);
            if(round==1){
                d.DrawEllipse(Brushes.Goldenrod,null,new Point(161,24),7,8);
                Line(d,Brushes.SaddleBrown,2,153,31,169,31);
                Disc(d,Brushes.SaddleBrown,161,34,2);
            }
            for(int i=0;i<5;i++)
                d.DrawRectangle(i%2==0?Brushes.Bisque:Paper,new Pen(Brushes.SlateGray,1),new Rect(35+28*i,51,28,11));
            if(round==0&&side==1)for(int i=0;i<22;i++)Line(d,Brushes.SeaGreen,2,35+i*6,50,38+i*6,46);
            double travel=seen?(double)GetValue(TravelProperty):0;
            double x=start+(35+28*(count-.5)-start)*travel;
            double y=x<35?top+(x-5)*(50-top)/30:50;
            Disc(d,Brushes.Sienna,x,y-7,7);Disc(d,Brushes.Wheat,x-2,y-9,2);
        }
        private static void Person(DrawingContext d,double x,double y,Brush coat){
            d.DrawRoundedRectangle(coat,null,new Rect(x-8,y+7,16,15),5,5);
            Disc(d,Brushes.Peru,x,y,7);d.DrawEllipse(Ink,null,new Point(x,y-4),7,3);
        }
        private void Visitor(DrawingContext d){
            Person(d,46,35,side==0?Brushes.Teal:Brushes.IndianRed);
            d.DrawRoundedRectangle(Paper,new Pen(Ink,1.5),new Rect(68,8,69,43),12,12);
            Line(d,Ink,2,68,40,60,47);
            if(!seen){for(int i=0;i<3;i++)Disc(d,Ink,91+i*11,30,2);return;}
            if(art=="seat"){Line(d,Brushes.Sienna,5,88,33,119,33);Line(d,Brushes.Sienna,4,91,34,91,44);Line(d,Brushes.Sienna,4,115,34,115,44);Line(d,Brushes.Sienna,6,89,23,117,23);}
            if(art=="quiet"){d.DrawEllipse(Brushes.DarkSeaGreen,null,new Point(104,26),13,11);Line(d,Brushes.Sienna,4,104,33,104,44);}
            if(art=="draw"){Line(d,Brushes.Goldenrod,6,94,39,112,17);Line(d,Ink,3,90,43,94,38);}
            if(art=="ball"){Disc(d,Brushes.SteelBlue,104,30,12);Line(d,Paper,2,94,23,114,36);}
        }
        private void Sign(DrawingContext d){
            Line(d,Brushes.Sienna,5,41,37,41,60);
            d.DrawRoundedRectangle(Paper,new Pen(Ink,2),new Rect(21,9,40,30),4,4);
            if(art=="sign-star")Star(d,Brushes.Goldenrod,41,24,12);
            else{d.DrawRoundedRectangle(Brushes.Teal,null,new Rect(31,17,16,15),3,3);d.DrawEllipse(null,new Pen(Brushes.Teal,3),new Point(48,23),4,4);}
            if(art=="sign-hidden"||art=="sign-clear"){
                double x=art=="sign-hidden"?25:63;
                d.DrawRectangle(Brushes.Tan,new Pen(Brushes.SaddleBrown,1),new Rect(x,13,32,41));
            }
            if(!seen)return;
            for(int i=0;i<3;i++){
                double x=110+i*23;
                if(i<count)Person(d,x,33,Brushes.Teal);
                else d.DrawEllipse(null,new Pen(Brushes.DarkGray,1.5),new Point(x,42),7,9);
            }
        }
        protected override void OnRender(DrawingContext drawing){
            if(art=="stars"||art=="moons")Pocket(drawing);
            else if(art=="roll")Track(drawing);
            else if(art.StartsWith("sign-"))Sign(drawing);
            else Visitor(drawing);
        }
    }
}
