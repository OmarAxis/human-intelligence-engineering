using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace HumanIntelligence {
    public class SourceDraft {
        public string Title,Outline,Warning="";
        public Dictionary<string,string> Passages=new Dictionary<string,string>();
    }
    public static class Outline {
        // Keep multiline provider output inside its original field, even when a line resembles an outline tag.
        static string Encode(string text){
            text=text??"";
            return text.Contains("\n")||text.Contains("\r")||text.StartsWith("@json ",StringComparison.Ordinal)?"@json "+Packs.Json.Serialize(text):text;
        }
        static string Decode(string text){return text.StartsWith("@json \"",StringComparison.Ordinal)?Packs.Json.Deserialize<string>(text.Substring(6)):text;}
        public const string Help="Lesson: title\nObjective: what you can do\nRead: explanation\nExample: worked example\nAsk: question\nOption: first choice\nOption: second choice\nAnswer: 2\nFeedback: explanation\nReflect: apply the idea\nShadow: design a comparison with card height and lamp distance";
        public static bool Tagged(string line){string key=line.Split(':')[0].ToLowerInvariant();return line.Contains(":")&&new[]{"lesson","objective","read","example","ask","option","answer","feedback","reflect","source","hint","level","flow","pump","shadow","tickets","brushes","station","interactive","image"}.Contains(key);}
        public static List<UnitLesson> Parse(string outline){
            var lessons=new List<UnitLesson>(); UnitLesson lesson=null; Block block=null;
            foreach(string raw in (outline??"").Replace("\r","").Split('\n')){
                var line=raw.Trim();if(line.Length==0)continue;
                int sep=line.IndexOf(':');var tag=Tagged(line)?line.Substring(0,sep).Trim().ToLowerInvariant():""; string val=tag==""?line:Decode(line.Substring(sep+1).Trim());
                if(tag=="lesson"||lesson==null){
                    lesson=new UnitLesson{id="lesson-"+(lessons.Count+1),title=tag=="lesson"?val:"New lesson"};
                    lessons.Add(lesson);block=null;if(tag=="lesson")continue;
                }
                if(tag=="objective"){lesson.objective=val;continue;}if(tag=="level"){lesson.level=val;continue;}
                if(tag=="option"||tag=="answer"||tag=="feedback"||tag=="hint"||tag=="source"||tag=="image"){
                    Packs.Require(block!=null,"Move "+tag+" below an activity.");
                    if(tag=="option"||tag=="answer")Packs.Require(block.type=="choice","Place choices and answers below an Ask line.");
                    if(tag=="option")block.choices=block.choices.Concat(new[]{val}).ToArray();
                    if(tag=="answer"){int n;block.answer=int.TryParse(val,out n)?n-1:-1;}
                    if(tag=="feedback")block.feedback=val;if(tag=="hint")block.hint=val;
                    if(tag=="source")block.source=val;if(tag=="image")block.asset=val;
                    continue;
                }
                if(tag==""&&block!=null){block.text+="\n"+val;continue;}
                block=new Block{id="a-"+(lesson.activities.Count+1),type=tag=="ask"?"choice":tag=="reflect"?"reflect":tag=="example"?"example":tag=="flow"?"flow":tag=="pump"?"pump":tag=="interactive"?"interactive":tag=="station"?"station":tag=="brushes"?"brushes":tag=="tickets"?"tickets":tag=="shadow"?"shadow":"read",text=val};
                lesson.activities.Add(block);
            }
            return lessons;
        }
        public static string Print(IEnumerable<UnitLesson> lessons){
            var s=new StringBuilder();
            foreach(var l in lessons){
                s.AppendLine("Lesson: "+Encode(l.title));
                if(!string.IsNullOrEmpty(l.level))s.AppendLine("Level: "+Encode(l.level));
                if(!string.IsNullOrEmpty(l.objective))s.AppendLine("Objective: "+Encode(l.objective));
                foreach(var a in l.activities){
                    string label=a.type=="choice"?"Ask":a.type=="read"?"Read":a.type=="example"?"Example":a.type=="flow"?"Flow":a.type=="pump"?"Pump":a.type=="interactive"?"Interactive":a.type=="station"?"Station":a.type=="brushes"?"Brushes":a.type=="tickets"?"Tickets":a.type=="shadow"?"Shadow":"Reflect";
                    s.AppendLine(label+": "+Encode(a.text));
                    if(a.type=="choice"){foreach(var c in a.choices)s.AppendLine("Option: "+Encode(c));s.AppendLine("Answer: "+(a.answer+1));}
                    foreach(var pair in new[]{new[]{ "Feedback",a.feedback},new[]{"Hint",a.hint},new[]{"Source",a.source},new[]{"Image",a.asset}})
                        if(!string.IsNullOrWhiteSpace(pair[1]))s.AppendLine(pair[0]+": "+Encode(pair[1]));
                }
                s.AppendLine();
            }return s.ToString();
        }
    }
    public static class Documents {
        static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        public static SourceDraft Import(string path){
            Packs.Require(new FileInfo(path).Length<32000000,"Choose a document under 32 MB.");
            string ext=Path.GetExtension(path).ToLowerInvariant();
            if(ext==".pdf")return PdfDocument.Import(path);
            Packs.Require(ext==".docx","Choose a .docx or text-based .pdf.");
            var draft=new SourceDraft{Title=Path.GetFileNameWithoutExtension(path)};
            var s=new StringBuilder();bool hasLesson=false;int n=0;
            using(var z=ZipFile.OpenRead(path)){
                var bytes=Packs.ReadEntry(z.GetEntry("word/document.xml"),8000000);
                XDocument doc;
                using(var ms=new MemoryStream(bytes))using(var xr=XmlReader.Create(ms,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000}))doc=XDocument.Load(xr);
                foreach(var p in doc.Descendants(W+"p")){
                    var value=string.Concat(p.Descendants(W+"t").Select(t=>t.Value)).Trim();
                    if(value=="")continue;
                    string id="paragraph-"+(++n);draft.Passages[id]=value;
                    string style=(string)p.Descendants(W+"pStyle").Select(v=>v.Attribute(W+"val")).FirstOrDefault()??"";
                    if(value.StartsWith("Lesson:",StringComparison.OrdinalIgnoreCase)){s.AppendLine(value);hasLesson=true;continue;}
                    if(!Outline.Tagged(value)&&style.StartsWith("Heading",StringComparison.OrdinalIgnoreCase)){
                        s.AppendLine("Lesson: "+value);hasLesson=true;continue;
                    }
                    if(!hasLesson){s.AppendLine("Lesson: "+draft.Title);hasLesson=true;}
                    bool tagged=Outline.Tagged(value);s.AppendLine(tagged?value:"Read: "+value);
                    if(!tagged||new[]{"Read:","Example:","Ask:","Reflect:","Pump:","Flow:","Shadow:","Tickets:","Brushes:","Station:","Interactive:"}.Any(x=>value.StartsWith(x,StringComparison.OrdinalIgnoreCase)))s.AppendLine("Source: "+id);
                }
                if(doc.Descendants(W+"drawing").Any()||doc.Descendants(W+"tbl").Any())draft.Warning="This document contains graphics or tables. Check their meaning and reading order in the original.";
            }
            Packs.Require(n>0,"No readable paragraphs were found.");draft.Outline=s.ToString();return draft;
        }
    }
    internal static class PdfDocument {
        const string D="pdfium.dll";
        [DllImport(D)]static extern void FPDF_InitLibrary();
        [DllImport(D)]static extern void FPDF_DestroyLibrary();
        [DllImport(D)]static extern IntPtr FPDF_LoadMemDocument(IntPtr data,int size,IntPtr password);
        [DllImport(D)]static extern void FPDF_CloseDocument(IntPtr doc);
        [DllImport(D)]static extern int FPDF_GetPageCount(IntPtr doc);
        [DllImport(D)]static extern IntPtr FPDF_LoadPage(IntPtr doc,int index);
        [DllImport(D)]static extern void FPDF_ClosePage(IntPtr p);
        [DllImport(D)]static extern IntPtr FPDFText_LoadPage(IntPtr p);
        [DllImport(D)]static extern void FPDFText_ClosePage(IntPtr p);
        [DllImport(D)]static extern int FPDFText_CountChars(IntPtr p);
        [DllImport(D)]static extern int FPDFText_GetText(IntPtr p,int start,int count,IntPtr output);
        static readonly object mutex=new object();
        internal static SourceDraft Import(string path){
            lock(mutex){
                var data=File.ReadAllBytes(path);var pin=GCHandle.Alloc(data,GCHandleType.Pinned);
                IntPtr doc=IntPtr.Zero;
                try {
                    FPDF_InitLibrary();doc=FPDF_LoadMemDocument(pin.AddrOfPinnedObject(),data.Length,IntPtr.Zero);
                    Packs.Require(doc!=IntPtr.Zero,"This PDF is encrypted or unreadable. Export an unlocked text PDF.");
                    int count=FPDF_GetPageCount(doc);Packs.Require(count>0&&count<=300,"Import up to 300 pages at a time.");
                    var d=new SourceDraft{Title=Path.GetFileNameWithoutExtension(path)};var s=new StringBuilder();
                    var blank=new List<int>();
                    for(int i=0;i<count;i++){
                        string text=Page(doc,i);
                        if(text.Length==0){blank.Add(i+1);continue;}
                        string id="page-"+(i+1);d.Passages[id]=text;
                        s.AppendLine("Lesson: Page "+(i+1));s.AppendLine("Read: "+text.Replace("\r","").Replace("\n"," "));s.AppendLine("Source: "+id);
                        Packs.Require(s.Length<=1000000,"Split this PDF into smaller sections before importing.");
                    }
                    Packs.Require(d.Passages.Count>0,"This PDF has no extractable text. Use a searchable PDF, a Word document or paste text.");
                    d.Warning="Check reading order and diagrams against the original PDF."+(blank.Count>0?" Pages without text: "+string.Join(", ",blank)+".":"");
                    d.Outline=s.ToString();return d;
                }finally{if(doc!=IntPtr.Zero)FPDF_CloseDocument(doc);FPDF_DestroyLibrary();pin.Free();}
            }
        }
        static string Page(IntPtr doc,int index){
            IntPtr p=FPDF_LoadPage(doc,index),t=IntPtr.Zero,b=IntPtr.Zero;
            try{
                Packs.Require(p!=IntPtr.Zero,"Cannot open PDF page "+(index+1));t=FPDFText_LoadPage(p);
                if(t==IntPtr.Zero)return "";int n=FPDFText_CountChars(t);if(n<=0)return "";
                Packs.Require(n<=120000,"Split oversized page "+(index+1));b=Marshal.AllocHGlobal((n+1)*2);
                int read=FPDFText_GetText(t,0,n,b);return read<=1?"":Marshal.PtrToStringUni(b,read-1).Replace("\0","").Trim();
            }finally{if(b!=IntPtr.Zero)Marshal.FreeHGlobal(b);if(t!=IntPtr.Zero)FPDFText_ClosePage(t);if(p!=IntPtr.Zero)FPDF_ClosePage(p);}
        }
    }
}
