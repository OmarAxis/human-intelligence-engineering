using System;
using System.IO;
using System.Threading;
using HumanIntelligence;

// Opt-in integration check. The only source sent is the original example below.
internal static class LiveChecks {
    static int Main(string[] args){
        bool complete=true;
        string trial=Path.Combine(args[0],"two-ages-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
        Directory.CreateDirectory(trial);
        Console.WriteLine("Trial evidence: "+trial);
        foreach(var provider in new[]{"OpenAI","Anthropic"}){
            string key=Vault.Get(provider);
            if(string.IsNullOrWhiteSpace(key)){Console.WriteLine(provider+": no configured API credential.");complete=false;continue;}
            try{
                foreach(var age in new[]{"9 to 12","16 to 18"}){
                    string label=provider+"-"+age.Replace(" to ","-");
                    var d=new Draft{provider=provider,model=provider=="OpenAI"?"gpt-5.4-mini":"claude-haiku-5-5",topic="What evidence would change your mind? Use a seedling comparison, then transfer the reasoning to another setting.",prior="Can compare quantities and describe an observation.",selectedSources="seed"};
                    d.meta.id="evidence-"+label.ToLowerInvariant();d.meta.title="What evidence would change your mind?";d.meta.domain="Thinking Sciences";d.meta.age=age;
                    d.sources.Add("seed","Two plants received different amounts of water and sunlight. Those observations alone cannot distinguish the effects of light and water.");
                    for(int i=0;i<Generation.Names.Length;i++){
                        var output=Generation.Request(d,i,key.Trim(),CancellationToken.None).GetAwaiter().GetResult();
                        Generation.Accept(d,i,output);d.Save(Path.Combine(trial,label+".json"));
                    }
                    var file=Path.Combine(trial,label+".hiepack");
                    Packs.Write(d.Build(),file);Packs.Read(file);
                    Console.WriteLine(label+": five live stages and verified pack.");
                }
            }catch(Exception e){
                string safe=e is IOException && e.Message.StartsWith(provider+" returned HTTP ")?e.Message:e.GetType().Name;
                Console.WriteLine(provider+": live generation unavailable. "+safe);
                for(var inner=e.InnerException;inner!=null;inner=inner.InnerException){
                    var web=inner as System.Net.WebException;
                    Console.WriteLine(web==null?inner.GetType().Name:web.Status.ToString());
                    if(inner is ArgumentException)Console.WriteLine(inner.Message.Replace(key,"[redacted]"));
                }
                complete=false;
            }
        }return complete?0:2;
    }
}
