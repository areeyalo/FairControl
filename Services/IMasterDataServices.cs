namespace FairControlManagement.Services
{
    public interface IMasterDataServices
    {
        Dictionary<string, string> GetCustomersDict();
        Dictionary<string, string> GetStatementDict();
    }

}
