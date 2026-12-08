using System.Xml.Linq;

namespace InformationRetrieval
{
    /// <summary>
    /// The professor's original lab code, kept unchanged and runnable from the menu.
    /// Uses the lab data: Data/XMLs/book-store.xml and three sample documents.
    /// </summary>
    public static class LabDemo
    {
        public static void Run()
        {
            string filePath = Path.Combine(AppContext.BaseDirectory, "Data", "XMLs", "book-store.xml");
            XDocument doc = XDocument.Load(filePath);
            XElement? root = doc.Root;

            Console.WriteLine("\nBooks in book-store.xml:");
            foreach (var book in root!.Elements("book"))
            {
                string? name = book.Element("title")?.Value;
                Console.WriteLine("  " + name);
            }

            var books = doc.Root!
                        .Elements("book")
                        .Select(p => new
                        {
                            Title = (string?)p.Element("title"),
                            Author = (string?)p.Element("author"),
                            Year = (int)p.Element("year")!,
                        })
                        .ToList();

            string doc1 = "The inverted index stores    a list of terms along with the associated \r\ndocuments in which each term appears.";
            string doc2 = "Each term serves as the key in the index, and the corresponding value is a list \r\nof document identifiers or pointers to the documents containing that term.";
            string doc3 = "This index contains @information about the presence or absence of terms in the\r\ndocuments! It helps identify which documents contain specific terms.";

            var documents = new Dictionary<string, string>
            {
                ["doc_1"] = doc1,
                ["doc_2"] = doc2,
                ["doc_3"] = doc3,
            };

            var irSystem = new InformationRetrievalSystem(IndexingMethod.StopWords);
            irSystem.IndexDocuments(documents);

            string query = "Inverted Index";
            var results = irSystem.Search(query);

            Console.WriteLine($"\nKet qua tim kiem cho truy van '{query}':");
            foreach (var result in results)
                Console.WriteLine($"  Doc: {result.Key} | Cosine Score: {result.Value:F4}");
        }
    }
}
