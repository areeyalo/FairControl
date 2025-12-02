using FairControlManagement.Models;

namespace FairControlManagement.Interfaces
{
    public interface IFairStatementRepository
    {
        List<(string FAIR_STATEMENT_CODE, DateTime? BILL_DATE)>
       GetFairDataWithDates(DateTime start, DateTime end);

        Dictionary<string, string> GetCustomerDict();
        Dictionary<string, string> GetStatementDict();

        Dictionary<int, string> GetFairDescByStatementCode(string statementCode);

        List<(UploadsFile upload, DateTime BILL_DATE)>
            GetFairDataTable(string statementCode, DateTime start, DateTime end);

        Dictionary<string, (string Name, string Surname)> GetUsersLookup();
        List<Logs> GetDownloadLogs();
    }
}
