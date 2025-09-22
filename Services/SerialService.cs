﻿﻿using System;
using System.IO.Ports;
using System.Text;
using System.Threading.Tasks;

namespace ControlContacto.Services;

public class SerialService : IDisposable
{
    private SerialPort? _serialPort;
    private readonly StringBuilder _serialBuffer = new();
    public event Func<string, Task>? DataReceivedAsync;

    public string[] GetAvailablePorts() => SerialPort.GetPortNames();

    public void Connect(string portName, int baudRate)
    {
        try
        {
            if (_serialPort?.IsOpen ?? false) Disconnect();

            _serialPort = new SerialPort(portName, baudRate);
            _serialPort.DataReceived += (s, e) =>
            {
                // Acumulamos los datos recibidos en nuestro búfer
                var data = _serialPort.ReadExisting();
                _serialBuffer.Append(data);

                // Procesamos línea por línea (los mensajes completos)
                while (_serialBuffer.ToString().Contains('\n'))
                {
                    string message = _serialBuffer.ToString();
                    int lineEnd = message.IndexOf('\n');
                    string completeLine = message.Substring(0, lineEnd).Trim();
                    
                    DataReceivedAsync?.Invoke(completeLine);
                    _serialBuffer.Remove(0, lineEnd + 1);
                }
            };
            _serialPort.Open();
            System.Diagnostics.Debug.WriteLine($"Servicio Serial conectado a {portName}.");
        }
        catch (Exception e)
        {
            System.Diagnostics.Debug.WriteLine($"Error al conectar al puerto serie: {e.Message}");
            throw;
        }
    }

    public void Write(string data)
    {
        if (_serialPort?.IsOpen ?? false)
        {
            try
            {
                // Usamos WriteLine para asegurar que se envía un terminador de línea (\n),
                // que es lo que la mayoría de los dispositivos esperan para procesar un comando.
                _serialPort.WriteLine(data);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al escribir en el puerto serie: {ex.Message}");
            }
        }
    }

    public void Disconnect() => _serialPort?.Close();

    public void Dispose() => _serialPort?.Dispose();
}