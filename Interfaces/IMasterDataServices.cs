namespace FairControlManagement.Interfaces
{
    public interface IMasterDataServices
    {
        Dictionary<string, string> GetCustomersDict();
        Dictionary<string, string> GetStatementDict();
    }

}
