using System.Xml.Linq;
using System.Xml.XPath;

namespace InformationRetrieval
{
    /// <summary>
    /// Structure-based retrieval over the student records (Week 8: Structured IR model).
    /// Every filter is an XPath expression, so results are exact matches (no ranking needed).
    /// Grades G1, G2, G3 are on the Portuguese 0-20 scale; 10 is the pass mark.
    /// </summary>
    public class StructuredSearch
    {
        private readonly XDocument _doc;

        // Value-based index (Week 8, slide 18): student id -> element, for direct lookup by id.
        private readonly Dictionary<string, XElement> _byId;

        public StructuredSearch(XDocument doc)
        {
            _doc = doc;
            _byId = doc.Root!.Elements("student")
                       .ToDictionary(s => (string)s.Attribute("id")!, s => s);
        }

        public XDocument Document => _doc;
        public int Count => _byId.Count;

        public XElement? GetById(string id)
            => _byId.TryGetValue(id.Trim().ToUpperInvariant(), out var s) ? s : null;

        /// <summary>Run any XPath expression, e.g. /students/student[G3 &lt; 10]</summary>
        public List<XElement> Query(string xpath)
            => _doc.XPathSelectElements(xpath).ToList();

        // Ready-made filters. Each one just builds an XPath string.
        public static string FinalGradeBelow(int g)      => $"/students/student[G3 < {g}]";
        public static string FinalGradeAtLeast(int g)    => $"/students/student[G3 >= {g}]";
        public static string AbsencesAbove(int n)        => $"/students/student[absences > {n}]";
        public static string HasPastFailures()           => "/students/student[failures > 0]";
        public static string BySubject(string subject)   => $"/students/student[@subject='{subject}']";
        public static string BySchool(string school)     => $"/students/student[school='{school}']";
        public static string AtRisk()                    => "/students/student[G3 < 10 and absences > 10]";

        public static string Format(XElement s)
        {
            string V(string name) => (string?)s.Element(name) ?? "";
            return $"{(string?)s.Attribute("id"),-8} {(string?)s.Attribute("subject"),-11} school {V("school"),-2} " +
                   $"{V("sex")} age {V("age"),-2}  grades G1 {V("G1"),2} G2 {V("G2"),2} G3 {V("G3"),2}  " +
                   $"absences {V("absences"),2}  failures {V("failures")}  wants higher ed: {V("higher")}";
        }
    }
}
