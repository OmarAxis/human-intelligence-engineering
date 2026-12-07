using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed partial class Studio {
        void BilingualView(){
            ResetPage("Bilingual interactive lesson");
            var options=draft.interactiveSettings;
            if(options==null){
                options=new BilingualSettings{Topic=draft.topic,Domain=draft.meta.domain,Age=draft.meta.age,Provider=draft.provider,
                    Model=string.IsNullOrWhiteSpace(draft.model)?DefaultModel(draft.provider):draft.model};
                draft.interactiveSettings=options;
            }
            root.Children.Add(Design.Text("Generate one English and Arabic lesson with sorting, allocation and prediction. The model receives the goal, age and field. The builder can retry once to correct an invalid rule. Preview both editions before import.",16,Design.Muted));
            var form=new StackPanel();root.Children.Add(form);
            var topic=Box(options.Topic,true,64);Field(form,"Interactive learning goal",topic);
            var row=new WrapPanel();form.Children.Add(row);
            var level=new StackPanel();var subject=new StackPanel();row.Children.Add(level);row.Children.Add(subject);
            var years=Select(Packs.Ages.Take(5),options.Age);Field(level,"Learner age group",years);
            var domain=Select(Packs.Domains,options.Domain);Field(subject,"Interactive knowledge field",domain);
            var provider=Select(new[]{"OpenAI","Anthropic","LM Studio"},options.Provider);Field(form,"Generation provider",provider);
            var model=Box(options.Model);Field(form,"Generation model ID",model);
            var localHelp=Design.Text("Enter a loaded model ID from the LM Studio server on this PC (port 1234).",14,Design.Muted);form.Children.Add(localHelp);
            var keys=new StackPanel();form.Children.Add(keys);
            var key=new PasswordBox{FontSize=15,Padding=new Thickness(6)};Field(keys,"API key (optional if already saved)",key);
            Action showProvider=delegate{bool local=(string)provider.SelectedItem=="LM Studio";
                keys.Visibility=local?Visibility.Collapsed:Visibility.Visible;localHelp.Visibility=local?Visibility.Visible:Visibility.Collapsed;};
            Action sync=delegate{options.Topic=topic.Text;options.Age=(string)years.SelectedItem;options.Domain=(string)domain.SelectedItem;
                options.Provider=(string)provider.SelectedItem;options.Model=model.Text.Trim();Changed();};
            topic.TextChanged+=delegate{sync();};model.TextChanged+=delegate{sync();};
            years.SelectionChanged+=delegate{sync();};domain.SelectionChanged+=delegate{sync();};
            provider.SelectionChanged+=delegate{key.Clear();model.Text=(string)provider.SelectedItem=="LM Studio"?"":DefaultModel((string)provider.SelectedItem);showProvider();sync();};showProvider();
            var cancelButton=Cmd("Cancel generation",delegate{if(cancel!=null)cancel.Cancel();});cancelButton.Visibility=Visibility.Collapsed;root.Children.Add(cancelButton);
            var generate=Design.Button("Generate English and Arabic",async delegate{
                if(busy)return;
                busy=true;form.IsEnabled=false;cancelButton.Visibility=Visibility.Visible;cancel=new CancellationTokenSource();
                try{
                    sync();timer.Stop();Persist();var brief=options.Brief();
                    Generation.Prompt(brief,Generation.BilingualStage);
                    Packs.Require(!string.IsNullOrWhiteSpace(brief.model),"Enter the model ID.");
                    string secret=null;
                    if(brief.provider!="LM Studio"){
                        if(!string.IsNullOrWhiteSpace(key.Password)){Vault.Set(brief.provider,key.Password.Trim());key.Clear();}
                        secret=credential(brief.provider);
                    }
                    message.Text="Generating and checking both editions…";
                    string raw=await request(brief,Generation.BilingualStage,secret,cancel.Token,"");
                    cancel.Token.ThrowIfCancellationRequested();
                    var ready=BilingualLesson.Compile(brief,raw);
                    if(draft.interactiveLesson!=null&&draft.interactiveLesson.English!=ready.English)Archive();
                    draft.interactiveLesson=ready;Persist();message.Text="Both editions are ready to preview.";
                }catch(OperationCanceledException){message.Text="Generation cancelled or timed out. You can retry.";}
                catch(System.Net.Http.HttpRequestException ex){message.Text=options.Provider=="LM Studio"?"Could not reach LM Studio. Check that its local server is running on port 1234.":ex.Message;}
                catch(Exception ex){message.Text=ex.Message;}
                finally{busy=false;cancel.Dispose();cancel=null;BilingualView();}
            },true);form.Children.Add(generate);
            if(draft.interactiveLesson!=null)BilingualPreview(form,draft.interactiveLesson);
            form.Children.Add(Cmd("Back to AI builder",delegate{Persist();AiView();}));
        }
        void BilingualPreview(Panel form,BilingualLesson pair){
            var editions=new[]{CurriculumFiles.ReadActivityJson(pair.English),CurriculumFiles.ReadActivityJson(pair.Arabic)};
            form.Children.Add(Design.Title("Review generated lesson",24,Design.Ink));
            var language=Select(new[]{"English","العربية"},"English");Field(form,"Preview edition",language);
            var activity=Select(new[]{"1. Sort","2. Allocate","3. Predict"},"1. Sort");Field(form,"Preview interaction",activity);
            var area=new StackPanel();form.Children.Add(area);
            Action render=delegate{
                var p=editions[language.SelectedIndex];var l=p.lessons[0];area.Children.Clear();
                area.Children.Add(Design.Text(p.meta.age+"   /   "+p.meta.domain,14,Design.Teal,true));
                var title=Design.Title(l.title,22,Design.Ink);title.FlowDirection=Languages.Direction(p.meta.language);area.Children.Add(title);
                var aim=Design.Text(l.objective,16,Design.Muted);aim.FlowDirection=title.FlowDirection;area.Children.Add(aim);
                Reader.RenderBlock(area,p,l.activities[activity.SelectedIndex],new LessonWork(),delegate{},delegate{});
            };
            language.SelectionChanged+=delegate{render();};activity.SelectionChanged+=delegate{render();};render();
            form.Children.Add(Cmd("Import both editions",delegate{
                pair.Import(folder,content);message.Text="Available in your library: "+editions[0].meta.title+" / "+editions[1].meta.title;
            },true));
            form.Children.Add(Cmd("Return to library",Close));
        }
    }
}
