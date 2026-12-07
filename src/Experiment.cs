using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace HumanIntelligence {
    public sealed partial class Reader {
        private void Experiment(XElement node) {
            RenderExperiment(body, Attr(track,"model")=="pump", Attr(node,"prompt"),work,Save);
        }
        internal static void RenderExperiment(StackPanel body,bool advanced,string prompt,LessonWork work,Action save) {
            int limit=advanced?18:5;
            body.Children.Add(Design.Text(prompt,17,Design.Ink));
            var settings=new WrapPanel(); body.Children.Add(settings);
            var result=new StackPanel();
            var actions=new WrapPanel();
            Button step=null,run=null,reset=null;
            Action refresh=delegate {
                var trace=Trace.Run(advanced,work,false);
                result.Children.Clear();
                var graph=new Grid();
                graph.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
                graph.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1.5,GridUnitType.Star) });
                graph.Children.Add(new TankDrawing(trace.Level,advanced?80:40));
                var metrics=new StackPanel { VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(12,0,0,0) };
                metrics.Children.Add(Design.Text("Minute "+work.Minute+" of "+limit,14,"#bfdfd7",true));
                metrics.Children.Add(Design.Title(trace.Level+" litres",28,"#ffffff"));
                if(advanced) {
                    var steady=Trace.Run(true,work,true);
                    metrics.Children.Add(Design.Text("Feedback: minimum "+trace.Minimum+" L, starts "+trace.Starts+".",14,"#ffffff"));
                    metrics.Children.Add(Design.Text("Constant: "+steady.Level+" L, minimum "+steady.Minimum+" L, starts "+steady.Starts+".",14,"#ffffff"));
                } else metrics.Children.Add(Design.Text("In "+work.Inflow+" L/min    Out "+work.Outflow+" L/min",15,"#ffffff"));
                Grid.SetColumn(metrics,1); graph.Children.Add(metrics);
                result.Children.Add(Design.Card(graph,Design.Dark,12));
                string reading=string.Join(", ",trace.Levels.Select(x=>x.ToString()));
                result.Children.Add(Design.Text("Level each minute (L): "+reading,15,Design.Muted));
                if(trace.Spill>0 || trace.Shortfall>0)
                    result.Children.Add(Design.Text("Overflow: "+trace.Spill+" L. Unmet demand: "+trace.Shortfall+" L.",15,Design.Muted));
                if(step!=null) { step.IsEnabled=run.IsEnabled=work.Minute<limit; reset.IsEnabled=work.Minute>0; }
            };
            Action restart=delegate {work.Minute=0; save();refresh();};
            if(advanced) settings.Children.Add(Setting("Start threshold (L)",12,50,work.Threshold,delegate(int v){work.Threshold=v;restart();}));
            else {
                settings.Children.Add(Setting("Inflow (L/min)",0,8,work.Inflow,delegate(int v){work.Inflow=v;restart();}));
                settings.Children.Add(Setting("Outflow (L/min)",0,8,work.Outflow,delegate(int v){work.Outflow=v;restart();}));
            }
            body.Children.Add(Design.Text("Changing a setting starts a fresh run at minute 0.",14,Design.Muted));
            body.Children.Add(result); body.Children.Add(actions);
            step=Design.Button("Step one minute",delegate{work.Minute++;save();refresh();},true);
            run=Design.Button("Run to minute "+limit,delegate{work.Minute=limit;save();refresh();});
            reset=Design.Button("Reset clock",restart);
            actions.Children.Add(step); actions.Children.Add(run); actions.Children.Add(reset); refresh();
        }
        private static StackPanel Setting(string title,int min,int max,int value,Action<int> changed) {
            var panel=new StackPanel {Margin=new Thickness(0,0,20,8)};
            panel.Children.Add(Design.Text(title,14,Design.Teal,true));
            var select=new ComboBox{FontSize=16,Padding=new Thickness(6,3,6,3),MinWidth=138,
                ItemsSource=Enumerable.Range(min,max-min+1),SelectedItem=value};
            Design.Label(select,title); select.SelectionChanged+=delegate { if(select.SelectedItem!=null) changed((int)select.SelectedItem); };
            panel.Children.Add(select);return panel;
        }
    }
}
