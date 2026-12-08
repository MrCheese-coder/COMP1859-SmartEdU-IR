using InformationRetrieval;
using InformationRetrieval.Utilities;

// =====================================================================
//  SmartEdU Academic Information Retrieval System (prototype)
//  Real public data only:
//   - Unstructured : CISI collection, 1,460 academic abstracts + 112 queries + expert judgments
//                    -> inverted index + TF-IDF + cosine similarity (InformationRetrievalSystem, lab code)
//   - Structured   : UCI Student Performance, 1,044 student records (CSV -> XML in memory)
//                    -> XPath structure-based retrieval (StructuredSearch)
//   - Lab data     : book-store.xml + 3 sample documents (LabDemo, the original lab code)
// =====================================================================

// ---------- 1. Load and index ----------
var sw = System.Diagnostics.Stopwatch.StartNew();
var cisiDocs = DataLoader.LoadCisiDocuments();
var cisiQueries = DataLoader.LoadCisiQueries();
var cisiRelevance = DataLoader.LoadCisiRelevance();
var titles = cisiDocs.ToDictionary(d => d.Id, d => d.Title);
var documents = cisiDocs.ToDictionary(d => d.Id, d => $"{d.Title} {d.Abstract}");  // index title + abstract
var students = new StructuredSearch(DataLoader.LoadStudentsAsXml());
double loadMs = sw.Elapsed.TotalMilliseconds;

sw.Restart();
var irSystem = new InformationRetrievalSystem(StopWords.English);
irSystem.IndexDocuments(documents);
double indexMs = sw.Elapsed.TotalMilliseconds;
var boolean = new BooleanSearch(irSystem, StopWords.English);

Console.WriteLine("=== SmartEdU Academic IR System ===");
Console.WriteLine($"Structured   : {students.Count} student records (UCI Student Performance)");
Console.WriteLine($"Unstructured : {documents.Count} documents (CISI), {irSystem.InvertedIndex.Count} unique terms in the inverted index");
Console.WriteLine($"Loading {loadMs:F0} ms, indexing {indexMs:F0} ms");

// ---------- 2. Menu ----------
while (true)
{
    Console.WriteLine("\n----------------------------------------------");
    Console.WriteLine(" 1. Search documents (TF-IDF ranked)");
    Console.WriteLine(" 2. Search documents (Boolean keyword, AND)");
    Console.WriteLine(" 3. Filter student records (XPath)");
    Console.WriteLine(" 4. Smart search (routes to the right data automatically)");
    Console.WriteLine(" 5. Look up a student by ID");
    Console.WriteLine(" 6. Run a CISI test query (shows which results experts judged relevant)");
    Console.WriteLine(" 7. Run full evaluation (Part B)");
    Console.WriteLine(" 8. Show inverted index entry for a word");
    Console.WriteLine(" 9. Professor's lab demo (book-store.xml + 3 sample documents)");
    Console.WriteLine(" 0. Exit");
    Console.Write("Choose: ");
    string? choice = Console.ReadLine()?.Trim();

    switch (choice)
    {
        case "1": RankedSearch(Ask("Query")); break;
        case "2": BooleanSearchUi(Ask("Query")); break;
        case "3": StructuredMenu(); break;
        case "4": SmartSearch(Ask("Search (words, or a condition like: G3 < 10 and absences > 20)")); break;
        case "5": StudentLookup(Ask("Student ID (e.g. MAT-001 or POR-120)")); break;
        case "6": CisiTestQuery(Ask($"CISI query number (1-{cisiQueries.Count}, judged ones e.g. 1, 2, 3)")); break;
        case "7": Evaluation.Run(irSystem, boolean, students, cisiQueries, cisiRelevance); break;
        case "8": ShowIndexEntry(Ask("Word")); break;
        case "9": LabDemo.Run(); break;
        case "0": return;
        default: Console.WriteLine("Unknown option."); break;
    }
}

// ---------- Menu actions ----------
string Ask(string label)
{
    Console.Write($"{label}: ");
    return Console.ReadLine()?.Trim() ?? "";
}

List<KeyValuePair<string, double>> RankedSearch(string query, int top = 10, HashSet<string>? relevant = null)
{
    var t = System.Diagnostics.Stopwatch.StartNew();
    var results = irSystem.Search(query).Where(r => r.Value > 0).Take(top).ToList();
    t.Stop();
    Console.WriteLine($"\nTF-IDF top {top} ({t.Elapsed.TotalMilliseconds:F2} ms):");
    if (results.Count == 0) Console.WriteLine("  No matching documents.");
    int rank = 1;
    foreach (var (docId, score) in results)
    {
        string mark = relevant == null ? "" : relevant.Contains(docId) ? " [RELEVANT]" : "";
        string title = titles[docId].Length > 70 ? titles[docId][..67] + "..." : titles[docId];
        Console.WriteLine($"  {rank++,2}. doc {docId,-5} {score:F3}  {title}{mark}");
    }
    return results;
}

void BooleanSearchUi(string query)
{
    var results = boolean.Search(query);
    Console.WriteLine($"\nBoolean AND: {results.Count} documents contain every query term (unranked):");
    foreach (var docId in results.Take(20)) Console.WriteLine($"  doc {docId,-5} {titles[docId]}");
    if (results.Count > 20) Console.WriteLine($"  ... and {results.Count - 20} more");
}

void StructuredMenu()
{
    Console.WriteLine("  a. Final grade below ...      b. Final grade at least ...");
    Console.WriteLine("  c. Absences above ...         d. Has past failures");
    Console.WriteLine("  e. At risk (G3<10 and absences>10)");
    Console.WriteLine("  f. Subject (Mathematics / Portuguese)");
    Console.WriteLine("  g. Custom XPath");
    string xpath;
    try
    {
        xpath = Ask("Filter").ToLowerInvariant() switch
        {
            "a" => StructuredSearch.FinalGradeBelow(int.Parse(Ask("Grade 0-20 (pass mark is 10)"))),
            "b" => StructuredSearch.FinalGradeAtLeast(int.Parse(Ask("Grade 0-20"))),
            "c" => StructuredSearch.AbsencesAbove(int.Parse(Ask("Number of absences"))),
            "d" => StructuredSearch.HasPastFailures(),
            "e" => StructuredSearch.AtRisk(),
            "f" => StructuredSearch.BySubject(Ask("Subject")),
            _   => Ask("XPath (e.g. /students/student[G3 >= 18 and @subject='Mathematics'])"),
        };
    }
    catch (FormatException) { Console.WriteLine("Please enter a whole number."); return; }
    RunXPath(xpath);
}

void RunXPath(string xpath)
{
    try
    {
        var t = System.Diagnostics.Stopwatch.StartNew();
        var results = students.Query(xpath);
        t.Stop();
        Console.WriteLine($"\nXPath: {xpath}");
        Console.WriteLine($"{results.Count} student(s) found ({t.Elapsed.TotalMilliseconds:F2} ms). First 15:");
        foreach (var s in results.Take(15)) Console.WriteLine("  " + StructuredSearch.Format(s));
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Invalid query: {ex.Message}");   // error handling (Week 8, slide 25)
    }
}

void SmartSearch(string input)
{
    // Query routing: a condition with a comparison operator goes to the structured store (XPath);
    // anything else is treated as free text and goes to the TF-IDF document index.
    if (input.IndexOfAny(new[] { '<', '>', '=' }) >= 0)
    {
        Console.WriteLine("-> Detected a field condition: searching STRUCTURED student records");
        RunXPath($"/students/student[{input}]");
    }
    else
    {
        Console.WriteLine("-> Detected free text: searching UNSTRUCTURED documents");
        RankedSearch(input);
    }
}

void StudentLookup(string id)
{
    var s = students.GetById(id);
    Console.WriteLine(s == null ? "Student not found." : "\n  " + StructuredSearch.Format(s));
}

void CisiTestQuery(string qid)
{
    if (!cisiQueries.TryGetValue(qid, out var q)) { Console.WriteLine("No such query."); return; }
    var relevant = cisiRelevance.GetValueOrDefault(qid) ?? new HashSet<string>();
    Console.WriteLine($"\nCISI query {qid}: {q}");
    Console.WriteLine($"Experts judged {relevant.Count} documents relevant.");
    var top = RankedSearch(q, 10, relevant);
    int hits = top.Count(r => relevant.Contains(r.Key));
    Console.WriteLine($"Relevant in top 10: {hits}  (Precision@10 = {hits / 10.0:F2})");
}

void ShowIndexEntry(string word)
{
    var token = new TextPreprocessor(StopWords.English).TokenizeAndClean(word).FirstOrDefault();
    if (token == null || !irSystem.InvertedIndex.TryGetValue(token, out var info))
    {
        Console.WriteLine("Not in index (stop word or unseen term).");
        return;
    }
    Console.WriteLine($"\nTerm '{token}' (after stemming)  DF={info.Df}  IDF={info.Idf:F3}  (first 10 postings)");
    foreach (var (docId, p) in info.Postings.Take(10))
        Console.WriteLine($"  doc {docId}: TF={p.Tf:F3}  TF-IDF={p.TfIdf:F3}");
}
