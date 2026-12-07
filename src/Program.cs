using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Reflection;

[assembly: AssemblyVersion("0.14.0.0")]
[assembly: AssemblyProduct("Human Intelligence Engineering")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("MvpChecks")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ReaderChecks")]
namespace HumanIntelligence {
    internal static class Program {
        [STAThread]
        private static void Main() {
            bool first;
            using(var mutex=new Mutex(true,@"Local\HumanIntelligenceEngineering.Reader.1",out first)) {
                if(!first){MessageBox.Show("The learning app is already open.","Human Intelligence Engineering");return;}
                try {
                    var course=new Course(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Content","systems.xml"));
                    var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Human Intelligence Engineering","Learning");
                    var app=new Application();
                    app.Run(new Reader(course,new Store(folder)));
                } catch(Exception ex) {
                    MessageBox.Show("The learning library could not open. "+ex.Message,"Human Intelligence Engineering",MessageBoxButton.OK,MessageBoxImage.Error);
                }
            }
        }
    }
}
