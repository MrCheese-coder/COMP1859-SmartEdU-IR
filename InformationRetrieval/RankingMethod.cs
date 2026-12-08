namespace InformationRetrieval
{
    public static class RankingMethod
    {
        public static int CalculateRawTermFrequency(string term, string[] tokens)
        {
            int count = 0;
            foreach (string token in tokens)
            {
                if (token == term)
                {
                    count++;
                }
            }
            return count;
        }

    }
}
