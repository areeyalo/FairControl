
﻿using System;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
namespace FairControlManagement.Services
{
    public class MasterDataServices : IMasterDataServices
    {
        private readonly IMasterDataRepository _masterDataRepository;

        public MasterDataServices(IMasterDataRepository masterDataRepository)
        {
            _masterDataRepository = masterDataRepository;
        }

        public Dictionary<string, string> GetCustomersDict()
        {
            return _masterDataRepository.GetActiveCustomers() ?? new Dictionary<string, string>();
        }

        public Dictionary<string, string> GetStatementDict()
        {
            return _masterDataRepository.GetActiveFairs() ?? new Dictionary<string, string>();
        }
    }
}
