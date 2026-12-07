using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    internal static class Languages {
        internal static bool Arabic(string language) {
            return string.Equals((language ?? "").Split('-')[0],"ar",StringComparison.OrdinalIgnoreCase);
        }
        internal static FlowDirection Direction(string language) {
            return Arabic(language) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        }
        internal static string Number(int value,bool arabic) {
            return arabic ? new string(value.ToString(System.Globalization.CultureInfo.InvariantCulture).Select(c=>(char)('٠'+c-'0')).ToArray()) : value.ToString();
        }
        internal static string Name(string language) {
            if(Arabic(language))return "العربية";
            if(string.Equals(language,"en",StringComparison.OrdinalIgnoreCase))return "English";
            return language ?? "";
        }
    }
    public sealed partial class Reader {
        private Button deskLink,homeLink,studioLink,helpLink;
        private TextBlock appName;
        private bool ArabicUI { get { return Languages.Arabic(journal.InterfaceLanguage); } }
        private string T(string english,string arabic) { return ArabicUI ? arabic : english; }
        private static string Level(UnitLesson lesson,Pack pack) {
            string level=string.IsNullOrWhiteSpace(lesson.level)?pack.meta.age:lesson.level;
            return level.StartsWith("Ages ",StringComparison.OrdinalIgnoreCase)?level.Substring(5):level;
        }
        private string LabelFor(string value) {
            if(!ArabicUI)return value;
            switch(value) {
                case "Any age or level": return "كل الأعمار والمستويات";
                case "All fields": return "كل المجالات";
                case "All learners": return "لجميع المتعلمين";
                case "University and adult": return "الجامعة والبالغون";
                case "Introduction": return "تمهيدي";
                case "Deeper challenge": return "متقدم";
                case "Thinking Sciences": return "علوم التفكير والاستدلال";
                case "Systems Sciences": return "علوم الأنظمة";
                case "Decision Sciences": return "علوم القرار";
                case "Fundamental Sciences": return "العلوم الأساسية";
                case "Human Sciences": return "العلوم الإنسانية";
                case "Innovation and Futures": return "الابتكار ودراسات المستقبل";
            }
            foreach(var age in Packs.Ages.Take(4)){
                if(value==age||value=="Ages "+age)return string.Join(" إلى ",age.Split(new[]{" to "},StringSplitOptions.None).Select(n=>Languages.Number(int.Parse(n),true)));
            }
            return value;
        }
        private bool MatchesLanguage(string code) {
            return journal.LessonLanguage=="all" || string.Equals(journal.LessonLanguage,code,StringComparison.OrdinalIgnoreCase);
        }
        private bool MatchesAge(string level) {return journal.BrowseAge=="Any age or level"||journal.BrowseAge==level;}
        private bool MatchesLesson(Pack p,UnitLesson l){
            bool packAge=p.meta.age!="All learners" && MatchesAge(p.meta.age) && !Packs.Ages.Contains(Level(l,p));
            return MatchesLanguage(p.meta.language) && (MatchesAge(Level(l,p))||packAge) && (libraryField=="All fields"||libraryField==p.meta.domain);
        }
        private void LibraryPicker(WrapPanel row,string caption,string automation,string[] values,string selected,Func<string,string> label,Action<string> choose) {
            var box=new StackPanel{Margin=new Thickness(0,0,12,10)};
            box.Children.Add(Design.Text(caption,13,Design.Muted,true));
            var select=new ComboBox{ItemsSource=values.Select(label).ToArray(),SelectedIndex=Array.IndexOf(values,selected),MinWidth=128,FontSize=15,Padding=new Thickness(6)};
            Design.Label(select,automation);box.Children.Add(select);row.Children.Add(box);
            select.SelectionChanged+=delegate{if(select.SelectedIndex>=0){choose(values[select.SelectedIndex]);Save();Home();}};
        }
        private void LibraryFilters(){
            var row=new WrapPanel();body.Children.Add(row);
            LibraryPicker(row,T("Interface","لغة الواجهة"),"Interface language",new[]{"en","ar"},journal.InterfaceLanguage,Languages.Name,v=>journal.InterfaceLanguage=v);
            var langs=new[]{"all","en","ar"}.Concat(catalog.Select(p=>p.meta.language).Where(v=>!string.IsNullOrWhiteSpace(v))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            LibraryPicker(row,T("Lesson language","لغة الدرس"),"Lesson language",langs,journal.LessonLanguage,v=>v=="all"?T("All languages","كل اللغات"):Languages.Name(v),v=>journal.LessonLanguage=v);
            var ages=new[]{"Any age or level"}.Concat(Packs.Ages).Concat(new[]{"Introduction","Deeper challenge"}).Concat(catalog.SelectMany(p=>p.lessons.Select(l=>Level(l,p)))).Distinct().ToArray();
            LibraryPicker(row,T("Age or level","العمر أو المستوى"),"Browse by age or level",ages,journal.BrowseAge,LabelFor,v=>journal.BrowseAge=v);
            LibraryPicker(row,T("Knowledge field","المجال المعرفي"),"Browse by knowledge field",new[]{"All fields"}.Concat(Packs.Domains).ToArray(),libraryField,LabelFor,v=>libraryField=v);
        }
        private void LocalizeHeader(){
            shell.FlowDirection=Languages.Direction(journal.InterfaceLanguage);
            deskLink.Content=T("Learning desk","مكتب التعلّم");homeLink.Content=T("Library","المكتبة");studioLink.Content=T("Curriculum studio","استوديو المناهج");
            helpLink.Content=T("Help","المساعدة");
            appName.Text=T("Human Intelligence\nEngineering","هندسة الذكاء\nالإنساني");
            Language=System.Windows.Markup.XmlLanguage.GetLanguage(ArabicUI?"ar":"en");
        }
    }
}

