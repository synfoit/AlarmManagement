namespace OPCAEDriver
{
    public class CollectorConfigDTO
    {
       public int CollectorId { get; set; }
        public string CollectorName { get; set; }
        public  string ConnectionJson { get; set; }

        public int PollIntervalSeconds { get; set; }
    }
}
