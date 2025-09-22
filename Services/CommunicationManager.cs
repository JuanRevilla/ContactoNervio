using System;
using System.Threading.Tasks;
using ControlContacto.Models;

namespace ControlContacto.Services;

public enum ConnectionType { None, Mqtt, Serial }

public class CommunicationManager
{
    private readonly MqttService _mqttService;
    private readonly SerialService _serialService;
    private readonly DataHandlerService _dataHandler;

    public ConnectionType CurrentConnection { get; private set; } = ConnectionType.None;

    public event Func<DeviceData, Task>? DataReceivedAsync;

    public CommunicationManager(MqttService mqttService, SerialService serialService, DataHandlerService dataHandler)
    {
        _mqttService = mqttService;
        _serialService = serialService;
        _dataHandler = dataHandler;

        // Propagamos los eventos de los servicios hacia el ViewModel
        _mqttService.MessageReceivedAsync += rawData =>
        {
            _dataHandler.ParseAndRaiseEvent(rawData);
            return Task.CompletedTask;
        };
        _serialService.DataReceivedAsync += rawData =>
        {
            _dataHandler.ParseAndRaiseEvent(rawData);
            return Task.CompletedTask;
        };
        _dataHandler.DataParsed += parsedData => DataReceivedAsync?.Invoke(parsedData) ?? Task.CompletedTask;
    }

    public async Task ConnectMqttAsync(string subscribeTopic, string publishTopic)
    {
        await _mqttService.ConnectAsync(subscribeTopic);
        CurrentConnection = ConnectionType.Mqtt;
    }

    public void ConnectSerial(string port, int baudRate)
    {
        _serialService.Connect(port, baudRate);
        CurrentConnection = ConnectionType.Serial;
    }

    public async Task DisconnectAsync()
    {
        if (CurrentConnection == ConnectionType.Mqtt)
        {
            await _mqttService.DisconnectAsync();
        }
        else if (CurrentConnection == ConnectionType.Serial)
        {
            _serialService.Disconnect();
        }
        CurrentConnection = ConnectionType.None;
    }

    public async Task SendDataAsync(DeviceData data, string? publishTopic = null)
    {
        var jsonPayload = _dataHandler.Serialize(data);
        if (string.IsNullOrEmpty(jsonPayload)) return;

        if (CurrentConnection == ConnectionType.Mqtt)
        {
            if (string.IsNullOrEmpty(publishTopic))
            {
                throw new ArgumentNullException(nameof(publishTopic), "El topic de publicación es necesario para MQTT.");
            }
            await _mqttService.PublishAsync(publishTopic, jsonPayload);
        }
        else if (CurrentConnection == ConnectionType.Serial)
        {
            _serialService.Write(jsonPayload);
        }
    }
}