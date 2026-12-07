using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace HumanIntelligence {
    public sealed class BilingualSettings {
        public string Topic="",Age="",Domain="Thinking Sciences",Provider="OpenAI",Model="";
        public Draft Brief(){
            return new Draft{topic=Topic,provider=Provider,model=Model,meta=new Manifest{age=Age,domain=Domain}};
        }
    }
    public static partial class Generation {
        public const int BilingualStage=6;
        static readonly HttpClient LocalClient=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false}){Timeout=TimeSpan.FromMinutes(6)};
        static object BilingualSchema(){
            var s=Field("string");var i=Field("integer");var pair=Record("en",s,"ar",s);
            return Record("title",pair,"objective",pair,
                "sort",Record("prompt",pair,"groups",ArrayOf(Record("id",s,"label",pair)),
                    "items",ArrayOf(Record("label",pair,"group",s)),"retry",pair,"success",pair),
                "allocate",Record("prompt",pair,"unit",pair,"budget",i,"groups",ArrayOf(Record("id",s,"label",pair,"target",i)),
                    "retry",pair,"success",pair),
                "predict",Record("prompt",pair,"unit",pair,"start",i,"steps",ArrayOf(Record("label",pair,"change",i)),
                    "options",ArrayOf(i),"retry",pair,"success",pair));
        }
        static string BilingualPrompt(Draft d){
            Packs.Require(Packs.Ages.Take(5).Contains(d.meta.age)&&Packs.Domains.Contains(d.meta.domain),"Choose a specific age group and knowledge field.");
            Packs.Require(!string.IsNullOrWhiteSpace(d.topic)&&d.topic.Length<=4000,"Enter a learning goal of up to 4,000 characters.");
            string challenge;
            switch(d.meta.age){
                case "5 to 8": challenge="Use familiar objects, small counts, and one short instruction at a time. Let a child act on visible clues.";break;
                case "9 to 12": challenge="Use concrete evidence and simple whole-number changes. Ask the learner to explain a pattern in their own words.";break;
                case "13 to 15": challenge="Distinguish observations from model assumptions. Use a constraint the learner must infer and connect the final count to a decision.";break;
                case "16 to 18": challenge="Use a realistic trade-off under limited resources. Have the learner justify a decision and identify one limitation of the model.";break;
                default: challenge="Use a practical workplace or community decision with explicit assumptions and a meaningful resource constraint.";break;
            }
            return "Design ONE hands-on lesson for ages/level "+d.meta.age+" in "+d.meta.domain+". Topic: "+d.topic+
                "\nLearning challenge: "+challenge+" Use natural English and Modern Standard Arabic for each paired text. Match the reading level, vocabulary, numbers and decisions to this specific learner. Explain the reason for each decision in the feedback. "+
                "Use one coherent scenario. Use a short title and a measurable objective. Sort: 2 distinct groups with short lowercase ASCII IDs; 3 distinct items with exact destination IDs; clearly distinguish the groups. "+
                "Allocate: 2 or 3 groups with distinct IDs, positive integer targets totaling the budget (1 to 60). Give enough clues in BOTH prompts to uniquely deduce each target. "+
                "Predict: a starting count, 2 or 3 signed changes and 3 distinct integer options including the computed final count. Keep every count between 0 and 10000. Step labels describe the direction and amount. "+
                "Make retry a hint and success an explanation. Keep each localized field to one short sentence. Use exact quantities and the same answer conditions in both languages. Output the structured data only.";
        }
        static object LocalPayload(Draft d,string system,string prompt,object schema){
            return Obj("model",d.model,"messages",new[]{Obj("role","system","content",system),Obj("role","user","content",prompt)},
                "stream",false,"reasoning_effort","none","temperature",0.3,"max_tokens",2800,"response_format",Obj("type","json_schema",
                "json_schema",Obj("name","bilingual_lesson","strict",true,"schema",schema)));
        }
    }
    public sealed class BilingualLesson {
        public string English,Arabic;
        static readonly string[] Kinds={"sort","allocate","predict"};
        static readonly string[] Localized={"title","objective","prompt","unit","label","retry","success"};
        static object Translate(object value,string key,string lang){
            var map=value as Dictionary<string,object>;
            if(Localized.Contains(key)){
                var pair=new RuleObject(value,key);pair.Only("en","ar");
                string en=pair.Text("en"),ar=pair.Text("ar");
                Packs.Require(Regex.IsMatch(en,"[A-Za-z]")&&Regex.IsMatch(ar,@"[\u0621-\u064a]")&&en!=ar,"Supply English and Arabic wording for "+key+".");
                return lang=="en"?en:ar;
            }
            if(map!=null)return map.ToDictionary(p=>p.Key,p=>Translate(p.Value,p.Key,lang));
            var list=value as object[];return list==null?value:list.Select(v=>Translate(v,key,lang)).ToArray();
        }
        static void NormalizeGroupIds(Dictionary<string,object> fields,string kind){
            if(kind=="predict")return;
            var rule=new RuleObject(fields,kind);
            var groups=rule.List("groups",2,8).Select(g=>new RuleObject(g,"group")).ToArray();
            var ids=groups.Select(g=>g.Text("id",150)).ToArray();
            if(ids.All(id=>Packs.Id(id)&&id==id.Trim()))return;
            var links=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<ids.Length;i++){
                string key=ids[i].Trim();Packs.Require(!links.ContainsKey(key),"Generated group names must be distinct.");
                links.Add(key,"group-"+(i+1));
            }
            foreach(var entry in rule.List("groups",2,8)){
                var g=(Dictionary<string,object>)entry;g["id"]=links[((string)g["id"]).Trim()];
            }
            if(kind=="sort")foreach(var entry in rule.List("items",2,24)){
                string original=new RuleObject(entry,"item").Text("group",150).Trim(),destination;
                Packs.Require(links.TryGetValue(original,out destination),"A generated sorting item has no matching group.");
                ((Dictionary<string,object>)entry)["group"]=destination;
            }
        }
        public static BilingualLesson Compile(Draft brief,string response){
            Packs.Require(Packs.Ages.Take(5).Contains(brief.meta.age)&&Packs.Domains.Contains(brief.meta.domain),"Choose an age group and field.");
            Packs.Require(response!=null&&response.Length<=200000,"The generated lesson exceeds the size limit.");
            object decoded=Packs.Json.DeserializeObject(response);
            var root=new RuleObject(decoded,"lesson");root.Only("title","objective","sort","allocate","predict");
            string id;
            using(var sha=SHA256.Create()){
                var bytes=Encoding.UTF8.GetBytes(Packs.Json.Serialize(new[]{brief.meta.age,brief.meta.domain,response}));
                id="ai-"+BitConverter.ToString(sha.ComputeHash(bytes),0,12).Replace("-","").ToLowerInvariant();
            }
            var pair=new BilingualLesson();
            foreach(string lang in new[]{"en","ar"}){
                var data=new RuleObject(Translate(decoded,"",lang),"lesson");
                var activities=new List<object>();
                foreach(string kind in Kinds){
                    var fields=data.Value(kind) as Dictionary<string,object>;
                    Packs.Require(fields!=null&&!fields.ContainsKey("kind"),"Expected generated fields for "+kind+".");
                    string prompt=new RuleObject(fields,kind).Text("prompt");
                    NormalizeGroupIds(fields,kind);fields.Remove("prompt");fields.Add("kind",kind);
                    activities.Add(new{id=kind,prompt=prompt,rule=fields});
                }
                string title=data.Text("title",200);
                string json=Packs.Json.Serialize(new{format="hie.interactive/1",id=id+"-"+lang,edition=1,language=lang,
                    age=brief.meta.age,domain=brief.meta.domain,title=title,lessons=new[]{new{id="lesson",title=title,objective=data.Text("objective"),activities=activities}}});
                CurriculumFiles.ReadActivityJson(json);
                if(lang=="en")pair.English=json;else pair.Arabic=json;
            }
            return pair;
        }
        public void Import(string learning,string content){
            var packs=new[]{CurriculumFiles.ReadActivityJson(English),CurriculumFiles.ReadActivityJson(Arabic)};
            string library=Path.Combine(learning,"Packs"),bundled=Path.Combine(content,"Packs");
            string staging=Path.Combine(learning,"incoming-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            try{
                // Preflight both editions before making either available. A retry after an IO interruption reuses any completed installation.
                var paths=new List<string>();
                foreach(var pack in packs){
                    string file=pack.meta.id+"."+pack.meta.edition+".hiepack",path=Path.Combine(staging,file);
                    Packs.Write(pack,path);
                    string existing=Path.Combine(library,file);
                    if(File.Exists(existing))Packs.CheckEdition(Packs.Read(existing),pack);
                    paths.Add(Packs.Install(path,Path.Combine(staging,"checked"),bundled));
                }
                foreach(string path in paths)Packs.Install(path,library,bundled);
            }finally{Directory.Delete(staging,true);}
        }
    }
}
