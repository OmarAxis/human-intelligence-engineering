using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HumanIntelligence {
    internal sealed class HelpGuide : Window {
        internal HelpGuide(Window owner,bool arabic,bool author){
            Owner=owner;WindowStartupLocation=WindowStartupLocation.CenterOwner;
            Func<string,string,string> t=(en,ar)=>arabic?ar:en;
            Title=t("Help","المساعدة");Width=600;Height=520;MinWidth=350;MinHeight=300;
            FlowDirection=Languages.Direction(arabic?"ar":"en");
            Background=Design.Paint(Design.Paper);
            var layout=new DockPanel{Margin=new Thickness(22)};
            var close=Design.Button(t("Back to my work","العودة إلى عملي"),Close,true);
            close.IsCancel=true;DockPanel.SetDock(close,Dock.Bottom);layout.Children.Add(close);
            var topics=new StackPanel();
            topics.Children.Add(Design.Title(author?t("Curriculum Studio help","مساعدة استوديو المناهج"):t("Learning desk help","مساعدة مكتب التعلّم"),30,Design.Ink));
            if(!author){
                Topic(topics,t("Start your first lesson","ابدأ درسك الأول"),t("Choose your age group and select Start lesson. If you want a suggestion, Find my first lesson asks three optional questions. You can start without an account.","اختر فئتك العمرية ثم اضغط على «ابدأ الدرس». يقترح عليك الاختبار الاختياري درسًا بعد ثلاثة أسئلة. يمكنك البدء من دون حساب."));
                Topic(topics,t("Find the bicycle lesson","ابحث عن درس الدراجات"),t("Open Library and look under Illustrated lessons for Balancing the bike-share docks. Select Open this lesson. If it is hidden, choose age 13 to 15 and the Systems Sciences field.","افتح المكتبة وابحث في الدروس المصوّرة عن درس توزيع الدراجات بين المحطات، ثم اضغط على «افتح هذا الدرس». إذا لم يظهر، اختر عمر ١٣ إلى ١٥ سنة ومجال علوم الأنظمة."));
                Topic(topics,t("Try an activity and return later","جرّب نشاطًا وعُد إليه لاحقًا"),t("Classify each report, allocate the available items, or make a prediction and run the steps. Check your answer to see feedback. Learning desk resumes the activity saved on this PC.","صنّف كل تقرير، أو وزّع العناصر المتاحة، أو ضع توقّعًا ونفّذ الخطوات. تحقّق من إجابتك لعرض الملاحظات. يعيدك مكتب التعلّم إلى نشاطك المحفوظ على هذا الجهاز."));
                Topic(topics,t("Change language or sound","غيّر اللغة أو الصوت"),t("Use the language button on the desk. In Library you can set the interface and lesson languages separately. In narrated activities, Listen starts audio and Stop sound ends it.","استخدم زر اللغة في مكتب التعلّم. تتيح المكتبة اختيار لغة الواجهة ولغة الدروس بشكل منفصل. في الأنشطة الصوتية يبدأ زر «استمع» القراءة، ويوقفها زر «أوقف الصوت»."));
            }else{
                Topic(topics,"Import a ready-to-play lesson","Select Import curriculum file and choose a .hiepack or interactive JSON file. Return to library and find its title. The Examples folder opens with English and Arabic samples.");
                Topic(topics,"Turn a document into a lesson","Select Import document and choose a Word .docx or a PDF with selectable text. Review the editable outline, choose an age and field, preview the activities, then select Publish to library.");
                Topic(topics,"Generate with AI","Open Generate with AI and choose Bilingual interactive lesson. Choose an age and field, enter a goal, and select a configured provider. Preview both editions before importing them.");
            }
            Topic(topics,t("What works offline?","ماذا يعمل دون إنترنت؟"),t("Installed lessons, help, progress and local file import work offline. AI generation needs access to the provider you select. Cloud generation sends the generation brief to that provider.","تعمل الدروس المثبّتة والمساعدة وحفظ التقدّم واستيراد الملفات دون إنترنت. يتطلب التوليد بالذكاء الاصطناعي الاتصال بالمزوّد الذي تختاره، ويُرسل طلب التوليد إلى ذلك المزوّد عند استخدام خدمة سحابية."));
            layout.Children.Add(new ScrollViewer{Content=topics,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            Content=layout;Loaded+=delegate{close.Focus();};
        }
        private static void Topic(StackPanel panel,string title,string description){
            panel.Children.Add(Design.Text(title,18,Design.Teal,true));panel.Children.Add(Design.Text(description,16,Design.Ink));
        }
        internal static void BindShortcut(Window window,Action show){
            window.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.F1){e.Handled=true;show();}};
        }
    }
}
