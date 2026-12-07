using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace HumanIntelligence {
    // PlaySound reads the in-memory WAV until completion or cancellation. Keep it pinned
    // until the next clip or until the activity leaves the screen.
    internal sealed class LessonVoice : IDisposable {
        [DllImport("winmm.dll",EntryPoint="PlaySoundW")]
        [return:MarshalAs(UnmanagedType.Bool)]
        private static extern bool PlaySound(IntPtr sound,IntPtr module,uint flags);
        private static LessonVoice playing;
        private static bool silentOutput;
        internal static void UseSilentOutput(){silentOutput=true;}
        private GCHandle pinned;
        internal bool Play(byte[] audio) {
            if(silentOutput)return NarratedBoard.ValidClip(audio);
            if(playing!=null)playing.Dispose();
            pinned=GCHandle.Alloc(audio,GCHandleType.Pinned);
            if(PlaySound(pinned.AddrOfPinnedObject(),IntPtr.Zero,7)){playing=this;return true;}
            pinned.Free();return false;
        }
        public void Dispose() {
            if(!pinned.IsAllocated)return;
            if(playing==this){PlaySound(IntPtr.Zero,IntPtr.Zero,0);playing=null;}
            pinned.Free();
        }
    }

    internal abstract class NarratedBoard : StackPanel {
        private readonly Pack pack;
        private readonly LessonVoice voice=new LessonVoice();
        protected readonly bool ar;
        private bool listening;
        private string clip;
        private TextBlock audioStatus;

        protected NarratedBoard(Pack p){
            pack=p;ar=Languages.Arabic(p.meta.language);
            Unloaded+=delegate{listening=false;voice.Dispose();};
        }
        protected void NarrateIfEnabled(){if(listening)Speak();}
        protected void DrawNarration(string stage){
            clip=stage;
            var controls=new WrapPanel();Children.Add(controls);
            controls.Children.Add(BigButton(L("▶ Listen","▶ استمع"),Speak,true));
            controls.Children.Add(BigButton(L("■ Stop sound","■ أوقف الصوت"),delegate{
                voice.Dispose();listening=false;audioStatus.Text=L("Sound off","الصوت متوقّف");
            }));
            audioStatus=Design.Text(listening?L("Read-aloud on","الصوت مُفعّل"):"",14,Design.Muted);
            controls.Children.Add(audioStatus);
            Children.Add(Design.Text(pack.sources[clip],21,Design.Ink));
        }
        internal static void ValidateAudio(Pack pack,string[] stages) {
            Packs.Require(pack.meta.language=="en"||Languages.Arabic(pack.meta.language),"This activity needs English or Arabic narration.");
            foreach(string key in stages){
                string caption;byte[] data;
                Packs.Require(pack.sources.TryGetValue(key,out caption)&&!string.IsNullOrWhiteSpace(caption),"Missing narration text: "+key);
                Packs.Require(pack.assets.TryGetValue("assets/"+key+".wav",out data)&&ValidClip(data),"Missing or invalid narration: "+key);
            }
        }
        internal static bool ValidClip(byte[] data) {
            if(data==null||data.Length<46)return false;
            // The lesson pack uses canonical mono, 16-bit PCM WAV.
            var ascii=System.Text.Encoding.ASCII;
            int rate=BitConverter.ToInt32(data,24),size=BitConverter.ToInt32(data,40);
            return ascii.GetString(data,0,4)=="RIFF" && ascii.GetString(data,8,8)=="WAVEfmt " &&
                BitConverter.ToInt32(data,4)==data.Length-8 && BitConverter.ToInt32(data,16)==16 &&
                BitConverter.ToInt16(data,20)==1 && BitConverter.ToInt16(data,22)==1 &&
                rate>=8000 && rate<=48000 && BitConverter.ToInt32(data,28)==rate*2 && BitConverter.ToInt16(data,32)==2 &&
                BitConverter.ToInt16(data,34)==16 && ascii.GetString(data,36,4)=="data" && size==data.Length-44 && size%2==0;
        }
        protected string L(string en,string arabic){return ar?arabic:en;}
        private void Speak() {
            listening=voice.Play(pack.assets["assets/"+clip+".wav"]);
            audioStatus.Text=listening ? L("Read-aloud on","الصوت مُفعّل") :
                L("Check your sound output, then press Listen again.","تحقّق من الصوت ثم اضغط على «استمع» مرة أخرى.");
        }
        protected Button BigButton(string text,Action click,bool primary=false){
            var b=Design.Button(text,click,primary);b.MinHeight=45;b.FontSize=18;
            return b;
        }
    }
}
