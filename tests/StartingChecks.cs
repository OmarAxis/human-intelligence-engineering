using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using HumanIntelligence;

internal static partial class MvpChecks {
    static void StartingChecks(){
        var forms=Packs.Json.Deserialize<StartForm[]>(File.ReadAllText(Path.Combine(content,"starting-test.json")));
        var answers=new[]{new[]{0,1,1},new[]{0,0,1},new[]{1,0,1},new[]{1,0,1},new[]{0,1,1}};
        var ages=new[]{"5 to 8","9 to 12","13 to 15","16 to 18","University and adult"};
        Ok("Starting test covers all five ages in both languages",forms.Length==10&&ages.All(age=>new[]{"en","ar"}.All(lang=>forms.Count(f=>f.language==lang&&f.age==age)==1)));
        foreach(var form in forms){
            int age=Array.IndexOf(ages,form.age);bool ar=form.language=="ar";var keys=answers[age];
            Func<string,string,string> t=(en,arabic)=>ar?arabic:en;
            string label=form.language+" "+form.age;
            var store=new Store(Path.Combine(run,"start-"+form.language+"-"+age));
            var course=new Course(Path.Combine(content,"systems.xml"));
            Func<Reader> open=()=>{var r=new Reader(course,store){Width=660,Height=625};Show(r);return r;};
            var r0=open();
            string entry=t("Find my first lesson","اقترح لي درسًا"),browse=t("Browse lessons instead","تصفّح الدروس");
            string begin=t("Start the questions","ابدأ الأسئلة"),next=t("Next question","السؤال التالي"),back=t("Back","السابق");
            string finish=t("See my lesson","اعرض درسي"),savedButton=t("My suggested lesson","درسي المقترح");
            if(ar)ByName<ComboBox>(r0,"Interface language").SelectedItem="العربية";
            var journal=store.Read();string old=journal.Bookmark;
            Click(r0,entry);
            Ok(label+" age selection is explicit",!ByName<Button>(r0,begin).IsEnabled);
            ByName<ComboBox>(r0,"Starting age").SelectedIndex=age;
            ByName<ComboBox>(r0,"Starting language").SelectedIndex=ar?0:1;
            ByName<ComboBox>(r0,"Starting language").SelectedIndex=ar?1:0;
            Click(r0,begin);Click(r0,browse);
            Ok(label+" optional exit keeps library and history available",store.Read().Bookmark==old&&store.Read().Suggestion==null&&store.Read().Lessons.Count==journal.Lessons.Count);
            bool all=true;
            for(int a=0;a<3;a++)for(int b=0;b<3;b++)for(int c=0;c<3;c++){
                int[] picks={a,b,c};int firstWrong=Array.FindIndex(new[]{0,1,2},i=>picks[i]!=keys[i]);if(firstWrong<0)firstWrong=3;
                all&=form.Recommend(picks)==firstWrong;
            }
            Ok(label+" all 27 answer patterns resolve to the expected skill",all&&form.Valid&&form.targets.Distinct().Count()==4);
            for(int branch=0;branch<4;branch++){
                Click(r0,entry);
                ByName<ComboBox>(r0,"Starting age").SelectedIndex=age;Click(r0,begin);
                for(int i=0;i<3;i++){
                    var q=form.questions[i];string advance=i<2?next:finish;
                    Ok(label+" question "+(i+1)+" asks for an answer before continuing (path "+(branch+1)+")",
                        Shows(r0,q.prompt)&&!ByName<Button>(r0,advance).IsEnabled&&
                        ByName<RadioButton>(r0,q.choices[0]).FlowDirection==(ar?FlowDirection.RightToLeft:FlowDirection.LeftToRight));
                    if(age==0&&i==0&&branch==0){
                        Click(r0,t("▶ Listen","▶ استمع"));Ok(label+" read-aloud control accepts the question clip silently",Shows(r0,t("Read-aloud on","الصوت مُفعّل")));
                        Click(r0,t("■ Stop sound","■ أوقف الصوت"));Ok(label+" local read-aloud stops",Shows(r0,t("Sound off","الصوت متوقّف")));
                    }
                    int pick=i!=branch?keys[i]:branch==1?2:1-keys[i];
                    if(branch==2&&i==0)pick=1-keys[0];
                    string choice=pick==2?t("I'm not sure yet","لست متأكّدًا بعد"):q.choices[pick];
                    ByName<RadioButton>(r0,choice).IsChecked=true;
                    if(i==1&&branch==2){
                        Click(r0,back);
                        Ok(label+" back keeps the earlier choice for revision",ByName<RadioButton>(r0,form.questions[0].choices[1-keys[0]]).IsChecked==true);
                        ByName<RadioButton>(r0,form.questions[0].choices[keys[0]]).IsChecked=true;
                        Click(r0,next);
                        Ok(label+" forward keeps the later choice",ByName<RadioButton>(r0,choice).IsChecked==true);
                    }
                    if(i==0&&branch==0&&age==0)Capture(r0,Path.Combine(run,"start-question-"+form.language+".png"));
                    Click(r0,advance);
                }
                var history=store.Read();var recommendation=history.Suggestion;
                string key=form.targets[branch];var parts=key.Split('/');
                var pack=Packs.Read(Path.Combine(content,"Packs",parts[0]+".hiepack"));var lesson=pack.lessons.Single(l=>pack.Key(l)==key);
                Ok(label+" path "+(branch+1)+" explains its localized lesson without changing the bookmark",
                    recommendation.Key==key&&recommendation.Branch==branch&&recommendation.Age==form.age&&recommendation.Language==form.language&&
                    history.Bookmark==old&&Shows(r0,lesson.title)&&Shows(r0,form.reasons[branch])&&pack.meta.language==form.language);
                if(branch==0){
                    r0.Close();r0=open();Click(r0,savedButton);
                    Ok(label+" reopens the recommendation without a retest",Shows(r0,lesson.title)&&Shows(r0,form.reasons[branch]));
                    if(age==0){Click(r0,t("▶ Listen","▶ استمع"));Ok(label+" read-aloud control accepts the result clip silently",Shows(r0,t("Read-aloud on","الصوت مُفعّل")));}
                    if(age==0||age==4)Capture(r0,Path.Combine(run,"start-result-"+age+"-"+form.language+".png"));
                }
                Click(r0,t("Open this lesson","افتح هذا الدرس"));old=key;
                Ok(label+" path "+(branch+1)+" opens the actual published lesson",store.Read().Bookmark==key&&Shows(r0,lesson.title));
                if(lesson.activities.Count>1)Click(r0,t("Next activity","النشاط التالي"));
                Click(r0,t("Library","المكتبة"));
                if(branch==3){
                    Click(r0,savedButton);Click(r0,t("Continue this lesson","تابع هذا الدرس"));
                    Ok(label+" reopening from the suggestion preserves the saved page",store.Read().For(key).Page==(lesson.activities.Count>1?1:0));
                    Click(r0,t("Library","المكتبة"));Click(r0,savedButton);Click(r0,t("Try the test again","أعد الاختبار"));Click(r0,begin);
                    Click(r0,browse);Ok(label+" abandoning a retake preserves the last result",store.Read().Suggestion.Key==key&&store.Read().Bookmark==key);
                }
            }
            r0.Close();
        }
    }
}
