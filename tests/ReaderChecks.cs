using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HumanIntelligence;

internal static class ReaderChecks {
    private static Reader window;
    private static Store store;
    private static Course course;
    private static readonly List<string> checks = new List<string>();
    private static void Check(string name,bool ok) { if(!ok)throw new Exception(name); checks.Add(name); }
    private static IEnumerable<DependencyObject> Children(DependencyObject parent) {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++) {
            var child=VisualTreeHelper.GetChild(parent,i);
            yield return child;
            foreach(var sub in Children(child))yield return sub;
        }
    }
    private static IEnumerable<T> Find<T>() where T:DependencyObject {
        window.UpdateLayout(); return Children(window).OfType<T>();
    }
    private static bool Has(string text) { return Find<TextBlock>().Any(x=>x.Text==text); }
    private static void Click(string label,int index=0) {
        var b=Find<Button>().Where(x=>Equals(x.Content,label)).ElementAt(index);
        if(!b.IsEnabled)throw new Exception("Disabled: "+label);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); window.UpdateLayout();
    }
    private static void Show() {
        window=new Reader(course,store){ WindowStartupLocation=WindowStartupLocation.Manual, ShowInTaskbar=false, ShowActivated=false, Left=-8000, Top=0 };
        window.Show(); window.UpdateLayout();
    }
    private static void Capture(string path) {
        var view=(FrameworkElement)window.Content;
        var img=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);
        var framed=new DrawingVisual();
        using(var context=framed.RenderOpen()) {
            var bounds=new Rect(0,0,view.ActualWidth,view.ActualHeight);
            context.DrawRectangle(window.Background,null,bounds);
            context.DrawRectangle(new VisualBrush(view),null,bounds);
        }
        img.Render(framed);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
        using(var output=File.Create(path))encoder.Save(output);
    }
    [STAThread]
    private static int Main(string[] args) {
        try {
            course=new Course(Path.Combine(args[0],"Content","systems.xml")); store=new Store(args[1]);
            LessonVoice.UseSilentOutput();
            var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
            Show(); Check("First launch offers a lesson",Has("Choose your first lesson")); Capture(Path.Combine(args[1],"first-visit.png"));Click("Library");Check("Library opens from the desk",Has("Choose a lesson")); Capture(Path.Combine(args[1],"library.png"));
            Click("Start learning"); Check("Starter reading opens",Has("An open drain tells half the story"));
            Click("Next: Predict");Click("5 litres"); Click("Show hint");Click("15 litres");
            Check("First and revised predictions retained",Has("First prediction: 5 litres")&&Has("That matches the model."));
            Click("Next: Experiment"); Click("Step one minute"); Check("One step gives 11 L",Has("11 litres"));
            Click("Run to minute 5");Check("Five steps give 15 L",Has("15 litres"));
            Capture(Path.Combine(args[1],"experiment.png"));
            Find<ComboBox>().First().SelectedItem=0; Check("Changing flow resets time",Has("Minute 0 of 5"));
            Find<ComboBox>().Last().SelectedItem=8;Click("Run to minute 5");
            Check("Tank and demand bounded at zero",Has("0 litres")&&Has("Overflow: 0 L. Unmet demand: 30 L."));
            Find<ComboBox>().First().SelectedItem=8;Find<ComboBox>().Last().SelectedItem=0;Click("Run to minute 5");
            Check("Capacity and overflow",Has("40 litres")&&Has("Overflow: 10 L. Unmet demand: 0 L."));
            Click("Next: Apply"); Click("11 people"); Find<TextBox>().Single().Text="The arrivals are the inflow.";
            window.Close(); Show(); Click("Continue lesson");
            Check("Resume restores page and unsaved-on-exit reflection",Has("From a tank to a queue")&&Find<TextBox>().Single().Text=="The arrivals are the inflow.");
            Click("Read a worked answer");Click("Finish lesson");
            Check("Completion displayed",Has("Introduction   /   English   ·   Completed"));
            Click("Open lesson");Click("Predict");Click("Exactly 40 litres"); Check("Advanced prediction feedback",Has("That matches the model."));
            Click("Experiment");Click("Run to minute 18");
            var measured=store.Read().For(course.Key("control"));
            var constant=Trace.Run(true,measured,true); var feedback=Trace.Run(true,measured,false);
            Check("Constant trace has expected cycle",constant.Level==40&&constant.Minimum==40&&constant.Starts==1);
            Check("Feedback switches on at 28 L and off at 62 L",feedback.Minimum==28&&feedback.Starts==1&&feedback.Levels[5]==30&&feedback.Levels[13]==62&&feedback.Levels[14]==60&&feedback.Level==40);
            Find<ComboBox>().Single().SelectedItem=50;Click("Step one minute");
            Check("Threshold changes actual pump behavior",Has("46 litres"));
            window.Close();Show();Click("Continue lesson");
            Check("Advanced settings and experiment clock survive restart",Has("46 litres")&&Has("Minute 1 of 18")&&(int)Find<ComboBox>().Single().SelectedItem==50);
            Click("Apply");Click("Peak queue and extra-worker starts");Click("Finish lesson");window.Close();
            var data=store.Read(); var basic=data.For(course.Key("flows"));
            Check("Both lessons have independent completion and answers",basic.Finished&&basic.FirstPrediction==0&&basic.Prediction==2&&basic.Hint&&basic.Transfer==2&&data.For(course.Key("control")).Finished);
            File.WriteAllText(Path.Combine(args[1],"progress.xml"),"<bad");
            Check("Recovery reads previous atomic save",store.Read().Lessons.Count==2);
            app.Shutdown(); Console.WriteLine(string.Join(Environment.NewLine,checks)); return 0;
        } catch(Exception ex) { Console.Error.WriteLine(ex.ToString());return 1; }
    }
}
