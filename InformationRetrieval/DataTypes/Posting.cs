namespace InformationRetrieval.DataTypes
{
    /// <summary>
    /// Postings List gồm các thông số
    ///     + Tf: Term Frequency
    ///     + TfIdf: Term Frequency - Inversion Document frequency
    /// </summary>
    public class Posting
    {
        public double Tf { get; set; }
        public double TfIdf { get; set; }
    }
}
