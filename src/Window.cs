using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml.Linq;

namespace HumanIntelligence {
    public sealed partial class Reader : Window {
        private readonly DockPanel shell=new DockPanel();
        private readonly Course course;
        private readonly Store store;
        private readonly Journal journal;
        private readonly DispatcherTimer noteTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        private readonly StackPanel body = new StackPanel { MaxWidth = 1080, Margin = new Thickness(28,22,28,24) };
        private readonly ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        private readonly TextBlock status = Design.Text("",13,Design.Muted);
        private XElement track;
        private LessonWork work;
        private bool pending;
        private static readonly string[] Pages = { "Read", "Predict", "Experiment", "Apply" };
        private static string Attr(XElement el,string key) { return (string)el.Attribute(key); }
        public Reader(Course curriculum, Store storage) {
            course=curriculum; store=storage; journal=store.Read();
            Title="Human Intelligence Engineering"; Width=1080; Height=790; MinWidth=570; MinHeight=440;
            Background=Design.Paint(Design.Paper); WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var bar = new WrapPanel();
            var mark=new Image{Source=Artwork("learning-mark.png"),Width=43,Height=43,Margin=new Thickness(0,0,9,5)};
            Design.Label(mark,"Human Intelligence Engineering logo");bar.Children.Add(mark);
            Icon=Artwork("learning-mark.png");
            var name=appName=Design.Text("Human Intelligence Engineering",17,Design.Ink,true);
            name.VerticalAlignment=VerticalAlignment.Center;name.Margin=new Thickness(0,0,24,7);bar.Children.Add(name);
            deskLink=Design.Button("Learning desk",Desk);bar.Children.Add(deskLink);
            homeLink=Design.Button("Library",Home);bar.Children.Add(homeLink);
            studioLink=Design.Button("Curriculum studio",OpenStudio);bar.Children.Add(studioLink);
            Action help=delegate{new HelpGuide(this,ArabicUI,false).ShowDialog();};
            helpLink=Design.Button("Help",help);bar.Children.Add(helpLink);HelpGuide.BindShortcut(this,help);
            var header=new Border { Background=Design.Paint("#fffdf6"),BorderBrush=Design.Paint("#dbe0d4"),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(24,12,16,3), Child=bar };
            DockPanel.SetDock(header,Dock.Top); shell.Children.Add(header);
            status.Margin=new Thickness(24,3,24,6); status.Visibility=Visibility.Collapsed;
            DockPanel.SetDock(status,Dock.Bottom); shell.Children.Add(status);
            scroll.Content=body; shell.Children.Add(scroll);
            Content=new Border{Child=shell,FlowDirection=FlowDirection.LeftToRight};
            noteTimer.Tick += delegate { noteTimer.Stop(); Save(); };
            Closing += delegate { startVoice.Dispose();noteTimer.Stop(); if (pending) Save(); };
            Desk();
        }
        private void Save() {
            try { store.Save(journal); pending=false; status.Visibility=Visibility.Collapsed; }
            catch(Exception ex) {
                if (!(ex is IOException || ex is UnauthorizedAccessException)) throw;
                pending=true; status.Text=T("Progress could not be saved. Check storage space and folder permissions.","تعذّر حفظ التقدّم. تحقّق من مساحة التخزين وأذونات المجلد.");
                status.Visibility=Visibility.Visible;
            }
        }
        private void MarkNavigation(bool library){
            foreach(var b in new[]{deskLink,homeLink,studioLink,helpLink}){
                bool active=b==(library?homeLink:deskLink);
                b.Background=Design.Paint(active?"#e3ead9":"#fffdf6");
                b.BorderBrush=b.Background;
            }
        }
        private void Clear() { MarkNavigation(false);startVoice.Dispose();body.ClearValue(LanguageProperty);body.Children.Clear(); body.ClearValue(FlowDirectionProperty); scroll.ScrollToTop(); }
        private void Home() {
            if(pending) Save();
            testRead=false;testAnswers=null;track=null; Clear(); LocalizeHeader();MarkNavigation(true);
            ReadLibrary(); LoadPathways();
            body.Children.Add(Design.Title(T("Choose a lesson","اختر درسًا"),28,Design.Ink));
            StartingCard();LibraryFilters();IllustratedLessons(true);
            bool legacy=MatchesLanguage("en")&&(libraryField=="All fields"||libraryField=="Systems Sciences");
            var intro=new StackPanel();
            intro.Children.Add(Design.Title(Attr(course.Unit,"title"),38,"#ffffff"));
            intro.Children.Add(Design.Text(course.Unit.Element("summary").Value,17,"#d7eeea"));
            var hero=new Grid();
            hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});
            hero.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            var resume=course.Unit.Elements("track").FirstOrDefault(t=>course.Key(Attr(t,"id"))==journal.Bookmark);
            var first=resume??course.Unit.Element("track");
            bool showLegacy=legacy && MatchesAge(Attr(first,"level"));
            var previous=FindPublished(journal.Bookmark);
            if(previous!=null && !MatchesLesson(previous.Item1,previous.Item2))previous=null;
            if(previous!=null){intro.Children.Clear();intro.Children.Add(Design.Title(previous.Item2.title,32,"#ffffff"));intro.Children.Add(Design.Text(LabelFor(previous.Item1.meta.domain)+"   /   "+LabelFor(Level(previous.Item2,previous.Item1))+"   /   "+Languages.Name(previous.Item1.meta.language),17,"#d7eeea"));}
            var start=Design.Button(resume==null&&previous==null?T("Start learning","ابدأ التعلّم"):T("Continue lesson","تابع الدرس"),delegate{if(previous!=null)OpenPublished(previous.Item1,previous.Item2);else Open(first);});
            intro.Children.Add(start); hero.Children.Add(intro);
            if(previous==null){var tank=new TankDrawing(15,40); Grid.SetColumn(tank,1); hero.Children.Add(tank);}else Grid.SetColumnSpan(intro,2);
            var decisionRoute=BookmarkedDecision();
            var lastWork=previous==null ? null : Saved(journal.Bookmark);
            var finishedRoute=lastWork!=null&&lastWork.Finished&&pathways!=null ? pathways.routes.FirstOrDefault(r=>r.keys.Contains(journal.Bookmark)) : null;
            if(decisionRoute!=null){
                var card=new StackPanel{FlowDirection=Languages.Direction(RouteLanguage(decisionRoute))};
                card.Children.Add(Design.Text(decisionRoute.title??pathways.title,16,"#d7eeea"));
                card.Children.Add(Design.Title(decisionRoute.decision.title,30,"#ffffff"));
                var entry=Saved(decisionRoute.decision.Key);
                card.Children.Add(Design.Button(entry!=null&&entry.Finished?T("Review your final decision","راجع قرارك النهائي"):T("Continue your final decision","تابع كتابة قرارك"),delegate{OpenDecision(decisionRoute);}));
                body.Children.Add(Design.Card(card,Design.Dark,18));
            }else if(finishedRoute!=null){
                var route=finishedRoute;
                var card=new StackPanel{FlowDirection=Languages.Direction(RouteLanguage(route))};
                card.Children.Add(Design.Text(LabelFor(route.label),16,"#d7eeea"));
                card.Children.Add(Design.Title(route.title??pathways.title,30,"#ffffff"));
                card.Children.Add(Design.Button(T("Return to my course","ارجع إلى مساري"),delegate{RouteIndex(route);}));
                body.Children.Add(Design.Card(card,Design.Dark,18));
            }else if(previous!=null || showLegacy)body.Children.Add(Design.Card(hero,Design.Dark,24));
            int beforeCards=body.Children.Count;
            PathwayCard();
            LibraryCards(true);
            if(legacy)foreach(var entry in course.Unit.Elements("track").Where(e=>MatchesAge(Attr(e,"level")))) {
                var item=entry; var panel=new StackPanel();
                var saved=journal.Lessons.FirstOrDefault(v=>v.Key==course.Key(Attr(item,"id")));
                panel.Children.Add(Design.Text(LabelFor(Attr(item,"level"))+"   /   English"+(saved!=null&&saved.Finished?T("   ·   Completed","   ·   مكتمل"):""),13,Design.Teal,true));
                panel.Children.Add(Design.Title(Attr(item,"title"),23,Design.Ink));
                panel.Children.Add(Design.Text(item.Element("summary").Value,16,Design.Muted));
                panel.Children.Add(Design.Button(saved==null?T("Open lesson","افتح الدرس"):T("Revisit lesson","راجع الدرس"),delegate{Open(item);}));
                body.Children.Add(Design.Card(panel,"#ffffff",16));
            }
            LibraryCards(false);
            if(beforeCards==body.Children.Count){body.Children.Add(Design.Text(T("No lessons match these filters yet.","لا توجد دروس تطابق هذه الاختيارات حاليًا."),18,Design.Ink));body.Children.Add(Design.Button(T("Show all lessons","عرض كل الدروس"),delegate{libraryField="All fields";journal.BrowseAge="Any age or level";journal.LessonLanguage="all";Save();Home();}));}
        }
        private void Open(XElement entry) {
            track=entry; journal.Bookmark=course.Key(Attr(track,"id")); work=journal.For(journal.Bookmark);
            work.Page=Math.Max(0,Math.Min(3,work.Page)); Save(); Lesson();
        }
        private void Go(int page) { work.Page=page; Save(); Lesson(); }
        private void Lesson() {
            Clear(); body.FlowDirection=FlowDirection.LeftToRight; body.Children.Add(Design.Text(Attr(course.Unit,"subject")+"   /   "+Attr(track,"level"),14,Design.Teal,true));
            body.Children.Add(Design.Title(Attr(track,"title"),31,Design.Ink));
            var tabs=new WrapPanel(); body.Children.Add(tabs);
            for(int i=0;i<Pages.Length;i++){int n=i; tabs.Children.Add(Design.Button(T(Pages[i],new[]{"اقرأ","توقّع","جرّب","طبّق"}[i]),delegate{Go(n);},i==work.Page));}
            var node=track.Element(new[]{"read","predict","experiment","apply"}[work.Page]);
            body.Children.Add(Design.Title(Attr(node,"title"),27,Design.Ink));
            if(work.Page==0) Read(node);
            if(work.Page==1||work.Page==3) Question(node,work.Page==3);
            if(work.Page==2) Experiment(node);
            var nav=new WrapPanel(); body.Children.Add(nav);
            if(work.Page>0)nav.Children.Add(Design.Button(T("Back","رجوع"),delegate{Go(work.Page-1);}));
            if(work.Page<3)nav.Children.Add(Design.Button(T("Next: "+Pages[work.Page+1],"التالي: "+new[]{"اقرأ","توقّع","جرّب","طبّق"}[work.Page+1]),delegate{Go(work.Page+1);},true));
            else nav.Children.Add(Design.Button(T("Finish lesson","إنهاء الدرس"),delegate{work.Finished=true; Save(); Home();},true));
        }
        private void Read(XElement node) {
            body.Children.Add(Design.Text(node.Element("body").Value,18,Design.Ink));
            var card=new StackPanel(); card.Children.Add(Design.Text(T("Worked example","مثال محلول"),14,Design.Teal,true));
            card.Children.Add(Design.Text(node.Element("example").Value,18,Design.Ink));
            body.Children.Add(Design.Card(card,"#e0eeea"));
            body.Children.Add(Design.Text(node.Element("takeaway").Value,17,Design.Muted));
        }
        private void Question(XElement node,bool transfer) {
            body.Children.Add(Design.Text(Attr(node,"prompt"),18,Design.Ink));
            var choices=Attr(node,"choices").Split('|'); var options=new WrapPanel(); body.Children.Add(options);
            int selected=transfer?work.Transfer:work.Prediction;
            for(int i=0;i<choices.Length;i++){
                int n=i; options.Children.Add(Design.Button(choices[i],delegate {
                    if(transfer)work.Transfer=n;
                    else { if(work.FirstPrediction<0)work.FirstPrediction=n; work.Prediction=n; }
                    Save(); Lesson();
                },selected==i));
            }
            int correct=int.Parse(Attr(node,"correct"));
            if(selected>=0) {
                var feedback=new StackPanel();
                feedback.Children.Add(Design.Text(selected==correct?T("That matches the model.","تتفق إجابتك مع النموذج."):T("Work through the example.","راجع المثال خطوة بخطوة."),16,Design.Teal,true));
                feedback.Children.Add(Design.Text(node.Element("feedback").Value,16,Design.Ink));
                if(!transfer && work.FirstPrediction!=selected)
                    feedback.Children.Add(Design.Text(T("First prediction: ","توقّعك الأول: ")+choices[work.FirstPrediction],14,Design.Muted));
                body.Children.Add(Design.Card(feedback,"#e0eeea",14));
            }
            if(!transfer) {
                if(work.Hint)body.Children.Add(Design.Text(node.Element("hint").Value,16,Design.Muted));
                else body.Children.Add(Design.Button(T("Show hint","اعرض تلميحًا"),delegate{work.Hint=true;Save();Lesson();}));
            } else {
                body.Children.Add(Design.Text(node.Element("reflection").Value,17,Design.Ink));
                var note=new TextBox { Text=work.Note, FontSize=16, MinHeight=56, MaxHeight=120,
                    VerticalScrollBarVisibility=ScrollBarVisibility.Auto, TextWrapping=TextWrapping.Wrap, AcceptsReturn=true,
                    Padding=new Thickness(8), Margin=new Thickness(0,0,0,10) };
                Design.Label(note,T("Your optional reflection","تأمّلك الاختياري"));
                note.TextChanged+=delegate{work.Note=note.Text;pending=true;noteTimer.Stop();noteTimer.Start();};
                body.Children.Add(note);
                if(work.Example)body.Children.Add(Design.Text(node.Element("example").Value,16,Design.Muted));
                else body.Children.Add(Design.Button(T("Read a worked answer","اقرأ نموذج إجابة"),delegate{work.Example=true;Save();Lesson();}));
            }
        }
    }
}
