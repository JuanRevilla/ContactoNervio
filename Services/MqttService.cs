using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Formatter;
using System;
using System.Text;
using System.Threading.Tasks;

namespace ControlContacto.Services;

public class MqttService
{
    private readonly IMqttClient _mqttClient;
    public event Func<string, Task>? MessageReceivedAsync;

    public MqttService()
    {
        var factory = new MqttFactory();
        _mqttClient = factory.CreateMqttClient();

        _mqttClient.ApplicationMessageReceivedAsync += e =>
        {
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
            MessageReceivedAsync?.Invoke(payload);
            return Task.CompletedTask;
        };
    }

    public async Task ConnectAsync(string subscribeTopic)
    {
        var options = new MqttClientOptionsBuilder()
            .WithClientId("ControlContacto")
            .WithProtocolVersion(MqttProtocolVersion.V500)
            .WithCleanSession()
            .WithTcpServer("192.168.236.209", 6209)
            .WithCredentials("contactoPC", "PCnervio")
            .Build();
        await _mqttClient.ConnectAsync(options);
        await _mqttClient.SubscribeAsync(new MqttTopicFilterBuilder().WithTopic(subscribeTopic).Build());
        System.Diagnostics.Debug.WriteLine("Servicio MQTT conectado y suscrito.");
    }

    public async Task PublishAsync(string topic, string payload)
    {
        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .Build();
        await _mqttClient.PublishAsync(message);
    }

    public async Task DisconnectAsync() => await _mqttClient.DisconnectAsync();
}