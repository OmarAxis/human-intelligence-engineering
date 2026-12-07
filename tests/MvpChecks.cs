using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HumanIntelligence;

internal static partial class MvpChecks {
    static string content,run,fixtures;
    static int total;
    static void Ok(string message,bool ok){if(!ok)throw new Exception(message);Console.WriteLine("PASS  "+message);total++;}
    static void Reject(string name,Action op){try{op();}catch(Exception e){Ok(name,!string.IsNullOrWhiteSpace(e.Message));return;}throw new Exception("Unexpected success: "+name);}
    static IEnumerable<T> Find<T>(DependencyObject d)where T:DependencyObject{
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(d);i++){var c=VisualTreeHelper.GetChild(d,i);if(c is T)yield return (T)c;foreach(var s in Find<T>(c))yield return s;}
    }
    static void Click(Window w,string text){
        w.UpdateLayout();var b=Find<Button>(w).FirstOrDefault(x=>Equals(x.Content,text)||AutomationProperties.GetName(x)==text);
        if(b==null||!b.IsEnabled)throw new Exception("Cannot click "+text);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));w.UpdateLayout();
    }
    static T ByName<T>(Window w,string name)where T:DependencyObject {w.UpdateLayout();return Find<T>(w).Single(x=>AutomationProperties.GetName(x)==name);}
    static bool Shows(Window w,string s){w.UpdateLayout();return Find<TextBlock>(w).Any(x=>x.Text.Contains(s));}
    static void Show(Window w){w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-8000;w.Top=0;w.ShowInTaskbar=false;w.ShowActivated=false;w.Show();w.UpdateLayout();}
    static void Show(Reader reader){
        Show((Window)reader);
        var library=Find<Button>(reader).First(b=>Equals(b.Content,"Library")||Equals(b.Content,"المكتبة"));
        Click(reader,(string)library.Content);
    }
    static void Capture(Window window,string path){
        window.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(window.UpdateLayout));
        var view=(FrameworkElement)window.Content;view.UpdateLayout();var v=new DrawingVisual();
        using(var dc=v.RenderOpen()){var r=new Rect(0,0,view.ActualWidth,view.ActualHeight);dc.DrawRectangle(window.Background,null,r);var brush=new VisualBrush(view){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=r,Stretch=Stretch.Fill};dc.DrawRectangle(brush,null,r);}
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);bmp.Render(v);
        var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))e.Save(f);
    }
    static void Author(){
        var ui=new Studio(run,content);Show(ui);ui.ImportDocument(Path.Combine(content,"Curriculum template.docx"));
        var title=ByName<TextBox>(ui,"Curriculum title");title.Text="Evidence workshop";
        var outline=ByName<TextBox>(ui,"Editable lesson outline");
        Ok("Template preserves interactive question, alternatives and paragraph references",outline.Text.Contains("Answer: 1")&&outline.Text.Contains("Source: paragraph-"));
        outline.Text=outline.Text.Replace("Answer: 1","Answer: 9");Reject("Missing or invalid answer cannot publish",()=>ui.Publish());
        outline.Text=outline.Text.Replace("Answer: 9","Answer: 1");
        ByName<ComboBox>(ui,"Preview activity").SelectedIndex=2;Click(ui,"Compare different light with equal water.");
        Ok("The author can try the same choice in the learner preview",Shows(ui,"That fits the evidence."));
        Capture(ui,Path.Combine(run,"studio.png"));Click(ui,"Publish to library");
        Ok("Editor publishes a real pack",Shows(ui,"Published edition 1"));
        var installed=Directory.GetFiles(Path.Combine(run,"Packs"),"*.hiepack").Single();
        var p=Packs.Read(installed);Ok("Pack retains objective, source passages and checked key",p.lessons[0].objective.Length>0&&p.sources.Count>1&&p.lessons[0].activities[2].answer==0);
        ui.Close();var r=new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(run));Show(r);
        Click(r,p.lessons[0].title);Click(r,"Next activity");Click(r,"Next activity");
        Click(r,"Change both water and light.");Ok("A learner sees explanatory feedback for an incorrect choice",Shows(r,"Reconsider your choice."));
        Click(r,"Compare different light with equal water.");Ok("Revision retains original answer",Shows(r,"First choice: Change both"));
        Click(r,"Next activity");ByName<TextBox>(r,"Your reflection").Text="I will keep water constant.";r.Close();
        ui=new Studio(run,content);Show(ui);Click(ui,"Edit a published pack");Click(ui,"Evidence workshop · edition 1");
        ByName<TextBox>(ui,"Editable lesson outline").Text+="\nReflect: What other observation might change your view?";
        Click(ui,"Publish to library");ui.Close();
        r=new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(run));Show(r);Click(r,"Continue lesson");
        Ok("Open attempt stays on original edition after update",Shows(r,"Activity 4 of 4")&&ByName<TextBox>(r,"Your reflection").Text=="I will keep water constant.");
        Click(r,"Finish lesson");Click(r,p.lessons[0].title);Ok("New attempt opens the revised edition",Shows(r,"Activity 1 of 5"));r.Close();
        ui=new Studio(run,content);Show(ui);ui.ImportDocument(Path.Combine(fixtures,"two-pages.pdf"));
        var src=ByName<TextBox>(ui,"Editable lesson outline");
        Ok("Text PDF maps two actual pages to source locators",src.Text.Contains("One comparison")&&src.Text.Contains("Source: page-2"));
        src.Text="Lesson: Edited page order\nRead: Second passage first.\nSource: page-2\nReflect: Compare the first passage.\nSource: page-1";
        var pdf=Packs.Read(ui.Publish());Ok("Edited PDF mappings survive publication",pdf.lessons.Count==1&&pdf.lessons[0].activities[0].source=="page-2");
        Reject("Image-only PDF reports missing extractable text",()=>ui.ImportDocument(Path.Combine(fixtures,"no-text.pdf")));
        Click(ui,"Generate with AI");Ok("AI editor exposes topic, age and provider",ByName<ComboBox>(ui,"API provider").Items.Count==2&&ByName<ComboBox>(ui,"Age range").Items.Count>=5);
        Click(ui,"Preview and edit draft");Click(ui,"Saved drafts");Ok("Imported drafts remain accessible after replacement",Shows(ui,"Evidence workshop"));ui.Close();
    }
    static void GeneratedJourney(){
        foreach(var provider in new[]{"OpenAI","Anthropic"}){
            string dir=Path.Combine(run,"journey-"+provider);
            var seen=new List<int>();bool disrupt=true;
            var window=new Studio(dir,content,(d,n,key,token,sel)=>{
                seen.Add(n);
                var h=new Handler{open=d.provider=="OpenAI",age=d.meta.age,source="",stage=n,failure=n==2&&disrupt?"auth":""};
                return Generation.Request(d,n,key,token,h,sel);
            },p=>"fixture-key");
            Show(window);Click(window,"Generate with AI");ByName<TextBox>(window,"Topic or learning goal").Text="Should we trust this comparison?";
            ByName<ComboBox>(window,"API provider").SelectedItem=provider;
            ByName<ComboBox>(window,"Age range").SelectedItem=provider=="OpenAI"?"9 to 12":"16 to 18";
            Click(window,"Generate remaining stages");
            WaitFor(window,"returned HTTP 401");Ok(provider+" simulated author sees actionable failure",seen.SequenceEqual(new[]{0,1,2}));
            disrupt=false;Click(window,"Generate remaining stages");WaitFor(window,"Review the unit saved.");
            Ok(provider+" simulated author resumes only unfinished stages",seen.SequenceEqual(new[]{0,1,2,2,3,4}));
            Click(window,"Preview and edit draft");Click(window,"Edit activity");
            ByName<TextBox>(window,"Feedback or worked answer").Text="Changing one variable helps us compare the results.";
            Click(window,"Apply activity");Click(window,"Publish to library");Ok(provider+" simulated author edits and publishes",Shows(window,"Published edition 1"));window.Close();
            var reader=new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(dir));Show(reader);
            ByName<ComboBox>(reader,"Browse by knowledge field").SelectedItem="Thinking Sciences";
            Click(reader,"Fixture lesson "+(provider=="OpenAI"?"9 to 12":"16 to 18"));
            Click(reader,"Vary only light");Ok(provider+" generated fixture plays with edited feedback offline",Shows(reader,"Changing one variable helps"));
            Click(reader,"Finish lesson");reader.Close();
        }
    }
    static void WaitFor(Window w,string text){
        DateTime until=DateTime.UtcNow.AddSeconds(8);
        while(!Shows(w,text)&&DateTime.UtcNow<until){
            var frame=new System.Windows.Threading.DispatcherFrame();
            w.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>frame.Continue=false));
            System.Windows.Threading.Dispatcher.PushFrame(frame);Thread.Sleep(10);
        }
        if(!Shows(w,text))throw new Exception("Did not reach UI state: "+text+"; "+string.Join(" / ",Find<TextBlock>(w).Select(t=>t.Text).Take(8)));
    }
    static void Integrity(){
        var seeds=Directory.GetFiles(Path.Combine(content,"Packs"),"*.hiepack").Select(Packs.Read).ToList();
        var earlier=seeds.Where(p=>!p.meta.id.StartsWith("adult-starters-")&&!p.meta.id.StartsWith("fair-stop-")&&!p.meta.id.StartsWith("paint-tent-")&&!p.meta.id.StartsWith("ticket-lines-")&&!p.meta.id.StartsWith("fair-teen-")&&(!p.meta.id.StartsWith("fair-")||p.meta.language=="en")).ToList();
        Ok("Six fields have introductory and deeper routes",new HashSet<string>(earlier.Select(p=>p.meta.domain)).SetEquals(Packs.Domains)&&earlier.All(p=>p.lessons.Count==2&&p.lessons.All(l=>l.activities.Any(a=>a.type=="choice")&&l.activities.Any(a=>a.type=="reflect")))&&new Course(Path.Combine(content,"systems.xml")).Unit.Elements("track").Count()==2);
        var arabic=seeds.Where(p=>p.meta.id.StartsWith("fair-")&&p.meta.language=="ar"&&p.meta.age=="9 to 12").ToList();
        Ok("Arabic age 9 to 12 covers all six fields",arabic.Count==6&&new HashSet<string>(arabic.Select(p=>p.meta.domain)).SetEquals(Packs.Domains)&&arabic.All(p=>p.meta.age=="9 to 12"&&p.lessons.Count==1));
        foreach(string language in new[]{"en","ar"}){
            var teens=seeds.Where(p=>p.meta.age=="13 to 15"&&p.meta.language==language&&p.meta.id.StartsWith("fair-teen-")).ToList();
            Ok(language+" teen route has six fields and thirty activities",teens.Count==6&&new HashSet<string>(teens.Select(p=>p.meta.domain)).SetEquals(Packs.Domains)&&teens.All(p=>p.lessons.Count==1&&p.lessons[0].level=="13 to 15"&&p.lessons[0].activities.Select(a=>a.type).SequenceEqual(new[]{"read","choice","example","choice","reflect"})));
        }
        string dir=Path.Combine(run,"integrity");Directory.CreateDirectory(dir);
        var files=Directory.GetFiles(Path.Combine(content,"Packs"),"*.hiepack");string first=Packs.Install(files[0],dir);
        Ok("Repeated import reuses the same immutable edition",Packs.Install(files[0],dir)==first&&Directory.GetFiles(dir,"*.hiepack").Length==1);
        var p0=Packs.Read(first);p0.lessons[0].title+=" different";string collision=Path.Combine(run,"conflict.hiepack");Packs.Write(p0,collision);
        Reject("Conflicting content with the same ID and edition is rejected",()=>Packs.Install(collision,dir));
        string broken=Path.Combine(run,"broken.hiepack");File.Copy(first,broken);
        using(var z=ZipFile.Open(broken,ZipArchiveMode.Update)){z.GetEntry("lessons.json").Delete();using(var w=new StreamWriter(z.CreateEntry("lessons.json").Open()))w.Write("[]");}
        Reject("Altered payloads fail the checksum",()=>Packs.Install(broken,dir));Ok("Invalid import preserves the working pack",Packs.Read(first).lessons.Count==p0.lessons.Count);
        File.WriteAllText(Path.Combine(dir,"interrupted.pending"),"truncated");Ok("Interrupted staging leaves active edition intact",Directory.GetFiles(dir,"*.hiepack").Length==1&&Packs.Read(first).meta.edition==1);
        var activity=p0.lessons[0].activities[0];activity.asset="assets/missing.png";Reject("Missing media is identified before publishing",()=>Packs.Validate(p0));activity.asset="";activity.type="unknown";Reject("Unsupported activity identified before activation",()=>Packs.Validate(p0));
        var q=Outline.Parse("Lesson: Trial\nFlow: Adjust the inflow.\nPump: Choose a threshold.");Ok("Registered simulations can appear in an authored lesson",q[0].activities.Select(b=>b.type).SequenceEqual(new[]{"flow","pump"}));
        q[0].activities[0].text="First line\nLesson: quoted title";var roundTrip=Outline.Parse(Outline.Print(q));
        Ok("Multiline material preserves literal lesson-like text",roundTrip.Count==1&&roundTrip[0].activities[0].text==q[0].activities[0].text);
        Reject("Conflicting imported edition cannot shadow a bundled unit",()=>Packs.Install(collision,dir,Path.Combine(content,"Packs")));
        var ordinary=Documents.Import(Path.Combine(fixtures,"ordinary.docx"));var headings=Outline.Parse(ordinary.Outline);
        Ok("Ordinary Word heading styles map into two sourced lessons",headings.Count==2&&headings[1].title=="Test your explanation"&&ordinary.Passages[headings[0].activities[0].source].StartsWith("Count arrivals"));
    }
    static void StudyAllFields(){
        string saved=Path.Combine(run,"study-all");var r=new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(saved));Show(r);
        r.Width=630;r.Height=530;
        foreach(var f in Directory.GetFiles(Path.Combine(content,"Packs"),"*.hiepack")){
            var p=Packs.Read(f);
            if(p.meta.id.StartsWith("ticket-lines-")||p.meta.id.StartsWith("paint-tent-")||p.meta.id.StartsWith("fair-stop-"))continue; // These run through both complete routes with HTTP blocked.
            ByName<ComboBox>(r,"Browse by knowledge field").SelectedItem=p.meta.domain;
            foreach(var lesson in p.lessons){
                Click(r,lesson.title);
                foreach(var a in lesson.activities){
                    if(a.type=="shadow")CompleteShadow(r,p,lesson,false);
                    if(a.type=="choice")Click(r,a.choices[a.answer]);
                    if(a.type=="reflect"){ByName<TextBox>(r,"Your reflection").Text="My transfer response";Click(r,"Show a worked answer");}
                    Click(r,a==lesson.activities.Last()?"Finish lesson":"Next activity");
                }
                var j=new Store(saved).Read();
                Ok("Small-window learner completes "+lesson.title,j.For(p.Key(lesson)).Finished&&j.For(p.Key(lesson)+"/"+lesson.activities.Last().id).Note=="My transfer response");
            }
        }
        r.Close();
    }
    sealed class OfflineProxy : IWebProxy {
        public int Attempts;
        public ICredentials Credentials {get;set;}
        public bool IsBypassed(Uri uri){return false;}
        public Uri GetProxy(Uri uri){Attempts++;throw new WebException("Offline learner scenario");}
    }
    static void OfflineCourses(){
        var proxy=new OfflineProxy();
        var previous=WebRequest.DefaultWebProxy;
        try {
            WebRequest.DefaultWebProxy=proxy;
            InteractiveChecks();
            StartingChecks();
            TicketJourneys();
            FollowPathways();
            string dir=Path.Combine(run,"upgraded-junior");Directory.CreateDirectory(dir);
            File.Copy(Path.Combine(fixtures,"junior-progress-0.3.0.xml"),Path.Combine(dir,"progress.xml"));
            var reader=new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(dir));Show(reader);
            Click(reader,"Return to my course");Click(reader,"Write your final decision");
            var notes=Find<Expander>(reader).Single(e=>Equals(e.Header,"My chapter reflections"));notes.IsExpanded=true;
            Ok("Version 0.3.0 journal unlocks the final decision with all original notes",Enumerable.Range(1,6).All(n=>Shows(reader,"Chapter reflection "+n)));
            reader.Close();
            dir=Path.Combine(run,"upgraded-senior");Directory.CreateDirectory(dir);
            File.Copy(Path.Combine(fixtures,"senior-progress-0.5.0.xml"),Path.Combine(dir,"progress.xml"));
            reader=new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(dir));Show(reader);
            Click(reader,"Return to my course");Click(reader,"Write your final decision");
            notes=Find<Expander>(reader).Single(e=>Equals(e.Header,"My chapter reflections"));notes.IsExpanded=true;
            Ok("Completed 0.5.0 senior journal opens the new decision with all six original notes",Shows(reader,"What should the refill team do?")&&Enumerable.Range(1,6).All(n=>Shows(reader,"Chapter reflection "+n)));
            reader.Close();
            Ok("All course editions and migrated journals work with HTTP unavailable",proxy.Attempts==0);
        } finally { WebRequest.DefaultWebProxy=previous; }
    }
    static void TicketJourneys(){
        var store=new Store(Path.Combine(run,"ticket-lines"));
        var course=new Course(Path.Combine(content,"systems.xml"));
        Func<Reader> open=()=>{var r=new Reader(course,store){Width=780,Height=840};Show(r);return r;};
        var keys=new List<string>();
        foreach(string lang in new[]{"en","ar"}){
            bool ar=lang=="ar";
            Func<string,string,string> t=(en,arabic)=>ar?arabic:en;
            var p=Packs.Read(Path.Combine(content,"Packs","ticket-lines-"+lang+".hiepack"));
            var lesson=p.lessons.Single();string key=p.Key(lesson);keys.Add(key);
            var r=open();
            ByName<ComboBox>(r,"Interface language").SelectedItem=t("English","العربية");
            ByName<ComboBox>(r,"Lesson language").SelectedItem=t("English","العربية");
            ByName<ComboBox>(r,"Browse by age or level").SelectedItem=t("5 to 8","٥ إلى ٨");
            Ok(lang+" finds the ticket lesson through the youngest age filter",Shows(r,lesson.title)&&store.Read().BrowseAge=="5 to 8");
            Click(r,lesson.title);
            string finish=t("Finish lesson","إنهاء الدرس"), move=t("Move the visitors","تحريك الزوّار");
            string listen=t("▶ Listen","▶ استمع"), stop=t("■ Stop sound","■ أوقف الصوت");
            string star=t("★ Star line","★ طابور النجمة"), moon=t("☾ Moon line","☾ طابور القمر");
            Func<bool> canFinish=()=>Find<Button>(r).Single(b=>Equals(b.Content,finish)).IsEnabled;
            Func<TicketWork> state=()=>store.Read().For(key+"/move-visitors").Tickets;
            Ok(lang+" child must predict before moving or finishing",!canFinish()&&!Find<Button>(r).Any(b=>Equals(b.Content,move))&&Shows(r,p.sources["intro"]));
            Click(r,listen);Ok(lang+" enables the read-aloud control silently",Shows(r,t("Read-aloud on","الصوت مُفعّل")));
            Click(r,stop);Ok(lang+" stops narration",Shows(r,t("Sound off","الصوت متوقّف")));Click(r,listen);
            Click(r,ar?moon:star);Click(r,move);
            string equal=t("Waiting  2","ينتظرون  ٢");
            Ok(lang+" first turn moves one and two visitors and updates the narration cue",Find<TextBlock>(r).Count(b=>b.Text==equal)==2&&Shows(r,p.sources["one"])&&Shows(r,t("Read-aloud on","الصوت مُفعّل"))&&state().Turn==1);
            Capture(r,Path.Combine(run,"ticket-lines-"+lang+".png"));r.Close();
            r=open();Click(r,t("Continue lesson","تابع الدرس"));
            Ok(lang+" reopens after one turn with the original guess",state().Pick==(ar?1:0)&&Shows(r,p.sources["one"])&&!canFinish());
            Click(r,listen);Click(r,move);
            Ok(lang+" moon clears on turn two with one visitor left at the star",Shows(r,p.sources["two"])&&Shows(r,t("Waiting  1","ينتظرون  ١"))&&Shows(r,t("Waiting  0","ينتظرون  ٠"))&&Shows(r,t("Inside  4","في الداخل  ٤")));
            Click(r,move);
            Ok(lang+" third turn admits the last visitor and asks why",state().Turn==3&&Shows(r,p.sources["why"])&&Find<TextBlock>(r).Count(b=>b.Text==t("Waiting  0","ينتظرون  ٠"))==2&&!canFinish());
            Click(r,t("It started shorter","كان أقصر في البداية"));
            Ok(lang+" mistaken explanation gets a narrated retry",Shows(r,p.sources["retry"])&&state().Reason==0&&!canFinish());
            Click(r,t("Two went in each turn","دخل اثنان في كل دور"));
            Ok(lang+" evidence unlocks finishing regardless of the original guess",Shows(r,p.sources["done"])&&canFinish()&&state().Complete);
            Click(r,t("Play again","العب من جديد"));
            Ok(lang+" replay resets both queues and the prediction",Shows(r,p.sources["intro"])&&state().Turn==0&&state().Pick==-1&&!canFinish());
            Click(r,ar?star:moon);Click(r,move);Click(r,move);Click(r,move);Click(r,t("Two went in each turn","دخل اثنان في كل دور"));
            Click(r,t("Finish and open next chapter","أنه الدرس وافتح الفصل التالي"));
            PaintJourney(r,store,open,lang);
            Ok(lang+" completed lesson persists after exit",store.Read().For(key).Finished&&state().Complete);
            var draft=new Draft{meta=p.meta,assets=p.assets,sources=p.sources,outline=Outline.Print(p.lessons)};
            string temp=Path.Combine(run,"ticket-"+lang+"-draft.json");draft.Save(temp);
            var rebuilt=Draft.Read(temp).Build();string copy=Path.Combine(run,"ticket-"+lang+"-copy.hiepack");
            Packs.Write(rebuilt,copy);var reloaded=Packs.Read(copy);
            Ok(lang+" studio draft and republished pack retain all seven recordings",reloaded.lessons.Single().activities.Single().type=="tickets"&&p.assets.Count==7&&p.assets.All(x=>reloaded.assets[x.Key].SequenceEqual(x.Value)));
            reloaded.assets["assets/intro.wav"]=new byte[50];
            Reject(lang+" malformed ticket audio is caught at validation",()=>Packs.Validate(reloaded));
        }
        Ok("Both ticket editions keep independent guesses in one journal",keys.All(k=>store.Read().For(k).Finished)&&keys.Select(k=>store.Read().For(k+"/move-visitors").Tickets.Pick).Distinct().Count()==2);
    }
    static void PaintJourney(Reader reader,Store store,Func<Reader> open,string language){
        bool arabic=language=="ar";
        Func<string,string,string> t=(en,ar)=>arabic?ar:en;
        var pack=Packs.Read(Path.Combine(content,"Packs","paint-tent-"+language+".hiepack"));
        var lesson=pack.lessons.Single();string key=pack.Key(lesson);
        Func<BrushWork> saved=()=>store.Read().For(key+"/at-the-tables").Brushes;
        Func<string,bool> enabled=name=>Find<Button>(reader).Single(b=>Equals(b.Content,name)||AutomationProperties.GetName(b)==name).IsEnabled;
        string check=t("Check","تحقّق"),finish=t("Finish lesson","إنهاء الدرس"),review=t("Finish and open next chapter","أنه الدرس وافتح الفصل التالي");
        string listen=t("▶ Listen","▶ استمع"),stop=t("■ Stop sound","■ أوقف الصوت");
        string sun=t("Sun table","طاولة الشمس")+" · ",moon=t("Moon table","طاولة القمر")+" · ";
        string give=t("Give a brush","أعطِ فرشاة"),back=t("Put one back","أعِدْ فرشاة");
        Action<string,int> press=(label,n)=>{for(int i=0;i<n;i++)Click(reader,label);};
        Ok(language+" ticket gate leads to the art tent with six brushes",Shows(reader,lesson.title)&&Shows(reader,pack.sources["paint-start"])&&!enabled(finish)&&!enabled(review)&&!enabled(sun+back));
        Click(reader,listen);Ok(language+" art tent read-aloud control accepts its local clip silently",Shows(reader,t("Read-aloud on","الصوت مُفعّل")));
        Click(reader,check);Ok(language+" checking an empty table points to the tray",Shows(reader,pack.sources["paint-tray"])&&saved().Tray==6);
        Click(reader,stop);Ok(language+" learner can silence the instructions",Shows(reader,t("Sound off","الصوت متوقّف")));
        press(sun+give,3);press(moon+give,3);Click(reader,check);
        Ok(language+" equal piles leave one painter without a brush",Shows(reader,pack.sources["paint-extra"])&&!enabled(sun+give)&&!enabled(moon+give)&&saved().Tray==0&&!enabled(review));
        reader.Close();reader=open();Click(reader,t("Continue lesson","تابع الدرس"));
        Ok(language+" closing the app preserves both tables and the feedback",saved().Sun==3&&saved().Moon==3&&Shows(reader,pack.sources["paint-extra"]));
        Click(reader,listen);Click(reader,sun+back);Click(reader,moon+give);Click(reader,check);
        Ok(language+" child changes tables while all six brushes stay put",saved().Round==2&&saved().Sun==2&&saved().Moon==4&&Shows(reader,pack.sources["paint-switch"])&&Shows(reader,t("Read-aloud on","الصوت مُفعّل"))&&!enabled(finish));
        Capture(reader,Path.Combine(run,"paint-tent-"+language+".png"));
        Click(reader,check);
        Ok(language+" second round checks the new seating",Shows(reader,pack.sources["paint-extra"])&&!enabled(finish));
        Click(reader,moon+back);reader.Close();reader=open();Click(reader,t("Continue lesson","تابع الدرس"));
        Ok(language+" reopens mid-transfer with exactly one brush in the tray",saved().Round==2&&saved().Tray==1&&saved().Sun==2&&saved().Moon==3&&Shows(reader,pack.sources["paint-again"]));
        Click(reader,sun+give);Click(reader,check);
        Ok(language+" one brush per painter unlocks course completion",saved().Complete&&Shows(reader,pack.sources["paint-done"])&&enabled(review));
        Click(reader,t("Play again","العب من جديد"));
        Ok(language+" replay refills the tray and restores the original group sizes",saved().Round==1&&saved().Sun==0&&saved().Moon==0&&!enabled(finish)&&Shows(reader,pack.sources["paint-start"]));
        press(sun+give,2);press(moon+give,4);Click(reader,check);Click(reader,moon+back);Click(reader,sun+give);Click(reader,check);Click(reader,review);
        Ok(language+" youngest route retains both earlier chapters",store.Read().For(key).Finished&&store.Read().For("ticket-lines-"+language+"/1/at-the-gates").Finished);
        StationJourney(reader,store,open,language);
        var draft=new Draft{meta=pack.meta,sources=pack.sources,assets=pack.assets,outline=Outline.Print(pack.lessons)};
        string path=Path.Combine(run,"paint-"+language+"-draft.json");draft.Save(path);
        var rebuilt=Draft.Read(path).Build();
        string output=Path.Combine(run,"paint-"+language+"-copy.hiepack");Packs.Write(rebuilt,output);
        var copy=Packs.Read(output);
        Ok(language+" reopened studio draft preserves the brush activity and six voices",copy.meta.minimumReader==4&&copy.lessons.Single().activities.Single().type=="brushes"&&copy.assets.Count==6&&pack.assets.All(pair=>copy.assets[pair.Key].SequenceEqual(pair.Value)));
        copy.assets.Remove("assets/paint-switch.wav");
        Reject(language+" missing seat-change recording prevents publication",()=>Packs.Validate(copy));
        if(arabic)Ok("Arabic completion preserves the English art tent lesson",store.Read().For("paint-tent-en/1/share-brushes").Finished&&store.Read().For("paint-tent-en/1/share-brushes/at-the-tables").Brushes.Complete);
    }
    static void StationJourney(Reader reader,Store store,Func<Reader> open,string language){
        bool arabic=language=="ar";Func<string,string,string> t=(en,ar)=>arabic?ar:en;
        var index=Packs.Json.Deserialize<CoursePathways>(File.ReadAllText(Path.Combine(content,"pathways.json")));
        var route=index.routes.Single(r=>r.keys[0]=="ticket-lines-"+language+"/1/at-the-gates");
        var slugs=new[]{"clues","ramps","welcome","signs"};
        var answers=new[]{new[]{1,0},new[]{0,1},new[]{1,0},new[]{0,1}};
        var domains=new HashSet<string>{"Systems Sciences","Decision Sciences"};
        string finish=t("Finish lesson","إنهاء الدرس"),listen=t("▶ Listen","▶ استمع"),stop=t("■ Stop sound","■ أوقف الصوت");
        string choose=t("Make my choice","أختار إجابتي"),next=t("Try round two","جرّب الجولة الثانية");
        Func<string,bool> enabled=name=>Find<Button>(reader).Single(b=>Equals(b.Content,name)||AutomationProperties.GetName(b)==name).IsEnabled;
        for(int i=0;i<slugs.Length;i++){
            var pack=Packs.Read(Path.Combine(content,"Packs","fair-stop-"+slugs[i]+"-"+language+".hiepack"));
            var lesson=pack.lessons.Single();var key=pack.Key(lesson);domains.Add(pack.meta.domain);
            string label=language+" "+slugs[i];
            Ok(label+" opens from the previous fair booth",route.keys[i+2]==key&&pack.meta.age=="5 to 8"&&Shows(reader,lesson.title)&&!enabled(finish));
            var plan=StationPlan.Read(pack,lesson.activities.Single());
            Func<StationWork> saved=()=>store.Read().For(key+"/explore").Station;
            for(int round=0;round<2;round++){
                var r=plan.rounds[round];int correct=answers[i][round];
                Ok(label+" round "+(round+1)+" starts with a spoken prompt and two unexplored trials",Shows(reader,pack.sources[r.prefix+"-prompt"])&&!enabled(choose));
                Click(reader,listen);Ok(label+" round "+(round+1)+" validates the bundled narration cue silently",Shows(reader,t("Read-aloud on","الصوت مُفعّل")));
                int first=arabic?1:0;Click(reader,r.cards[first].label);
                Ok(label+" reveals the tested outcome and requires the other trial",Shows(reader,pack.sources[r.cards[first].clip])&&saved().Seen==(1<<first)&&!enabled(choose));
                if(round==0){
                    Click(reader,stop);reader.Close();reader=open();Click(reader,t("Continue lesson","تابع الدرس"));
                    Ok(label+" interruption restores the exact explored card",saved().Last==first&&Shows(reader,pack.sources[r.cards[first].clip])&&!enabled(choose));
                    Click(reader,listen);
                }
                Click(reader,r.cards[1-first].label);Click(reader,choose);
                Ok(label+" both results remain visible beside the voiced decision",saved().Seen==3&&Shows(reader,pack.sources[r.prefix+"-question"])&&Shows(reader,pack.sources[r.cards[0].clip])&&Shows(reader,pack.sources[r.cards[1].clip]));
                if(round==1)Capture(reader,Path.Combine(run,"station-"+slugs[i]+"-"+language+".png"));
                Click(reader,r.choices[1-correct]);
                Ok(label+" wrong answer prompts a retry without losing the evidence",saved().Choice==1-correct&&!saved().Solved&&!enabled(finish)&&Shows(reader,pack.sources[r.prefix+"-retry"]));
                Click(reader,r.choices[correct]);
                Ok(label+" supported decision unlocks the right next action",saved().Solved&&Shows(reader,pack.sources[r.prefix+"-done"])&&enabled(finish)==(round==1));
                if(round==0)Click(reader,next);
            }
            if(i==3){
                Click(reader,t("Play again","العب من جديد"));Ok(label+" replay clears both trials",saved().Round==0&&saved().Seen==0&&!enabled(finish));
                for(int round=0;round<2;round++){
                    var r=plan.rounds[round];Click(reader,r.cards[0].label);Click(reader,r.cards[1].label);Click(reader,choose);Click(reader,r.choices[answers[i][round]]);
                    if(round==0)Click(reader,next);
                }
            }
            Click(reader,i==3?t("Finish and review course","أنه الدرس وراجع المسار"):t("Finish and open next chapter","أنه الدرس وافتح الفصل التالي"));
            Ok(label+" completed work is saved",store.Read().For(key).Finished&&saved().Complete);
            var draft=new Draft{meta=pack.meta,sources=pack.sources,assets=pack.assets,outline=Outline.Print(pack.lessons)};
            string draftPath=Path.Combine(run,label+".json");draft.Save(draftPath);
            string packPath=Path.Combine(run,label+".hiepack");Packs.Write(Draft.Read(draftPath).Build(),packPath);
            var copy=Packs.Read(packPath);var copied=StationPlan.Read(copy,copy.lessons.Single().activities.Single());
            Ok(label+" republished draft retains both rounds and twelve recordings",copied.rounds.Length==2&&copy.assets.Count==12&&pack.assets.All(x=>copy.assets[x.Key].SequenceEqual(x.Value)));
            copy.assets.Remove("assets/"+copied.rounds[1].prefix+"-question.wav");
            Reject(label+" missing spoken decision is rejected",()=>Packs.Validate(copy));
        }
        Ok(language+" six booths cover all six knowledge fields",route.keys.Length==6&&domains.SetEquals(Packs.Domains)&&Shows(reader,t("6 of 6 chapters completed","الفصول المكتملة: ٦ من ٦")));
        reader.Close();reader=open();Click(reader,t("Ages 5 to 8","من ٥ إلى ٨ سنوات"));
        Ok(language+" full youngest route remains complete after restart",route.keys.All(k=>store.Read().For(k).Finished)&&Shows(reader,t("6 of 6 chapters completed","الفصول المكتملة: ٦ من ٦")));
        if(arabic)Ok("Both complete youngest editions coexist in one journal",index.routes.Where(r=>r.keys[0].StartsWith("ticket-lines-")).SelectMany(r=>r.keys).Count(k=>store.Read().For(k).Finished)==12);
        reader.Close();
    }
    static void FollowPathways(){
        var index=Packs.Json.Deserialize<CoursePathways>(File.ReadAllText(Path.Combine(content,"pathways.json")));
        var all=Directory.GetFiles(Path.Combine(content,"Packs"),"fair-*.hiepack").Select(Packs.Read)
            .SelectMany(p=>p.lessons.Select(l=>new {key=p.Key(l),lesson=l,domain=p.meta.domain})).ToDictionary(item=>item.key);
        foreach(var route in index.routes.Where(x=>!x.keys[0].StartsWith("ticket-lines-"))){
            var ar=route.keys[0].Contains("-ar/");
            bool teen=route.keys[0].EndsWith("/map-desk");
            bool senior=route.keys[0].EndsWith("/investigate");
            Func<string,string,string> lang=(en,arabic)=>ar?arabic:en;
            string folder=Path.Combine(run,"fair-routes");
            Func<Reader> open=()=>new Reader(new Course(Path.Combine(content,"systems.xml")),new Store(folder));
            var reader=open();reader.Width=650;reader.Height=600;Show(reader);
            ByName<ComboBox>(reader,"Interface language").SelectedItem=lang("English","العربية");
            ByName<ComboBox>(reader,"Lesson language").SelectedItem=lang("English","العربية");
            ByName<ComboBox>(reader,"Browse by age or level").SelectedIndex=0;
            if(teen||senior){
                ByName<ComboBox>(reader,"Browse by age or level").SelectedItem=senior?lang("16 to 18","١٦ إلى ١٨"):lang("13 to 15","١٣ إلى ١٥");
                Ok(route.label+" age filter shows only the relevant fair route",!Find<Button>(reader).Any(b=>Equals(b.Content,lang("Ages 9 to 12","من ٩ إلى ١٢ سنة")))&&ByName<ComboBox>(reader,"Browse by age or level").SelectedIndex>0);
            }
            Click(reader,route.label);
            Ok(route.label+" shows six chapters with distinct fields",Shows(reader,lang("0 of 6 chapters completed","الفصول المكتملة: ٠ من ٦"))&&route.keys.Select(k=>all[k].domain).Distinct().Count()==6);
            if(route==index.routes[0])Capture(reader,Path.Combine(run,"fair-path.png"));
            Click(reader,lang("Start course","ابدأ المسار"));
            for(int i=0;i<route.keys.Length;i++){
                var lesson=all[route.keys[i]].lesson;
                foreach(var activity in lesson.activities){
                    if(activity.type=="choice"){
                        Click(reader,activity.choices[(activity.answer+1)%activity.choices.Length]);
                        Click(reader,lang("Show hint","اعرض تلميحًا"));
                        Click(reader,activity.choices[activity.answer]);
                        if(!Shows(reader,lang("That fits the evidence.","إجابتك تتفق مع الأدلة."))||!Shows(reader,activity.hint)||!Shows(reader,activity.feedback))throw new Exception("Missing feedback: "+lesson.title);
                    }
                    if(senior&&ar&&i==3&&activity.type=="example"){
                        reader.UpdateLayout();
                        Ok("Arabic optics diagram renders inside its worked example",Find<Image>(reader).Any(img=>img.Source!=null&&img.ActualWidth>0));
                        Capture(reader,Path.Combine(run,"senior-optics-ar.png"));
                    }
                    if(activity.type=="reflect")ByName<TextBox>(reader,lang("Your reflection","تأمّلك")).Text=lang("Chapter reflection ","ملاحظتي للفصل ")+(i+1);
                    if(activity!=lesson.activities.Last())Click(reader,lang("Next activity","النشاط التالي"));
                }
                if(i==1){reader.Close();reader=open();Show(reader);Click(reader,lang("Continue lesson","تابع الدرس"));
                    Ok(route.label+" resumes reflection in the correct chapter",ByName<TextBox>(reader,lang("Your reflection","تأمّلك")).Text==lang("Chapter reflection 2","ملاحظتي للفصل 2"));}
                Click(reader,i+1<route.keys.Length?lang("Finish and open next chapter","أنه الدرس وافتح الفصل التالي"):lang("Finish and review course","أنه الدرس وراجع المسار"));
            }
            Ok(route.label+" completes all chapters and exposes all reflections",Shows(reader,lang("6 of 6 chapters completed","الفصول المكتملة: ٦ من ٦"))&&Find<Expander>(reader).Count(x=>Equals(x.Header,lang("Your reflection","تأمّلك")))==6);
            if(route.decision!=null){
                var task=route.decision;
                Click(reader,lang("Write your final decision","اكتب قرارك النهائي"));
                string save=lang("Save final decision","احفظ قراري النهائي");
                var notes=Find<Expander>(reader).Single(x=>Equals(x.Header,lang("My chapter reflections","تأمّلاتي في الفصول")));
                notes.IsExpanded=true;reader.UpdateLayout();
                Ok(route.label+" all six notes are readable beside the decision",Enumerable.Range(1,6).All(n=>Shows(reader,lang("Chapter reflection ","ملاحظتي للفصل ")+n)));
                notes.IsExpanded=false;
                string action=lang("Try a second refill point for one round.","أجرّب نقطة تعبئة ثانية في جولة واحدة.");
                string evidence=lang("Six of eight found water. Five queued, above our limit of four.","وجد الماء ستة من ثمانية. انتظر خمسة، والحد أربعة.");
                string change=lang("Move the refill point if the queue still exceeds four.","أنقل نقطة التعبئة إذا زاد عدد المنتظرين على أربعة.");
                if(teen){
                    action=lang("Print 30 for a self-service trial with newcomers.","أطبع ٣٠ نسخة لتجربة الخدمة الذاتية مع زوار جدد.");
                    evidence=lang("Success rose from 55% to 75%, but the queue of 6 exceeded 4. The afternoon crowd changed too.","ارتفعت نسبة الوصول من ٥٥٪ إلى ٧٥٪، لكن الطابور بلغ ٦ وتجاوز الحد ٤. وتغيّر حجم الدفعة بعد الظهر.");
                    change=lang("Compare similar arrival periods. Expand only at 70% success or better and queues of 4 or fewer.","أقارن فترات متشابهة في وصول الزوار. أتوسّع إذا بلغت نسبة الوصول ٧٠٪ على الأقل وبقي الطابور عند ٤ أو أقل.");
                }
                if(senior){
                    action=lang("Pilot the new sign with the volunteer at a second refill point. Check visitors with limited mobility separately.","أختبر اللافتة الجديدة مع متطوّع في نقطة ماء ثانية، وأتابع تجربة ذوي الحركة المحدودة على حدة.");
                    evidence=lang("For the expected mix, 37.5% becomes 50%, a gain of 12.5 points. The peak of 9 exceeded 7. Period differences could affect both outcomes.","بعد توحيد تركيبة الزوار ترتفع النسبة من ٣٧٫٥٪ إلى ٥٠٪، بفارق ١٢٫٥ نقطة مئوية. بلغ الطابور ٩، والحدّ المقبول ٧. وقد يؤثّر اختلاف الفترتين في النتيجتين.");
                    change=lang("Vary sign and staffing independently across matched periods. Expand only if access improves and the peak stays at or below 7.","أغيّر اللافتة وتوزيع العاملين بصورة مستقلة في فترات متشابهة. أتوسّع إذا تحسّن الوصول وبقيت الذروة عند ٧ أو أقل.");
                }
                ByName<TextBox>(reader,task.action).Text=action;
                Ok(route.label+" incomplete final decision stays a draft",!Find<Button>(reader).Single(b=>Equals(b.Content,save)).IsEnabled);
                reader.Close();reader=open();Show(reader);Click(reader,lang("Continue your final decision","تابع كتابة قرارك"));
                Ok(route.label+" partial decision resumes from the library",ByName<TextBox>(reader,task.action).Text==action&&ByName<TextBox>(reader,task.evidence).Text=="");
                ByName<TextBox>(reader,task.evidence).Text=evidence;ByName<TextBox>(reader,task.reconsider).Text=change;Click(reader,save);
                reader.Close();reader=open();reader.Width=700;reader.Height=710;Show(reader);Click(reader,lang("Review your final decision","راجع قرارك النهائي"));
                Ok(route.label+" submitted decision survives restart",Shows(reader,action)&&Shows(reader,evidence)&&Shows(reader,change)&&new Store(folder).Read().For(task.Key).Finished);
                if(ar)Capture(reader,Path.Combine(run,senior?"fair-senior-decision-ar.png":teen?"fair-teen-decision-ar.png":"fair-decision-ar.png"));
                Click(reader,lang("Edit my decision","عدّل قراري"));ByName<TextBox>(reader,task.reconsider).Text=change+"!";
                Click(reader,save);Click(reader,lang("Back to course","ارجع إلى المسار"));Click(reader,lang("Review your final decision","راجع قرارك النهائي"));
                Ok(route.label+" revised decision and reflections remain accessible",Shows(reader,change+"!")&&Find<Expander>(reader).Any());
                if(ar)Ok("Earlier English decision is preserved in the shared journal",new Store(folder).Read().For(index.routes[0].decision.Key).Decision.Action=="Try a second refill point for one round.");

            }
            reader.Close();
        }
        var history=new Store(Path.Combine(run,"fair-routes")).Read();
        var decisions=index.routes.Where(r=>r.decision!=null).Select(r=>history.For(r.decision.Key)).ToArray();
        Ok("All three ages retain independent final decisions in both languages",decisions.Length==6&&decisions.All(s=>s.Finished)&&decisions.Select(s=>s.Decision.Action).Distinct().Count()==6);
    }
    static string LabWord(bool ar,string english,string arabic){return ar?arabic:english;}
    static void CompleteShadow(Reader r,Pack p,UnitLesson lesson,bool uiArabic){
        bool ar=Languages.Arabic(p.meta.language);
        Func<string,string,string> w=(en,ara)=>LabWord(ar,en,ara);
        string reveal=w("Reveal measurements","اعرض القياسات");
        var button=Find<Button>(r).Single(b=>Equals(b.Content,reveal));
        string next=LabWord(uiArabic,"Next activity","النشاط التالي");
        Ok("Measurements wait for the learner's own plan "+p.Key(lesson),!button.IsEnabled&&!Find<Button>(r).Single(b=>Equals(b.Content,next)).IsEnabled);
        ByName<TextBox>(r,w("My testable question","سؤالي القابل للاختبار")).Text=w("How will the shadow change?","كيف سيتغيّر طول الظل؟");
        int factor=lesson.id=="explore"?0:1;
        ByName<ComboBox>(r,w("What will you change?","ماذا ستغيّر؟")).SelectedIndex=factor;
        ByName<ComboBox>(r,w("What will you do with the other factor?","ماذا ستفعل بالعامل الآخر؟")).SelectedIndex=ar?1:0;
        ByName<TextBox>(r,w("My prediction and reason","توقّعي وسببه")).Text=w("I expect the shadow to grow.","أتوقّع أن يطول الظل.");
        Click(r,reveal);
        string result=w("Shadow height ","طول الظل ")+Languages.Number(ar?12:factor==0?24:6,ar)+w(" cm"," سم");
        Ok("Model gives the expected second measurement "+p.Key(lesson),Find<TextBlock>(r).Count(t=>t.Text==result)==(ar?2:1)&&!Find<Button>(r).Single(b=>Equals(b.Content,next)).IsEnabled);
        ByName<TextBox>(r,w("What do the measurements tell you? Revise or defend your prediction.","ماذا تخبرك القياسات؟ راجع توقّعك أو ادعمه بدليل.")).Text=w("I used both measurements.","قارنت بين القياسين.");
        Ok("The original forecast stays locked after reveal "+p.Key(lesson),ByName<TextBox>(r,w("My prediction and reason","توقّعي وسببه")).IsReadOnly&&Find<Button>(r).Single(b=>Equals(b.Content,next)).IsEnabled);
    }
    static void BilingualJourneys(){
        string folder=Path.Combine(run,"bilingual");
        var store=new Store(folder);
        var course=new Course(Path.Combine(content,"systems.xml"));
        Func<Reader> open=()=>{var win=new Reader(course,store);win.Width=620;win.Height=560;Show(win);return win;};
        var reader=open();
        ByName<ComboBox>(reader,"Browse by age or level").SelectedItem="13 to 15";
        ByName<ComboBox>(reader,"Lesson language").SelectedItem="العربية";
        var ar=Packs.Read(Path.Combine(content,"Packs","shadow-lab-ar.hiepack"));
        var middle=ar.lessons.Single(l=>l.level=="13 to 15");
        Ok("Age and lesson language narrow the library",Shows(reader,middle.title)&&!Shows(reader,ar.lessons[0].title)&&!Shows(reader,"School Fair")&&!Shows(reader,"Will the tank drain"));
        ByName<ComboBox>(reader,"Interface language").SelectedItem="العربية";
        Ok("Arabic interface mirrors the library",ByName<ComboBox>(reader,"Interface language").FlowDirection==FlowDirection.RightToLeft&&Shows(reader,"اختر درسًا"));
        Click(reader,middle.title);Click(reader,"النشاط التالي");Click(reader,middle.activities[1].choices[0]);Click(reader,middle.activities[1].choices[2]);
        Ok("Arabic choice feedback retains the first answer",Shows(reader,"اختيارك الأول")&&Shows(reader,"إجابتك تتفق مع الأدلة."));
        Click(reader,"النشاط التالي");
        ByName<TextBox>(reader,"سؤالي القابل للاختبار").Text="ماذا يحدث عندما نبعد البطاقة؟";
        reader.Close();reader=open();Click(reader,"تابع الدرس");
        Ok("Arabic draft survives exit before reveal",ByName<TextBox>(reader,"سؤالي القابل للاختبار").Text=="ماذا يحدث عندما نبعد البطاقة؟"&&!Shows(reader,"طول الظل ١٢ سم"));
        CompleteShadow(reader,ar,middle,true);reader.Close();reader=open();Click(reader,"تابع الدرس");
        var conclusion=ByName<TextBox>(reader,"ماذا تخبرك القياسات؟ راجع توقّعك أو ادعمه بدليل.");
        Ok("Reopen preserves Arabic predictions, measured state and revisions",conclusion.Text=="قارنت بين القياسين."&&ByName<TextBox>(reader,"توقّعي وسببه").Text=="أتوقّع أن يطول الظل."&&conclusion.FlowDirection==FlowDirection.RightToLeft);
        conclusion.BringIntoView();reader.UpdateLayout();Capture(reader,Path.Combine(run,"arabic-evidence.png"));
        Click(reader,"النشاط التالي");ByName<TextBox>(reader,"تأمّلك").Text="أقارن بين مجموعتين.";Click(reader,"اعرض نموذج إجابة");Click(reader,"إنهاء الدرس");
        Ok("Arabic completion and preferences persist",store.Read().For(ar.Key(middle)).Finished&&store.Read().BrowseAge=="13 to 15"&&store.Read().InterfaceLanguage=="ar");
        ByName<ComboBox>(reader,"Browse by age or level").SelectedItem="متقدم";
        Ok("Empty Arabic age route gives a recovery action",Shows(reader,"لا توجد دروس تطابق"));
        Click(reader,"عرض كل الدروس");ByName<ComboBox>(reader,"Lesson language").SelectedItem="English";
        var en=Packs.Read(Path.Combine(content,"Packs","shadow-lab-en.hiepack"));
        Click(reader,en.lessons[0].title);Click(reader,"النشاط التالي");Click(reader,en.lessons[0].activities[1].choices[1]);
        Ok("English content stays LTR with Arabic navigation",Find<TextBlock>(reader).Single(t=>t.Text==en.lessons[0].activities[1].text).FlowDirection==FlowDirection.LeftToRight&&Shows(reader,"إجابتك تتفق مع الأدلة."));
        reader.Close();
        var draft=new Draft();var enSig=Generation.Signature(draft);draft.meta.language="ar";
        Ok("AI brief uses Arabic and invalidates checkpoints from another language",Generation.Signature(draft)!=enSig&&Generation.Prompt(draft,0).Contains("Modern Standard Arabic"));
        var rebuilt=Outline.Parse(Outline.Print(ar.lessons));
        Ok("Editable outline retains experimental activity and Arabic text",rebuilt[1].activities[2].type=="shadow"&&rebuilt[1].activities[2].text==middle.activities[2].text);
        var studio=new Studio(folder,content);Show(studio);ByName<ComboBox>(studio,"Curriculum language").SelectedItem="العربية";
        ByName<TextBox>(studio,"Curriculum title").Text="تجربة الظل";
        ByName<TextBox>(studio,"Editable lesson outline").Text="Lesson: تجربة\nShadow: اختبر أثر بُعد البطاقة.";
        var published=Packs.Read(studio.Publish());
        Ok("Studio publishes a playable Arabic experiment pack",published.meta.language=="ar"&&published.meta.minimumReader==2&&published.lessons[0].activities[0].type=="shadow");
        studio.Close();
    }
    class Handler:HttpMessageHandler {
        public bool open;public int stage;public string failure="",age,source;public bool seen;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel){
            string text=await request.Content.ReadAsStringAsync();
            if(!text.Contains(age)||!text.Contains("json_schema")||!text.Contains(source)||request.RequestUri.Host!=(open?"api.openai.com":"api.anthropic.com"))throw new Exception("Invalid API request construction");
            if(open?request.Headers.Authorization==null:!request.Headers.Contains("x-api-key"))throw new Exception("Auth header missing");
            seen=true;if(failure=="auth")return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            string raw;
            if(stage==3||stage==5){
                var activity=new {type="choice",text="Which test isolates light?",choices=new[]{"Vary only light","Vary light and water"},answer=1,feedback="Keep water constant.",hint="",source=source==""?"":"s1"};
                raw=stage==5?Packs.Json.Serialize(new{activity=activity}):Packs.Json.Serialize(new{lessons=new[]{new{title="Fixture lesson "+age,objective="Compare explanations.",activities=new[]{activity}}}});
            }else raw=Packs.Json.Serialize(new{result="Fixture stage "+stage+" for "+age});
            if(failure=="bad")raw="{invalid";
            if(failure=="locator")raw=raw.Replace("\"s1\"","\"fabricated\"");
            string payload=open?Packs.Json.Serialize(new{status="completed",output=new[]{new{content=new[]{new{type="output_text",text=raw}}}},usage=new{input_tokens=5,output_tokens=4}}):
                Packs.Json.Serialize(new{stop_reason="end_turn",content=new[]{new{type="text",text=raw}},usage=new{input_tokens=5,output_tokens=4}});
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(payload,Encoding.UTF8,"application/json")};
        }
    }
    static async Task Providers(){
        foreach(string provider in new[]{"OpenAI","Anthropic"}){
            var d=new Draft{provider=provider,model="fixture-model",topic="Causal reasoning",selectedSources="s1"};d.meta.title="Fixture comparison";d.meta.age=provider=="OpenAI"?"9 to 12":"16 to 18";d.sources.Add("s1","Compare water and light.");d.sources.Add("excluded","private unused excerpt");
            string path=Path.Combine(run,provider+"-draft.json");
            for(int stage=0;stage<5;stage++){
                var h=new Handler{open=provider=="OpenAI",age=d.meta.age,stage=stage,source="Compare water and light."};
                if(stage==2){h.failure="auth";bool failed=false;try{await Generation.Request(d,stage,"fixture",CancellationToken.None,h);}catch(IOException){failed=true;}
                    Ok(provider+" fixture: failed stage leaves earlier checkpoints available",failed&&Draft.Read(path).stages.Count==2);h.failure="";}
                var raw=await Generation.Request(d,stage,"fixture",CancellationToken.None,h);Generation.Accept(d,stage,raw);d.Save(path);d=Draft.Read(path);
                Ok(provider+" fixture: "+Generation.Names[stage]+" checkpoint",h.seen&&d.stages.Count==stage+1);
            }
            var p=d.Build();Packs.Validate(p);Packs.Write(p,Path.Combine(run,provider+".hiepack"));Ok(provider+" fixture: generated material publishes with the correct answer index",p.lessons[0].activities[0].answer==0&&d.usage.Count==5);
            Ok(provider+" fixture: only selected source reaches the provider",!Generation.Prompt(d,0).Contains("private unused excerpt"));
            var rev=new Handler{open=provider=="OpenAI",age=d.meta.age,stage=5,source="Compare water and light."};var outp=await Generation.Request(d,5,"fixture",CancellationToken.None,rev,"old activity");
            Ok(provider+" fixture: targeted revision is parsed before applying",Generation.Revision(d,outp).answer==0);
            foreach(string mode in new[]{"bad","locator"}){var h=new Handler{open=provider=="OpenAI",age=d.meta.age,stage=3,source="Compare water and light.",failure=mode};bool failed=false;
                try{await Generation.Request(d,3,"fixture",CancellationToken.None,h);}catch(Exception){failed=true;}Ok(provider+" fixture: rejected "+mode+" output",failed);}
        }
    }
    [STAThread]static int Main(string[] args){
        try{LessonVoice.UseSilentOutput();
            content=Path.Combine(args[0],"Content");run=args[1];fixtures=args[2];
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(app.Dispatcher));
            if(args.Length==5&&args[3]=="generate-bilingual"){GenerateLiveBilingual(args[4]);app.Shutdown();return 0;}
            if(args.Length>3&&args[3]=="interactive"){
                InteractiveChecks();app.Shutdown();Console.WriteLine(total+" interactive checks passed.");return 0;
            }
            if(args.Length>3&&args[3]=="desk"){DeskChecks();app.Shutdown();Console.WriteLine(total+" desk checks passed.");return 0;}
            DeskChecks();Integrity();Author();GeneratedJourney();StudyAllFields();OfflineCourses();BilingualJourneys();
            Task.Run((Func<Task>)Providers).GetAwaiter().GetResult();app.Shutdown();Console.WriteLine(total+" MVP checks passed.");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

