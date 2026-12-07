using System;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed partial class Reader {
        private static bool ShadowComplete(LessonWork response) {
            return response.Shadow!=null && response.Shadow.Observed && !string.IsNullOrWhiteSpace(response.Shadow.Conclusion);
        }
        private static TextBox LabInput(Panel parent,string label,string value,Action<string> edit) {
            parent.Children.Add(Design.Text(label,15,Design.Ink,true));
            var box=new TextBox{Text=value,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,MinHeight=48,
                MaxHeight=130,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=16,
                Padding=new Thickness(7),Margin=new Thickness(0,0,0,10)};
            Design.Label(box,label);parent.Children.Add(box);
            box.TextChanged+=delegate{edit(box.Text);};
            return box;
        }
        private static ComboBox LabSelect(Panel parent,string label,string[] options,int selected) {
            parent.Children.Add(Design.Text(label,15,Design.Ink,true));
            var box=new ComboBox{ItemsSource=options,SelectedIndex=selected,Padding=new Thickness(6),
                FontSize=16,Margin=new Thickness(0,0,0,10)};
            Design.Label(box,label);parent.Children.Add(box);return box;
        }
        private static void ShadowLab(StackPanel area,Pack pack,Block activity,LessonWork response,Action save,Action delayed,Action changed) {
            if(response.Shadow==null)response.Shadow=new ShadowWork();
            var trial=response.Shadow;
            bool ar=Languages.Arabic(pack.meta.language);
            Func<string,string,string> t=(en,arabic)=>ar?arabic:en;
            Func<int,string> cm=n=>Languages.Number(n,ar)+t(" cm"," سم");
            area.Children.Add(Design.Text(t("Design an experiment","صمّم تجربة"),14,Design.Teal,true));
            area.Children.Add(Design.Text(activity.text,18,Design.Ink));
            var setup=new StackPanel();
            setup.Children.Add(Design.Text(t("Starting setup","إعداد التجربة"),16,Design.Teal,true));
            setup.Children.Add(Design.Text(t("The screen stays 60 cm from a point light. Start with a 3 cm card, 15 cm from the lamp. Compare that setup with one you choose below.","تبقى الشاشة على بُعد ٦٠ سم من مصدر ضوئي نقطي. ابدأ ببطاقة طولها ٣ سم على بُعد ١٥ سم من المصباح، ثم قارن هذا الوضع بما تختاره أدناه."),16,Design.Ink));
            area.Children.Add(Design.Card(setup,"#e0eeea",14));
            var form=new StackPanel();area.Children.Add(form);
            var reveal=Design.Button(t("Reveal measurements","اعرض القياسات"),delegate{},true);
            Action refresh=delegate{reveal.IsEnabled=!trial.Observed && !string.IsNullOrWhiteSpace(trial.Question) &&
                trial.Factor>=0 && trial.Other>=0 && !string.IsNullOrWhiteSpace(trial.Forecast);};
            var question=LabInput(form,t("My testable question","سؤالي القابل للاختبار"),trial.Question,v=>{trial.Question=v;delayed();refresh();});
            var factor=LabSelect(form,t("What will you change?","ماذا ستغيّر؟"),
                new[]{t("Card height, from 3 to 6 cm","طول البطاقة، من ٣ إلى ٦ سم"),t("Lamp-to-card distance, from 15 to 30 cm","بُعد البطاقة عن المصباح، من ١٥ إلى ٣٠ سم")},trial.Factor);
            var other=LabSelect(form,t("What will you do with the other factor?","ماذا ستفعل بالعامل الآخر؟"),
                new[]{t("Keep it at its starting value","أُبقيه عند قيمته الأصلية"),t("Double it as well","أضاعفه أيضًا")},trial.Other);
            factor.SelectionChanged+=delegate{trial.Factor=factor.SelectedIndex;save();refresh();};
            other.SelectionChanged+=delegate{trial.Other=other.SelectedIndex;save();refresh();};
            var prediction=LabInput(form,t("My prediction and reason","توقّعي وسببه"),trial.Forecast,v=>{trial.Forecast=v;delayed();refresh();});
            area.Children.Add(reveal);
            var observations=new StackPanel();area.Children.Add(observations);
            Action observe=delegate{
                question.IsReadOnly=true;prediction.IsReadOnly=true;
                factor.IsEnabled=false;other.IsEnabled=false;reveal.Visibility=Visibility.Collapsed;
                observations.Children.Add(Design.Title(t("Measurements","القياسات"),23,Design.Ink));
                observations.Children.Add(Design.Text(t("These are results from an ideal light model.","هذه نتائج نموذج مثالي للضوء."),15,Design.Muted));
                int height=trial.Factor==0||trial.Other==1?6:3;
                int distance=trial.Factor==1||trial.Other==1?30:15;
                Action<string,int,int> measurement=(title,h,d)=>{
                    int shadow=h*60/d;
                    var row=new StackPanel();
                    row.Children.Add(Design.Text(title,15,Design.Teal,true));
                    row.Children.Add(Design.Text(t("Card ","طول البطاقة ")+cm(h)+t("  ·  Distance from lamp ","  ·  البُعد عن المصباح ")+cm(d),15,Design.Ink));
                    row.Children.Add(Design.Text(t("Shadow height ","طول الظل ")+cm(shadow),18,Design.Ink,true));
                    var bar=new Border{Background=Design.Paint("#398778"),Height=8,Width=shadow*8,HorizontalAlignment=ar?HorizontalAlignment.Right:HorizontalAlignment.Left};
                    row.Children.Add(bar);observations.Children.Add(Design.Card(row,"#eef3ed",12));
                };
                measurement(t("Starting setup","الوضع الأول"),3,15);
                measurement(t("Your comparison","وضع المقارنة"),height,distance);
                observations.Children.Add(Design.Text(trial.Other==1?
                    t("Both factors changed. Would keeping the distance or the card height steady give you a different conclusion?","تغيّر العاملان معًا. كيف قد يتغيّر استنتاجك لو ثبّتَّ بُعد البطاقة أو طولها؟"):
                    t("One factor changed. Use the two shadow heights to check your prediction.","تغيّر عامل واحد. استخدم طولي الظل للتحقّق من توقّعك."),16,Design.Muted));
                LabInput(observations,t("What do the measurements tell you? Revise or defend your prediction.","ماذا تخبرك القياسات؟ راجع توقّعك أو ادعمه بدليل."),trial.Conclusion,v=>{trial.Conclusion=v;delayed();changed();});
            };
            reveal.Click+=delegate{if(!reveal.IsEnabled||trial.Observed)return;trial.Observed=true;save();observe();changed();};
            if(trial.Observed)observe();else refresh();
        }
    }
}

