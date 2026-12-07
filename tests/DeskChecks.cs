using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using HumanIntelligence;

internal static partial class MvpChecks {
    static void CheckHelp(Window owner,string button,string expected){
        bool matched=false;
        owner.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(delegate{
            var dialog=owner.OwnedWindows.OfType<HelpGuide>().SingleOrDefault();
            if(dialog==null)return;
            try{matched=Shows(dialog,expected)&&Find<Button>(dialog).Any(b=>b.IsCancel);}
            finally{dialog.Close();}
        }));
        Click(owner,button);Ok("Offline help opens and closes: "+expected,matched);
    }
    static void DeskChecks(){
        var previous=WebRequest.DefaultWebProxy;var offline=new OfflineProxy();
        WebRequest.DefaultWebProxy=offline;
        try{
            var shadowStore=new Store(Path.Combine(run,"existing-shadow-bookmark"));
            var saved=new Journal{Bookmark="shadow-lab-ar/1/explore"};saved.For(saved.Bookmark).Page=1;shadowStore.Save(saved);
            var shadowReader=new Reader(new Course(Path.Combine(content,"systems.xml")),shadowStore){Width=1080,Height=790};
            Show((Window)shadowReader);
            string bikeTitle="Balancing the bike-share docks";
            Ok("Returning shadow learner sees the four-tile logo and both illustrated lessons",ByName<Image>(shadowReader,"Human Intelligence Engineering logo").Source!=null&&
                ByName<Border>(shadowReader,bikeTitle).Background is System.Windows.Media.ImageBrush&&ByName<Border>(shadowReader,"Open the book swap").Background is System.Windows.Media.ImageBrush);
            Capture(shadowReader,Path.Combine(run,"returning-shadow-desk.png"));
            Ok("Showing illustrated lessons preserves the existing bookmark",shadowStore.Read().Bookmark==saved.Bookmark);
            Click(shadowReader,"Continue lesson");Ok("Existing shadow activity still resumes",shadowStore.Read().For(saved.Bookmark).Page==1);
            Click(shadowReader,"Library");Ok("Library includes the illustrated bike lesson",ByName<Border>(shadowReader,bikeTitle).Background is System.Windows.Media.ImageBrush);
            Click(shadowReader,"Open "+bikeTitle);Ok("Library cover launches the real interactive lesson",shadowStore.Read().Bookmark.StartsWith("ai-bb02d6f0a196c6e3ef657cef-en/"));
            shadowReader.Close();
            foreach(string language in new[]{"en","ar"}){
                bool ar=language=="ar";Func<string,string,string> t=(en,arabic)=>ar?arabic:en;
                var store=new Store(Path.Combine(run,"native-desk-"+language));
                var course=new Course(Path.Combine(content,"systems.xml"));
                Func<Reader> open=()=>{var r=new Reader(course,store){Width=1040,Height=790};Show((Window)r);return r;};
                var reader=open();if(ar)Click(reader,"Switch to Arabic");
                CheckHelp(reader,t("Help","المساعدة"),t("Learning desk help","مساعدة مكتب التعلّم"));
                string ageLabel=t("Choose an age group","اختر الفئة العمرية");
                for(int i=0;i<5;i++){
                    ByName<ComboBox>(reader,ageLabel).SelectedIndex=i;
                    Ok(language+" desk offers an opening lesson for age group "+i,Find<Button>(reader).Any(b=>Equals(b.Content,t("Start lesson","ابدأ الدرس"))));
                }
                ByName<ComboBox>(reader,ageLabel).SelectedIndex=2;
                Capture(reader,Path.Combine(run,"native-welcome-"+language+".png"));
                var pack=CurriculumFiles.ReadActivityFile(Path.Combine(content,"Examples","bike-share-"+language+".json"));
                var lesson=pack.lessons[0];var activities=lesson.activities;
                Click(reader,t("Start lesson","ابدأ الدرس"));var sort=InteractiveRule.From(pack,activities[0]);
                for(int i=0;i<sort.Items.Length;i++)ByName<ComboBox>(reader,sort.Items[i]).SelectedIndex=i==0?1-sort.Targets[i]:sort.Targets[i];
                string check=t("Check my plan","تحقّق من خطّتي"),next=t("Next activity","النشاط التالي");
                Click(reader,check);
                Ok(language+" sorting identifies a specific report to reconsider",Shows(reader,t("Reconsider","راجع اختيارك"))&&Shows(reader,t("Confirmed","صحيح")));
                ByName<ComboBox>(reader,sort.Items[0]).SelectedIndex=sort.Targets[0];
                Ok(language+" changing one report keeps the two confirmations",Find<TextBlock>(reader).Count(v=>v.Text==t("Confirmed","صحيح"))==2);
                Click(reader,check);Click(reader,next);
                var bookmark=store.Read().Bookmark;CheckHelp(reader,t("Help","المساعدة"),t("Try an activity","جرّب نشاطًا"));
                Ok(language+" closing help preserves the active allocation",store.Read().Bookmark==bookmark&&store.Read().For(bookmark).Page==1);
                var allocate=InteractiveRule.From(pack,activities[1]);
                Func<int,string> add=i=>allocate.Groups[i]+" · "+t("Add one","أضف واحدًا");
                Click(reader,add(0));reader.Close();reader=open();
                string resume=t("Continue lesson","تابع الدرس");
                Ok(language+" desk shows the saved allocation",Shows(reader,t("1 of 8 assigned","١ من ٨ موزّعة")));
                Capture(reader,Path.Combine(run,"native-desk-"+language+".png"));Click(reader,resume);
                Ok(language+" allocation shows the local illustrated map",Find<Image>(reader).Any(i=>i.Source!=null&&i.Source.ToString().EndsWith("-map.png",StringComparison.OrdinalIgnoreCase)));
                for(int i=0;i<3;i++)for(int j=i==0?1:0;j<allocate.Targets[i];j++)Click(reader,add(i));
                Capture(reader,Path.Combine(run,"native-map-"+language+".png"));Click(reader,check);Click(reader,next);
                string step=t("Run next step","نفّذ الخطوة التالية");
                Click(reader,Languages.Number(7,ar));Click(reader,step);
                Ok(language+" chart reveals the intermediate count and conceals the final one",Find<TextBlock>(reader).Any(v=>v.Text==Languages.Number(2,ar))&&Find<TextBlock>(reader).Any(v=>v.Text=="?"));
                reader.Width=620;reader.UpdateLayout();Capture(reader,Path.Combine(run,"native-prediction-"+language+".png"));
                Click(reader,step);Click(reader,Languages.Number(5,ar));Click(reader,t("Finish lesson","إنهاء الدرس"));reader.Width=1040;reader.UpdateLayout();
                Ok(language+" recap retains first prediction and observed result",Shows(reader,t("First prediction: 7","التوقّع الأول: ٧"))&&Shows(reader,t("Observed: 5","العدد المرصود: ٥"))&&Shows(reader,t("Your decisions","قراراتك")));
                Capture(reader,Path.Combine(run,"native-recap-"+language+".png"));
                reader.Close();reader=open();Click(reader,t("Review lesson","راجع الدرس"));Click(reader,t("Review activity","راجع النشاط"));
                Click(reader,t("Try again","جرّب من جديد"));reader.Close();reader=open();
                Ok(language+" reopening a replay resumes the active attempt",Find<Button>(reader).Any(b=>Equals(b.Content,resume))&&!store.Read().For(pack.Key(lesson)).Finished);
                reader.Close();
            }
            var author=new Studio(Path.Combine(run,"help-studio"),content);Show(author);
            CheckHelp(author,"Help","Turn a document into a lesson");author.Close();
            Ok("Native desk and recap made zero HTTP proxy requests",offline.Attempts==0);
        }finally{WebRequest.DefaultWebProxy=previous;}
    }
}
