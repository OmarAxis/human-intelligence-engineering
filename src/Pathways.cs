using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    internal sealed class CourseRoute {
        public string label { get; set; }
        public string[] keys { get; set; }
        public string title { get; set; }
        public string summary { get; set; }
        public DecisionTask decision { get; set; }
    }
    internal sealed class DecisionTask {
        public string id { get; set; }
        public string title { get; set; }
        public string scenario { get; set; }
        public string action { get; set; }
        public string evidence { get; set; }
        public string reconsider { get; set; }
        public string Key { get { return "course-decision:" + id; } }
    }
    internal sealed class CoursePathways {
        public string title { get; set; }
        public string summary { get; set; }
        public CourseRoute[] routes { get; set; }
    }
    public sealed partial class Reader {
        private CoursePathways pathways;

        private void LoadPathways() {
            pathways = null;
            string file = Path.Combine(course.ContentFolder, "pathways.json");
            if (!File.Exists(file)) return;
            try {
                var index = Packs.Json.Deserialize<CoursePathways>(File.ReadAllText(file));
                Packs.Require(index != null && !string.IsNullOrWhiteSpace(index.title) &&
                    index.routes != null && index.routes.Length > 0, "The course index is incomplete.");
                var decisionIds = new HashSet<string>();
                foreach (var route in index.routes) {
                    Packs.Require(route != null && !string.IsNullOrWhiteSpace(route.label) &&
                        route.keys != null && route.keys.Length > 0 &&
                        route.keys.Distinct().Count() == route.keys.Length &&
                        route.keys.All(key => FindPublished(key) != null), "A course chapter is missing.");
                    var task = route.decision;
                    if (task != null) Packs.Require(Packs.Id(task.id) && decisionIds.Add(task.id) &&
                        new[]{task.title,task.scenario,task.action,task.evidence,task.reconsider}.All(s=>!string.IsNullOrWhiteSpace(s)),
                        "The final decision needs a unique identifier and complete prompts.");
                }
                pathways = index;
            } catch (Exception ex) {
                libraryErrors.Add("Course index: " + ex.Message);
            }
        }
        private string RouteLanguage(CourseRoute route) { return FindPublished(route.keys[0]).Item1.meta.language; }
        private bool RouteVisible(CourseRoute route) {
            var first = FindPublished(route.keys[0]);
            return libraryField == "All fields" && MatchesLesson(first.Item1, first.Item2);
        }
        private void PathwayCard() {
            if (pathways == null) return;
            foreach (var group in pathways.routes.Where(RouteVisible).GroupBy(r=>new { language=RouteLanguage(r), title=r.title??pathways.title })) {
                var first = group.First();
                var card = new StackPanel { FlowDirection = Languages.Direction(group.Key.language) };
                card.Children.Add(Design.Text(Languages.Name(group.Key.language),14,Design.Teal,true));
                card.Children.Add(Design.Title(first.title ?? pathways.title, 26, Design.Ink));
                card.Children.Add(Design.Text(first.summary ?? pathways.summary, 16, Design.Muted));
                var choices = new WrapPanel();
                foreach (var item in group) {
                    var route = item;
                    choices.Children.Add(Design.Button(LabelFor(route.label), delegate { RouteIndex(route); }));
                }
                card.Children.Add(choices);
                body.Children.Add(Design.Card(card, "#e0eeea", 18));
            }
        }
        private LessonWork Saved(string key) { return journal.Lessons.FirstOrDefault(s=>s.Key==key); }
        private string ReflectionFor(string key) {
            var task = FindPublished(key).Item2.activities.LastOrDefault(a=>a.type=="reflect");
            var saved = task==null ? null : Saved(key+"/"+task.id);
            return saved==null ? "" : saved.Note;
        }
        private void RouteIndex(CourseRoute route) {
            if (pending) Save();
            Clear();
            body.FlowDirection=Languages.Direction(RouteLanguage(route));
            body.Children.Add(Design.Text(LabelFor(route.label), 14, Design.Teal, true));
            body.Children.Add(Design.Title(route.title ?? pathways.title, 30, Design.Ink));
            var completed = new HashSet<string>(journal.Lessons.Where(x => x.Finished).Select(x => x.Key));
            int count = route.keys.Count(completed.Contains);
            body.Children.Add(Design.Text(T(count + " of " + route.keys.Length + " chapters completed","الفصول المكتملة: "+Languages.Number(count,true)+" من "+Languages.Number(route.keys.Length,true)), 16, Design.Muted));
            if(count < route.keys.Length) {
                var key=route.keys.Contains(journal.Bookmark)&&!completed.Contains(journal.Bookmark)
                    ? journal.Bookmark : route.keys.First(k=>!completed.Contains(k));
                var next=FindPublished(key);
                body.Children.Add(Design.Button(Saved(key)==null&&count==0 ? T("Start course","ابدأ المسار") : T("Continue course","تابع المسار"),
                    delegate{OpenPublished(next.Item1,next.Item2);},true));
            }
            if(route.decision!=null) {
                if(count==route.keys.Length) {
                    var previous=Saved(route.decision.Key);
                    var caption=previous==null?T("Write your final decision","اكتب قرارك النهائي"):
                        previous.Finished?T("Review your final decision","راجع قرارك النهائي"):T("Continue your final decision","تابع كتابة قرارك");
                    body.Children.Add(Design.Button(caption,delegate{OpenDecision(route);},true));
                } else body.Children.Add(Design.Text(T("After chapter six, use your notes to make an opening-day decision.","بعد الفصل السادس، استعن بملاحظاتك لاتخاذ قرار يوم الافتتاح."),15,Design.Muted));
            }
            for (int i = 0; i < route.keys.Length; i++) {
                var item = FindPublished(route.keys[i]);
                var panel = new StackPanel();
                panel.Children.Add(Design.Text(Languages.Number(i+1,ArabicUI) + ". " + LabelFor(item.Item1.meta.domain), 14, Design.Teal, true));
                panel.Children.Add(Design.Button(item.Item2.title, delegate { OpenPublished(item.Item1, item.Item2); }));
                panel.Children.Add(Design.Text(item.Item2.objective, 15, Design.Muted));
                if (completed.Contains(route.keys[i])) {
                    var note=ReflectionFor(route.keys[i]);
                    if (!string.IsNullOrWhiteSpace(note))
                        panel.Children.Add(new Expander { Header = T("Your reflection","تأمّلك"), Content = Design.Text(note, 15, Design.Ink) });
                    else panel.Children.Add(Design.Text(T("Completed","مكتمل"), 14, Design.Teal));
                }
                body.Children.Add(Design.Card(panel, "#ffffff", 12));
            }
        }
        private void AddRouteNavigation(Panel nav, string key) {
            if (pathways == null) return;
            var route = pathways.routes.FirstOrDefault(r => r.keys.Contains(key));
            if (route == null) return;
            int next = Array.IndexOf(route.keys, key) + 1;
            nav.Children.Add(Design.Button(next < route.keys.Length ? T("Finish and open next chapter","أنه الدرس وافتح الفصل التالي") : T("Finish and review course","أنه الدرس وراجع المسار"), delegate {
                work.Finished = true;
                Save();
                if (next == route.keys.Length) RouteIndex(route);
                else {
                    var chapter = FindPublished(route.keys[next]);
                    OpenPublished(chapter.Item1, chapter.Item2);
                }
            }, true));
        }
    }
}

