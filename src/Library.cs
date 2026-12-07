using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace HumanIntelligence {
    public sealed partial class Reader {
        readonly List<Pack> catalog=new List<Pack>();
        readonly HashSet<Pack> examplePacks=new HashSet<Pack>();
        string libraryField="All fields";
        readonly List<string> libraryErrors=new List<string>();
        string LibraryFolder{get{return Path.Combine(store.Folder,"Packs");}}
        void ReadLibrary(){
            catalog.Clear();examplePacks.Clear();libraryErrors.Clear();
            foreach(var dir in new[]{Path.Combine(course.ContentFolder,"Packs"),LibraryFolder}){
                if(!Directory.Exists(dir))continue;
                foreach(var f in Directory.GetFiles(dir,"*.hiepack")){
                    try{var p=Packs.Read(f);if(!catalog.Any(x=>x.meta.id==p.meta.id&&x.meta.edition==p.meta.edition))catalog.Add(p);}
                    catch(Exception e){libraryErrors.Add(Path.GetFileName(f)+": "+e.Message);}
                }
            }
            foreach(string name in new[]{"book-swap","bike-share"})foreach(string lang in new[]{"en","ar"}){
                var file=Path.Combine(course.ContentFolder,"Examples",name+"-"+lang+".json");
                if(!File.Exists(file))continue;
                try{var pack=CurriculumFiles.ReadActivityFile(file);
                    if(!catalog.Any(p=>p.meta.id==pack.meta.id&&p.meta.edition==pack.meta.edition)){
                        catalog.Add(pack);examplePacks.Add(pack);
                    }
                }catch(Exception ex){libraryErrors.Add(Path.GetFileName(file)+": "+ex.Message);}
            }
        }
        Tuple<Pack,UnitLesson> FindPublished(string bookmark){
            foreach(var p in catalog){var l=p.lessons.FirstOrDefault(v=>p.Key(v)==bookmark);if(l!=null)return Tuple.Create(p,l);}
            return null;
        }
        void LibraryCards(bool featured){
            if(!featured)foreach(var e in libraryErrors)body.Children.Add(Design.Text(e,14,Design.Muted));
            foreach(var group in catalog.GroupBy(x=>x.meta.id).OrderByDescending(g=>g.First().meta.id.StartsWith("shadow-lab-")).ThenBy(g=>g.First().meta.domain).ThenByDescending(g=>g.First().meta.language=="en")){
                if((group.Key.StartsWith("shadow-lab-")||group.Key.StartsWith("ticket-lines-")||group.Key.StartsWith("paint-tent-")||group.Key.StartsWith("fair-stop-"))!=featured)continue;
                var pack=group.OrderBy(x=>examplePacks.Contains(x)).ThenByDescending(x=>x.meta.edition).First();
                var visible=pack.lessons.Where(l=>MatchesLesson(pack,l)).ToArray();
                var past=group.Where(x=>x!=pack).SelectMany(x=>x.lessons.Select(l=>Tuple.Create(x,l))).Where(t=>MatchesLesson(t.Item1,t.Item2)&&journal.Lessons.Any(s=>s.Key==t.Item1.Key(t.Item2))).ToArray();
                if(visible.Length==0&&past.Length==0)continue;
                var panel=new StackPanel();
                panel.Children.Add(Design.Text(LabelFor(pack.meta.domain)+"   /   "+Languages.Name(pack.meta.language),14,Design.Teal,true));panel.Children.Add(Design.Title(pack.meta.title,23,Design.Ink));
                var actions=new WrapPanel();
                foreach(var l in visible){var lesson=l;var state=journal.Lessons.FirstOrDefault(x=>x.Key==pack.Key(l));
                    var item=new StackPanel{MaxWidth=350};item.Children.Add(Design.Text(LabelFor(Level(l,pack)),13,Design.Muted));
                    var open=Design.Button(l.title+(state!=null&&state.Finished?"  ✓":""),delegate{OpenPublished(pack,lesson);});open.FlowDirection=Languages.Direction(pack.meta.language);item.Children.Add(open);actions.Children.Add(item);}
                panel.Children.Add(actions);

                foreach(var t in past){var v=t;panel.Children.Add(Design.Button(T("Earlier work · edition ","عمل سابق · نسخة ")+v.Item1.meta.edition+" · "+v.Item2.title,delegate{OpenPublished(v.Item1,v.Item2);}));}
                body.Children.Add(Design.Card(panel,"#ffffff",16));
            }
        }
        void OpenPublished(Pack p,UnitLesson l){
            if(pending)Save();journal.Bookmark=p.Key(l);work=journal.For(journal.Bookmark);
            work.Page=Math.Max(0,Math.Min(l.activities.Count-1,work.Page));Save();PublishedPage(p,l);
        }
        void PublishedPage(Pack p,UnitLesson l){
            Clear();var index=work.Page;var a=l.activities[index];
            body.Children.Add(Design.Text(LabelFor(p.meta.domain)+"   /   "+LabelFor(Level(l,p))+"   /   "+Languages.Name(p.meta.language),14,Design.Teal,true));
            var heading=Design.Title(l.title,32,Design.Ink);heading.FlowDirection=Languages.Direction(p.meta.language);body.Children.Add(heading);
            if(index==0&&!string.IsNullOrWhiteSpace(l.objective)){var objective=Design.Text(l.objective,16,Design.Muted);objective.FlowDirection=Languages.Direction(p.meta.language);body.Children.Add(objective);}
            if((a.type!="tickets"&&a.type!="brushes"&&a.type!="station")||l.activities.Count>1)body.Children.Add(Design.Text(T("Activity "+(index+1)+" of "+l.activities.Count,"النشاط "+Languages.Number(index+1,true)+" من "+Languages.Number(l.activities.Count,true)),14,Design.Teal,true));
            if(a.type=="interactive"){
                var trail=new WrapPanel();body.Children.Add(trail);
                foreach(var block in l.activities){
                    if(block.type!="interactive")continue;
                    var item=Design.Text(ActivityName(p,block),14,block==a?"#ffffff":Design.Ink,block==a);item.Margin=new Thickness(0);
                    var tag=Design.Card(item,block==a?Design.Teal:"#e6ebdc",7);tag.Margin=new Thickness(0,0,8,12);trail.Children.Add(tag);
                }
            }
            var answer=journal.For(p.Key(l)+"/"+a.id);
            var forward=new System.Collections.Generic.List<Button>();
            Action updateNavigation=delegate {foreach(var b in forward)b.IsEnabled=a.type=="interactive"?answer.Interactive!=null&&answer.Interactive.Solved:a.type=="station"?answer.Station!=null&&answer.Station.Complete:a.type=="brushes"?answer.Brushes!=null&&answer.Brushes.Complete:a.type=="tickets"?answer.Tickets!=null&&answer.Tickets.Complete:a.type!="shadow"||ShadowComplete(answer);};
            Action saveAnswer=delegate{
                if(work.Finished&&a.type=="interactive"&&answer.Interactive!=null&&!answer.Interactive.Solved)work.Finished=false;
                Save();
            };
            RenderBlock(body,p,a,answer,saveAnswer,delegate{pending=true;noteTimer.Stop();noteTimer.Start();},ArabicUI,updateNavigation,Path.Combine(course.ContentFolder,"Artwork"));
            var nav=new WrapPanel();body.Children.Add(nav);
            if(index>0)nav.Children.Add(Design.Button(T("Previous activity","النشاط السابق"),delegate{work.Page--;Save();PublishedPage(p,l);}));
            int firstForward=nav.Children.Count;
            if(index<l.activities.Count-1)nav.Children.Add(Design.Button(T("Next activity","النشاط التالي"),delegate{work.Page++;Save();PublishedPage(p,l);},true));
            else {
                nav.Children.Add(Design.Button(T("Finish lesson","إنهاء الدرس"),delegate{work.Finished=true;Save();if(l.activities.All(block=>block.type=="interactive"))Recap(p,l);else Home();},true));
                AddRouteNavigation(nav,p.Key(l));
            }
            forward.AddRange(nav.Children.OfType<Button>().Skip(firstForward));updateNavigation();
        }
        internal static void RenderBlock(StackPanel host,Pack p,Block a,LessonWork response,Action save,Action delayed,bool arabicUI=false,Action changed=null,string artwork=null){
            Func<string,string,string> ui=(en,ar)=>arabicUI?ar:en;
            var area=new StackPanel{FlowDirection=Languages.Direction(p.meta.language),Language=System.Windows.Markup.XmlLanguage.GetLanguage(Languages.Arabic(p.meta.language)?"ar":"en")};host.Children.Add(area);
            if(a.type=="interactive"){area.Children.Add(new InteractiveBoard(p,a,response,save,changed??delegate{},artwork));return;}
            if(a.type=="station"){area.Children.Add(new FairStation(p,a,response,save,changed??delegate{}));return;}
            if(a.type=="brushes"){area.Children.Add(new PaintTent(p,response,save,changed??delegate{}));return;}
            if(a.type=="tickets"){area.Children.Add(new TicketLines(p,response,save,changed??delegate{}));return;}
            if(a.type=="shadow"){ShadowLab(area,p,a,response,save,delayed,changed??delegate{});return;}
            if(a.type=="flow"||a.type=="pump"){RenderExperiment(area,a.type=="pump",a.text,response,save);return;}
            area.Children.Add(Design.Text(a.type=="choice"?ui("Make a choice","اختر إجابة"):a.type=="reflect"?ui("Try it in a new setting","جرّب الفكرة في موقف جديد"):a.type=="example"?ui("Worked example","مثال محلول"):ui("Read","اقرأ"),14,Design.Teal,true));
            area.Children.Add(Design.Text(a.text,18,Design.Ink));
            if(!string.IsNullOrWhiteSpace(a.asset)){
                try{var pic=new BitmapImage();using(var data=new MemoryStream(p.assets[a.asset])){
                    pic.BeginInit();pic.CacheOption=BitmapCacheOption.OnLoad;pic.DecodePixelWidth=800;pic.StreamSource=data;pic.EndInit();pic.Freeze();}
                    area.Children.Add(new Image{Source=pic,MaxHeight=280});
                }catch(Exception){area.Children.Add(Design.Text(ui("This illustration could not be displayed.","تعذّر عرض الرسم."),14,Design.Muted));}
            }
            if(a.type=="choice"){
                var options=new StackPanel();area.Children.Add(options);var result=new StackPanel();area.Children.Add(result);
                Action refresh=delegate{result.Children.Clear();if(response.Prediction<0||response.Prediction>=a.choices.Length)return;
                    result.Children.Add(Design.Text(response.Prediction==a.answer?ui("That fits the evidence.","إجابتك تتفق مع الأدلة."):ui("Reconsider your choice.","راجع اختيارك."),16,Design.Teal,true));
                    result.Children.Add(Design.Text(ui("Your choice: ","اختيارك: ")+a.choices[response.Prediction]+"\n"+a.feedback,16,Design.Ink));
                    if(response.FirstPrediction!=response.Prediction&&response.FirstPrediction>=0)result.Children.Add(Design.Text(ui("First choice: ","اختيارك الأول: ")+a.choices[response.FirstPrediction],14,Design.Muted));
                };
                for(int i=0;i<a.choices.Length;i++){int n=i;var b=Design.Button(a.choices[n],delegate{if(response.FirstPrediction<0)response.FirstPrediction=n;response.Prediction=n;save();refresh();});b.Content=Design.Text(a.choices[n],15,Design.Ink);((TextBlock)b.Content).Margin=new Thickness(0);Design.Label(b,a.choices[n]);options.Children.Add(b);}
                refresh();
            }
            if(a.type=="reflect"){
                var note=new TextBox{Text=response.Note,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,MinHeight=68,MaxHeight=200,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=16,Padding=new Thickness(8),Margin=new Thickness(0,0,0,10)};
                Design.Label(note,ui("Your reflection","تأمّلك"));note.TextChanged+=delegate{response.Note=note.Text;delayed();};area.Children.Add(note);
                if(!string.IsNullOrWhiteSpace(a.feedback)){var answer=Design.Text(a.feedback,16,Design.Muted);answer.Visibility=response.Example?Visibility.Visible:Visibility.Collapsed;
                    area.Children.Add(Design.Button(ui("Show a worked answer","اعرض نموذج إجابة"),delegate{response.Example=true;answer.Visibility=Visibility.Visible;save();}));area.Children.Add(answer);}
            }
            if(!string.IsNullOrWhiteSpace(a.hint)){
                var hint=Design.Text(a.hint,16,Design.Muted);hint.Visibility=response.Hint?Visibility.Visible:Visibility.Collapsed;
                area.Children.Add(Design.Button(ui("Show hint","اعرض تلميحًا"),delegate{response.Hint=true;hint.Visibility=Visibility.Visible;save();}));area.Children.Add(hint);
            }
            if(!string.IsNullOrWhiteSpace(a.source)&&p.sources.ContainsKey(a.source)){
                var cite=new Expander{Header=ui("Source · ","المصدر · ")+a.source,Content=Design.Text(p.sources[a.source],15,Design.Muted),Margin=new Thickness(0,2,0,12)};area.Children.Add(cite);
            }
        }
        void OpenStudio(){if(pending)Save();try{var studio=new Studio(store.Folder,course.ContentFolder){Owner=this};studio.ShowDialog();Home();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,"Curriculum editor");}}
    }
}
