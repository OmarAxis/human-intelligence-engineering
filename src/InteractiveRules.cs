using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HumanIntelligence {
    // External JSON is bounded, declarative data. The persisted pack uses the same rule object.
    internal sealed class RuleObject {
        private readonly Dictionary<string,object> fields;
        private readonly string where;
        internal RuleObject(object value,string location){
            fields=value as Dictionary<string,object>;where=location;
            Packs.Require(fields!=null,"Expected an object at "+where+".");
        }
        internal void Only(params string[] names){
            foreach(string key in fields.Keys)Packs.Require(names.Contains(key),"Unknown field "+where+"."+key+".");
        }
        internal object Value(string key){
            object value;Packs.Require(fields.TryGetValue(key,out value)&&value!=null,"Missing "+where+"."+key+".");return value;
        }
        internal string Text(string key,int max=4000){
            string s=Value(key) as string;
            Packs.Require(!string.IsNullOrWhiteSpace(s)&&s.Length<=max,"Check the text at "+where+"."+key+".");return s;
        }
        internal string Id(string key){
            string s=Text(key,71);Packs.Require(s==s.Trim()&&Packs.Id(s),"Invalid identifier at "+where+"."+key+".");return s;
        }
        internal int Number(string key,int min,int max){return Number(Value(key),min,max,where+"."+key);}
        internal static int Number(object v,int min,int max,string label){
            Packs.Require(v is int&&(int)v>=min&&(int)v<=max,"Expected a whole number from "+min+" to "+max+" at "+label+".");return (int)v;
        }
        internal object[] List(string key,int min,int max){
            var values=Value(key) as object[];
            Packs.Require(values!=null&&values.Length>=min&&values.Length<=max,"Expected "+min+" to "+max+" entries at "+where+"."+key+".");return values;
        }
        internal IEnumerable<RuleObject> Objects(string key,int min,int max){
            return List(key,min,max).Select((v,i)=>new RuleObject(v,where+"."+key+"["+(i+1)+"]"));
        }
    }
    internal sealed class InteractiveRule {
        internal string Kind,Retry,Success,Unit;
        internal string[] Groups,Items;
        internal int[] Targets,Changes,Options;
        internal int Budget,Start;
        internal static InteractiveRule From(Pack p,Block b){
            string json;
            Packs.Require(!string.IsNullOrEmpty(b.source)&&p.sources.TryGetValue(b.source,out json),"Missing interactive rule for "+b.id+".");
            return Parse(p.sources[b.source]);
        }
        internal static InteractiveRule Parse(string json){
            Packs.Require(json!=null&&json.Length<=96000,"Interactive rule exceeds the size limit.");
            var root=new RuleObject(Packs.Json.DeserializeObject(json),"rule");
            var rule=new InteractiveRule{Kind=root.Text("kind",20),Retry=root.Text("retry"),Success=root.Text("success")};
            if(rule.Kind=="sort"||rule.Kind=="allocate"){
                bool allocation=rule.Kind=="allocate";
                if(allocation)root.Only("kind","groups","unit","budget","success","retry");
                else root.Only("kind","groups","items","success","retry");
                var groups=root.Objects("groups",2,8).ToArray();
                foreach(var g in groups)g.Only(allocation?new[]{"id","label","target"}:new[]{"id","label"});
                string[] ids=groups.Select(g=>g.Id("id")).ToArray();
                rule.Groups=groups.Select(g=>g.Text("label",120)).ToArray();
                Packs.Require(ids.Distinct().Count()==ids.Length&&rule.Groups.Distinct().Count()==groups.Length,"Give each group a distinct ID and label.");
                if(allocation){
                    rule.Unit=root.Text("unit",100);rule.Budget=root.Number("budget",1,60);
                    rule.Targets=groups.Select(g=>g.Number("target",0,rule.Budget)).ToArray();
                    Packs.Require(rule.Targets.Sum()==rule.Budget,"Allocation targets must total the budget.");
                }else{
                    var items=root.Objects("items",2,24).ToArray();foreach(var item in items)item.Only("label","group");
                    rule.Items=items.Select(x=>x.Text("label",300)).ToArray();
                    rule.Targets=items.Select(x=>Array.IndexOf(ids,x.Id("group"))).ToArray();
                    Packs.Require(rule.Targets.All(n=>n>=0)&&rule.Items.Distinct().Count()==items.Length,"Check each item's label and destination group.");
                }
            }else{
                Packs.Require(rule.Kind=="predict","Unknown interactive kind. Choose sort, allocate or predict.");
                root.Only("kind","unit","start","steps","options","success","retry");rule.Unit=root.Text("unit",100);
                rule.Start=root.Number("start",0,10000);
                var steps=root.Objects("steps",1,12).ToArray();foreach(var step in steps)step.Only("label","change");
                rule.Items=steps.Select(x=>x.Text("label",150)).ToArray();rule.Changes=steps.Select(x=>x.Number("change",-10000,10000)).ToArray();
                rule.Options=root.List("options",2,8).Select(v=>RuleObject.Number(v,0,10000,"rule.options")).ToArray();
                int count=rule.Start;
                foreach(int change in rule.Changes){count+=change;Packs.Require(count>=0&&count<=10000,"Every prediction step must leave a count between 0 and 10000.");}
                Packs.Require(rule.Options.Distinct().Count()==rule.Options.Length&&rule.Options.Contains(count),"Prediction options must be distinct and include the final count.");
            }
            return rule;
        }
        internal static string Sample(bool ar){
            return Packs.Json.Serialize(new {kind="sort",groups=new[]{new{id="observed",label=ar?"ملاحظة":"Observation"},new{id="forecast",label=ar?"توقّع":"Prediction"}},
                items=new[]{new{label=ar?"وصل زائران.":"Two visitors arrived.",group="observed"},new{label=ar?"سيصل ثلاثة آخرون.":"Three more will arrive.",group="forecast"}},
                retry=ar?"ميّز ما حدث بالفعل عمّا قد يحدث.":"Look for what happened and what might happen.",
                success=ar?"فصلت الملاحظات عن التوقّعات.":"You separated observations from predictions."});
        }
    }
    public static class CurriculumFiles {
        private static object Canonical(object obj){
            var map=obj as Dictionary<string,object>;
            if(map!=null)return new SortedDictionary<string,object>(map.ToDictionary(x=>x.Key,x=>Canonical(x.Value)),StringComparer.Ordinal);
            var list=obj as object[];return list==null?obj:list.Select(Canonical).ToArray();
        }
        internal static Pack ReadActivityFile(string file){
            string json;
            using(var stream=File.OpenRead(file)){
                Packs.Require(stream.Length<=1000000,"Activity JSON must fit in 1 MB.");
                using(var reader=new StreamReader(stream,new UTF8Encoding(false,true)))json=reader.ReadToEnd();
            }
            return ReadActivityJson(json);
        }
        internal static Pack ReadActivityJson(string json){
            Packs.Require(json!=null&&Encoding.UTF8.GetByteCount(json)<=1000000,"Activity JSON must fit in 1 MB.");
            var root=new RuleObject(Packs.Json.DeserializeObject(json),"curriculum");
            root.Only("format","id","edition","title","language","age","domain","lessons");
            Packs.Require(root.Text("format")=="hie.interactive/1","Expected curriculum format hie.interactive/1.");
            var pack=new Pack();pack.meta=new Manifest{id=root.Id("id"),edition=root.Number("edition",1,int.MaxValue),minimumReader=6,
                title=root.Text("title",200),domain=root.Text("domain",100),age=root.Text("age",80),language=root.Text("language",16)};
            Packs.Require(Packs.Ages.Contains(pack.meta.age)&&(pack.meta.language=="en"||pack.meta.language=="ar"),"Choose a supported age and an English or Arabic edition.");
            foreach(var unit in root.Objects("lessons",1,40)){
                unit.Only("id","title","objective","activities");
                var lesson=new UnitLesson{id=unit.Id("id"),title=unit.Text("title",200),objective=unit.Text("objective"),level=pack.meta.age};
                foreach(var entry in unit.Objects("activities",1,40)){
                    entry.Only("id","prompt","rule");
                    var key="interaction-"+pack.lessons.Count+"-"+lesson.activities.Count;
                    var block=new Block{id=entry.Id("id"),text=entry.Text("prompt"),type="interactive",source=key};
                    pack.sources.Add(key,Packs.Json.Serialize(Canonical(entry.Value("rule"))));lesson.activities.Add(block);
                }
                pack.lessons.Add(lesson);
            }
            Packs.Validate(pack);return pack;
        }
        public static string Install(string file,string learningFolder,string contentFolder){
            string library=Path.Combine(learningFolder,"Packs"),bundled=Path.Combine(contentFolder,"Packs");
            if(!string.Equals(Path.GetExtension(file),".json",StringComparison.OrdinalIgnoreCase))return Packs.Install(file,library,bundled);
            var pack=ReadActivityFile(file);Directory.CreateDirectory(learningFolder);
            string tmp=Path.Combine(learningFolder,Guid.NewGuid().ToString("N")+".hiepack");
            try{Packs.Write(pack,tmp);return Packs.Install(tmp,library,bundled);}
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
