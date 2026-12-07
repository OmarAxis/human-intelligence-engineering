using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace HumanIntelligence {
    public sealed class StationWork {
        public int Round, Seen, Last=-1, Choice=-1;
        public bool Picking, Solved;
        public bool Complete {get{return Round==1&&Solved;}}
    }
    internal sealed class StationCard {
        public string label,art,clip;
        public int count;
    }
    internal sealed class StationRound {
        public string prefix,question;
        public string[] choices;
        public int answer;
        public StationCard[] cards;
    }
    internal sealed class StationPlan {
        public StationRound[] rounds;
        internal static StationPlan Read(Pack pack,Block block){
            string json;
            Packs.Require(!string.IsNullOrEmpty(block.source)&&pack.sources.TryGetValue(block.source,out json),"The station needs a plan in its source table.");
            var plan=Packs.Json.Deserialize<StationPlan>(pack.sources[block.source]);
            Packs.Require(plan!=null&&plan.rounds!=null&&plan.rounds.Length==2,"A fair station needs two rounds.");
            var stages=new List<string>();
            foreach(var r in plan.rounds){
                Packs.Require(r!=null&&Packs.Id(r.prefix)&&!string.IsNullOrWhiteSpace(r.question)&&r.choices!=null&&r.choices.Length==2&&
                    r.choices.All(v=>!string.IsNullOrWhiteSpace(v))&&r.choices.Distinct().Count()==2&&r.answer>=0&&r.answer<2&&r.cards!=null&&r.cards.Length==2,
                    "Check the station prompts, choices and answer.");
                foreach(string stage in new[]{"prompt","question","retry","done"})stages.Add(r.prefix+"-"+stage);
                for(int i=0;i<2;i++){
                    var c=r.cards[i];
                    Packs.Require(c!=null&&!string.IsNullOrWhiteSpace(c.label)&&c.clip==r.prefix+"-try"+i&&StationDrawing.Supports(c.art,c.count),"Check the station picture and its narration.");
                    stages.Add(c.clip);
                }
            }
            Packs.Require(stages.Distinct().Count()==stages.Count,"Station rounds need distinct narration keys.");
            NarratedBoard.ValidateAudio(pack,stages.ToArray());return plan;
        }
    }
    internal sealed class FairStation : NarratedBoard {
        private readonly StationPlan plan;
        private readonly Pack pack;
        private readonly StationWork state;
        private readonly Action save,changed;
        private readonly List<Button> actions=new List<Button>();
        private StationRound Round {get{return plan.rounds[state.Round];}}
        internal FairStation(Pack pack,Block block,LessonWork response,Action save,Action changed):base(pack){
            this.pack=pack;this.save=save;this.changed=changed;
            plan=StationPlan.Read(pack,block);state=response.Station??(response.Station=new StationWork());
            Draw(-1);
        }
        private string Stage(){
            if(state.Solved)return Round.prefix+"-done";
            if(state.Picking)return Round.prefix+(state.Choice<0?"-question":"-retry");
            return state.Last<0?Round.prefix+"-prompt":Round.cards[state.Last].clip;
        }
        private Button ButtonFor(string label,Action action,bool enabled,bool primary=false){
            var button=BigButton(label,action,primary);
            button.Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,MaxWidth=210};
            Design.Label(button,label);button.IsEnabled=enabled;actions.Add(button);return button;
        }
        private void Refresh(int animate=-1){
            var focused=actions.FirstOrDefault(b=>b.IsKeyboardFocusWithin);
            string name=focused==null?null:AutomationProperties.GetName(focused);
            save();Draw(animate);changed();
            if(name!=null){
                var next=actions.FirstOrDefault(b=>b.IsEnabled&&AutomationProperties.GetName(b)==name)??actions.FirstOrDefault(b=>b.IsEnabled);
                if(next!=null)next.Focus();
            }
            NarrateIfEnabled();
        }
        private void Explore(int side){
            state.Seen|=1<<side;state.Last=side;state.Picking=false;state.Choice=-1;Refresh(side);
        }
        private void Choose(int choice){
            state.Choice=choice;state.Solved=choice==Round.answer;Refresh();
        }
        private void Start(int index){
            state.Round=index;state.Seen=0;state.Last=-1;state.Choice=-1;state.Solved=false;state.Picking=false;Refresh();
        }
        private void Draw(int animate){
            Children.Clear();actions.Clear();
            Children.Add(Design.Text(L("Round ","الجولة ")+Languages.Number(state.Round+1,ar)+L(" of 2"," من ٢"),14,Design.Teal,true));
            DrawNarration(Stage());
            var grid=new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(10)});grid.ColumnDefinitions.Add(new ColumnDefinition());
            for(int i=0;i<2;i++){
                int side=i;var card=Round.cards[i];bool seen=(state.Seen&(1<<i))!=0;
                var panel=new StackPanel();
                var picture=new Viewbox{MaxWidth=220,Height=74,Child=new StationDrawing(card.art,card.count,seen,animate==i,i,state.Round)};
                panel.Children.Add(picture);
                panel.Children.Add(ButtonFor(card.label,()=>Explore(side),!state.Solved));
                if(seen&&Stage()!=card.clip)panel.Children.Add(Design.Text(pack.sources[card.clip],16,Design.Ink));
                var box=Design.Card(panel,i==0?"#fff0d3":"#dfeeea",12);
                Grid.SetColumn(box,i*2);grid.Children.Add(box);
            }
            Children.Add(grid);
            if(state.Solved){
                if(state.Round==0)Children.Add(ButtonFor(L("Try round two","جرّب الجولة الثانية"),()=>Start(1),true,true));
                else Children.Add(ButtonFor(L("Play again","العب من جديد"),()=>Start(0),true));
            }else if(state.Picking){
                if(state.Choice>=0)Children.Add(Design.Text(Round.question,19,Design.Ink,true));
                var options=new WrapPanel();
                for(int i=0;i<2;i++){int pick=i;options.Children.Add(ButtonFor(Round.choices[i],()=>Choose(pick),true));}
                Children.Add(options);
            }else{
                Children.Add(ButtonFor(L("Make my choice","أختار إجابتي"),delegate{state.Picking=true;state.Choice=-1;Refresh();},state.Seen==3,true));
            }
        }
    }
}
