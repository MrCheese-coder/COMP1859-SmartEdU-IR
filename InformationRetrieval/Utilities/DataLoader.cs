using System.Text;
using System.Xml.Linq;

namespace InformationRetrieval.Utilities
{
    /// <summary>
    /// Loads the two REAL public datasets used by the prototype. Files are read as-is (never edited).
    ///
    ///  Unstructured: CISI test collection (University of Glasgow IR group)
    ///    Data/CISI/CISI.ALL  1,460 information-science article abstracts (.I id, .T title, .A author, .W abstract)
    ///    Data/CISI/CISI.QRY  112 real user queries
    ///    Data/CISI/CISI.REL  expert relevance judgments (query id -> relevant document ids)
    ///
    ///  Structured: UCI Student Performance dataset (Cortez &amp; Silva, 2008), CC BY 4.0
    ///    Data/Students/student-mat.csv  395 students, Mathematics
    ///    Data/Students/student-por.csv  649 students, Portuguese
    ///    The CSV rows are converted into one XML document in memory so they can be queried with XPath.
    /// </summary>
    public static class DataLoader
    {
        public static string DataPath(params string[] parts)
            => Path.Combine(new[] { AppContext.BaseDirectory, "Data" }.Concat(parts).ToArray());

        // ------------------------------------------------------------------ CISI

        public class CisiDocument
        {
            public string Id { get; set; } = "";
            public string Title { get; set; } = "";
            public string Authors { get; set; } = "";
            public string Abstract { get; set; } = "";
        }

        /// <summary>Parses CISI.ALL. Fields start with a line ".X" where X is I, T, A, W, B or X.</summary>
        public static List<CisiDocument> LoadCisiDocuments()
        {
            var docs = new List<CisiDocument>();
            foreach (var record in ParseCisiFile(DataPath("CISI", "CISI.ALL")))
            {
                docs.Add(new CisiDocument
                {
                    Id = record["I"],
                    Title = record.GetValueOrDefault("T", ""),
                    Authors = record.GetValueOrDefault("A", ""),
                    Abstract = record.GetValueOrDefault("W", ""),
                });
            }
            return docs;
        }

        /// <summary>Parses CISI.QRY into query id -> query text (the .W field).</summary>
        public static Dictionary<string, string> LoadCisiQueries()
            => ParseCisiFile(DataPath("CISI", "CISI.QRY"))
                .ToDictionary(r => r["I"], r => r.GetValueOrDefault("W", ""));

        /// <summary>Parses CISI.REL into query id -> set of relevant document ids.</summary>
        public static Dictionary<string, HashSet<string>> LoadCisiRelevance()
        {
            var rel = new Dictionary<string, HashSet<string>>();
            foreach (var line in File.ReadLines(DataPath("CISI", "CISI.REL")))
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;
                if (!rel.TryGetValue(parts[0], out var set)) rel[parts[0]] = set = new HashSet<string>();
                set.Add(parts[1]);
            }
            return rel;
        }

        /// <summary>Generic reader for the CISI ".I / .T / .A / .W / .X" format.</summary>
        private static List<Dictionary<string, string>> ParseCisiFile(string path)
        {
            var records = new List<Dictionary<string, string>>();
            Dictionary<string, string>? current = null;
            string field = "";
            var buffer = new StringBuilder();

            void Flush()
            {
                if (current != null && field != "" && field != "I")
                    current[field] = (current.GetValueOrDefault(field, "") + " " + buffer.ToString()).Trim();
                buffer.Clear();
            }

            foreach (var raw in File.ReadLines(path))
            {
                string line = raw.TrimEnd();
                if (line.StartsWith(".I "))
                {
                    Flush();
                    current = new Dictionary<string, string> { ["I"] = line[3..].Trim() };
                    records.Add(current);
                    field = "I";
                }
                else if (line.Length == 2 && line[0] == '.' && char.IsUpper(line[1]))
                {
                    Flush();
                    field = line[1].ToString();
                }
                else
                {
                    buffer.Append(line.Trim()).Append(' ');
                }
            }
            Flush();
            return records;
        }

        // ------------------------------------------------------------------ Students

        // Only academic fields are kept. Personal/sensitive columns in the source
        // (alcohol use, relationships, health, family) are deliberately NOT loaded: data minimisation.
        private static readonly string[] KeptFields =
            { "school", "sex", "age", "studytime", "failures", "schoolsup", "higher", "internet", "absences", "G1", "G2", "G3" };

        /// <summary>
        /// Reads both CSV files and builds:
        ///   &lt;students&gt;
        ///     &lt;student id="MAT-001" subject="Mathematics"&gt;&lt;school&gt;GP&lt;/school&gt; ... &lt;G3&gt;6&lt;/G3&gt;&lt;/student&gt;
        /// The id is the row number in the source file (the dataset has no ids of its own).
        /// </summary>
        public static XDocument LoadStudentsAsXml()
        {
            var root = new XElement("students");
            AddCsv(root, DataPath("Students", "student-mat.csv"), "MAT", "Mathematics");
            AddCsv(root, DataPath("Students", "student-por.csv"), "POR", "Portuguese");
            return new XDocument(root);
        }

        private static void AddCsv(XElement root, string path, string prefix, string subject)
        {
            var lines = File.ReadAllLines(path);
            char sep = lines[0].Contains(';') ? ';' : ',';   // original UCI files use ';', some mirrors use ','
            var header = SplitCsv(lines[0], sep);
            for (int row = 1; row < lines.Length; row++)
            {
                if (string.IsNullOrWhiteSpace(lines[row])) continue;
                var values = SplitCsv(lines[row], sep);
                var student = new XElement("student",
                    new XAttribute("id", $"{prefix}-{row:D3}"),
                    new XAttribute("subject", subject));
                for (int c = 0; c < header.Count && c < values.Count; c++)
                    if (KeptFields.Contains(header[c]))
                        student.Add(new XElement(header[c], values[c]));
                root.Add(student);
            }
        }

        private static List<string> SplitCsv(string line, char sep)
            => line.Split(sep).Select(v => v.Trim().Trim('"')).ToList();
    }
}
