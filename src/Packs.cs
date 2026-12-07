using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HumanIntelligence {
    public class Manifest {
        public int format=1, edition=1, minimumReader=1;
        public string id="unit-"+Guid.NewGuid().ToString("N"), title="", domain="Thinking Sciences", language="en", age="All learners";
        public Dictionary<string,string> hashes=new Dictionary<string,string>();
    }
    public class Block {
        public string id, type, text, feedback="", hint="", source="", asset="";
        public string[] choices=new string[0];
        public int answer=-1;
    }
    public class UnitLesson {
        public string id,title,objective="",level="";
        public List<Block> activities=new List<Block>();
    }
    public class Pack {
        public Manifest meta=new Manifest();
        public List<UnitLesson> lessons=new List<UnitLesson>();
        public Dictionary<string,string> sources=new Dictionary<string,string>();
        [ScriptIgnore] public Dictionary<string,byte[]> assets=new Dictionary<string,byte[]>();
        public string Key(UnitLesson l){return meta.id+"/"+meta.edition+"/"+l.id;}
    }
    public static class Packs {
        public static readonly string[] Domains={"Thinking Sciences","Systems Sciences","Decision Sciences","Fundamental Sciences","Human Sciences","Innovation and Futures"};
        public static readonly string[] Ages={"5 to 8","9 to 12","13 to 15","16 to 18","University and adult","All learners"};
        public static JavaScriptSerializer Json {get{return new JavaScriptSerializer{MaxJsonLength=8000000,RecursionLimit=48};}}
        public static void Require(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
        public static bool Id(string s){return s!=null&&Regex.IsMatch(s,@"^[a-z0-9][a-z0-9_-]{0,70}$");}
        public static void Validate(Pack p){
            Require(p!=null&&p.meta!=null,"Missing curriculum manifest.");
            var m=p.meta;
            Require(m.format==1&&m.minimumReader>=1&&m.minimumReader<=6,"This pack requires another reader version.");
            Require(Id(m.id)&&m.id!="systems.water"&&m.edition>0,"Invalid pack ID or edition.");
            Require(!string.IsNullOrWhiteSpace(m.title)&&Domains.Contains(m.domain)&&!string.IsNullOrWhiteSpace(m.age),"Choose a title, a field and an age range.");
            Require(p.lessons!=null&&p.lessons.Count>0&&p.lessons.Count<=120,"A pack needs 1 to 120 lessons.");
            Require(p.sources!=null&&p.assets!=null,"Missing source or asset table.");
            var checkedAudio=new HashSet<string>();
            var lessonIds=new HashSet<string>();
            foreach(var l in p.lessons){
                Require(l!=null&&Id(l.id)&&lessonIds.Add(l.id)&&!string.IsNullOrWhiteSpace(l.title),"Lesson titles and unique IDs are required.");
                Require(l.activities!=null&&l.activities.Count>0&&l.activities.Count<=150,"Add at least one activity to "+l.title+".");
                var ids=new HashSet<string>();
                foreach(var a in l.activities){
                    Require(a!=null&&Id(a.id)&&ids.Add(a.id),"Duplicate or missing activity ID in "+l.title+".");
                    if((a.type=="tickets"||a.type=="brushes")&&checkedAudio.Add(a.type)){
                        bool tickets=a.type=="tickets";
                        Require(m.minimumReader >= (tickets?3:4),"The activity needs a newer reader declaration.");
                        NarratedBoard.ValidateAudio(p,tickets?TicketLines.Stages:PaintTent.Stages);
                    }
                    if(a.type=="interactive"){
                        Require(m.minimumReader>=6,"Interactive rules require reader version 6.");
                        InteractiveRule.From(p,a);
                    }
                    if(a.type=="station"){
                        Require(m.minimumReader>=5,"Fair stations require reader version 5.");
                        StationPlan.Read(p,a);
                    }
                    string at=l.title+" / "+a.id;
                    Require(new[]{"read","example","choice","reflect","flow","pump","shadow","tickets","brushes","station","interactive"}.Contains(a.type),"Unsupported activity in "+at+".");
                    Require(!string.IsNullOrWhiteSpace(a.text)&&a.text.Length<=64000,"Add the activity text in "+at+".");
                    if(a.type=="choice")Require(a.choices!=null&&a.choices.Length>=2&&a.choices.Length<=12&&a.choices.All(c=>!string.IsNullOrWhiteSpace(c))&&a.answer>=0&&a.answer<a.choices.Length&&!string.IsNullOrWhiteSpace(a.feedback),"Check choices, answer number and feedback in "+at+".");
                    Require(string.IsNullOrEmpty(a.source)||p.sources.ContainsKey(a.source),"Unknown source in "+at+".");
                    Require(string.IsNullOrEmpty(a.asset)||(p.assets.ContainsKey(a.asset)&&!a.asset.EndsWith(".wav")),"Missing illustration in "+at+".");
                }
            }
        }
        static string Hash(byte[] b){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
        static byte[] Bytes(string s){return new UTF8Encoding(false).GetBytes(s);}
        public static byte[] ReadEntry(ZipArchiveEntry e,int limit){
            Require(e!=null&&e.Length<=limit,"Missing or oversized document entry.");
            using(var r=e.Open())using(var dest=new MemoryStream()){
                byte[] buf=new byte[16384];int n;
                while((n=r.Read(buf,0,buf.Length))>0){Require(dest.Length+n<=limit,"Document exceeds the import limit.");dest.Write(buf,0,n);}
                return dest.ToArray();
            }
        }
        static bool AssetName(string name){return Regex.IsMatch(name,@"^assets/[a-zA-Z0-9_-]{1,70}\.(png|jpg|wav)$");}
        internal static void SetMinimumReader(Pack p){
            if(p.lessons==null)return;
            foreach(var a in p.lessons.Where(l=>l!=null&&l.activities!=null).SelectMany(l=>l.activities).Where(a=>a!=null)){
                int required=a.type=="interactive"?6:a.type=="station"?5:a.type=="brushes"?4:a.type=="tickets"?3:a.type=="shadow"?2:1;
                p.meta.minimumReader=Math.Max(p.meta.minimumReader,required);
            }
        }
        public static void Write(Pack p,string path){
            SetMinimumReader(p);
            Validate(p);var files=new SortedDictionary<string,byte[]>(StringComparer.Ordinal);
            files["lessons.json"]=Bytes(Json.Serialize(p.lessons));files["sources.json"]=Bytes(Json.Serialize(p.sources));
            foreach(var a in p.assets){Require(AssetName(a.Key),"Unsupported asset name.");files.Add(a.Key,a.Value);}
            p.meta.hashes=files.ToDictionary(x=>x.Key,x=>Hash(x.Value));
            files["manifest.json"]=Bytes(Json.Serialize(p.meta));
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create))foreach(var f in files){using(var s=zip.CreateEntry(f.Key).Open())s.Write(f.Value,0,f.Value.Length);}
                Read(tmp);
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        public static Pack Read(string path){
            Require(new FileInfo(path).Length<=25000000,"Pack exceeds the import limit.");
            var p=new Pack();var f=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            using(var z=ZipFile.OpenRead(path)){
                Require(z.Entries.Count<=80,"Too many items in pack.");
                long total=0;
                foreach(var e in z.Entries){
                    string n=e.FullName;
                    Require(n=="manifest.json"||n=="lessons.json"||n=="sources.json"||AssetName(n),"Unsupported pack entry: "+n);
                    Require(!f.ContainsKey(n)&&(total+=e.Length)<=24000000,"Duplicate entry or pack too large.");
                    f[n]=ReadEntry(e,8000000);
                }
            }
            Require(f.ContainsKey("manifest.json")&&f.ContainsKey("lessons.json"),"Missing manifest or lessons.");
            string manifest=Encoding.UTF8.GetString(f["manifest.json"]);
            var fields=Json.Deserialize<Dictionary<string,object>>(manifest);
            Require(fields!=null&&new[]{"id","edition","format","minimumReader","title","domain","age","language","hashes"}.All(fields.ContainsKey),"Manifest is missing required fields.");
            p.meta=Json.Deserialize<Manifest>(manifest);f.Remove("manifest.json");
            Require(p.meta!=null&&p.meta.hashes!=null&&p.meta.hashes.Count==f.Count,"Invalid file inventory.");
            foreach(var item in f){string h;Require(p.meta.hashes.TryGetValue(item.Key,out h)&&h==Hash(item.Value),"File checksum failed: "+item.Key);}
            p.lessons=Json.Deserialize<List<UnitLesson>>(Encoding.UTF8.GetString(f["lessons.json"]));
            if(f.ContainsKey("sources.json"))p.sources=Json.Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(f["sources.json"]));
            p.assets=f.Where(x=>AssetName(x.Key)).ToDictionary(x=>x.Key,x=>x.Value);
            Validate(p);return p;
        }
        internal static void CheckEdition(Pack existing,Pack incoming){
            var a=existing.meta;var b=incoming.meta;
            bool same=a.format==b.format&&a.minimumReader==b.minimumReader&&a.title==b.title&&a.age==b.age&&a.language==b.language&&a.domain==b.domain&&a.hashes.Count==b.hashes.Count&&a.hashes.All(x=>b.hashes.ContainsKey(x.Key)&&b.hashes[x.Key]==x.Value);
            Require(same,"This edition already exists with different content. Publish a new edition.");
        }
        public static string Install(string file,string folder,string bundledFolder=null){
            Directory.CreateDirectory(folder);
            string tmp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".pending");
            try{
                Require(new FileInfo(file).Length<=25000000,"Pack exceeds the import limit.");
                File.Copy(file,tmp);var p=Read(tmp);
                string target=Path.Combine(folder,p.meta.id+"."+p.meta.edition+".hiepack");
                if(bundledFolder!=null&&Directory.Exists(bundledFolder)){
                    foreach(var builtIn in Directory.GetFiles(bundledFolder,"*.hiepack")){
                        var original=Read(builtIn);
                        if(original.meta.id==p.meta.id&&original.meta.edition==p.meta.edition){CheckEdition(original,p);return builtIn;}
                    }
                }
                if(!File.Exists(target)){
                    try{File.Move(tmp,target);return target;}catch(IOException){if(!File.Exists(target))throw;}
                }
                CheckEdition(Read(target),p);
                return target;
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
