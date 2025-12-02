namespace FairControlManagement.Interfaces
{
    public interface IMasterDataRepository
    {
        Dictionary<string, string> GetActiveCustomers();
        Dictionary<string, string> GetActiveFairs();
    }
}
