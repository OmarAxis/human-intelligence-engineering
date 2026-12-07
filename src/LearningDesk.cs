using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HumanIntelligence {
    public sealed partial class Reader {
        private string deskAge;
        private string Num(int n){return Languages.Number(n,ArabicUI);}
        private string ActivityName(Pack p,Block a){
            if(a.type!="interactive")return T("Activity","نشاط");
            string kind=InteractiveRule.From(p,a).Kind;
            if(p.meta.edition==2&&p.meta.id.StartsWith("ai-bb02d6f0a196c6e3ef657cef-"))
                return kind=="sort"?T("Read the reports","اقرأ التقارير"):kind=="allocate"?T("Dispatch the bikes","وزّع الدراجات"):T("Predict the return count","توقّع عدد الدراجات");
            if(p.meta.edition==1&&p.meta.id.StartsWith("book-swap-"))
                return kind=="sort"?T("Read the team notes","اقرأ ملاحظات الفريق"):kind=="allocate"?T("Assign the helpers","وزّع المساعدين"):T("Track the book table","تابع عدد الكتب");
            return kind=="sort"?T("Classify reports","صنّف التقارير"):kind=="allocate"?T("Allocate resources","وزّع الموارد"):T("Test a prediction","اختبر توقّعًا");
        }
        private Tuple<Pack,UnitLesson> DeskChoice(string age){
            string lang=ArabicUI?"ar":"en";
            string preferred=age==Packs.Ages[1]?"book-swap-"+lang:age==Packs.Ages[2]?"ai-bb02d6f0a196c6e3ef657cef-"+lang:
                age==Packs.Ages[0]?"ticket-lines-"+lang:age==Packs.Ages[4]?"adult-starters-"+lang:ArabicUI?"fair-senior-evidence-ar":"fair-evidence";
            return catalog.Where(p=>p.meta.language==lang).OrderByDescending(p=>p.meta.id==preferred).ThenByDescending(p=>p.meta.edition)
                .SelectMany(p=>p.lessons.Where(l=>Level(l,p)==age).Select(l=>Tuple.Create(p,l))).FirstOrDefault();
        }
        internal static Grid SpreadPanels(UIElement left,UIElement right,double breakpoint=690){
            var grid=new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.2,GridUnitType.Star)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            grid.Children.Add(left);grid.Children.Add(right);
            Action<double> arrange=width=>{
                bool narrow=width<breakpoint;
                Grid.SetColumnSpan(left,narrow?2:1);Grid.SetColumnSpan(right,narrow?2:1);
                Grid.SetColumn(right,narrow?0:1);Grid.SetRow(right,narrow?1:0);
            };
            arrange(1000);
            grid.SizeChanged+=delegate{arrange(grid.ActualWidth);};
            return grid;
        }
        private BitmapImage Artwork(string file){
            var path=Path.Combine(course.ContentFolder,"Artwork",file);
            if(!File.Exists(path))return null;
            return new BitmapImage(new Uri(Path.GetFullPath(path)));
        }
        private static string Illustration(Pack p){
            return p.meta.id.StartsWith("book-swap-")?"books":p.meta.id.StartsWith("ai-bb02d6f0a196c6e3ef657cef-")?"bikes":null;
        }
        private FrameworkElement Cover(Pack p,UnitLesson l,Action open=null){
            var stack=new StackPanel();
            string art=Illustration(p);
            if(art!=null){
                var photo=new Border{Height=open==null?195:218,Background=new ImageBrush(Artwork(art+".jpg")){
                    Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Bottom}};
                Design.Label(photo,l.title);stack.Children.Add(photo);
            }
            var words=new StackPanel{Margin=new Thickness(20,14,20,12)};
            words.Children.Add(Design.Text(LabelFor(p.meta.domain)+"   ·   "+LabelFor(Level(l,p)),14,"#d6e5bd",true));
            var name=Design.Title(l.title,27,"#fffcf0");name.FlowDirection=Languages.Direction(p.meta.language);words.Children.Add(name);
            if(!string.IsNullOrEmpty(l.objective)){var description=Design.Text(l.objective,16,"#eff3df");description.FlowDirection=name.FlowDirection;words.Children.Add(description);}
            if(open!=null){
                var start=Design.Button(T("Open this lesson","افتح هذا الدرس"),open);
                Design.Label(start,T("Open ","افتح ")+l.title);words.Children.Add(start);
            }
            stack.Children.Add(words);return Design.Card(stack,Design.Dark,0);
        }
        private void IllustratedLessons(bool filter){
            string lang=filter&&journal.LessonLanguage!="all"?journal.LessonLanguage:journal.InterfaceLanguage;
            var illustrated=catalog.Where(p=>p.meta.language==lang&&Illustration(p)!=null)
                .GroupBy(p=>Illustration(p)).OrderBy(g=>g.Key=="bikes"?0:1)
                .Select(g=>g.OrderBy(p=>examplePacks.Contains(p)).ThenByDescending(p=>p.meta.edition).First())
                .Select(p=>Tuple.Create(p,p.lessons.FirstOrDefault(l=>!filter||MatchesLesson(p,l))))
                .Where(pair=>pair.Item2!=null).ToArray();
            if(illustrated.Length==0)return;
            body.Children.Add(Design.Title(T("Illustrated lessons","دروس مصوّرة"),24,Design.Ink));
            var cards=illustrated.Select(pair=>Cover(pair.Item1,pair.Item2,delegate{OpenPublished(pair.Item1,pair.Item2);})).ToArray();
            if(cards.Length==1){body.Children.Add(cards[0]);return;}
            var spread=SpreadPanels(cards[0],cards[1]);
            spread.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);
            cards[0].Margin=new Thickness(0,0,9,12);cards[1].Margin=new Thickness(0,0,0,12);
            body.Children.Add(spread);
        }
        private void Desk(){
            if(pending)Save();Clear();LocalizeHeader();if(catalog.Count==0){ReadLibrary();LoadPathways();}testAnswers=null;testRead=false;
            var last=FindPublished(journal.Bookmark);
            var decision=pathways==null?null:pathways.routes.FirstOrDefault(r=>r.decision!=null&&r.decision.Key==journal.Bookmark);
            var legacy=course.Unit.Elements("track").FirstOrDefault(x=>course.Key(Attr(x,"id"))==journal.Bookmark);
            bool returning=last!=null||decision!=null||legacy!=null;
            var heading=Design.Title(returning?T("Learning desk","مكتب التعلّم"):T("Choose your first lesson","اختر درسك الأول"),39,Design.Ink);
            var headingBar=new DockPanel();body.Children.Add(headingBar);
            var bar=new WrapPanel();
            var toggle=Design.Button(ArabicUI?"English":"العربية",delegate{
                journal.InterfaceLanguage=ArabicUI?"en":"ar";Save();Desk();
            });
            Design.Label(toggle,T("Switch to Arabic","التبديل إلى الإنجليزية"));bar.Children.Add(toggle);if(returning){DockPanel.SetDock(bar,Dock.Right);headingBar.Children.Add(bar);}headingBar.Children.Add(heading);
            if(last!=null){
                var p=last.Item1;var l=last.Item2;var state=Saved(journal.Bookmark);
                int i=Math.Max(0,Math.Min(l.activities.Count-1,state==null?0:state.Page));var a=l.activities[i];
                var info=new StackPanel();
                bool finished=state!=null&&state.Finished;
                info.Children.Add(Design.Text(finished?T("Lesson complete","اكتمل الدرس"):T("Saved on this PC","محفوظ على هذا الجهاز"),14,Design.Teal,true));
                info.Children.Add(Design.Title(a.type=="interactive"?ActivityName(p,a):l.title,28,Design.Ink));
                info.Children.Add(Design.Text(T("Activity ","النشاط ")+Num(i+1)+T(" of "," من ")+Num(l.activities.Count),16,Design.Muted));
                if(a.type=="interactive")info.Children.Add(Design.Text(DecisionLine(p,l,a),16,Design.Ink));
                info.Children.Add(Design.Button(finished?T("Review lesson","راجع الدرس"):T("Continue lesson","تابع الدرس"),delegate{
                    if(finished&&l.activities.All(v=>v.type=="interactive")){work=journal.For(p.Key(l));Recap(p,l);}else OpenPublished(p,l);
                },true));
                var route=pathways==null?null:pathways.routes.FirstOrDefault(r=>r.keys.Contains(journal.Bookmark));
                if(finished&&route!=null)info.Children.Add(Design.Button(T("Return to my course","ارجع إلى مساري"),delegate{RouteIndex(route);}));
                if(Illustration(p)!=null)body.Children.Add(SpreadPanels(Design.Card(info,"#fffdf5"),Cover(p,l)));
                else{
                    var row=new DockPanel();var resumeButton=info.Children.OfType<Button>().First();info.Children.Remove(resumeButton);
                    resumeButton.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(resumeButton,Dock.Right);
                    row.Children.Add(resumeButton);row.Children.Add(info);body.Children.Add(Design.Card(row,"#edf0e2",14));
                }
                if(l.activities.All(b=>b.type=="interactive")){
                    body.Children.Add(Design.Title(T("Inside this lesson","داخل هذا الدرس"),24,Design.Ink));
                    foreach(var block in l.activities)body.Children.Add(Design.Text(ActivityName(p,block),16,Design.Ink));
                }
            }else if(decision!=null){
                body.Children.Add(Design.Title(decision.decision.title,28,Design.Ink));var entry=Saved(journal.Bookmark);
                body.Children.Add(Design.Button(entry!=null&&entry.Finished?T("Review your final decision","راجع قرارك النهائي"):T("Continue your final decision","تابع كتابة قرارك"),delegate{OpenDecision(decision);},true));
            }else if(legacy!=null){
                body.Children.Add(Design.Title(Attr(legacy,"title"),28,Design.Ink));body.Children.Add(Design.Button(T("Continue lesson","تابع الدرس"),delegate{Open(legacy);},true));
            }else{
                if(deskAge==null)deskAge=Packs.Ages.Take(5).Contains(journal.BrowseAge)?journal.BrowseAge:Packs.Ages[2];
                var choice=DeskChoice(deskAge);var form=new StackPanel();
                form.Children.Add(Design.Text(T("Learning language","لغة التعلّم"),15,Design.Teal,true));
                bar.Children.Insert(0,Design.Text(Languages.Name(journal.InterfaceLanguage),18,Design.Ink,true));form.Children.Add(bar);
                form.Children.Add(Design.Text(T("Age group","الفئة العمرية"),16,Design.Teal,true));
                var ages=Packs.Ages.Take(5).ToArray();
                var pick=new ComboBox{ItemsSource=ages.Select(LabelFor).ToArray(),SelectedIndex=Array.IndexOf(ages,deskAge),FontSize=18,MinHeight=40,Margin=new Thickness(0,0,0,18)};
                Design.Label(pick,T("Choose an age group","اختر الفئة العمرية"));form.Children.Add(pick);
                pick.SelectionChanged+=delegate{if(pick.SelectedIndex>=0){deskAge=ages[pick.SelectedIndex];Desk();}};
                if(choice!=null){
                    form.Children.Add(Design.Text(choice.Item2.title,20,Design.Ink,true));
                    form.Children.Add(Design.Button(T("Start lesson","ابدأ الدرس"),delegate{OpenPublished(choice.Item1,choice.Item2);},true));
                    body.Children.Add(SpreadPanels(Design.Card(form,"#fffdf5",26),Cover(choice.Item1,choice.Item2)));
                }else body.Children.Add(form);
                StartingCard();
            }
            if((returning&&(last==null||Illustration(last.Item1)==null))||(!returning&&deskAge!=Packs.Ages[2]&&deskAge!=Packs.Ages[1]))IllustratedLessons(false);
            body.Children.Add(Design.Button(T("Browse all lessons","تصفّح كل الدروس"),Home));
        }
        private string DecisionLine(Pack p,UnitLesson l,Block a){
            var stored=Saved(p.Key(l)+"/"+a.id);
            if(stored==null||stored.Interactive==null)return T("Ready to start","جاهز للبدء");
            var s=stored.Interactive;var r=InteractiveRule.From(p,a);
            if(r.Kind=="sort"){
                int count=s.Values==null?0:s.Values.Zip(r.Targets,(v,t)=>v==t).Count(x=>x);
                if(s.Checked)return Num(count)+T(" of "," من ")+Num(r.Items.Length)+T(" classified correctly"," صُنّفت بشكل صحيح");
                return Num(s.Values==null?0:s.Values.Count(v=>v>=0))+T(" of "," من ")+Num(r.Items.Length)+T(" reports classified"," تقارير مصنّفة");
            }
            if(r.Kind=="allocate"){
                if(s.Values==null)return T("Ready to start","جاهز للبدء");
                if(!s.Solved)return Num(s.Values.Sum())+T(" of "," من ")+Num(r.Budget)+T(" assigned"," موزّعة");
                return string.Join("   ·   ",r.Groups.Zip(s.Values,(label,n)=>label+" ("+Num(n)+")"));
            }
            if(s.Guess<0)return T("Ready to predict","جاهز للتوقّع");
            int observed=r.Start+r.Changes.Take(s.Step).Sum();
            return T("First prediction: ","التوقّع الأول: ")+Num(s.Guess)+"   ·   "+(s.Step==r.Changes.Length?T("Observed: ","العدد المرصود: "):T("Current: ","العدد الحالي: "))+Num(observed);
        }
        private void Recap(Pack p,UnitLesson l){
            Clear();var panel=new StackPanel();
            body.Children.Add(Design.Title(T("Your decisions","قراراتك"),39,Design.Ink));
            panel.Children.Add(Design.Text(T("Lesson complete","اكتمل الدرس"),16,Design.Teal,true));
            for(int i=0;i<l.activities.Count;i++){
                int index=i;var a=l.activities[i];
                panel.Children.Add(Design.Title(ActivityName(p,a),21,Design.Ink));
                panel.Children.Add(Design.Text(DecisionLine(p,l,a),16,Design.Muted));
                panel.Children.Add(Design.Button(T("Review activity","راجع النشاط"),delegate{work.Page=index;Save();PublishedPage(p,l);}));
            }
            body.Children.Add(SpreadPanels(Cover(p,l),Design.Card(panel,"#fffdf5")));
            body.Children.Add(Design.Button(T("Choose another lesson","اختر درسًا آخر"),Home,true));
        }
    }
}

