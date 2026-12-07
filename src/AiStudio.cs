using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed partial class Studio {
        bool busy;
        CancellationTokenSource cancel;
        static string DefaultModel(string provider){return provider=="OpenAI"?"gpt-5.4-mini":"claude-haiku-5-5";}
        void AiView(){
            ResetPage("Generate a curriculum");
            root.Children.Add(Design.Text("Select a field and an age range, then describe what the learner should be able to do. Only the brief, selected sources and draft stages go to your chosen provider.",16,Design.Muted));
            var form=new StackPanel();root.Children.Add(form);
            form.Children.Add(Cmd("Bilingual interactive lesson",BilingualView));
            var titleBox=Box(draft.topic);Field(form,"Topic or learning goal",titleBox);
            var row=new WrapPanel();form.Children.Add(row);
            var p1=new StackPanel();var p2=new StackPanel();var p3=new StackPanel();row.Children.Add(p1);row.Children.Add(p2);row.Children.Add(p3);
            var field=Select(Packs.Domains,draft.meta.domain);Field(p1,"Knowledge field",field);
            var years=Select(Packs.Ages,draft.meta.age);Field(p2,"Age range",years);
            var num=Select(new[]{"1","2","3","4"},draft.length.ToString());Field(p3,"Lesson count",num);
            ContentLanguage(row);
            var prior=Box(draft.prior);Field(form,"Prior knowledge",prior);
            var picker=Select(new[]{"OpenAI","Anthropic"},draft.provider);Field(form,"API provider",picker);
            var model=Box(string.IsNullOrWhiteSpace(draft.model)?DefaultModel(draft.provider):draft.model);Field(form,"Model ID",model);
            var key=new PasswordBox{FontSize=15,Padding=new Thickness(6),Margin=new Thickness(0,0,0,8)};Field(form,"API key (leave blank to use the saved or environment key)",key);
            var sources=Box(draft.selectedSources);if(draft.sources.Count>0){Field(form,"Source locators to send, separated by commas",sources);
                form.Children.Add(new Expander{Header="Choose passages from the source",Content=Design.Text(draft.sourceText,14,Design.Muted)});
                form.Children.Add(Cmd("Select all passages",delegate{sources.Text=string.Join(", ",draft.sources.Keys);}));}
            Action sync=delegate {
                draft.topic=titleBox.Text;draft.prior=prior.Text;draft.meta.domain=(string)field.SelectedItem;draft.meta.age=(string)years.SelectedItem;
                draft.length=int.Parse((string)num.SelectedItem);draft.provider=(string)picker.SelectedItem;draft.model=model.Text.Trim();draft.selectedSources=sources.Text;
            };
            titleBox.TextChanged+=delegate{sync();Changed();};prior.TextChanged+=delegate{sync();Changed();};model.TextChanged+=delegate{sync();Changed();};sources.TextChanged+=delegate{sync();Changed();};
            field.SelectionChanged+=delegate{sync();Changed();};years.SelectionChanged+=delegate{sync();Changed();};num.SelectionChanged+=delegate{sync();Changed();};
            picker.SelectionChanged+=delegate{model.Text=DefaultModel((string)picker.SelectedItem);key.Clear();sync();Changed();};sync();
            form.Children.Add(Design.Text("Saved stages",16,Design.Teal,true));
            for(int i=0;i<draft.stages.Count;i++){
                int n=i;var stageBox=Box(draft.stages[i],true,85);
                if(i<3&&i==draft.stages.Count-1)stageBox.TextChanged+=delegate{draft.stages[n]=stageBox.Text;Changed();};
                else stageBox.IsReadOnly=true;
                form.Children.Add(new Expander{Header=Generation.Names[i],Content=stageBox,IsExpanded=i==draft.stages.Count-1});
                if(i<3&&i<draft.stages.Count-1)form.Children.Add(Cmd("Revise "+Generation.Names[i],delegate{
                    Archive();draft.stages.RemoveRange(n+1,draft.stages.Count-n-1);Persist();AiView();
                }));
            }
            var actions=new WrapPanel();form.Children.Add(actions);
            var cancelButton=Cmd("Cancel current request",delegate{if(cancel!=null)cancel.Cancel();});cancelButton.Visibility=Visibility.Collapsed;root.Children.Add(cancelButton);
            Action<string> persistKey=delegate(string v){if(!string.IsNullOrWhiteSpace(v)){Vault.Set(draft.provider,v.Trim());key.Clear();}};
            Func<Func<string,CancellationToken,Task>,Task> perform=async operation=>{
                if(busy)return;busy=true;form.IsEnabled=false;cancelButton.Visibility=Visibility.Visible;cancel=new CancellationTokenSource();
                try{sync();persistKey(key.Password);Persist();await operation(credential(draft.provider),cancel.Token);Persist();}
                catch(OperationCanceledException){message.Text="Request cancelled or timed out. Completed stages are saved.";}
                catch(Exception ex){message.Text=ex.Message;}
                finally{busy=false;cancel.Dispose();cancel=null;AiView();}
            };
            Func<bool,Task> generateStages=async all=>{
                await perform(async (secret,token)=>{
                    Packs.Require(!string.IsNullOrWhiteSpace(draft.topic),"Enter a topic first.");
                    if(string.IsNullOrWhiteSpace(draft.meta.title))draft.meta.title=draft.topic;
                    string sig=Generation.Signature(draft);if(sig!=draft.inputSignature||draft.stages.Count>=5){Archive();draft.stages.Clear();draft.usage.Clear();draft.inputSignature=sig;}
                    do{
                        token.ThrowIfCancellationRequested();
                        int stage=draft.stages.Count;message.Text="Generating "+(stage+1)+" of 5: "+Generation.Names[stage]+"…";
                        string output=await request(draft,stage,secret,token,"");
                        if(stage==3&&!string.IsNullOrWhiteSpace(draft.outline))Archive();
                        Generation.Accept(draft,stage,output);Persist();message.Text=Generation.Names[stage]+" saved.";
                    }while(all&&draft.stages.Count<Generation.Names.Length);
                });
            };
            actions.Children.Add(Design.Button(draft.stages.Count==5?"Generate a new unit":"Generate remaining stages",async delegate{await generateStages(true);},true));
            actions.Children.Add(Design.Button("Run one stage",async delegate{await generateStages(false);}));
            actions.Children.Add(Design.Button("Test connection",async delegate{
                await perform(async (secret,token)=>{
                    var probe=new Draft{topic="Identify one observable change in a queue.",model=draft.model,provider=draft.provider};probe.meta.title="Connection test";
                    await request(probe,0,secret,token,"");message.Text="Connection verified with a structured response.";
                });
            }));
            actions.Children.Add(Cmd("Preview and edit draft",delegate{sync();Persist();EditorView();}));
            if(draft.stages.Count>=4&&!string.IsNullOrWhiteSpace(draft.outline)){
                var parsed=draft.Build();
                var entries=parsed.lessons.SelectMany(l=>l.activities.Select(a=>Tuple.Create(l,a))).ToArray();
                var targets=Select(entries.Select(t=>t.Item1.title+" / "+t.Item2.id),null);targets.SelectedIndex=0;Field(form,"Activity to revise",targets);
                form.Children.Add(Design.Button("Propose a revised activity",async delegate{
                    await perform(async (secret,token)=>{
                        Packs.Require(targets.SelectedIndex>=0,"Select an activity.");var t=entries[targets.SelectedIndex];message.Text="Revising "+t.Item2.id+"…";
                        string raw=await request(draft,5,secret,token,Packs.Json.Serialize(t.Item2));
                        var proposed=Generation.Revision(draft,raw);proposed.id=t.Item2.id;
                        var after=Outline.Print(new[]{new UnitLesson{title=t.Item1.title,activities=new System.Collections.Generic.List<Block>{proposed}}});
                        if(MessageBox.Show(this,"Current activity:\n"+t.Item2.text+"\n\nProposed activity:\n"+after+"\nApply this revision?","Review change",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
                            Archive();t.Item1.activities[t.Item1.activities.IndexOf(t.Item2)]=proposed;draft.outline=Outline.Print(parsed.lessons);message.Text="Selected activity revised.";}
                    });
                }));
            }
            if(draft.usage.Count>0)form.Children.Add(Design.Text(string.Join("\n",draft.usage),13,Design.Muted));
        }
    }
}
