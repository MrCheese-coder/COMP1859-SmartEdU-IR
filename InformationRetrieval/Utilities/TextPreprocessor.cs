using Porter2Stemmer;
using System.Text.RegularExpressions;

namespace InformationRetrieval.Utilities
{
    public class TextPreprocessor
    {
        private readonly HashSet<string> _stopwords;
        private readonly PorterStemmer _stemmer;

        public TextPreprocessor(IEnumerable<string> stopwords)
        {
            // HashSet giúp kiểm tra từ dừng với độ phức tạp O(1)
            _stopwords = new HashSet<string>(stopwords, StringComparer.OrdinalIgnoreCase);
            _stemmer = new PorterStemmer();
        }

        /// <summary>
        /// Xử lý chuỗi văn bản đầu vào thành danh sách Tokens đã chuẩn hóa
        /// </summary>
        public List<string> TokenizeAndClean(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<string>();

            // 1. Chuyển về chữ thường
            string normalized = text.ToLowerInvariant();

            // 2. Loại bỏ dấu câu và ký tự đặc biệt (chỉ giữ lại chữ cái, số và khoảng trắng)
            normalized = Regex.Replace(normalized, @"[^\w\s]", " ");

            // 3. Tách từ theo khoảng trắng
            var rawTokens = normalized.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            // 4. Lọc bỏ Stopwords và các từ quá ngắn (< 2 ký tự nếu cần)
            //var cleanedTokens = rawTokens
            //    .Select(t => t.Trim())
            //    .Where(t => t.Length > 1 && !_stopwords.Contains(t))
            //    .ToList();

            // 4. Lọc Stopwords & Áp dụng Porter Stemmer
            var cleanedTokens = rawTokens
                .Select(t => t.Trim())
                .Where(t => t.Length > 1 && !_stopwords.Contains(t))
                .Select(t => _stemmer.StemWord(t)) // <--- Stemming từng từ ở đây
                .ToList();

            return cleanedTokens;
        }
    }
}
