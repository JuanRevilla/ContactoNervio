﻿﻿using System;
using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using ControlContacto.Models;

namespace ControlContacto.Services;

public class DataHandlerService
{
    public event Func<DeviceData, Task>? DataParsed;

    public string? Serialize(DeviceData data)
    {
        try
        {
            return JsonSerializer.Serialize(data);
        }
        catch (JsonException ex)
        {
            Debug.WriteLine($"Error al serializar JSON: {ex.Message}");
            return null;
        }
    }

    public void ParseAndRaiseEvent(string rawData)
    {
        var trimmedData = rawData.Trim();

        // Un filtro rápido para descartar mensajes que claramente no son un objeto JSON.
        // Un JSON válido de un objeto siempre empieza con '{' y termina con '}'.
        if (!trimmedData.StartsWith("{") || !trimmedData.EndsWith("}"))
        {
            // Opcional: registrar los mensajes que no son JSON para depuración.
            //Debug.WriteLine($"Mensaje descartado (no es un objeto JSON): {trimmedData}");
            return; // Descartamos el mensaje.
        }

       try
        {
            using (JsonDocument doc = JsonDocument.Parse(trimmedData))
            {
                // Comprobamos si el JSON tiene el formato estándar {"type": "...", "value": ...}
                if (doc.RootElement.TryGetProperty("type", out JsonElement typeElement) && typeElement.ValueKind == JsonValueKind.String)
                {
                    // Es un mensaje estándar, lo procesamos normalmente.
                    var deviceData = JsonSerializer.Deserialize<DeviceData>(trimmedData);
                    if (deviceData != null)
                    {
                        DataParsed?.Invoke(deviceData);
                    }
                }
                else
                {
                    // No es estándar. Asumimos que es el objeto de estado plano del dispositivo.
                    // Lo "desempaquetamos" en mensajes individuales.
                    foreach (JsonProperty property in doc.RootElement.EnumerateObject())
                    {
                        var individualData = new DeviceData
                        {
                            modo = property.Name,
                            data = GetPrimitiveValue(property.Value) // Extraemos el valor primitivo del JsonElement
                        };
                        DataParsed?.Invoke(individualData);
                    }
                }
            }
        }
        catch (JsonException ex)
        {
            Debug.WriteLine($"Error al deserializar JSON: {ex.Message} | Datos: {trimmedData}");
        }
    }

    /// <summary>
    /// Extrae el valor primitivo de un JsonElement (int, double, string, bool)
    /// para evitar pasar el JsonElement completo.
    /// </summary>
    private object? GetPrimitiveValue(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return element.GetString();
            case JsonValueKind.Number:
                if (element.TryGetInt32(out int intValue)) return intValue;
                if (element.TryGetInt64(out long longValue)) return longValue;
                return element.GetDouble(); // Fallback a double
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            default:
                // Para objetos o arrays complejos, clonamos el elemento para no perder datos.
                return element.Clone();
        }
    }
}