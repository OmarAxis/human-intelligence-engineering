using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using HumanIntelligence;

internal static partial class MvpChecks {
    sealed class BilingualReply:HttpMessageHandler {
        internal string Provider,Raw,Age;
        internal bool BreakFirst,BreakAlways;internal int Calls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            string body=await request.Content.ReadAsStringAsync();
            bool local=Provider=="LM Studio",open=Provider=="OpenAI";
            string endpoint=local?"http://127.0.0.1:1234/v1/chat/completions":open?"https://api.openai.com/v1/responses":"https://api.anthropic.com/v1/messages";
            if(request.RequestUri.ToString()!=endpoint||!body.Contains(Age)||!body.Contains("Modern Standard Arabic")||!body.Contains("json_schema")||!body.Contains("\"allocate\"")||!body.Contains("\"sort\"")||!body.Contains("\"predict\""))throw new Exception("Incorrect provider endpoint, brief or response schema");
            if((open!=(request.Headers.Authorization!=null))||((!open&&!local)!=request.Headers.Contains("x-api-key")))throw new Exception("Incorrect credential routing");
            Calls++;
            if(Calls==2&&!body.Contains("failed validation"))throw new Exception("Validation feedback missing from retry");
            string response=(BreakFirst&&Calls==1)||BreakAlways?"{}":Raw;
            string res=local?Packs.Json.Serialize(new{choices=new[]{new{finish_reason="stop",message=new{content=response}}}}):
                open?Packs.Json.Serialize(new{status="completed",output=new[]{new{content=new[]{new{type="output_text",text=response}}}}}):
                Packs.Json.Serialize(new{stop_reason="end_turn",content=new[]{new{type="text",text=response}}});
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(res,Encoding.UTF8,"application/json")};
        }
    }
    static void BilingualChecks(){
        string raw=File.ReadAllText(Path.Combine(fixtures,"bilingual-model-response.json"));
        foreach(string age in Packs.Ages.Take(5)){
            var brief=new BilingualSettings{Age=age,Topic="Decide where to send bikes."}.Brief();
            var pair=BilingualLesson.Compile(brief,raw);
            Ok(age+" enters the model brief and both editions' age filters",Generation.Prompt(brief,Generation.BilingualStage).Contains("ages/level "+age)&&
                CurriculumFiles.ReadActivityJson(pair.English).meta.age==age&&CurriculumFiles.ReadActivityJson(pair.Arabic).meta.age==age);
        }
        var settings=new BilingualSettings{Age="13 to 15",Topic="Morning bike share",Domain="Systems Sciences",Model="fixture"};
        var d=settings.Brief();
        foreach(string provider in new[]{"OpenAI","Anthropic","LM Studio"}){
            d.provider=provider;
            string answer=Task.Run(()=>Generation.Request(d,Generation.BilingualStage,provider=="LM Studio"?null:"fixture",CancellationToken.None,new BilingualReply{Provider=provider,Raw=raw,Age=d.meta.age})).GetAwaiter().GetResult();
            Ok(provider+" structured transport fixture returns a validated bilingual lesson",answer==raw);
        }
        var repair=new BilingualReply{Provider=d.provider,Raw=raw,Age=d.meta.age,BreakFirst=true};
        var repaired=Task.Run(()=>Generation.Request(d,Generation.BilingualStage,null,CancellationToken.None,repair)).GetAwaiter().GetResult();
        Ok("An invalid rule gets one correction request with the validator's feedback",repair.Calls==2&&repaired==raw);
        var stuck=new BilingualReply{Provider=d.provider,Raw=raw,Age=d.meta.age,BreakAlways=true};
        Reject("A second invalid generation stops without publishing",()=>Task.Run(()=>Generation.Request(d,Generation.BilingualStage,null,CancellationToken.None,stuck)).GetAwaiter().GetResult());
        Ok("An invalid provider response cannot trigger an unbounded retry",stuck.Calls==2);
        var broken=(Dictionary<string,object>)Packs.Json.DeserializeObject(raw);
        var names=(Dictionary<string,object>)Packs.Json.DeserializeObject(raw);
        var sortData=(Dictionary<string,object>)names["sort"];
        var firstGroup=(Dictionary<string,object>)((object[])sortData["groups"])[0];var oldId=(string)firstGroup["id"];
        firstGroup["id"]="Group A";
        foreach(Dictionary<string,object> item in (object[])sortData["items"])if((string)item["group"]==oldId)item["group"]="Group A";
        var normalized=BilingualLesson.Compile(d,Packs.Json.Serialize(names));
        var normalPack=CurriculumFiles.ReadActivityJson(normalized.Arabic);var originalPack=CurriculumFiles.ReadActivityJson(BilingualLesson.Compile(d,raw).Arabic);
        Ok("Descriptive model group IDs map to valid pack IDs without changing sorting answers",
            InteractiveRule.From(normalPack,normalPack.lessons[0].activities[0]).Targets.SequenceEqual(InteractiveRule.From(originalPack,originalPack.lessons[0].activities[0]).Targets));
        var title=(Dictionary<string,object>)broken["title"];var ar=title["ar"];title["ar"]=title["en"];
        Reject("Missing translated content fails before import",()=>BilingualLesson.Compile(d,Packs.Json.Serialize(broken)));
        title["ar"]=ar;((Dictionary<string,object>)broken["predict"])["options"]=new[]{999,998};
        Reject("An impossible generated prediction fails before import",()=>BilingualLesson.Compile(d,Packs.Json.Serialize(broken)));
        d.meta.age="All learners";Reject("Generation requires a particular age group",()=>Generation.Prompt(d,Generation.BilingualStage));
        string folder=Path.Combine(run,"generated-bilingual");var store=new Store(folder);
        bool fail=false;int requests=0;
        var ui=new Studio(folder,content,(brief,n,key,token,s)=>{
            requests++;
            if(brief.meta.age!="13 to 15"||n!=Generation.BilingualStage||brief.topic!="Morning bike share")throw new Exception("Incorrect generation settings");
            return Task.FromResult(fail?"{}":raw);
        },p=>"fixture");
        Show(ui);Click(ui,"Generate with AI");Click(ui,"Bilingual interactive lesson");
        ByName<TextBox>(ui,"Interactive learning goal").Text=settings.Topic;
        ByName<ComboBox>(ui,"Learner age group").SelectedItem=settings.Age;ByName<ComboBox>(ui,"Interactive knowledge field").SelectedItem=settings.Domain;
        Click(ui,"Generate English and Arabic");WaitFor(ui,"Both editions are ready to preview.");
        var made=Draft.Read(Path.Combine(folder,"author-draft.json")).interactiveLesson;
        var english=CurriculumFiles.ReadActivityJson(made.English);var arabic=CurriculumFiles.ReadActivityJson(made.Arabic);
        var realEn=CurriculumFiles.ReadActivityFile(Path.Combine(content,"Examples","bike-share-en.json"));
        var realAr=CurriculumFiles.ReadActivityFile(Path.Combine(content,"Examples","bike-share-ar.json"));
        Ok("Both previews use the captured live model lesson before any import",!Directory.Exists(Path.Combine(folder,"Packs"))&&english.meta.id==realEn.meta.id&&arabic.meta.id==realAr.meta.id);
        ByName<ComboBox>(ui,"Preview edition").SelectedIndex=1;ByName<ComboBox>(ui,"Preview interaction").SelectedIndex=2;
        Ok("Arabic prediction renders in the author preview",Shows(ui,arabic.lessons[0].activities[2].text));
        fail=true;Click(ui,"Generate English and Arabic");WaitFor(ui,"Missing lesson.");
        Ok("Rejected regeneration retains the prior pair and leaves the library untouched",Draft.Read(Path.Combine(folder,"author-draft.json")).interactiveLesson.Arabic==made.Arabic&&!Directory.Exists(Path.Combine(folder,"Packs")));
        ui.Close();ui=new Studio(folder,content);Show(ui);Click(ui,"Generate with AI");Click(ui,"Bilingual interactive lesson");
        Click(ui,"Import both editions");Click(ui,"Import both editions");
        Click(ui,"Back to AI builder");Click(ui,"Preview and edit draft");Click(ui,"New draft");Click(ui,"Saved drafts");
        var archived=Find<Button>(ui).Select(b=>b.Content as string).First(n=>n!=null&&n.StartsWith(settings.Topic+" · "));
        Click(ui,archived);Click(ui,"Generate with AI");Click(ui,"Bilingual interactive lesson");
        Ok("Starting a new draft archives a bilingual-only lesson and restores its preview",Shows(ui,english.meta.title));
        ui.Close();
        Ok("Reopening and reimporting the saved pair makes exactly two local editions",Directory.GetFiles(Path.Combine(folder,"Packs"),"*.hiepack").Length==2&&requests==2);
        var conflict=Path.Combine(run,"bilingual-conflict");string library=Path.Combine(conflict,"Packs");Directory.CreateDirectory(library);
        var collision=CurriculumFiles.ReadActivityJson(made.Arabic);collision.meta.title+=" 2";
        Packs.Write(collision,Path.Combine(library,collision.meta.id+".1.hiepack"));
        Reject("Conflicting second edition is detected before either edition is imported",()=>made.Import(conflict,content));
        Ok("Conflicting import preserves the original library",Directory.GetFiles(library,"*.hiepack").Length==1);
        PlayGenerated(store,english);PlayGenerated(store,arabic);
        var reviewed=new BilingualLesson{English=File.ReadAllText(Path.Combine(content,"Examples","bike-share-en.json")),
            Arabic=File.ReadAllText(Path.Combine(content,"Examples","bike-share-ar.json"))};
        reviewed.Import(folder,content);
        Ok("Reviewed editions retain the generated lesson identities and original saved work",
            realEn.meta.edition==2&&realAr.meta.edition==2&&store.Read().For(english.Key(english.lessons.Single())).Finished&&store.Read().For(arabic.Key(arabic.lessons.Single())).Finished);
        PlayGenerated(store,realEn);PlayGenerated(store,realAr);
    }
    static void PlayGenerated(Store store,Pack p){
        bool ar=p.meta.language=="ar";Func<string,string,string> t=(en,arabic)=>ar?arabic:en;
        var course=new Course(Path.Combine(content,"systems.xml"));Func<Reader> open=()=>{var w=new Reader(course,store){Width=840,Height=810};Show(w);return w;};
        var r=open();var l=p.lessons.Single();var a=l.activities;
        ByName<ComboBox>(r,"Interface language").SelectedItem=t("English","العربية");ByName<ComboBox>(r,"Lesson language").SelectedItem=t("English","العربية");
        ByName<ComboBox>(r,"Browse by age or level").SelectedItem=t("13 to 15","١٣ إلى ١٥");Click(r,l.title);
        string check=t("Check my plan","تحقّق من خطّتي"),next=t("Next activity","النشاط التالي"),step=t("Run next step","نفّذ الخطوة التالية");
        var sort=InteractiveRule.From(p,a[0]);
        for(int i=0;i<sort.Items.Length;i++)ByName<ComboBox>(r,sort.Items[i]).SelectedIndex=sort.Targets[i];
        Click(r,check);Ok(p.meta.language+" solves the generated sort",Shows(r,sort.Success));Click(r,next);
        var allocation=InteractiveRule.From(p,a[1]);Click(r,check);Ok(p.meta.language+" receives the generated allocation hint",Shows(r,allocation.Retry));
        for(int i=0;i<allocation.Groups.Length;i++)for(int n=0;n<allocation.Targets[i];n++)Click(r,allocation.Groups[i]+" · "+t("Add one","أضف واحدًا"));
        Click(r,check);Ok(p.meta.language+" correct allocation uses every available bike",Shows(r,allocation.Success));Click(r,next);
        var predict=InteractiveRule.From(p,a[2]);int correct=predict.Start+predict.Changes.Sum(),wrong=predict.Options.First(v=>v!=correct);
        Click(r,Languages.Number(wrong,ar));Click(r,step);r.Close();r=open();Click(r,t("Continue lesson","تابع الدرس"));
        var saved=store.Read().For(p.Key(l)+"/predict").Interactive;
        Ok(p.meta.language+" restores its prediction and simulated step after closing",saved.Guess==wrong&&saved.Step==1);
        for(int i=1;i<predict.Changes.Length;i++)Click(r,step);Click(r,Languages.Number(correct,ar));
        Ok(p.meta.language+" corrects its first prediction from the observed count",Shows(r,predict.Success));
        Capture(r,Path.Combine(run,"generated-bikes-"+p.meta.language+".png"));
        Click(r,t("Finish lesson","إنهاء الدرس"));r.Close();
        Ok(p.meta.language+" completion persists offline",store.Read().For(p.Key(l)).Finished);
    }
}
