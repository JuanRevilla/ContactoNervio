using Avalonia.Controls;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace ControlContacto.Views;

public partial class LogViewerWindow : Window
{
    private readonly ObservableCollection<string> _logMessages;

    // Constructor para el diseñador de Avalonia
    public LogViewerWindow()
    {
        InitializeComponent();
        _logMessages = new ObservableCollection<string> { "Log viewer design mode." };
        LogListBox.ItemsSource = _logMessages;
    }

    // Constructor principal que se usa en la aplicación
    public LogViewerWindow(ObservableCollection<string> logMessages)
    {
        InitializeComponent();
        _logMessages = logMessages;
        LogListBox.ItemsSource = _logMessages;

        // Asignamos la acción de limpiar al botón
        ClearButton.Click += (s, e) => _logMessages.Clear();

        // Nos suscribimos a los cambios para el auto-scroll
        _logMessages.CollectionChanged += LogMessages_CollectionChanged;

        // Nos aseguramos de limpiar la suscripción cuando la ventana se cierra para evitar fugas de memoria
        this.Closed += (s, e) => _logMessages.CollectionChanged -= LogMessages_CollectionChanged;
    }

    private void LogMessages_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Si se añade un nuevo mensaje, hacemos que la lista se desplace al último elemento.
        if (e.Action == NotifyCollectionChangedAction.Add && LogListBox.ItemCount > 0)
        {
            LogListBox.ScrollIntoView(LogListBox.ItemCount - 1);
        }
    }
}