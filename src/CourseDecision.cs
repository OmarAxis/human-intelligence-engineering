using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed class DecisionResponse {
        public string Action = "", Evidence = "", Reconsider = "";
        public bool Ready() {
            return !string.IsNullOrWhiteSpace(Action) && !string.IsNullOrWhiteSpace(Evidence) && !string.IsNullOrWhiteSpace(Reconsider);
        }
    }
    public sealed partial class Reader {
        private CourseRoute BookmarkedDecision() {
            return pathways==null ? null : pathways.routes.FirstOrDefault(r=>r.decision!=null &&
                r.decision.Key==journal.Bookmark && RouteVisible(r));
        }
        private void OpenDecision(CourseRoute route) {
            journal.Bookmark=route.decision.Key;
            var entry=journal.For(journal.Bookmark);
            if(entry.Decision==null)entry.Decision=new DecisionResponse();
            Save();
            DecisionPage(route,entry,entry.Finished);
        }
        private void DecisionPage(CourseRoute route,LessonWork entry,bool review) {
            Clear();
            var task=route.decision;
            var answer=entry.Decision;
            body.FlowDirection=Languages.Direction(RouteLanguage(route));
            body.Children.Add(Design.Text(route.title ?? pathways.title,15,Design.Teal,true));
            body.Children.Add(Design.Title(task.title,30,Design.Ink));
            body.Children.Add(Design.Card(Design.Text(task.scenario,17,Design.Ink),"#e0eeea",15));
            var notes=new StackPanel();
            foreach(var key in route.keys) {
                notes.Children.Add(Design.Text(FindPublished(key).Item2.title,15,Design.Teal,true));
                var note=ReflectionFor(key);
                notes.Children.Add(Design.Text(string.IsNullOrWhiteSpace(note)?T("No reflection recorded.","لم تكتب تأمّلًا لهذا الفصل."):note,16,Design.Ink));
            }
            body.Children.Add(new Expander{Header=T("My chapter reflections","تأمّلاتي في الفصول"),Content=notes,Margin=new Thickness(0,0,0,14)});
            if(review) {
                body.Children.Add(Design.Text(T("Final decision saved","حُفظ قرارك النهائي"),16,Design.Teal,true));
                foreach(var pair in new[]{new[]{task.action,answer.Action},new[]{task.evidence,answer.Evidence},new[]{task.reconsider,answer.Reconsider}}){
                    body.Children.Add(Design.Text(pair[0],15,Design.Muted,true));
                    body.Children.Add(Design.Text(pair[1],18,Design.Ink));
                }
                body.Children.Add(Design.Button(T("Edit my decision","عدّل قراري"),delegate{DecisionPage(route,entry,false);}));
            } else {
                var finish=Design.Button(T("Save final decision","احفظ قراري النهائي"),delegate{
                    if(!answer.Ready())return;
                    entry.Finished=true;Save();
                    if(!pending)DecisionPage(route,entry,true);
                },true);
                finish.IsEnabled=answer.Ready();
                Action changed=delegate{
                    entry.Finished=false;pending=true;noteTimer.Stop();noteTimer.Start();
                    finish.IsEnabled=answer.Ready();
                };
                LabInput(body,task.action,answer.Action,v=>{answer.Action=v;changed();});
                LabInput(body,task.evidence,answer.Evidence,v=>{answer.Evidence=v;changed();});
                LabInput(body,task.reconsider,answer.Reconsider,v=>{answer.Reconsider=v;changed();});
                body.Children.Add(Design.Text(T("Your draft saves as you write.","تُحفظ مسودّتك أثناء الكتابة."),14,Design.Muted));
                body.Children.Add(finish);
            }
            body.Children.Add(Design.Button(T("Back to course","ارجع إلى المسار"),delegate{RouteIndex(route);}));
        }
    }
}
