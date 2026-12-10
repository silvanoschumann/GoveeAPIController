using GoveeAPIController.src.Models;
using GoveeAPIController.src.Services;
using GoveeAPIController.src.Services.Implementation;
using GoveeAPIController.src.Services.Interfaces;
using GoveeAPIController.View;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;

namespace GoveeAPIController;

public partial class MainWindow : MetroWindow, INotifyPropertyChanged
{
    const int SLEEPTIME = 4000;
    private DeviceService _deviceService;
    private IApiService _apiService;
    private IHttpService _httpService;
    private OpenWeatherService _weatherService;
    private TemperatureControlView _temperatureControlView;
    private ColorControlView _colorControlView;
    private SegmentControlView _segmentControlView;
    private Button _selectedModeButton;
    private bool _isPowerCommandInProgress;

    public event PropertyChangedEventHandler PropertyChanged;

    private bool _isSwitchOn;

    public bool IsSwitchOn
    {
        get => _isSwitchOn;
        set
        {
            if (_isSwitchOn != value)
            {
                _isSwitchOn = value;
                OnPropertyChanged();
            }
        }
    }

    private string _heutigerSonnenuntergang;
    public string HeutigerSonnenuntergang
    {
        get => _heutigerSonnenuntergang;
        set
        {
            if (_heutigerSonnenuntergang != value)
            {
                _heutigerSonnenuntergang = value;
                OnPropertyChanged();
            }
        }
    }

    private string _letzteAktualisierung;
    public string LetzteAktualisierung
    {
        get => _letzteAktualisierung;
        set
        {
            if (_letzteAktualisierung != value)
            {
                _letzteAktualisierung = value;
                OnPropertyChanged();
            }
        }
    }

    public string Response => string.IsNullOrWhiteSpace(ResponseCode)
        ? "Noch keine Rückmeldung"
        : $"{ResponseCode} · {ResponseMessage}";

    private string _responseCode;
    public string ResponseCode
    {
        get => _responseCode;
        set
        {
            if (_responseCode != value)
            {
                _responseCode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Response));
            }
        }
    }

    private string _responseMessage;
    public string ResponseMessage
    {
        get => _responseMessage; set
        {
            if (_responseMessage != value)
            {
                _responseMessage = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Response));
            }
        }
    }


    private string _ApiKey;
    private bool _hasAPIKey;

    public string ApiKey
    {
        get => _ApiKey; set
        {
            if (_ApiKey != value)
            {
                _ApiKey = value;
                OnPropertyChanged();
            }
        }
    }

    public bool HasAPIKey
    {
        get => _hasAPIKey;
        set
        {
            if (_hasAPIKey != value)
            {
                _hasAPIKey = value;
                OnPropertyChanged();
            }
        }
    }

    public MainWindow()
    {
        InitializeComponent();
        this.DataContext = this;
        InitializeModeViews();
        MainImplementation();
    }

    private void InitializeModeViews()
    {
        _temperatureControlView = new TemperatureControlView(ApplyTemperatureAsync);
        _colorControlView = new ColorControlView(ApplyColorAsync);
        _segmentControlView = new SegmentControlView(ApplySegmentsAsync);
        ModeContentHost.Content = _temperatureControlView;
        SetSelectedMode(BtnTemperatureMode);
    }

    private async void MainImplementation()
    {
        GoveeApplication.LoadAppSettings();
        SetTheme();

        if (LookForApiKey())
        {
            InitializeServices();
            _temperatureControlView.SetCanApply(true);
            _colorControlView.SetCanApply(true);
            _segmentControlView.SetCanApply(true);
            await GetDeviceState();
            await TurnOnAfterSunset();
        }

    }

    private async Task TurnOnAfterSunset()
    {
        DateTimeOffset sunsetUtc = await _weatherService.GetSunsetAsync();
        DateTime sunsetLocal = sunsetUtc.LocalDateTime;
        HeutigerSonnenuntergang = $"{sunsetLocal:HH:mm}";


        if (DateTime.Now < sunsetLocal)
        {
            return;
        }

        if (IsSwitchOn != true)
        {
            await PutOnOff("on");
            IsSwitchOn = true;
        }
    }

    private void InitializeServices()
    {
        _deviceService = new DeviceService(GoveeApplication.Device, GoveeApplication.Model);
        _apiService = new ApiService();
        _httpService = new HttpService(_deviceService, _apiService);
        _weatherService = new OpenWeatherService();
    }

    private bool LookForApiKey()
    {
        ApiKey = GoveeApplication.ApiKey;
        if (!string.IsNullOrWhiteSpace(ApiKey))
        {
            HasAPIKey = true;
            return true;
        }
        return false;
    }

    protected void OnPropertyChanged([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }


    private async void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button)
        {
            return;
        }

        var dialogSetting = new MetroDialogSettings()
        {
            AffirmativeButtonText = "Ja",
            NegativeButtonText = "Nein",
            AnimateShow = true,
            AnimateHide = true
        };

        var erg = await this.ShowMessageAsync("ACHTUNG", "Wollen Sie die Anwendung wirklich schließen?", MessageDialogStyle.AffirmativeAndNegative, dialogSetting);

        if (erg == MessageDialogResult.Affirmative)
        {
            Application.Current.Shutdown();
        }
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button)
        {
            this.WindowState = WindowState.Minimized;
        }

    }

    private void TglBtnMaximize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton senderTglBtn)
        {
            this.WindowState = senderTglBtn.IsChecked == true ? WindowState.Maximized : WindowState.Normal;
        }

    }

    private void Grid_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            this.DragMove();
        }

    }

    private async void BtnBrightness_Click(object sender, RoutedEventArgs e)
    {
        int b = (int)brightness_slider.Value;
        await PutBrightness(b);
        await Task.Delay(SLEEPTIME);
    }

    public async Task PutColorTemp(int colorTemp)
    {
        await _httpService.SetColorTemp(colorTemp);
    }

    private async Task ApplyTemperatureAsync(int colorTemp)
    {
        await PutColorTemp(colorTemp);
        await Task.Delay(SLEEPTIME);
    }

    public async Task PutBrightness(int brightness)
    {
        await _httpService.SetBrightness(brightness);
    }

    public async Task<bool> PutOnOff(string OnOff)
    {
        return await _httpService.ToggleLight(OnOff);
    }

    public async Task PutColor(RgbColor color)
    {
        await _httpService.SetColor(color);
    }

    private async Task ApplyColorAsync(RgbColor color)
    {
        await PutColor(color);
        await Task.Delay(SLEEPTIME);
    }

    private async Task<bool> ApplySegmentsAsync(int[] segments, RgbColor color)
    {
        bool succeeded = await _httpService.SetSegmentColor(segments, color);
        if (succeeded)
        {
            await Task.Delay(SLEEPTIME);
        }

        return succeeded;
    }

    public async Task GetDeviceState()
    {
        var response = await _httpService.GetDeviceState();

        if (response != null)
        {
            SetSlider(response);
        }

    }

    private void SetSlider(DeviceStateResponse response)
    {
        if (response.data.properties[1].powerState == "on")
        {
            IsSwitchOn = true;
        }

        if (response.data.properties[1].powerState == "off")
        {
            IsSwitchOn = false;
        }

        LetzteAktualisierung = $"{DateTime.Now:HH:mm:ss}";
        ResponseCode = response.code.ToString();
        ResponseMessage = response.message;

        brightness_slider.Value = response.data.properties[2].brightness;
        _colorControlView.SetColor(response.data.properties[3].color);
        _temperatureControlView.SetTemperature(response.data.properties.Length == 5
            ? response.data.properties[4].colorTem ?? 2000
            : 2000);
    }

    private void BtnTemperatureMode_Click(object sender, RoutedEventArgs e)
    {
        ModeContentHost.Content = _temperatureControlView;
        SetSelectedMode(BtnTemperatureMode);
    }

    private void BtnColorMode_Click(object sender, RoutedEventArgs e)
    {
        ModeContentHost.Content = _colorControlView;
        SetSelectedMode(BtnColorMode);
    }

    private void BtnSegmentsMode_Click(object sender, RoutedEventArgs e)
    {
        ModeContentHost.Content = _segmentControlView;
        SetSelectedMode(BtnSegmentsMode);
    }

    private void SetSelectedMode(Button selectedButton)
    {
        _selectedModeButton = selectedButton;
        Button[] modeButtons = { BtnTemperatureMode, BtnColorMode, BtnSegmentsMode };
        foreach (Button button in modeButtons)
        {
            bool isSelected = button == selectedButton;
            button.Tag = isSelected ? "Selected" : null;
            button.BorderThickness = button == selectedButton
                ? new Thickness(2, 2, 2, 0)
                : new Thickness(1);
            if (button == selectedButton)
            {
                button.SetResourceReference(Control.BorderBrushProperty, "SliderColor");
            }
            else
            {
                button.ClearValue(Control.BorderBrushProperty);
            }
        }

        ModeContentBorder.SetResourceReference(Border.BorderBrushProperty, "SliderColor");
        ModeContentBorder.BorderThickness = new Thickness(2, 0, 2, 2);
        UpdateModeTopBorder();
    }

    private void ModeCardContent_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateModeTopBorder();
    }

    private void UpdateModeTopBorder()
    {
        if (_selectedModeButton is null || ModeCardContent.ActualWidth <= 0 || _selectedModeButton.ActualWidth <= 0)
        {
            return;
        }

        Point selectedTabOrigin = _selectedModeButton
            .TransformToVisual(ModeCardContent)
            .Transform(new Point(0, 0));
        double selectedTabStart = Math.Clamp(selectedTabOrigin.X, 0, ModeCardContent.ActualWidth);
        double selectedTabEnd = Math.Clamp(selectedTabOrigin.X + _selectedModeButton.ActualWidth, 0, ModeCardContent.ActualWidth);

        ModeTopLeftLine.Width = selectedTabStart;
        ModeTopRightLine.Width = Math.Max(0, ModeCardContent.ActualWidth - selectedTabEnd);
    }

    private async void TglBtnSwitch_Click(object sender, RoutedEventArgs e)
    {
        if (_isPowerCommandInProgress)
        {
            return;
        }

        bool requestedOn = TglBtnSwitch.IsChecked == true;
        _isPowerCommandInProgress = true;
        TglBtnSwitch.SetCurrentValue(UIElement.IsEnabledProperty, false);

        try
        {
            bool succeeded = await PutOnOff(requestedOn ? "on" : "off");
            if (!succeeded)
            {
                IsSwitchOn = !requestedOn;
            }
        }
        finally
        {
            _isPowerCommandInProgress = false;
            TglBtnSwitch.SetCurrentValue(UIElement.IsEnabledProperty, HasAPIKey);
        }
    }

    private async void BtnDeviceState_Click(object sender, RoutedEventArgs e)
    {
        await GetDeviceState();
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsView settingsView = new()
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        settingsView.ShowDialog();
    }

    public static void SetTheme()
    {
        string theme = GoveeApplication.CurrentTheme.Path;
        var uri = new Uri(theme, UriKind.Relative);
        ResourceDictionary resourceDict = new() { Source = uri };

        var mergedDictionaries = Application.Current.Resources.MergedDictionaries;
        var existingTheme = mergedDictionaries.FirstOrDefault(dictionary =>
            dictionary.Source is not null &&
            (dictionary.Source.OriginalString.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
             dictionary.Source.OriginalString.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)));

        if (existingTheme is not null)
        {
            mergedDictionaries.Remove(existingTheme);
        }

        mergedDictionaries.Add(resourceDict);
    }

}
