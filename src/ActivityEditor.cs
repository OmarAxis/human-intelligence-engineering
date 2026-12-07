using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed partial class Studio {
        void EditActivity(bool add){
            var pack=draft.Build();
            if(pack.lessons.Count==0)pack.lessons.Add(new UnitLesson{id="lesson-1",title=string.IsNullOrWhiteSpace(draft.meta.title)?"New lesson":draft.meta.title});
            int li=Math.Min(Math.Max(previewLesson.SelectedIndex,0),pack.lessons.Count-1);
            var lesson=pack.lessons[li];int ai=Math.Max(0,previewActivity.SelectedIndex);
            var original=add||lesson.activities.Count==0?new Block{type="read",text=""}:lesson.activities[ai];
            ResetPage(add?"Add an activity":"Edit activity");
            var types=Select(new[]{"read","example","choice","reflect","flow","pump","shadow","interactive"}.Concat(original.type=="tickets"||draft.assets.ContainsKey("assets/intro.wav")?new[]{"tickets"}:new string[0]).Concat(original.type=="brushes"||draft.assets.ContainsKey("assets/paint-start.wav")?new[]{"brushes"}:new string[0]).Concat(original.type=="station"||draft.sources.ContainsKey("station-plan")?new[]{"station"}:new string[0]),original.type);
            Field(root,"Activity type",types);var prompt=Box(original.text,true,85);Field(root,"Prompt or passage",prompt);
            var choicesPanel=new StackPanel();root.Children.Add(choicesPanel);
            var choices=Box(string.Join("\n",original.choices??new string[0]),true,85);Field(choicesPanel,"Choices, one per line",choices);
            var correct=Box(original.answer>=0?(original.answer+1).ToString():"");Field(choicesPanel,"Correct choice number",correct);
            var notesPanel=new StackPanel();root.Children.Add(notesPanel);
            var explanation=Box(original.feedback,true,65);Field(notesPanel,"Feedback or worked answer",explanation);
            var hint=Box(original.hint);Field(notesPanel,"Hint",hint);
            var sourceList=Select(new[]{"Generated or original material"}.Concat(draft.sources.Keys),string.IsNullOrWhiteSpace(original.source)?"Generated or original material":original.source);
            var sourcePanel=new StackPanel();root.Children.Add(sourcePanel);Field(sourcePanel,"Source passage",sourceList);
            string originalRule;
            if(original.type!="interactive"||!draft.sources.TryGetValue(original.source??"",out originalRule))originalRule=InteractiveRule.Sample(Languages.Arabic(draft.meta.language));
            var rulesPanel=new StackPanel();root.Children.Add(rulesPanel);
            var rules=Box(originalRule,true,160);Field(rulesPanel,"Interaction rules (JSON)",rules);
            Action showChoices=delegate{
                bool interactive=(string)types.SelectedItem=="interactive";
                rulesPanel.Visibility=interactive?Visibility.Visible:Visibility.Collapsed;
                notesPanel.Visibility=interactive?Visibility.Collapsed:Visibility.Visible;
                sourcePanel.Visibility=interactive?Visibility.Collapsed:Visibility.Visible;
                choicesPanel.Visibility=(string)types.SelectedItem=="choice"?Visibility.Visible:Visibility.Collapsed;};
            types.SelectionChanged+=delegate{showChoices();};showChoices();
            var buttons=new WrapPanel();root.Children.Add(buttons);
            buttons.Children.Add(Cmd("Apply activity",delegate{
                var block=new Block{id=add?"a-"+(lesson.activities.Count+1):original.id,type=(string)types.SelectedItem,text=prompt.Text.Trim(),feedback=explanation.Text.Trim(),hint=hint.Text.Trim(),source=sourceList.SelectedIndex<=0?"":(string)sourceList.SelectedItem,asset=original.asset};
                Packs.Require(block.text.Length>0,"Enter the prompt or passage.");
                if(block.type=="interactive"){
                    InteractiveRule.Parse(rules.Text);
                    bool reuse=original.type=="interactive"&&!string.IsNullOrEmpty(original.source)&&pack.lessons.SelectMany(l=>l.activities).Count(a=>a.source==original.source)==1;
                    block.source=reuse?original.source:"rule-"+Guid.NewGuid().ToString("N");
                    draft.sources[block.source]=rules.Text;
                }else if(original.type=="interactive"&&block.source==original.source)block.source="";
                if(block.type=="choice"){
                    block.choices=choices.Text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim()).ToArray();
                    int number;Packs.Require(int.TryParse(correct.Text,out number)&&number>=1&&number<=block.choices.Length&&block.choices.Length>=2,"Choose a valid answer and enter at least two choices.");
                    Packs.Require(block.feedback.Length>0,"Add feedback explaining the answer.");block.answer=number-1;
                }
                if(add||lesson.activities.Count==0)lesson.activities.Add(block);else lesson.activities[ai]=block;
                draft.outline=Outline.Print(pack.lessons);Persist();EditorView();previewLesson.SelectedIndex=li;previewActivity.SelectedIndex=add?lesson.activities.Count-1:ai;message.Text="Activity saved.";
            },true));buttons.Children.Add(Cmd("Cancel edit",EditorView));
        }
    }
}
