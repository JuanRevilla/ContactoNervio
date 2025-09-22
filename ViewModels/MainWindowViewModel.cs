﻿﻿﻿﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media;
using System.Collections.ObjectModel;
using System.Linq;
using ControlContacto.Services;
using System.Threading.Tasks;
using ControlContacto.Views;
using ControlContacto.Models;
using System.Text.Json;
using System;
using Avalonia.Threading;

namespace ControlContacto.ViewModels;

public partial class MainWindowViewModel : ViewModelBase, IDisposable
{
    private readonly CommunicationManager _communicationManager;
    private readonly SerialService _serialService;
    private readonly DataHandlerService _dataHandler;

    // --- Propiedades para la Pestaña MQTT ---
    [ObservableProperty]
    private string _mqttSubscribeTopic = "/Contacto1/PlacaAPC";
    [ObservableProperty]
    private string _mqttPublishTopic = "/Contacto1/PCAPlaca";
    [ObservableProperty]
    private bool _isMqttConnected = false;
    [ObservableProperty]
    private bool _isSerialConnected = false;

    [ObservableProperty]
    private string _mqttConnectButtonText = "Conectar";
    [ObservableProperty]
    private string _serialConnectButtonText = "Conectar";
    // --- Propiedades para la Pestaña Serial ---
    [ObservableProperty]
    private ObservableCollection<string> _serialPorts = new();
    [ObservableProperty]
    private string? _selectedSerialPort;
    [ObservableProperty]
    private ObservableCollection<int> _baudRates = new() { 9600, 19200, 38400, 57600, 115200 };
    [ObservableProperty]
    private int _selectedBaudRate = 115200;

    // --- Propiedades para los Indicadores Superiores ---
    [ObservableProperty]
    private string _modoOperacion = "Local";

    [ObservableProperty]
    private int _numeroToques = 0;

    [ObservableProperty]
    private IBrush _contactoColor = Brushes.Gray;

    // --- Propiedades para el Altavoz ---
    [ObservableProperty]
    private double _frecuencia = 1000;

    [ObservableProperty]
    private double _duracion = 200;

    // --- Propiedades para el Control General ---
    [ObservableProperty]
    private string _onOffButtonText = "OFF";
    private bool _isOn = false;

    [ObservableProperty]
    private string _lightButtonText = "Luz OFF";
    private bool _isLightOn = false;

    // --- Propiedades para los Ajustes ---
    [ObservableProperty]
    private int _valorAjustable = 50;

    [ObservableProperty]
    private int _modoSensorIndex = 0;

    // --- Propiedades para el Log Viewer ---
    [ObservableProperty]
    private ObservableCollection<string> _logMessages = new();

    private const int MaxLogEntries = 200;
    private LogViewerWindow? _logViewerWindow;

    public MainWindowViewModel()
    {
        var mqttService = new MqttService();
        _serialService = new SerialService();
        _dataHandler = new DataHandlerService();
        _communicationManager = new CommunicationManager(mqttService, _serialService, _dataHandler);

        // Escuchamos los datos que llegan del CommunicationManager
        _communicationManager.DataReceivedAsync += OnDataReceived;

        // Escuchamos los datos crudos directamente del servicio serie para logging
        _serialService.DataReceivedAsync += LogRawSerialData;

        // Rellenamos los puertos serie disponibles
        RefreshSerialPorts();
    }

    [RelayCommand]
    private async Task ToggleMqttConnection()
    {
        if (IsMqttConnected)
        {
            // Desconectar
            await _communicationManager.DisconnectAsync();
            IsMqttConnected = false;
            MqttConnectButtonText = "Conectar";
        }
        else
        {
            // Conectar
            await _communicationManager.ConnectMqttAsync(MqttSubscribeTopic, MqttPublishTopic);
            IsMqttConnected = true;
            MqttConnectButtonText = "Desconectar";
        }
    }

    [RelayCommand]
    private void RefreshSerialPorts()
    {
        SerialPorts.Clear();
        foreach (var port in _serialService.GetAvailablePorts())
        {
            SerialPorts.Add(port);
        }
        SelectedSerialPort = SerialPorts.FirstOrDefault();
    }

    [RelayCommand]
    private async Task ConectarSerial()
    {
        if (IsSerialConnected)
        {
            // Desconectar
            await _communicationManager.DisconnectAsync();
            IsSerialConnected = false;
            SerialConnectButtonText = "Conectar";
        }
        else
        {
            // Conectar
            if (SelectedSerialPort is null) return;
            _communicationManager.ConnectSerial(SelectedSerialPort, SelectedBaudRate);
            IsSerialConnected = true;
            SerialConnectButtonText = "Desconectar";
        }
    }
    
    [RelayCommand]
    private async Task AplicarAltavoz()
    {
        var command = new DeviceData
        {
            modo = "Altavoz",
            data = new { frecuencia = Frecuencia, duracion = Duracion } // Enviamos un objeto anónimo
        };
        Log($"--> OUT: {_dataHandler.Serialize(command) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(command, MqttPublishTopic);
    }

    [RelayCommand]
    private async Task ToggleOnOff() //Cambiar este metodo Este metodo envia el comando de start
    {
        // El estado _isOn se actualiza DESPUÉS de enviar el comando actual.
        // Por lo tanto, si _isOn es 'false', significa que estamos a punto de encenderlo.
        // El dispositivo debe recibir el estado al que queremos cambiar.
        _isOn = !_isOn;
        OnOffButtonText = _isOn ? "ON" : "OFF";
        var command = new DeviceData
        {
            modo = "toggleRunningState",
            data = _isOn ? "True" : "False"
        };
        Log($"--> OUT: {_dataHandler.Serialize(command) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(command, MqttPublishTopic);
    }

    [RelayCommand]
    private async Task ToggleLight()
    {
        _isLightOn = !_isLightOn;
        LightButtonText = _isLightOn ? "Luz ON" : "Luz OFF";
        var command = new DeviceData
        {
            modo = "toggleLight",
            data = _isLightOn ? "True" : "False"
        };
        Log($"--> OUT: {_dataHandler.Serialize(command) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(command, MqttPublishTopic);
    }

    [RelayCommand]
    private async Task ReiniciarToques() //Cambiar este metodo
    {
        var command = new DeviceData { modo = "RESET_TOUCHES" };
        Log($"--> OUT: {_dataHandler.Serialize(command) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(command, MqttPublishTopic);
        NumeroToques = 0; // Actualización optimista en la UI
    }

    [RelayCommand]
    private async Task BuscarActualizacionOta()
    {
        var command = new DeviceData { modo = "OTA" };
        Log($"--> OUT: {_dataHandler.Serialize(command) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(command, MqttPublishTopic);
    }
    [RelayCommand]
    private async Task AplicarAjuste() //Cambiar este metodo
    {
        // 1. Enviar el valor ajustable por separado
        var valueCommand = new DeviceData
        {
            modo = "setAdjustableValue",
            data = ValorAjustable
        };
        Log($"--> OUT: {_dataHandler.Serialize(valueCommand) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(valueCommand, MqttPublishTopic);

        // 2. Enviar el modo del sensor por separado
        string modoSensor = ModoSensorIndex == 1 ? "Picos" : "Valor";
        var modeCommand = new DeviceData
        {
            modo = "setSensorMode",
            data = modoSensor
        };
        Log($"--> OUT: {_dataHandler.Serialize(modeCommand) ?? "Serialization Error"}");
        await _communicationManager.SendDataAsync(modeCommand, MqttPublishTopic);
    }

    [RelayCommand]
    private void ShowLogViewer()
    {
        // Si la ventana ya está abierta y visible, la traemos al frente.
        if (_logViewerWindow != null && _logViewerWindow.IsVisible)
        {
            _logViewerWindow.Activate();
            return;
        }

        // Si la ventana no existe o fue cerrada, creamos una nueva.
        _logViewerWindow = new LogViewerWindow(LogMessages);
        
        // Limpiamos la referencia cuando el usuario la cierra, para poder abrirla de nuevo.
        _logViewerWindow.Closed += (s, e) => _logViewerWindow = null; 
        
        _logViewerWindow.Show();
    }

    partial void OnValorAjustableChanged(int value)
    {
        if (value < 0)
        {
            // Aseguramos que el valor no sea negativo, ajustándolo a 0.
            ValorAjustable = 0;
        }
    }

    private void Log(string message)
    {
        // Aseguramos que la actualización de la colección se haga en el hilo de la UI
        Dispatcher.UIThread.InvokeAsync(() =>
        {
            var timestampedMessage = $"{DateTime.Now:HH:mm:ss.fff}: {message}";
            LogMessages.Add(timestampedMessage);

            // Mantenemos el log con un tamaño manejable para no consumir demasiada memoria
            if (LogMessages.Count > MaxLogEntries)
            {
                LogMessages.RemoveAt(0);
            }
        });
    }

    private Task LogRawSerialData(string rawData)
    {
        Log($"<-- IN: {rawData}");
        return Task.CompletedTask;
    }

    private Task OnDataReceived(DeviceData data)
    {
        // Es CRUCIAL despachar las actualizaciones de la UI al hilo principal.
        Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            //La placa envia modoOperacion (Local / Remoto), Modo Sensor (Picos, Umbral), frecuencia, duracion, valorAjustable,toques
            try
            {
                switch (data.modo) //Creo que lo mando mal 
                {
                    case "modoOperacion":
                        ModoOperacion = Convert.ToString(data.data) ?? "Desconocido";
                        break;
                    case "modoSensor":
                        var sensorMode = Convert.ToString(data.data);
                        ModoSensorIndex = "Picos".Equals(sensorMode, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                        break;
                    case "frecuencia":
                        Frecuencia = Convert.ToDouble(data.data);
                        break;
                    case "duracion":
                        Duracion = Convert.ToDouble(data.data);
                        break;
                    case "valorAjustable":
                        ValorAjustable = Convert.ToInt32(data.data);
                        break;
                    case "toques":
                        NumeroToques = Convert.ToInt32(data.data);
                        break;
                    case "Estado":
                        var estado = Convert.ToInt32(data.data);
                        ContactoColor = estado switch
                        {
                            0 => Brushes.Yellow,
                            2 => Brushes.Green,
                            1 => Brushes.Red,
                            _ => Brushes.Gray
                        };
                        break;
                    default:
                        // Opcional: registrar tipos no reconocidos para depuración.
                        // System.Diagnostics.Debug.WriteLine($"Tipo de dato no manejado: {data.Type}");
                        break;
                }
            }
            catch (Exception ex)
            {
                // El error de procesamiento ya se registra, pero usamos el objeto 'data' para más detalle
                var errorValue = data.data is JsonElement je
                    ? je.GetRawText()
                    : Convert.ToString(data.data);

                Log($"### ERROR procesando dato: {ex.Message} | Tipo: {data.modo}, Valor: {errorValue}");
            }
        });

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _serialService.Dispose();
        GC.SuppressFinalize(this);
    }
}
