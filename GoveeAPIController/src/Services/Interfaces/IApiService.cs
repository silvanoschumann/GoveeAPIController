using GoveeAPIController.src.Models;

using System.Collections.Generic;

namespace GoveeAPIController.src.Services.Interfaces;

public interface IApiService
{
    Task<bool> SendCommand<T>(Command<T> command);
    Task<DeviceStateResponse> GetDeviceState(string device, string model);
    Task<bool> SetSegmentColor(IEnumerable<int> segments, RgbColor color);
}
