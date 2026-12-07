using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using HumanIntelligence;

internal static partial class MvpChecks {
    // An explicit live run uses the user's local model. Ordinary regressions use the captured lesson.
    static void GenerateLiveBilingual(string model){
        var learning=Path.Combine(run,"live-bilingual");
        string brief="Create a community bike-share lesson for a thirteen-year-old dispatcher. Keep the three tasks distinct. SORT: use exactly two categories: Measured observation (id observed) and Forecast (id forecast). Classify three evidence notes: the counter recorded six bikes at 08:00; the team expects a rush after school; a worker counted two returns. Target groups observed, forecast, observed. Explain how the time and source of a claim distinguish observation from forecast. ALLOCATE: only here introduce North, Market and Park docks. Eight bikes must cover all reservations. North needs three, Park needs one, Market needs all remaining bikes; let the student infer four. Feedback should mention that every dock's demand must be met, not just the total. PREDICT: now consider a separate midday snapshot at Market. Start with six bikes, four checked-out bikes leave, three bikes are returned. Distinguish actual trips from reservations in the explanation. Use three numeric choices including five. Give the lesson a short engaging title. Write clear, idiomatic Arabic.";
        var ui=new Studio(learning,content,async(d,n,k,t,s)=>{
            var raw=await Generation.Request(d,n,k,t,null,s);
            File.WriteAllText(Path.Combine(run,"model-response.json"),raw);return raw;
        },p=>null);
        Show(ui);Click(ui,"Generate with AI");Click(ui,"Bilingual interactive lesson");
        ByName<TextBox>(ui,"Interactive learning goal").Text=brief;
        ByName<ComboBox>(ui,"Learner age group").SelectedItem="13 to 15";
        ByName<ComboBox>(ui,"Interactive knowledge field").SelectedItem="Systems Sciences";
        ByName<ComboBox>(ui,"Generation provider").SelectedItem="LM Studio";
        ByName<TextBox>(ui,"Generation model ID").Text=model;
        Click(ui,"Generate English and Arabic");
        DateTime until=DateTime.UtcNow.AddMinutes(7);
        while(DateTime.UtcNow<until && !ByName<ComboBox>(ui,"Generation provider").IsEnabled){
            var frame=new DispatcherFrame();
            ui.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>frame.Continue=false));
            Dispatcher.PushFrame(frame);Thread.Sleep(45);
        }
        if(!Shows(ui,"Both editions are ready to preview."))throw new Exception("Live generation failed: "+string.Join(" / ",Find<TextBlock>(ui).Select(v=>v.Text).Take(5)));
        var result=Draft.Read(Path.Combine(learning,"author-draft.json")).interactiveLesson;
        File.WriteAllText(Path.Combine(run,"bike-share-en.json"),result.English);
        File.WriteAllText(Path.Combine(run,"bike-share-ar.json"),result.Arabic);
        Click(ui,"Import both editions");
        Ok("Live model output imports in both languages through the builder",Directory.GetFiles(Path.Combine(learning,"Packs"),"*.hiepack").Length==2&&Shows(ui,"Available in your library:"));
        ui.Close();
        var previous=System.Net.WebRequest.DefaultWebProxy;var offline=new OfflineProxy();
        try{
            System.Net.WebRequest.DefaultWebProxy=offline;
            var store=new Store(learning);
            PlayGenerated(store,CurriculumFiles.ReadActivityJson(result.English));
            PlayGenerated(store,CurriculumFiles.ReadActivityJson(result.Arabic));
            Ok("Both live-generated lessons play and resume with HTTP blocked",offline.Attempts==0);
        }finally{System.Net.WebRequest.DefaultWebProxy=previous;}
    }
}
