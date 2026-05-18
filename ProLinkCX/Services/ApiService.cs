using Newtonsoft.Json;
using System.Net.Http;

namespace ProLinkCX.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        public ApiService() { _httpClient = new HttpClient(); }

        public async Task<(string City, string ISP)> GetLocationData(string ip)
        {
            try
            {
                var response = await _httpClient.GetStringAsync($"http://ip-api.com/json/{ip}");
                dynamic data = JsonConvert.DeserializeObject(response);
                return (data.city, data.isp);
            }
            catch { return ("Unknown", "Unknown"); }
        }

        public async Task<bool> ValidateEmail(string email)
        {
            string apiKey = "YOUR_FREE_API_KEY";
            try
            {
                var response = await _httpClient.GetStringAsync($"https://emailvalidation.abstractapi.com/v1/?api_key={apiKey}&email={email}");
                dynamic data = JsonConvert.DeserializeObject(response);
                return data.is_valid_format.value == true;
            }
            catch { return true; } 
        }
    }
}