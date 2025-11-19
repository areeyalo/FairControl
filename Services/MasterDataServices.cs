using System;
using FairControlManagement.Models;

namespace FairControlManagement.Services
{
    public class MasterDataServices : IMasterDataServices
    {
        private readonly fairexpensedatabaseContext _dbcontext;

        public MasterDataServices(fairexpensedatabaseContext dbcontext)
        {
            _dbcontext = dbcontext;
        }
        public Dictionary<string, string> GetCustomersDict()
        {
            return _dbcontext.MasCust
                .Where(c => c.FLAG_STATUS == "A")
                .ToDictionary(c => c.CUST_ID, c => c.CUST_NAME);
        }

        public Dictionary<string, string> GetStatementDict()
        {
            return _dbcontext.MasFair
                .Where(c => c.FLAG_STATUS == "A")
                .ToDictionary(c => c.FAIR_CODE.Trim().ToLower(), c => c.FAIR_NAME);
        }
    }

}
