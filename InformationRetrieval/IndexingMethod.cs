using Porter2Stemmer;

namespace InformationRetrieval
{
    public static class IndexingMethod
    {
        public static string[] StopWords = ["a", "an", "the", "of", "at", "in"];
        public static char[] SpecialCharacter = ['-', '!', '.', ',', '~', '`', '*', '&', '@', '^', '%', '$', '#', '"', '\n', '\r'];


        public static string[] TokenizeDocument(string document, bool shouldStemWords = false, bool shouldStopWords = false)
        {
            //=== Step 1: Splitting by space ===//
            string[] terms = document.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            List<string> docTermList = new List<string>();
            if (terms != null && terms.Length > 0)
            {
                for (int i = 0; i < terms.Length; i++)
                {
                    //=== Step 2: Normalization (lowercasing) ===//
                    terms[i] = terms[i].ToLower().Trim();

                    //=== Step 3: Rule-based Tokenization Removing ===//
                    foreach (char c in SpecialCharacter)
                    {
                        terms[i] = terms[i].Replace(c.ToString(), string.Empty);
                    }

                    //=== Step 4: Stemming ===//
                    if (shouldStemWords)
                    {
                        var stemmer = new EnglishPorter2Stemmer();
                        terms[i] = stemmer.Stem(terms[i]).Value;
                    }

                    if (docTermList.Contains(terms[i])) continue;
                    docTermList.Add(terms[i]);

                    //=== Step 5: Stop-word Removing ===//
                    if (shouldStopWords)
                    {
                        foreach (string word in StopWords)
                        {
                            if (terms[i] == word)
                            {
                                docTermList.Remove(terms[i]);
                                break;
                            }
                        }
                    }
                }
            }
            return docTermList.ToArray();
        }


        
    }
}
