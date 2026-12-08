namespace InformationRetrieval.DataTypes
{
    public class TermInfo
    {
        public int Df { get; set; }
        public double Idf { get; set; }
        // Key: DocId, Value: Posting
        public Dictionary<string, Posting> Postings { get; set; } = new();
    }
}
