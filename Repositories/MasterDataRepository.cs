using FairControlManagement.Interfaces;
using FairControlManagement.Models;

namespace FairControlManagement.Repositories
{
    public class MasterDataRepository : IMasterDataRepository
    {
        private readonly fairexpensedatabaseContext _dbcontext;

        public MasterDataRepository(fairexpensedatabaseContext dbcontext)
        {
            _dbcontext = dbcontext;
        }

        public Dictionary<string, string> GetActiveCustomers()
        {
            return _dbcontext.MasCust
                .Where(c => c.FLAG_STATUS == "A" && !string.IsNullOrEmpty(c.CUST_ID))
                .AsEnumerable()
                .ToDictionary(
                    c => c.CUST_ID.Trim(),
                    c => string.IsNullOrWhiteSpace(c.CUST_NAME) ? c.CUST_ID.Trim() : c.CUST_NAME.Trim()
                );
        }

        public Dictionary<string, string> GetActiveFairs()
        {
            return _dbcontext.MasFair
                .Where(c => c.FLAG_STATUS == "A" && !string.IsNullOrEmpty(c.FAIR_CODE))
                .AsEnumerable()
                .ToDictionary(
                    c => c.FAIR_CODE.Trim().ToLower(),
                    c => string.IsNullOrWhiteSpace(c.FAIR_NAME) ? c.FAIR_CODE.Trim() : c.FAIR_NAME.Trim()
                );
        }
    }
}
