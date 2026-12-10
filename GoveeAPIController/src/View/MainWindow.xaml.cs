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
        MainImplementation();
        InitializeComponent();
        this.DataContext = this;
        UpdateColorPreviews();
    }

    private async void MainImplementation()
    {
        GoveeApplication.LoadAppSettings();
        SetTheme();

        if (LookForApiKey())
        {
            InitializeServices();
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

    private async void BtnColorTemp_Click(object sender, RoutedEventArgs e)
    {
        await PutColorTemp((int)colorTemp_slider.Value);
        await Task.Delay(SLEEPTIME);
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
        blue_slider.Value = response.data.properties[3].color.b;
        red_slider.Value = response.data.properties[3].color.r;
        green_slider.Value = response.data.properties[3].color.g;
        colorTemp_slider.Value = response.data.properties.Length == 5 ? (double)response.data.properties[4].colorTem : 2000;
        UpdateColorPreviews();
    }

    private void ColorSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (RgbColorPreview is not null &&
            ColorTempPreview is not null &&
            red_slider is not null && blue_slider is not null && green_slider is not null && colorTemp_slider is not null)
        {
            UpdateColorPreviews();
        }
    }

    private void UpdateColorPreviews()
    {
        if (RgbColorPreview is not null)
        {
            RgbColorPreview.Background = new SolidColorBrush(Color.FromRgb(
                (byte)red_slider.Value,
                (byte)green_slider.Value,
                (byte)blue_slider.Value));
        }

        if (ColorTempPreview is not null)
        {
            // Keep the preview close to white while showing the warm-to-cool shift.
            double progress = Math.Clamp((colorTemp_slider.Value - colorTemp_slider.Minimum) /
                (colorTemp_slider.Maximum - colorTemp_slider.Minimum), 0, 1);
            byte red = (byte)Math.Round(255 + (224 - 255) * progress);
            byte green = (byte)Math.Round(238 + (244 - 238) * progress);
            byte blue = (byte)Math.Round(216 + (255 - 216) * progress);
            ColorTempPreview.Background = new SolidColorBrush(Color.FromRgb(red, green, blue));
        }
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

    private async void BtnColor_Click(object sender, RoutedEventArgs e)
    {
        RgbColor color = new()
        {
            r = (short)red_slider.Value,
            b = (short)blue_slider.Value,
            g = (short)green_slider.Value
        };
        await PutColor(color);
        await Task.Delay(SLEEPTIME);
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

    private void BtnSegments_Click(object sender, RoutedEventArgs e)
    {
        SegmentControlView segmentView = new(_httpService)
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        segmentView.ShowDialog();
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
