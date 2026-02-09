using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ParkHausTimerApp;

public partial class MainPage : ContentPage, INotifyPropertyChanged
{
    private ObservableCollection<ParkingTimer> _timers;
    private int _timerCounter = 0;

    public ObservableCollection<ParkingTimer> Timers
    {
        get => _timers;
        set
        {
            _timers = value;
            OnPropertyChanged();
        }
    }

    public MainPage()
    {
        InitializeComponent();
        Timers = new ObservableCollection<ParkingTimer>();
        BindingContext = this;

        // Update-Tick alle Sekunden
        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            foreach (var timer in Timers.Where(t => t.IsRunning))
            {
                timer.UpdateElapsedTime();
            }
            return true;
        });
    }

    private void OnStartTimerClicked(object sender, EventArgs e)
    {
        // Kosten pro Minute auslesen
        decimal costPerMinute = 0.10m; // Standard
        if (decimal.TryParse(CostPerMinuteEntry.Text?.Replace(",", "."),
            System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture,
            out var parsedCost))
        {
            costPerMinute = parsedCost;
        }

        _timerCounter++;
        var newTimer = new ParkingTimer
        {
            Name = $"Parkvorgang {_timerCounter}",
            StartTime = DateTime.Now,
            IsRunning = true,
            CostPerMinute = costPerMinute
        };
        Timers.Add(newTimer);
    }

    private void OnToggleTimerClicked(object sender, EventArgs e)
    {
        var button = (Button)sender;
        var timer = (ParkingTimer)button.CommandParameter;

        if (timer.IsRunning)
        {
            timer.Stop();
        }
        else
        {
            timer.Resume();
        }
    }

    private async void OnRenameTimerClicked(object sender, EventArgs e)
    {
        var button = (Button)sender;
        var timer = (ParkingTimer)button.CommandParameter;

        string result = await DisplayPromptAsync(
            "Timer umbenennen",
            "Neuer Name:",
            initialValue: timer.Name,
            maxLength: 50,
            placeholder: "Name eingeben");

        if (!string.IsNullOrWhiteSpace(result))
        {
            timer.Name = result;
        }
    }

    private async void OnDeleteTimerClicked(object sender, EventArgs e)
    {
        var button = (Button)sender;
        var timer = (ParkingTimer)button.CommandParameter;

        bool confirm = await DisplayAlert(
            "Löschen",
            $"Timer '{timer.Name}' wirklich löschen?",
            "Ja",
            "Nein");

        if (confirm)
        {
            Timers.Remove(timer);
        }
    }
}

// Mini-Model (erweitert)
public class ParkingTimer : INotifyPropertyChanged
{
    private string _name;
    public string Name
    {
        get => _name;
        set
        {
            _name = value;
            OnPropertyChanged(nameof(Name));
        }
    }

    public DateTime StartTime { get; set; }
    public decimal CostPerMinute { get; set; }

    private TimeSpan _totalElapsed = TimeSpan.Zero;
    private DateTime? _lastResumeTime;

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            _isRunning = value;
            OnPropertyChanged(nameof(IsRunning));
            OnPropertyChanged(nameof(ButtonText));
            OnPropertyChanged(nameof(ButtonColor));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusColor));
        }
    }

    private string _elapsedTime;
    public string ElapsedTime
    {
        get => _elapsedTime;
        set
        {
            _elapsedTime = value;
            OnPropertyChanged(nameof(ElapsedTime));
        }
    }

    private string _costText;
    public string CostText
    {
        get => _costText;
        set
        {
            _costText = value;
            OnPropertyChanged(nameof(CostText));
        }
    }

    public string ButtonText => IsRunning ? "🛑" : "▶";
    public Color ButtonColor => IsRunning ? Colors.Red : Colors.Green;
    public string StatusText => IsRunning ? "Läuft..." : "Gestoppt";
    public Color StatusColor => IsRunning ? Colors.Green : Colors.Orange;
    public string RateText => $"{CostPerMinute:F2} €/min";

    public ParkingTimer()
    {
        ElapsedTime = "00:00:00";
        CostText = "Kosten: 0,00 €";
        _lastResumeTime = DateTime.Now;
    }

    public void UpdateElapsedTime()
    {
        if (!IsRunning || !_lastResumeTime.HasValue) return;

        var currentElapsed = _totalElapsed + (DateTime.Now - _lastResumeTime.Value);
        ElapsedTime = $"{(int)currentElapsed.TotalHours:D2}:{currentElapsed.Minutes:D2}:{currentElapsed.Seconds:D2}";

        // Kosten berechnen
        decimal totalMinutes = (decimal)currentElapsed.TotalMinutes;
        decimal cost = totalMinutes * CostPerMinute;
        CostText = $"Kosten: {cost:F2} €";
    }

    public void Stop()
    {
        if (!IsRunning || !_lastResumeTime.HasValue) return;

        _totalElapsed += DateTime.Now - _lastResumeTime.Value;
        _lastResumeTime = null;
        IsRunning = false;

        // Finale Kosten aktualisieren
        decimal totalMinutes = (decimal)_totalElapsed.TotalMinutes;
        decimal cost = totalMinutes * CostPerMinute;
        CostText = $"Kosten: {cost:F2} €";
    }

    public void Resume()
    {
        if (IsRunning) return;

        _lastResumeTime = DateTime.Now;
        IsRunning = true;
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}