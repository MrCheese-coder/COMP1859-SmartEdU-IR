using System.Diagnostics;
using System.Text;
using System.Xml.Linq;

namespace InformationRetrieval
{
    /// <summary>
    /// Part B evaluation on real data.
    ///  1. Unstructured: every CISI query that has expert relevance judgments (76 queries).
    ///     Compares Boolean AND (unranked) with TF-IDF + cosine similarity (ranked).
    ///     Metrics: Precision@10, Recall@10, F1@10, Average Precision (MAP over all queries), time.
    ///  2. Structured: XPath filters on 1,044 UCI student records, checked against plain LINQ, with time.
    /// Results are printed and saved to evaluation_results.csv for charts in the report.
    /// </summary>
    public static class Evaluation
    {
        const int K = 10;   // judge the top 10 ranked results (what a user would see on one page)

        public static void Run(InformationRetrievalSystem ir, BooleanSearch boolean, StructuredSearch structured,
                               Dictionary<string, string> queries, Dictionary<string, HashSet<string>> relevance)
        {
            var csv = new StringBuilder("section,query_id,method,retrieved,relevant_found,total_relevant,precision,recall,f1,avg_precision,time_ms\n");
            var judged = relevance.Keys.OrderBy(q => int.Parse(q)).Where(queries.ContainsKey).ToList();

            Console.WriteLine($"\n=== PART 1: UNSTRUCTURED - CISI ({judged.Count} queries with expert judgments, top {K}) ===\n");
            Console.WriteLine($"{"Query",5} {"Rel",4} | {"Bool ret",8} {"P",5} {"R",5} | {"TF-IDF P@10",11} {"R@10",5} {"AP",5}");
            Console.WriteLine(new string('-', 62));

            double sPb = 0, sRb = 0, sFb = 0, sTb = 0; int boolEmpty = 0;
            double sPt = 0, sRt = 0, sFt = 0, sAP = 0, sTt = 0;

            foreach (var qid in judged)
            {
                string query = queries[qid];
                var relevant = relevance[qid];

                // Boolean AND
                var sw = Stopwatch.StartNew();
                var boolResults = boolean.Search(query);
                sw.Stop(); double tB = sw.Elapsed.TotalMilliseconds;
                var (pB, rB, fB, hB) = SetMetrics(boolResults, relevant);
                if (boolResults.Count == 0) boolEmpty++;

                // TF-IDF + cosine
                sw.Restart();
                var ranked = ir.Search(query).Where(r => r.Value > 0).Select(r => r.Key).ToList();
                sw.Stop(); double tT = sw.Elapsed.TotalMilliseconds;
                var topK = ranked.Take(K).ToList();
                var (pT, rT, fT, hT) = SetMetrics(topK, relevant);
                double ap = AveragePrecision(ranked, relevant);

                if (judged.IndexOf(qid) < 15)   // print first 15 rows; all rows go to the CSV
                    Console.WriteLine($"{qid,5} {relevant.Count,4} | {boolResults.Count,8} {pB,5:F2} {rB,5:F2} | {pT,11:F2} {rT,5:F2} {ap,5:F2}");

                csv.AppendLine($"unstructured,{qid},Boolean AND,{boolResults.Count},{hB},{relevant.Count},{pB:F3},{rB:F3},{fB:F3},,{tB:F3}");
                csv.AppendLine($"unstructured,{qid},TF-IDF cosine,{topK.Count},{hT},{relevant.Count},{pT:F3},{rT:F3},{fT:F3},{ap:F3},{tT:F3}");

                sPb += pB; sRb += rB; sFb += fB; sTb += tB;
                sPt += pT; sRt += rT; sFt += fT; sAP += ap; sTt += tT;
            }

            int n = judged.Count;
            Console.WriteLine($"  ... ({n - Math.Min(n, 15)} more rows in evaluation_results.csv)");
            Console.WriteLine(new string('-', 62));
            Console.WriteLine($"\nSUMMARY over {n} queries          Boolean AND    TF-IDF cosine");
            Console.WriteLine($"  Mean precision (P@{K} for TF-IDF)  {sPb / n,10:F3}    {sPt / n,10:F3}");
            Console.WriteLine($"  Mean recall    (R@{K} for TF-IDF)  {sRb / n,10:F3}    {sRt / n,10:F3}");
            Console.WriteLine($"  Mean F1                          {sFb / n,10:F3}    {sFt / n,10:F3}");
            Console.WriteLine($"  MAP (mean average precision)     {"-",10}    {sAP / n,10:F3}");
            Console.WriteLine($"  Queries with zero results        {boolEmpty,10}    {0,10}");
            Console.WriteLine($"  Mean time per query (ms)         {sTb / n,10:F3}    {sTt / n,10:F3}");

            // ---------------- Structured ----------------
            Console.WriteLine($"\n=== PART 2: STRUCTURED - UCI student records ({structured.Count} students, XPath) ===\n");
            var all = structured.Document.Root!.Elements("student").ToList();
            int I(XElement s, string f) => int.Parse((string)s.Element(f)!);

            var tests = new List<(string Need, string XPath, Func<int> Truth)>
            {
                ("Failed final grade (G3 < 10)",    StructuredSearch.FinalGradeBelow(10),     () => all.Count(s => I(s, "G3") < 10)),
                ("Top students (G3 >= 18)",         StructuredSearch.FinalGradeAtLeast(18),   () => all.Count(s => I(s, "G3") >= 18)),
                ("More than 20 absences",           StructuredSearch.AbsencesAbove(20),       () => all.Count(s => I(s, "absences") > 20)),
                ("Has past class failures",         StructuredSearch.HasPastFailures(),       () => all.Count(s => I(s, "failures") > 0)),
                ("At risk (G3<10 and absences>10)", StructuredSearch.AtRisk(),                () => all.Count(s => I(s, "G3") < 10 && I(s, "absences") > 10)),
                ("Mathematics students",            StructuredSearch.BySubject("Mathematics"),() => all.Count(s => (string)s.Attribute("subject")! == "Mathematics")),
            };

            Console.WriteLine($"{"Information need",-34} {"Found",6} {"Expected",8} {"Correct",8} {"Time(ms)",9}");
            Console.WriteLine(new string('-', 70));
            foreach (var (need, xpath, truth) in tests)
            {
                var sw = Stopwatch.StartNew();
                int found = structured.Query(xpath).Count;
                sw.Stop();
                int expected = truth();
                bool ok = found == expected;
                Console.WriteLine($"{need,-34} {found,6} {expected,8} {(ok ? "yes" : "NO"),8} {sw.Elapsed.TotalMilliseconds,9:F3}");
                double p = ok ? 1 : 0;
                csv.AppendLine($"structured,{need},XPath,{found},{(ok ? found : 0)},{expected},{p:F3},{p:F3},{p:F3},,{sw.Elapsed.TotalMilliseconds:F3}");
            }

            // Lookup by id: value-based index vs XPath scan (average of 1000 runs)
            double tIndex = TimeAvg(() => structured.GetById("POR-500"));
            double tScan = TimeAvg(() => structured.Query("/students/student[@id='POR-500']"));
            Console.WriteLine($"\nLookup POR-500 by id (avg of 1000): dictionary index {tIndex:F4} ms vs XPath scan {tScan:F4} ms");
            csv.AppendLine($"structured,lookup POR-500,Dictionary index,1,1,1,1,1,1,,{tIndex:F4}");
            csv.AppendLine($"structured,lookup POR-500,XPath scan,1,1,1,1,1,1,,{tScan:F4}");

            string outFile = Path.Combine(AppContext.BaseDirectory, "evaluation_results.csv");
            File.WriteAllText(outFile, csv.ToString());
            Console.WriteLine($"\nSaved: {outFile}");
        }

        // ---------- metric helpers ----------
        public static (double P, double R, double F1, int Hits) SetMetrics(List<string> retrieved, HashSet<string> relevant)
        {
            int hits = retrieved.Count(relevant.Contains);
            double p = retrieved.Count == 0 ? 0 : (double)hits / retrieved.Count;
            double r = relevant.Count == 0 ? 0 : (double)hits / relevant.Count;
            double f = p + r == 0 ? 0 : 2 * p * r / (p + r);
            return (p, r, f, hits);
        }

        /// <summary>Average Precision: mean of the precision at each rank where a relevant document appears.</summary>
        public static double AveragePrecision(List<string> ranked, HashSet<string> relevant)
        {
            int hits = 0; double sum = 0;
            for (int i = 0; i < ranked.Count; i++)
                if (relevant.Contains(ranked[i])) { hits++; sum += (double)hits / (i + 1); }
            return relevant.Count == 0 ? 0 : sum / relevant.Count;
        }

        static double TimeAvg(Action action, int repeats = 1000)
        {
            action();
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < repeats; i++) action();
            sw.Stop();
            return sw.Elapsed.TotalMilliseconds / repeats;
        }
    }
}
