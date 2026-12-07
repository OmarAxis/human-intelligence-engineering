using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using HumanIntelligence;

internal static partial class MvpChecks {
    static void InteractiveChecks(){
        using(var voice=new LessonVoice()){
            var clip=File.ReadAllBytes(Path.Combine(content,"StartAudio","ar","q0.wav"));
            Ok("Silent narration validates bundled WAV data and rejects a truncated recording",voice.Play(clip)&&!voice.Play(new byte[3]));
        }
        var before=WebRequest.DefaultWebProxy;
        var offline=new OfflineProxy();
        WebRequest.DefaultWebProxy=offline;
        try{
            var folder=Path.Combine(run,"imported-interactions");
            var store=new Store(folder);
            foreach(string lang in new[]{"en","ar"})InteractiveJourney(store,lang);
            RevisedRules(store);
            BilingualChecks();
            Ok("Import, author, play, revise and resume use zero HTTP proxy requests",offline.Attempts==0);
        }finally{WebRequest.DefaultWebProxy=before;}
    }

    static void InteractiveJourney(Store store,string language){
        bool ar=language=="ar";Func<string,string,string> t=(en,arabic)=>ar?arabic:en;
        var studio=new Studio(store.Folder,content);Show(studio);
        string file=Path.Combine(content,"Examples","book-swap-"+language+".json");
        var path=studio.ImportCurriculum(file);
        var pack=Packs.Read(path);var lesson=pack.lessons.Single();var blocks=lesson.activities;
        Ok(language+" imports the example in Studio and reports the title",Shows(studio,pack.meta.title)&&pack.meta.minimumReader==6&&blocks.Count==3);
        Ok(language+" reimport reuses the published file",studio.ImportCurriculum(file)==path);studio.Close();

        var course=new Course(Path.Combine(content,"systems.xml"));
        Func<Reader> open=()=>{var window=new Reader(course,store){Width=800,Height=800};Show(window);return window;};
        var r=open();string label=t("English","العربية");
        ByName<ComboBox>(r,"Interface language").SelectedItem=label;
        ByName<ComboBox>(r,"Lesson language").SelectedItem=label;
        ByName<ComboBox>(r,"Browse by age or level").SelectedItem=t("9 to 12","٩ إلى ١٢");
        ByName<ComboBox>(r,"Browse by knowledge field").SelectedItem=t("Systems Sciences","علوم الأنظمة");
        Ok(language+" library lists the imported lesson under its language, age and field",Shows(r,lesson.title));
        Click(r,lesson.title);
        string next=t("Next activity","النشاط التالي"),finish=t("Finish lesson","إنهاء الدرس"),check=t("Check my plan","تحقّق من خطّتي");
        string resume=t("Continue lesson","تابع الدرس"),step=t("Run next step","نفّذ الخطوة التالية");
        Func<string,bool> enabled=name=>Find<Button>(r).Single(b=>Equals(b.Content,name)||System.Windows.Automation.AutomationProperties.GetName(b)==name).IsEnabled;
        Func<int,InteractiveWork> state=n=>store.Read().For(pack.Key(lesson)+"/"+blocks[n].id).Interactive;
        var sort=InteractiveRule.From(pack,blocks[0]);
        var box=ByName<ComboBox>(r,sort.Items[0]);
        Ok(language+" presents the localized sorting prompt, reading direction and disabled controls",Shows(r,blocks[0].text)&&!enabled(check)&&!enabled(next)&&box.FlowDirection==Languages.Direction(language));
        for(int i=0;i<sort.Items.Length;i++)ByName<ComboBox>(r,sort.Items[i]).SelectedIndex=0;
        Click(r,check);
        Ok(language+" a wrong sort gives authored feedback and permits revision",Shows(r,sort.Retry)&&!enabled(next));
        ByName<ComboBox>(r,sort.Items[1]).SelectedIndex=1;
        r.Close();r=open();Click(r,resume);
        Ok(language+" all sorting choices resume after exit",Enumerable.Range(0,3).All(i=>ByName<ComboBox>(r,sort.Items[i]).SelectedIndex==sort.Targets[i]));
        Click(r,check);Ok(language+" sorting success unlocks forward navigation",Shows(r,sort.Success)&&enabled(next)&&state(0).Solved);
        Click(r,t("Try again","جرّب من جديد"));Ok(language+" replay resets the sort and navigation",state(0).Values.All(v=>v==-1)&&!enabled(next));
        for(int i=0;i<sort.Items.Length;i++)ByName<ComboBox>(r,sort.Items[i]).SelectedIndex=sort.Targets[i];
        Click(r,check);Click(r,next);

        var allocation=InteractiveRule.From(pack,blocks[1]);
        Func<int,string> add=i=>allocation.Groups[i]+" · "+t("Add one","أضف واحدًا");
        Func<int,string> give=i=>allocation.Groups[i]+" · "+t("Return one","أعِد واحدًا");
        Ok(language+" supply starts at four and an empty group cannot return a helper",!enabled(give(0))&&!enabled(next));
        Click(r,check);Ok(language+" incomplete allocation explains the unmet needs",Shows(r,allocation.Retry));
        for(int i=0;i<4;i++)Click(r,add(0));
        Ok(language+" every add control stops at the supply limit",Enumerable.Range(0,3).All(i=>!enabled(add(i)))&&state(1).Values.Sum()==4);
        for(int i=0;i<3;i++)Click(r,give(0));
        Click(r,add(1));Click(r,add(1));Click(r,add(2));Click(r,check);
        Ok(language+" 1, 2, 1 satisfies the imported allocation",Shows(r,allocation.Success)&&enabled(next)&&state(1).Values.SequenceEqual(new[]{1,2,1}));
        Click(r,next);

        var prediction=InteractiveRule.From(pack,blocks[2]);
        Click(r,Languages.Number(3,ar));Click(r,step);
        r.Close();r=open();Click(r,resume);
        Ok(language+" prediction and first simulated step resume together",state(2).Guess==3&&state(2).Step==1&&!enabled(finish)&&Shows(r,Languages.Number(8,ar)));
        Click(r,step);Click(r,Languages.Number(8,ar));
        Ok(language+" a wrong revision keeps the result open",Shows(r,prediction.Retry)&&!enabled(finish));
        Click(r,Languages.Number(4,ar));
        Ok(language+" a correct revision retains the first prediction",Shows(r,prediction.Success)&&state(2).Guess==3&&state(2).Revision==4&&enabled(finish));
        Capture(r,Path.Combine(run,"book-swap-"+language+".png"));Click(r,finish);r.Close();
        Ok(language+" completion is saved in its own local edition",store.Read().For(pack.Key(lesson)).Finished);
    }

    static void RevisedRules(Store store){
        var studio=new Studio(store.Folder,content);Show(studio);
        var original=Path.Combine(content,"Examples","book-swap-en.json");
        var old=CurriculumFiles.ReadActivityFile(original);var first=old.lessons.Single();
        var raw=Packs.Json.DeserializeObject(File.ReadAllText(original)) as Dictionary<string,object>;
        var lesson=(Dictionary<string,object>)((object[])raw["lessons"])[0];
        var block=(Dictionary<string,object>)((object[])lesson["activities"])[2];
        var rule=(Dictionary<string,object>)block["rule"];
        var temp=Path.Combine(run,"new-curriculum.json");
        Action write=()=>File.WriteAllText(temp,Packs.Json.Serialize(raw));
        lesson["activities"]=new object[]{block};lesson["title"]="Track repair requests";
        lesson["objective"]="Trace three changes to the repair queue.";
        block["prompt"]="How many repair requests will still be open?";
        rule["unit"]="Requests";rule["start"]=8;
        rule["steps"]=new[]{new{label="Close three",change=-3},new{label="Receive two",change=2},new{label="Close four",change=-4}};
        rule["options"]=new[]{7,5,3};rule["success"]="Three requests remain.";rule["retry"]="Trace all three changes.";
        write();Reject("Different data cannot replace an installed edition",()=>studio.ImportCurriculum(temp));
        raw["edition"]=2;rule["options"]=new[]{7,5};write();
        Reject("An import with no reachable answer is rejected",()=>studio.ImportCurriculum(temp));
        rule["options"]=new[]{7,5,3};rule["kind"]="unregistered";write();Reject("Unknown rule kinds are rejected before activation",()=>studio.ImportCurriculum(temp));
        rule["kind"]="predict";rule["extra"]="surprise";write();Reject("Unknown rule fields are rejected",()=>studio.ImportCurriculum(temp));
        rule.Remove("extra");write();
        var issued=Packs.Read(studio.ImportCurriculum(temp));
        Ok("A second edition changes the prompt, steps, answer options and target outcome as data",issued.meta.edition==2&&InteractiveRule.From(issued,issued.lessons[0].activities[0]).Changes.Length==3);
        string packDir=Path.Combine(store.Folder,"Packs");
        Ok("Rejected imports leave no partial editions",Directory.GetFiles(packDir,"*.hiepack").Length==3&&Directory.GetFiles(packDir,"*.pending").Length==0);
        var groups=new[]{new{id="a",label="A",target=3},new{id="b",label="B",target=2}};
        Reject("Allocation cannot require more than its budget",()=>InteractiveRule.Parse(Packs.Json.Serialize(new{kind="allocate",budget=4,unit="People",groups=groups,retry="Try",success="Yes"})));
        Reject("Sort items must name existing destinations",()=>InteractiveRule.Parse(InteractiveRule.Sample(false).Replace("\"group\":\"observed\"","\"group\":\"missing\"")));
        studio.Close();
        var r=new Reader(new Course(Path.Combine(content,"systems.xml")),store);Show(r);
        ByName<ComboBox>(r,"Interface language").SelectedItem="English";ByName<ComboBox>(r,"Lesson language").SelectedItem="English";
        Click(r,"Track repair requests");Click(r,"3");for(int i=0;i<3;i++)Click(r,"Run next step");
        Ok("Unchanged reader computes the new three-step outcome from edition 2",Shows(r,"Three requests remain.")&&Find<Button>(r).Single(b=>Equals(b.Content,"Finish lesson")).IsEnabled);
        Click(r,"Finish lesson");Click(r,"Choose another lesson");Click(r,"Earlier work · edition 1 · "+first.title);
        Ok("Original edition reopens with the revised four-book answer preserved",Shows(r,InteractiveRule.From(old,first.activities.Last()).Success)&&store.Read().For(old.Key(first)+"/count-books").Interactive.Revision==4);
        r.Close();

        studio=new Studio(store.Folder,content);Show(studio);Click(studio,"Edit a published pack");
        Click(studio,old.meta.title+" · edition 2");Click(studio,"Edit activity");
        var field=ByName<TextBox>(studio,"Interaction rules (JSON)");string valid=field.Text;field.Text="{}";Click(studio,"Apply activity");
        Ok("Studio retains the editable form after invalid rules",Shows(studio,"Missing rule.kind")&&ByName<TextBox>(studio,"Interaction rules (JSON)").Text=="{}");
        field.Text=valid.Replace("Three requests remain.","The queue now holds three requests.");Click(studio,"Apply activity");
        Click(studio,"3");for(int i=0;i<3;i++)Click(studio,"Run next step");
        Ok("Author preview uses the edited rules and feedback",Shows(studio,"The queue now holds three requests."));
        var published=Packs.Read(studio.Publish());
        Ok("Studio round trip preserves interactive rules, readiness version and earlier editions",published.meta.minimumReader==6&&published.meta.edition==3&&published.lessons[0].activities.Single().type=="interactive"&&Directory.GetFiles(packDir,"*.hiepack").Length==4);
        studio.Close();
    }
}
