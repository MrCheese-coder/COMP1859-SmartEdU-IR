using InformationRetrieval.Utilities;

namespace InformationRetrieval
{
    /// <summary>
    /// Baseline keyword search (Boolean AND): a document is returned only if it contains
    /// EVERY query term. Uses the same inverted index as the TF-IDF engine, but no ranking.
    /// Used to compare against TF-IDF + cosine similarity in the evaluation.
    /// </summary>
    public class BooleanSearch
    {
        private readonly InformationRetrievalSystem _ir;
        private readonly TextPreprocessor _preprocessor;

        public BooleanSearch(InformationRetrievalSystem ir, IEnumerable<string> stopwords)
        {
            _ir = ir;
            _preprocessor = new TextPreprocessor(stopwords);   // same cleaning as the index
        }

        public List<string> Search(string query)
        {
            var terms = _preprocessor.TokenizeAndClean(query).Distinct().ToList();
            if (terms.Count == 0) return new();

            HashSet<string>? result = null;
            foreach (var term in terms)
            {
                // A term that is not in the index means no document has ALL terms.
                if (!_ir.InvertedIndex.TryGetValue(term, out var info)) return new();

                var docs = info.Postings.Keys.ToHashSet();
                if (result == null) result = docs;
                else result.IntersectWith(docs);           // AND = intersection of posting lists
            }
            return result!.OrderBy(d => d).ToList();
        }
    }
}
