using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed class InteractiveWork {
        public int[] Values;
        public bool[] Reviewed;
        public int Guess=-1,Step,Revision=-1;
        public bool Checked,Solved;
    }
    internal sealed partial class InteractiveBoard : StackPanel {
        private readonly InteractiveRule rule;
        private readonly InteractiveWork work;
        private readonly Action persist,changed;
        private readonly string prompt;
        private readonly bool ar;
        private readonly string map;
        private Button checkPlan;
        private FrameworkElement feedback;
        private readonly List<Control> controls=new List<Control>();

        internal InteractiveBoard(Pack pack,Block block,LessonWork response,Action save,Action update,string artwork=null){
            rule=InteractiveRule.From(pack,block);ar=Languages.Arabic(pack.meta.language);
            if(rule.Kind=="allocate"&&artwork!=null&&rule.Groups.Length==3){
                string name=pack.meta.id.StartsWith("book-swap-")?"books":pack.meta.id.StartsWith("ai-bb02d6f0a196c6e3ef657cef-")?"bikes":null;
                if(name!=null)map=System.IO.Path.Combine(artwork,name+"-map.png");
            }
            prompt=block.text;persist=save;changed=update;
            work=response.Interactive??(response.Interactive=new InteractiveWork());
            if(rule.Kind!="predict"&&(work.Values==null||work.Values.Length!=rule.Targets.Length))Reset();
            Draw();
        }
        private string L(string en,string arabic){return ar?arabic:en;}
        private string N(int v){return Languages.Number(v,ar);}
        private void Reset(){
            work.Values=rule.Kind=="predict"?null:Enumerable.Repeat(rule.Kind=="sort"?-1:0,rule.Targets.Length).ToArray();
            work.Reviewed=null;work.Guess=-1;work.Revision=-1;work.Step=0;work.Checked=false;work.Solved=false;
        }
        private Button Btn(string label,Action action,bool enabled=true,bool primary=false,string name=null){
            var b=Design.Button(label,action,primary);b.MinHeight=40;b.IsEnabled=enabled;
            Design.Label(b,name??label);controls.Add(b);return b;
        }
        private void Refresh(){
            var focus=controls.FirstOrDefault(v=>v.IsKeyboardFocusWithin);
            string name=focus==null?null:AutomationProperties.GetName(focus);
            persist();Draw();changed();
            if(name!=null){var next=controls.FirstOrDefault(v=>v.IsEnabled&&AutomationProperties.GetName(v)==name)??controls.FirstOrDefault(v=>v.IsEnabled);if(next!=null)next.Focus();}
        }
        private void Draw(){
            Children.Clear();controls.Clear();checkPlan=null;feedback=null;
            Children.Add(Design.Text(prompt,21,Design.Ink,true));
            if(rule.Kind=="predict")Prediction();
            else{
                if(rule.Kind=="sort")Sorting();else Allocation();
                if(!work.Solved){checkPlan=Btn(L("Check my plan","تحقّق من خطّتي"),delegate{
                    work.Checked=true;if(rule.Kind=="sort")work.Reviewed=Enumerable.Repeat(true,work.Values.Length).ToArray();work.Solved=work.Values.SequenceEqual(rule.Targets);Refresh();
                },rule.Kind!="sort"||work.Values.All(n=>n>=0),true);Children.Add(checkPlan);}
            }
            if(work.Checked||work.Solved){
                feedback=Design.Card(Design.Text(work.Solved?rule.Success:rule.Retry,17,Design.Ink),work.Solved?"#dcefe6":"#fff0d2",12);
                Children.Add(feedback);
            }
            if(work.Solved)Children.Add(Btn(L("Try again","جرّب من جديد"),delegate{Reset();Refresh();}));
        }
        private void Sorting(){
            var board=new WrapPanel();Children.Add(board);
            for(int i=0;i<rule.Items.Length;i++){
                int item=i;var row=new StackPanel();
                bool reviewed=work.Reviewed!=null&&i<work.Reviewed.Length?work.Reviewed[i]:work.Checked;
                bool correct=work.Values[i]==rule.Targets[i];
                var state=Design.Text(reviewed?(correct?L("Confirmed","صحيح"):L("Reconsider","راجع اختيارك")):L("Report ","التقرير ")+N(i+1),14,Design.Teal,true);
                row.Children.Add(state);row.Children.Add(Design.Title(rule.Items[i],21,Design.Ink));
                var box=new ComboBox{ItemsSource=rule.Groups,SelectedIndex=work.Values[i],FontSize=16,MinHeight=38,IsEnabled=!work.Solved};
                Design.Label(box,rule.Items[i]);controls.Add(box);row.Children.Add(box);
                var card=Design.Card(row,reviewed&&!correct?"#fff0db":"#fffdf6",14);card.Width=246;card.Margin=new Thickness(0,0,10,12);board.Children.Add(card);
                box.SelectionChanged+=delegate{
                    if(box.SelectedIndex<0||work.Solved)return;
                    work.Values[item]=box.SelectedIndex;
                    if(work.Reviewed==null||work.Reviewed.Length!=rule.Items.Length)work.Reviewed=Enumerable.Repeat(work.Checked,rule.Items.Length).ToArray();
                    work.Reviewed[item]=false;work.Checked=false;
                    state.Text=L("Report ","التقرير ")+N(item+1);card.Background=Design.Paint("#fffdf6");
                    if(feedback!=null)feedback.Visibility=Visibility.Collapsed;
                    if(checkPlan!=null)checkPlan.IsEnabled=work.Values.All(n=>n>=0);
                    persist();
                };
            }
        }
        private void Allocation(){
            int left=rule.Budget-work.Values.Sum();
            Children.Add(Design.Text(rule.Unit+"   ·   "+L("Remaining ","المتبقّي ")+N(left)+" / "+N(rule.Budget),18,Design.Teal,true));
            var choices=new StackPanel();
            if(map!=null&&System.IO.File.Exists(map))Children.Add(Reader.SpreadPanels(LocationMap(),choices,810));
            else Children.Add(choices);
            for(int i=0;i<rule.Groups.Length;i++){
                int group=i;var panel=new StackPanel();var caption=rule.Groups[i];
                panel.Children.Add(Design.Text(caption+"   "+N(work.Values[i]),18,Design.Ink,true));
                panel.Children.Add(new ProgressBar{Minimum=0,Maximum=rule.Budget,Value=work.Values[i],Height=7,Margin=new Thickness(0,0,0,8),
                    Foreground=Design.Paint(Design.Teal),Background=Design.Paint("#e1e6df")});
                if(!work.Solved){
                    var row=new WrapPanel();
                    string take=L("Add one","أضف واحدًا"),give=L("Return one","أعِد واحدًا");
                    row.Children.Add(Btn(take,delegate{work.Values[group]++;work.Checked=false;Refresh();},left>0,false,caption+" · "+take));
                    row.Children.Add(Btn(give,delegate{work.Values[group]--;work.Checked=false;Refresh();},work.Values[i]>0,false,caption+" · "+give));panel.Children.Add(row);
                }
                choices.Children.Add(Design.Card(panel,"#fffdf6",12));
            }
        }
        private void Prediction(){
            Children.Add(PredictionChart());
            if(work.Guess<0){
                Children.Add(Design.Text(L("Predict the final count","توقّع العدد في النهاية"),17,Design.Ink,true));Numbers(true);return;
            }
            Children.Add(Design.Text(L("My first prediction: ","توقّعي الأوّل: ")+N(work.Guess),16,Design.Ink));
            if(work.Step<rule.Changes.Length){
                Children.Add(Btn(L("Run next step","نفّذ الخطوة التالية"),delegate{
                    work.Step++;
                    if(work.Step==rule.Changes.Length){work.Checked=true;work.Solved=work.Guess==rule.Start+rule.Changes.Sum();}
                    Refresh();
                },true,true));return;
            }
            if(!work.Solved){
                Children.Add(Design.Text(L("Which count did you observe?","ما العدد الذي لاحظته؟"),17,Design.Ink,true));Numbers(false);
            }else if(work.Revision>=0)Children.Add(Design.Text(L("My revised count: ","عددي بعد المراجعة: ")+N(work.Revision),16,Design.Teal,true));
        }
        private void Numbers(bool initial){
            var row=new WrapPanel();
            foreach(int number in rule.Options){int pick=number;row.Children.Add(Btn(N(pick),delegate{
                if(initial)work.Guess=pick;
                else{work.Revision=pick;work.Checked=true;work.Solved=pick==rule.Start+rule.Changes.Sum();}
                Refresh();
            }));}
            Children.Add(row);
        }
    }
}
