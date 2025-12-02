using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Globalization;

public class APIService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public APIService(HttpClient httpClient, IConfiguration config)
    {
        _http = httpClient;
        _config = config;
    }

    public async Task<string> GetAccessTokenAPIAsync()
    {
        string url = $"{_config["ApiCenter:BaseUrl"]}/v1/token";

        var data = new Dictionary<string, string>()
        {
            {"grant_type", "password"},
            {"username", _config["ApiCenter:Username"]},
            {"password", _config["ApiCenter:Password"]},
            {"client_id", _config["ApiCenter:ClientId"]},
            {"client_secret", _config["ApiCenter:ClientSecret"]},
        };

        var content = new FormUrlEncodedContent(data);
        var res = await _http.PostAsync(url, content);
        res.EnsureSuccessStatusCode();
        string json = await res.Content.ReadAsStringAsync();

        JObject obj = JObject.Parse(json);
        return obj["access_token"]?.ToString() ?? "";
    }

    public async Task<string> GetSapPasswordAsync(string username)
    {
        string token = await GetAccessTokenAPIAsync();
        string url = $"{_config["ApiCenter:BaseUrl"]}/v2/api/sapuser/getpassword";

        var jsonBody = JsonConvert.SerializeObject(new { username });
        var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var res = await _http.PostAsync(url, content);
        res.EnsureSuccessStatusCode();
        string json = await res.Content.ReadAsStringAsync();

        JObject obj = JObject.Parse(json);
        return obj["password"]?.ToString() ?? "";
    }
}
