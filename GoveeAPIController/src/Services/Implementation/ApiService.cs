using GoveeAPIController.src.Models;
using GoveeAPIController.src.Services.Interfaces;
using System.Diagnostics;

namespace GoveeAPIController.src.Services.Implementation;

public class ApiService : IApiService
{
    private readonly HttpClient _client = new();

    public static string ApiKey => GoveeApplication.ApiKey;

    public async Task<DeviceStateResponse> GetDeviceState(string device, string model)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, $"https://developer-api.govee.com/v1/devices/state?device={device}&model={model}");
            request.Headers.Add("Govee-API-Key", ApiKey);

            HttpResponseMessage response = await _client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var jsonString = await response.Content.ReadAsStringAsync();
            DeviceStateResponse deviceStateResponse = System.Text.Json.JsonSerializer.Deserialize<DeviceStateResponse>(jsonString);

            if (deviceStateResponse.code != 200)
                throw new Exception($"Request failed. Status code: {deviceStateResponse.code}, Message: {deviceStateResponse.message}");

            return deviceStateResponse;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
            return null;
        }
    }

    public async Task<bool> SendCommand<T>(Command<T> command)
    {
        var govee = new GoveeLightBar<T>
        {
            device = GoveeApplication.Device,
            model = GoveeApplication.Model,
            cmd = command
        };
        var json = JsonConvert.SerializeObject(govee, Formatting.Indented);

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, "https://developer-api.govee.com/v1/devices/control");
            request.Headers.Add("Govee-API-Key", GoveeApplication.ApiKey);
            request.Content = new StringContent(json, null, "application/json");

            HttpResponseMessage response = await _client.SendAsync(request);
            string responseBody = await response.Content.ReadAsStringAsync();
            Debug.WriteLine($"Govee control HTTP {(int)response.StatusCode}: {responseBody}");

            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show($"Govee request failed (HTTP {(int)response.StatusCode}).\n{responseBody}");
                return false;
            }

            ApiCommandResponse apiResponse = JsonConvert.DeserializeObject<ApiCommandResponse>(responseBody);
            if (apiResponse is null || apiResponse.code != 200)
            {
                string message = apiResponse?.message ?? "The API returned an invalid response.";
                MessageBox.Show($"Govee rejected the command (code {apiResponse?.code.ToString() ?? "unknown"}).\n{message}");
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
            return false;
        }
    }

    private sealed class ApiCommandResponse
    {
        public int code { get; set; }
        public string message { get; set; }
    }
}
