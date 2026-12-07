using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

namespace HumanIntelligence {
    public sealed class StartSuggestion {
        public string Age,Language,Key;
        public int Branch;
    }
    internal sealed class StartQuestion {
        public string prompt;
        public string[] choices;
        public int answer;
    }
    internal sealed class StartForm {
        public string age,language;
        public StartQuestion[] questions;
        public string[] targets,reasons;
        internal int Recommend(int[] answers){
            if(answers==null||answers.Length!=questions.Length||answers.Any(a=>a<0||a>2))throw new ArgumentException("Finish all three questions.");
            for(int i=0;i<answers.Length;i++)if(answers[i]!=questions[i].answer)return i;
            return questions.Length;
        }
        internal bool Valid {
            get{return questions!=null&&questions.Length==3&&questions.All(q=>q!=null&&!string.IsNullOrWhiteSpace(q.prompt)&&q.choices!=null&&q.choices.Length==2&&
                q.choices.All(c=>!string.IsNullOrWhiteSpace(c))&&q.choices[0]!=q.choices[1]&&q.answer>=0&&q.answer<=1)&&
                targets!=null&&targets.Length==4&&targets.All(k=>!string.IsNullOrWhiteSpace(k))&&reasons!=null&&reasons.Length==4&&reasons.All(s=>!string.IsNullOrWhiteSpace(s));}
        }
    }
    public sealed partial class Reader {
        private static readonly string[] StartAges=Packs.Ages.Take(5).ToArray();
        private readonly LessonVoice startVoice=new LessonVoice();
        private StartForm[] startForms;
        private StartForm activeForm;
        private string testAge,testLang;
        private int[] testAnswers;
        private int questionIndex;
        private bool testRead;
        private bool TestArabic {get{return testLang=="ar";}}
        private string Q(string en,string ar){return TestArabic?ar:en;}
        private string TestAgeLabel(string age){
            if(!TestArabic)return age;
            if(age=="University and adult")return "الجامعة والبالغون";
            return string.Join(" إلى ",age.Split(new[]{" to "},StringSplitOptions.None).Select(v=>Languages.Number(int.Parse(v),true)));
        }
        private void StartingCard(){
            var row=new WrapPanel();
            row.Children.Add(Design.Button(T("Find my first lesson","اقترح لي درسًا"),delegate{
                testAge=StartAges.Contains(journal.BrowseAge)?journal.BrowseAge:null;
                testLang=journal.LessonLanguage=="ar"||journal.LessonLanguage=="en"?journal.LessonLanguage:journal.InterfaceLanguage;
                TestSetup();
            },true));
            var last=journal.Suggestion;
            if(last!=null&&FindPublished(last.Key)!=null){
                row.Children.Add(Design.Button(T("My suggested lesson","درسي المقترح"),delegate{
                    testAge=last.Age;testLang=last.Language;
                    if(SelectForm()&&last.Branch>=0&&last.Branch<activeForm.targets.Length&&activeForm.targets[last.Branch]==last.Key)TestResult(last);
                    else TestSetup();
                }));
            }
            row.Children.Add(Design.Text(T("Optional · 3 questions","اختياري · ٣ أسئلة"),14,Design.Muted));
            body.Children.Add(row);
        }
        private bool SelectForm(){
            if(startForms==null){
                string path=Path.Combine(course.ContentFolder,"starting-test.json");
                try{startForms=Packs.Json.Deserialize<StartForm[]>(File.ReadAllText(path));}
                catch(IOException){return false;}
                catch(UnauthorizedAccessException){return false;}
                catch(ArgumentException){return false;}
                catch(InvalidOperationException){return false;}
            }
            activeForm=(startForms??new StartForm[0]).FirstOrDefault(f=>f!=null&&f.age==testAge&&f.language==testLang);
            return activeForm!=null&&activeForm.Valid&&activeForm.targets.All(key=>{
                var lesson=FindPublished(key);
                return lesson!=null&&lesson.Item1.meta.language==testLang&&Level(lesson.Item2,lesson.Item1)==testAge;
            });
        }
        private void TestPage(){
            Clear();body.FlowDirection=Languages.Direction(testLang);
            body.Language=XmlLanguage.GetLanguage(TestArabic?"ar":"en");
        }
        private Button TestButton(string label,Action action,bool primary=false){
            var b=Design.Button(label,action,primary);Design.Label(b,label);return b;
        }
        private void TestSetup(){
            testRead=false;TestPage();
            body.Children.Add(Design.Title(Q("Find your first lesson","اختر درسك الأوّل"),32,Design.Ink));
            body.Children.Add(Design.Text(Q("Answer three questions. Your answers will point to a lesson you can try.","أجب عن ثلاثة أسئلة لتحصل على درس يناسب إجاباتك."),18,Design.Muted));
            var panel=new StackPanel();
            panel.Children.Add(Design.Text(Q("Test and lesson language","لغة الاختبار والدرس"),16,Design.Ink,true));
            var languages=new ComboBox{ItemsSource=new[]{"English","العربية"},SelectedIndex=TestArabic?1:0,MinHeight=38,MaxWidth=310,HorizontalAlignment=HorizontalAlignment.Left,FontSize=17};
            Design.Label(languages,"Starting language");panel.Children.Add(languages);
            panel.Children.Add(Design.Text(Q("Choose your age group","اختر الفئة العمرية"),17,Design.Ink,true));
            var ages=new ComboBox{ItemsSource=StartAges.Select(TestAgeLabel).ToArray(),SelectedIndex=Array.IndexOf(StartAges,testAge),MinWidth=200,MinHeight=38,HorizontalAlignment=HorizontalAlignment.Left,FontSize=17};
            Design.Label(ages,"Starting age");panel.Children.Add(ages);
            body.Children.Add(Design.Card(panel,"#e4efeb",16));
            var actions=new WrapPanel();var start=TestButton(Q("Start the questions","ابدأ الأسئلة"),delegate{
                if(!SelectForm()){
                    TestPage();body.Children.Add(Design.Text(Q("This starting test or its lessons could not be opened.","تعذّر فتح هذا الاختبار أو دروسه."),18,Design.Ink));body.Children.Add(BrowseButton());return;
                }
                testAnswers=new[]{-1,-1,-1};questionIndex=0;TestQuestionPage();
            },true);
            start.IsEnabled=testAge!=null;
            ages.SelectionChanged+=delegate{if(ages.SelectedIndex>=0){testAge=StartAges[ages.SelectedIndex];start.IsEnabled=true;}};
            languages.SelectionChanged+=delegate{if(languages.SelectedIndex>=0){testLang=languages.SelectedIndex==1?"ar":"en";TestSetup();}};
            actions.Children.Add(start);actions.Children.Add(BrowseButton());body.Children.Add(actions);
        }
        private Button BrowseButton(){return TestButton(Q("Browse lessons instead","تصفّح الدروس"),Home);}
        private void TestAudio(string clip){
            if(testAge!="5 to 8")return;
            string path=Path.Combine(course.ContentFolder,"StartAudio",testLang,clip+".wav");
            var row=new WrapPanel();var statusText=Design.Text("",14,Design.Muted);
            Action play=delegate{
                try{testRead=startVoice.Play(File.ReadAllBytes(path));}
                catch(IOException){testRead=false;}catch(UnauthorizedAccessException){testRead=false;}
                statusText.Text=testRead?Q("Read-aloud on","الصوت مُفعّل"):Q("Could not play this recording.","تعذّر تشغيل هذا التسجيل.");
            };
            row.Children.Add(TestButton(Q("▶ Listen","▶ استمع"),play));
            row.Children.Add(TestButton(Q("■ Stop sound","■ أوقف الصوت"),delegate{testRead=false;startVoice.Dispose();statusText.Text=Q("Sound off","الصوت متوقّف");}));
            row.Children.Add(statusText);body.Children.Add(row);
            if(testRead)play();
        }
        private void TestQuestionPage(){
            TestPage();var q=activeForm.questions[questionIndex];
            body.Children.Add(Design.Text(TestAgeLabel(testAge)+"   /   "+Q("Question ","السؤال ")+Languages.Number(questionIndex+1,TestArabic)+Q(" of 3"," من ٣"),15,Design.Teal,true));
            body.Children.Add(Design.Title(q.prompt,26,Design.Ink));TestAudio("q"+questionIndex);
            var next=TestButton(questionIndex==2?Q("See my lesson","اعرض درسي"):Q("Next question","السؤال التالي"),delegate{
                if(questionIndex<2){questionIndex++;TestQuestionPage();return;}
                int match=activeForm.Recommend(testAnswers);
                journal.Suggestion=new StartSuggestion{Age=testAge,Language=testLang,Key=activeForm.targets[match],Branch=match};
                Save();TestResult(journal.Suggestion);
            },true);
            next.IsEnabled=testAnswers[questionIndex]>=0;
            var panel=new StackPanel();
            var labels=q.choices.Concat(new[]{Q("I'm not sure yet","لست متأكّدًا بعد")}).ToArray();
            for(int i=0;i<labels.Length;i++){
                int pick=i;var option=new RadioButton{GroupName="StartingAnswer",Content=new TextBlock{Text=labels[i],TextWrapping=TextWrapping.Wrap,FontSize=18},
                    Padding=new Thickness(6,0,0,0),Margin=new Thickness(2,7,2,7),IsChecked=testAnswers[questionIndex]==i,VerticalContentAlignment=VerticalAlignment.Center};
                Design.Label(option,labels[i]);option.Checked+=delegate{testAnswers[questionIndex]=pick;next.IsEnabled=true;};panel.Children.Add(option);
            }
            body.Children.Add(Design.Card(panel,"#ffffff",16));var nav=new WrapPanel();
            nav.Children.Add(TestButton(Q("Back","السابق"),delegate{if(questionIndex==0){TestSetup();return;}questionIndex--;TestQuestionPage();}));
            nav.Children.Add(next);nav.Children.Add(BrowseButton());body.Children.Add(nav);
        }
        private void TestResult(StartSuggestion result){
            TestPage();var target=FindPublished(result.Key);var saved=Saved(result.Key);
            body.Children.Add(Design.Text(TestAgeLabel(testAge)+"   /   "+Languages.Name(testLang),15,Design.Teal,true));
            body.Children.Add(Design.Text(Q("Your suggested first lesson","درسك الأوّل المقترح"),18,Design.Ink,true));
            var card=new StackPanel();card.Children.Add(Design.Title(target.Item2.title,30,Design.Ink));
            card.Children.Add(Design.Text(activeForm.reasons[result.Branch],18,Design.Ink));
            body.Children.Add(Design.Card(card,"#deeee8",18));TestAudio("r"+result.Branch);
            var nav=new WrapPanel();
            string action=saved==null?Q("Open this lesson","افتح هذا الدرس"):saved.Finished?Q("Revisit this lesson","راجع هذا الدرس"):Q("Continue this lesson","تابع هذا الدرس");
            nav.Children.Add(TestButton(action,delegate{
                if(!MatchesAge(result.Age))journal.BrowseAge=result.Age;
                if(!MatchesLanguage(result.Language))journal.LessonLanguage=result.Language;
                if(libraryField!=target.Item1.meta.domain)libraryField="All fields";
                OpenPublished(target.Item1,target.Item2);
            },true));
            nav.Children.Add(BrowseButton());nav.Children.Add(TestButton(Q("Try the test again","أعد الاختبار"),TestSetup));body.Children.Add(nav);
        }
    }
}
