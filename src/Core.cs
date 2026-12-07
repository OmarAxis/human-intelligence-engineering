using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace HumanIntelligence {
    public sealed class Course {
        public readonly XElement Unit;
        public readonly string ContentFolder;
        public Course(string file) { Unit = XElement.Load(file); ContentFolder=Path.GetDirectoryName(Path.GetFullPath(file)); }
        public XElement Track(string id) { return Unit.Elements("track").Single(t => (string)t.Attribute("id") == id); }
        public string Key(string id) { return (string)Unit.Attribute("id") + "/" + (string)Unit.Attribute("version") + "/" + id; }
    }
    public sealed class LessonWork {
        public string Key;
        public int Page, FirstPrediction = -1, Prediction = -1, Transfer = -1, Minute, Inflow = 3, Outflow = 2, Threshold = 30;
        public bool Hint, Example, Finished;
        public string Note = "";
        public ShadowWork Shadow;
        public TicketWork Tickets;
        public BrushWork Brushes;
        public StationWork Station;
        public InteractiveWork Interactive;
        public DecisionResponse Decision;
    }
    public sealed class ShadowWork {
        public string Question = "", Forecast = "", Conclusion = "";
        public int Factor = -1, Other = -1;
        public bool Observed;
    }
    public sealed class Journal {
        public string InterfaceLanguage = "en", LessonLanguage = "all", BrowseAge = "Any age or level";
        public StartSuggestion Suggestion;
        public string Bookmark;
        public List<LessonWork> Lessons = new List<LessonWork>();
        public LessonWork For(string key) {
            var item = Lessons.FirstOrDefault(s => s.Key == key);
            if (item == null) { item = new LessonWork { Key = key }; Lessons.Add(item); }
            return item;
        }
    }
    public sealed class Store {
        private readonly XmlSerializer format = new XmlSerializer(typeof(Journal));
        private readonly string file;
        public string Folder { get { return Path.GetDirectoryName(file); } }
        public Store(string folder) { file = Path.Combine(folder, "progress.xml"); }
        public Journal Read() {
            if (!File.Exists(file)) return new Journal();
            try { return ReadFile(file); }
            catch (InvalidOperationException) {
                if (!File.Exists(file + ".bak")) throw;
                var data = ReadFile(file + ".bak");
                File.Move(file, file + ".damaged-" + Guid.NewGuid().ToString("N"));
                File.Copy(file + ".bak", file);
                return data;
            }
        }
        private Journal ReadFile(string path) {
            using (var input = File.OpenRead(path)) return (Journal)format.Deserialize(input);
        }
        public void Save(Journal journal) {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                using (var output = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    format.Serialize(output, journal); output.Flush(true);
                }
                if (File.Exists(file)) File.Replace(tmp, file, file + ".bak", true);
                else File.Move(tmp, file);
            } finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
    public sealed class Trace {
        public readonly List<int> Levels = new List<int>();
        public int Starts, Shortfall, Spill;
        public int Level { get { return Levels[Levels.Count - 1]; } }
        public int Minimum { get { return Levels.Min(); } }
        public static Trace Run(bool advanced, LessonWork work, bool steady) {
            int capacity = advanced ? 80 : 40;
            var trace = new Trace(); trace.Levels.Add(advanced ? 40 : 10);
            bool on = false;
            for (int i = 0; i < work.Minute; i++) {
                int supply = work.Inflow, demand = work.Outflow;
                if (advanced) {
                    bool prior = on;
                    on = steady || (on ? trace.Level < 60 : trace.Level <= work.Threshold);
                    if (on && !prior) trace.Starts++;
                    supply = on ? (steady ? 4 : 8) : 0;
                    demand = ((i / 3) % 2 == 0) ? 2 : 6;
                }
                int next = trace.Level + supply - demand;
                trace.Shortfall += Math.Max(0, -next);
                trace.Spill += Math.Max(0, next - capacity);
                trace.Levels.Add(Math.Max(0, Math.Min(capacity, next)));
            }
            return trace;
        }
    }
}
