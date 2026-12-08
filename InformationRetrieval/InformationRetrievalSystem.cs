using InformationRetrieval.DataTypes;
using InformationRetrieval.Utilities;

namespace InformationRetrieval
{
    public class InformationRetrievalSystem
    {
        // Cấu trúc dữ liệu chính
        public Dictionary<string, TermInfo> InvertedIndex { get; } = new();
        public Dictionary<string, DocMetadata> DocMetadataStore { get; } = new();

        private readonly TextPreprocessor _preprocessor;


        public InformationRetrievalSystem(IEnumerable<string> stopwords)
        {
            _preprocessor = new TextPreprocessor(stopwords);
        }

        public void IndexDocuments(Dictionary<string, string> documents)
        {
            int N = documents.Count;

            // Step 1: Chuẩn hóa, lọc Stopwords & Tính TF
            foreach (var (docId, text) in documents)
            {
                // Sử dụng Preprocessor để xử lý văn bản
                List<string> tokens = _preprocessor.TokenizeAndClean(text);
                int docLen = tokens.Count;

                if (docLen == 0) continue;

                var termCounts = tokens
                    .GroupBy(t => t)
                    .ToDictionary(g => g.Key, g => g.Count());

                foreach (var (token, count) in termCounts)
                {
                    double tf = (double)count / docLen;

                    if (!InvertedIndex.TryGetValue(token, out var termInfo))
                    {
                        termInfo = new TermInfo();
                        InvertedIndex[token] = termInfo;
                    }

                    termInfo.Postings[docId] = new Posting { Tf = tf };
                }

                DocMetadataStore[docId] = new DocMetadata { Length = docLen };
            }

            // Step 2: Tính DF, IDF và TF-IDF
            foreach (var (token, termInfo) in InvertedIndex)
            {
                int df = termInfo.Postings.Count;
                termInfo.Df = df;

                double idf = df > 0 ? Math.Round(Math.Log10((double)N / df), 3) : 0.0;
                termInfo.Idf = idf;

                foreach (var posting in termInfo.Postings.Values)
                {
                    posting.TfIdf = Math.Round(posting.Tf * idf, 3);
                }
            }

            // Step 3: Tính Norm (độ dài Vector TF-IDF) cho từng Document
            foreach (var docId in documents.Keys)
            {
                if (!DocMetadataStore.ContainsKey(docId)) continue;

                double sumSq = 0.0;
                foreach (var termInfo in InvertedIndex.Values)
                {
                    if (termInfo.Postings.TryGetValue(docId, out var posting))
                    {
                        sumSq += Math.Pow(posting.TfIdf, 2);
                    }
                }

                DocMetadataStore[docId].Norm = Math.Round(Math.Sqrt(sumSq), 3);
            }
        }

        // Step 4: Tính Cosine Similarity với Query đã chuẩn hóa
        public List<KeyValuePair<string, double>> Search(string query)
        {
            // Query cũng phải qua cùng một luồng chuẩn hóa & lọc stopwords
            List<string> queryTokens = _preprocessor.TokenizeAndClean(query);
            if (queryTokens.Count == 0) return new();

            var queryCounts = queryTokens
                .GroupBy(t => t)
                .ToDictionary(g => g.Key, g => g.Count());

            var queryTfIdf = new Dictionary<string, double>();
            double querySumSq = 0.0;

            foreach (var (t, count) in queryCounts)
            {
                if (InvertedIndex.TryGetValue(t, out var termInfo))
                {
                    double tf = (double)count / queryTokens.Count;
                    double tfidf = tf * termInfo.Idf;
                    queryTfIdf[t] = tfidf;
                    querySumSq += Math.Pow(tfidf, 2);
                }
            }

            double queryNorm = Math.Sqrt(querySumSq);
            if (queryNorm == 0) return new();

            var scores = new Dictionary<string, double>();

            foreach (var (t, qTfIdf) in queryTfIdf)
            {
                var termInfo = InvertedIndex[t];
                foreach (var (docId, posting) in termInfo.Postings)
                {
                    if (!scores.ContainsKey(docId))
                        scores[docId] = 0.0;

                    scores[docId] += qTfIdf * posting.TfIdf;
                }
            }

            var results = new Dictionary<string, double>();
            foreach (var (docId, dotProduct) in scores)
            {
                double docNorm = DocMetadataStore[docId].Norm;
                results[docId] = docNorm > 0 ? Math.Round(dotProduct / (queryNorm * docNorm), 3) : 0.0;
            }

            return results
                .OrderByDescending(r => r.Value)
                .ToList();
        }

        //public void IndexDocuments(Dictionary<string, string> documents)
        //{
        //    int N = documents.Count;

        //    // Step 1: Xây dựng Inverted Index cơ bản & tính TF
        //    foreach (var (docId, text) in documents)
        //    {
        //        var tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        //        int docLen = tokens.Length;

        //        // Đếm số lần xuất hiện của từ trong Document
        //        var termCounts = tokens
        //            .GroupBy(t => t)
        //            .ToDictionary(g => g.Key, g => g.Count());

        //        foreach (var (token, count) in termCounts)
        //        {
        //            double tf = (double)count / docLen;

        //            if (!InvertedIndex.TryGetValue(token, out var termInfo))
        //            {
        //                termInfo = new TermInfo();
        //                InvertedIndex[token] = termInfo;
        //            }

        //            termInfo.Postings[docId] = new Posting { Tf = tf };
        //        }

        //        DocMetadataStore[docId] = new DocMetadata { Length = docLen };
        //    }

        //    // Step 2: Tính DF, IDF và TF-IDF
        //    foreach (var (token, termInfo) in InvertedIndex)
        //    {
        //        int df = termInfo.Postings.Count;
        //        termInfo.Df = df;

        //        double idf = df > 0 ? Math.Round(Math.Log10((double)N / df), 3) : 0.0;
        //        termInfo.Idf = idf;

        //        foreach (var posting in termInfo.Postings.Values)
        //        {
        //            posting.TfIdf = posting.Tf * idf;
        //        }
        //    }

        //    // Step 3: Tính Norm (độ dài Vector TF-IDF) cho từng Document
        //    foreach (var docId in documents.Keys)
        //    {
        //        double sumSq = 0.0;

        //        foreach (var termInfo in InvertedIndex.Values)
        //        {
        //            if (termInfo.Postings.TryGetValue(docId, out var posting))
        //            {
        //                sumSq += Math.Pow(posting.TfIdf, 2);
        //            }
        //        }

        //        DocMetadataStore[docId].Norm = Math.Sqrt(sumSq);
        //    }
        //}

        //// Step 4: Tính Cosine Similarity khi Tìm kiếm (Search)
        //public List<KeyValuePair<string, double>> Search(string query)
        //{
        //    //var queryTokens = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        //    var queryTokens = IndexingMethod.TokenizeDocument(query);
        //    if (queryTokens.Length == 0) return new();

        //    var queryCounts = queryTokens
        //        .GroupBy(t => t)
        //        .ToDictionary(g => g.Key, g => g.Count());

        //    var queryTfIdf = new Dictionary<string, double>();
        //    double querySumSq = 0.0;

        //    foreach (var (t, count) in queryCounts)
        //    {
        //        if (InvertedIndex.TryGetValue(t, out var termInfo))
        //        {
        //            double tf = (double)count / queryTokens.Length;
        //            double tfidf = tf * termInfo.Idf;
        //            queryTfIdf[t] = tfidf;
        //            querySumSq += Math.Pow(tfidf, 2);
        //        }
        //    }

        //    double queryNorm = Math.Sqrt(querySumSq);
        //    if (queryNorm == 0) return new();

        //    // Tính Dot Product với các Document chứa từ trong Query
        //    var scores = new Dictionary<string, double>();

        //    foreach (var (t, qTfIdf) in queryTfIdf)
        //    {
        //        var termInfo = InvertedIndex[t];
        //        foreach (var (docId, posting) in termInfo.Postings)
        //        {
        //            if (!scores.ContainsKey(docId))
        //                scores[docId] = 0.0;

        //            scores[docId] += qTfIdf * posting.TfIdf;
        //        }
        //    }

        //    // Chia cho Norms để hoàn tất Cosine Similarity
        //    var results = new Dictionary<string, double>();
        //    foreach (var (docId, dotProduct) in scores)
        //    {
        //        double docNorm = DocMetadataStore[docId].Norm;
        //        results[docId] = docNorm > 0 ? dotProduct / (queryNorm * docNorm) : 0.0;
        //    }

        //    // Sắp xếp kết quả giảm dần theo Score
        //    return results
        //        .OrderByDescending(r => r.Value)
        //        .ToList();
        //}
    }
}
