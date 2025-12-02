using FairControlManagement.DTO;

namespace FairControlManagement.Interfaces
{
    public interface IFairStatementServices
    {
        UploadFairData GetFairStatementData(int fairId, string statementCode, string startDate, string endDate);
    }
}
