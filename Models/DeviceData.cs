using System.Text.Json.Serialization;

namespace ControlContacto.Models;

public class DeviceData
{
    [JsonPropertyName("modo")]
    public string modo { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public object? data { get; set; }
}