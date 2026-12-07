using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace HumanIntelligence {
    public sealed partial class Studio:Window {
        readonly string folder,content,stateFile;
        readonly Func<Draft,int,string,System.Threading.CancellationToken,string,System.Threading.Tasks.Task<string>> request;
        readonly Func<string,string> credential;
        Draft draft;
        readonly StackPanel root=new StackPanel{Margin=new Thickness(20)};
        readonly StackPanel preview=new StackPanel();
        readonly TextBlock message=Design.Text("",15,Design.Teal,true);
        TextBox editor,title,source;
        ComboBox domain,age,previewLesson,previewActivity;
        bool updating;
        readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        public Studio(string learningFolder,string contentFolder):this(learningFolder,contentFolder,
            (d,n,k,t,s)=>Generation.Request(d,n,k,t,null,s),Vault.Get){}
        internal Studio(string learningFolder,string contentFolder,Func<Draft,int,string,System.Threading.CancellationToken,string,System.Threading.Tasks.Task<string>> api,Func<string,string> readKey){
            request=api;credential=readKey;
            folder=learningFolder;content=contentFolder;stateFile=Path.Combine(folder,"author-draft.json");draft=Draft.Read(stateFile);
            Title="Curriculum studio";Width=1000;Height=790;MinWidth=610;MinHeight=470;Background=Design.Paint(Design.Paper);
            Content=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            timer.Tick+=delegate{timer.Stop();Guard(delegate{Persist();Preview();});};
            Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(busy){if(cancel!=null)cancel.Cancel();e.Cancel=true;message.Text="Cancelling this stage. Close the editor again when it stops.";return;}timer.Stop();try{Persist();}catch(Exception ex){e.Cancel=true;message.Text=ex.Message;}};
            HelpGuide.BindShortcut(this,ShowHelp);
            EditorView();
        }
        static TextBox Box(string value,bool multiline=false,double height=0){
            var b=new TextBox{Text=value??"",FontSize=15,Padding=new Thickness(7),Margin=new Thickness(0,0,0,9),TextWrapping=TextWrapping.Wrap,AcceptsReturn=multiline,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            if(height>0)b.Height=height;return b;
        }
        static ComboBox Select(IEnumerable<string> options,string value){
            var b=new ComboBox{ItemsSource=options.ToArray(),SelectedItem=value,Padding=new Thickness(5),FontSize=15,Margin=new Thickness(0,0,10,9),MinWidth=130};return b;
        }
        void ContentLanguage(Panel host){
            var col=new StackPanel();host.Children.Add(col);
            var codes=new[]{"en","ar",draft.meta.language}.Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct().ToArray();
            var picker=Select(codes.Select(Languages.Name),Languages.Name(draft.meta.language));Field(col,"Curriculum language",picker);
            picker.SelectionChanged+=delegate{if(picker.SelectedIndex<0)return;draft.meta.language=codes[picker.SelectedIndex];Changed();Preview();};
        }
        static void Field(Panel host,string label,FrameworkElement control){host.Children.Add(Design.Text(label,14,Design.Muted,true));Design.Label(control,label);host.Children.Add(control);}
        void Guard(Action a){try{a();}catch(Exception ex){message.Text=ex.Message;}}
        void Persist(){draft.Save(stateFile);}
        void Changed(){if(updating)return;timer.Stop();timer.Start();}
        void ShowHelp(){new HelpGuide(this,false,true).ShowDialog();}
        void ResetPage(string heading){
            timer.Stop();root.Children.Clear();var header=new DockPanel();var help=Design.Button("Help",ShowHelp);DockPanel.SetDock(help,Dock.Right);header.Children.Add(help);header.Children.Add(Design.Title(heading,32,Design.Ink));root.Children.Add(header);root.Children.Add(message);
        }
        Button Cmd(string label,Action a,bool primary=false){return Design.Button(label,delegate{Guard(a);},primary);}
        static string OpenFile(string filter,string initial=null){var d=new OpenFileDialog{Filter=filter};if(Directory.Exists(initial))d.InitialDirectory=initial;return d.ShowDialog()==true?d.FileName:null;}
        static string SaveFile(string filter,string name){var d=new SaveFileDialog{Filter=filter,FileName=name};return d.ShowDialog()==true?d.FileName:null;}
        public string ImportCurriculum(string file){
            string path=CurriculumFiles.Install(file,folder,content);
            message.Text="Available in your library: "+Packs.Read(path).meta.title;
            return path;
        }
        void EditorView(){
            updating=true;ResetPage("Curriculum studio");
            var top=new WrapPanel();root.Children.Add(top);
            top.Children.Add(Cmd("Import document",delegate{var f=OpenFile("Documents|*.docx;*.pdf");if(f!=null)ImportDocument(f);}));
            top.Children.Add(Cmd("Import curriculum file",delegate{var f=OpenFile("Curriculum files|*.hiepack;*.json",Path.Combine(content,"Examples"));if(f!=null)ImportCurriculum(f);}));
            top.Children.Add(Cmd("Generate with AI",delegate{Persist();AiView();}));
            top.Children.Add(Cmd("Word template",delegate{var f=SaveFile("Word document|*.docx","Curriculum template.docx");if(f!=null){File.Copy(Path.Combine(content,"Curriculum template.docx"),f,true);message.Text="Word template saved.";}}));
            top.Children.Add(Cmd("New draft",delegate{Archive();draft=new Draft();message.Text="New draft. Earlier drafts are available under Saved drafts.";Persist();EditorView();}));
            top.Children.Add(Cmd("Saved drafts",DraftList));
            title=Box(draft.meta.title);Field(root,"Curriculum title",title);
            var filters=new WrapPanel();root.Children.Add(filters);var f1=new StackPanel();var f2=new StackPanel();filters.Children.Add(f1);filters.Children.Add(f2);
            domain=Select(Packs.Domains,draft.meta.domain);age=Select(Packs.Ages,draft.meta.age);Field(f1,"Knowledge field",domain);Field(f2,"Age range",age);
            ContentLanguage(filters);
            title.TextChanged+=delegate{draft.meta.title=title.Text;Changed();};
            domain.SelectionChanged+=delegate{draft.meta.domain=(string)domain.SelectedItem;Changed();};age.SelectionChanged+=delegate{draft.meta.age=(string)age.SelectedItem;Changed();};
            var split=new Grid();split.ColumnDefinitions.Add(new ColumnDefinition());split.ColumnDefinitions.Add(new ColumnDefinition());root.Children.Add(split);
            var left=new StackPanel{Margin=new Thickness(0,0,14,0)};var right=new StackPanel();Grid.SetColumn(right,1);split.Children.Add(left);split.Children.Add(right);
            source=Box(draft.sourceText,true,100);source.IsReadOnly=true;
            var exp=new Expander{Header="Source passages",IsExpanded=!string.IsNullOrEmpty(draft.sourceText),Content=source};left.Children.Add(exp);
            editor=Box(draft.outline,true,230);Field(left,"Editable lesson outline",editor);editor.TextChanged+=delegate{draft.outline=editor.Text;Changed();};
            left.Children.Add(new Expander{Header="How to write an activity",Content=Design.Text(Outline.Help,14,Design.Muted)});
            previewLesson=Select(new string[0],null);previewActivity=Select(new string[0],null);
            Field(right,"Preview lesson",previewLesson);Field(right,"Preview activity",previewActivity);
            if(preview.Parent!=null)((Panel)preview.Parent).Children.Remove(preview);right.Children.Add(preview);
            previewLesson.SelectionChanged+=delegate{if(!updating)Preview(true);};previewActivity.SelectionChanged+=delegate{if(!updating)Preview();};
            var actions=new WrapPanel{Margin=new Thickness(0,14,0,0)};root.Children.Add(actions);
            actions.Children.Add(Cmd("Publish to library",delegate{string f=Publish();message.Text="Published edition "+draft.meta.edition+" to your library. "+Path.GetFileName(f);},true));
            actions.Children.Add(Cmd("Export pack",delegate{var p=draft.Build();Packs.Validate(p);var f=SaveFile("Curriculum pack|*.hiepack",p.meta.id+".hiepack");if(f!=null){Packs.Write(p,f);message.Text="Pack exported.";}}));
            actions.Children.Add(Cmd("Edit activity",delegate{EditActivity(false);}));
            actions.Children.Add(Cmd("Add activity",delegate{EditActivity(true);}));
            actions.Children.Add(Cmd("Edit a published pack",PickEdition));
            actions.Children.Add(Cmd("Return to library",Close));
            if(!string.IsNullOrEmpty(draft.notice))root.Children.Add(Design.Text(draft.notice,14,Design.Muted));
            updating=false;Preview();
        }
        void Archive(){if(string.IsNullOrWhiteSpace(draft.outline)&&string.IsNullOrWhiteSpace(draft.topic)&&draft.interactiveLesson==null&&
                (draft.interactiveSettings==null||string.IsNullOrWhiteSpace(draft.interactiveSettings.Topic)))return;
            draft.Save(Path.Combine(folder,"Drafts",draft.meta.id+"-"+DateTime.UtcNow.Ticks+".json"));}
        void DraftList(){
            Persist();ResetPage("Saved drafts");root.Children.Add(Cmd("Back to editor",EditorView));
            var dir=Path.Combine(folder,"Drafts");
            if(!Directory.Exists(dir)){root.Children.Add(Design.Text("Earlier drafts appear here when you start a new one or import another document.",16,Design.Muted));return;}
            foreach(var file in Directory.GetFiles(dir,"*.json").OrderByDescending(File.GetLastWriteTimeUtc)){
                var d=Draft.Read(file);string name=string.IsNullOrWhiteSpace(d.meta.title)?d.topic:d.meta.title;
                if(string.IsNullOrWhiteSpace(name)&&d.interactiveSettings!=null)name=d.interactiveSettings.Topic;
                root.Children.Add(Cmd(name+" · "+File.GetLastWriteTime(file).ToString("g"),delegate{Archive();draft=d;Persist();EditorView();}));
            }
        }
        public void ImportDocument(string file){
            var imported=Documents.Import(file);Archive();draft=new Draft();draft.meta.title=imported.Title;draft.outline=imported.Outline;draft.sources=imported.Passages;
            draft.sourceText=string.Join("\n\n",draft.sources.Select(x=>x.Key+"\n"+x.Value));draft.notice=imported.Warning;
            message.Text="Document imported. Edit the outline and try the learner preview.";Persist();EditorView();
        }
        public string Publish(){
            var p=draft.Build();Packs.Validate(p);Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,Guid.NewGuid().ToString("N")+".hiepack");
            try{Packs.Write(p,file);var path=Packs.Install(file,Path.Combine(folder,"Packs"),Path.Combine(content,"Packs"));Persist();return path;}
            finally{if(File.Exists(file))File.Delete(file);}
        }
        void PickEdition(){
            ResetPage("Edit a published pack");root.Children.Add(Cmd("Back to editor",EditorView));
            var packs=new Dictionary<string,Pack>();
            foreach(var dir in new[]{Path.Combine(content,"Packs"),Path.Combine(folder,"Packs")}){
                if(!Directory.Exists(dir))continue;foreach(var f in Directory.GetFiles(dir,"*.hiepack")){
                    var p=Packs.Read(f);if(!packs.ContainsKey(p.meta.id)||packs[p.meta.id].meta.edition<p.meta.edition)packs[p.meta.id]=p;
                }
            }
            foreach(var pv in packs.Values){var p=pv;root.Children.Add(Cmd(p.meta.title+" · edition "+p.meta.edition,delegate{
                Archive();p.meta.edition++;draft=new Draft{meta=p.meta,sources=p.sources,assets=p.assets,outline=Outline.Print(p.lessons),sourceText=string.Join("\n\n",p.sources.Select(x=>x.Key+"\n"+x.Value))};Persist();EditorView();
            }));}
        }
        void Preview(bool first=false){
            if(updating||preview.Parent==null||!root.IsAncestorOf(preview))return;updating=true;
            try{
                int li=Math.Max(0,previewLesson.SelectedIndex),ai=first?0:Math.Max(0,previewActivity.SelectedIndex);
                var p=draft.Build();preview.Children.Clear();
                previewLesson.ItemsSource=p.lessons.Select(l=>l.title).ToArray();
                if(p.lessons.Count==0){previewActivity.ItemsSource=null;preview.Children.Add(Design.Text("Import a document or start with Lesson: and a title.",15,Design.Muted));return;}
                li=Math.Min(li,p.lessons.Count-1);previewLesson.SelectedIndex=li;var blocks=p.lessons[li].activities;
                previewActivity.ItemsSource=blocks.Select((item,i)=>(i+1)+". "+item.type).ToArray();if(blocks.Count==0)return;
                ai=Math.Min(ai,blocks.Count-1);previewActivity.SelectedIndex=ai;
                var a=blocks[ai];if(a.type=="choice"&&(a.answer<0||a.answer>=a.choices.Length))preview.Children.Add(Design.Text("Supply a valid Answer number before publishing.",14,Design.Muted));
                Reader.RenderBlock(preview,p,a,new LessonWork(),delegate{},delegate{});
            }catch(Exception e){preview.Children.Clear();preview.Children.Add(Design.Text(e.Message,14,Design.Muted));}
            finally{updating=false;}
        }
    }
}
