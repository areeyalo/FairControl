using FairControlManagement.Data;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Threading.Tasks;

namespace FairControlManagement.Services
{
    public class SapFairPrintService
    {
        private readonly SapFairPrintSetting _sapFairPrintSetting;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly APIService _apiService;

        public SapFairPrintService(
            IOptions<SapFairPrintSetting> options, IHttpClientFactory httpClientFactory, APIService apiService)
        {
            _sapFairPrintSetting = options.Value;
            _httpClientFactory = httpClientFactory;
            _apiService = apiService;
            

        }

        public SapFairPrintSetting GetConfig() => _sapFairPrintSetting;

        public async Task<string> GetSapPasswordAsync()
        {
            string username = _sapFairPrintSetting.Username;
            return await _apiService.GetSapPasswordAsync(username);
        }


    }
}
