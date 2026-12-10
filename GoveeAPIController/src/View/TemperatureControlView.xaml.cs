using System.Windows.Media;

namespace GoveeAPIController.View;

public partial class TemperatureControlView : UserControl
{
    private readonly Func<int, Task> _applyTemperature;
    private bool _canApply;

    public TemperatureControlView(Func<int, Task> applyTemperature)
    {
        _applyTemperature = applyTemperature;
        InitializeComponent();
        UpdatePreview();
    }

    public void SetTemperature(double value)
    {
        ColorTemperatureSlider.Value = value;
    }

    public void SetCanApply(bool canApply)
    {
        _canApply = canApply;
        ApplyTemperatureButton.IsEnabled = canApply;
    }

    private void ColorTemperatureSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ColorTemperaturePreview is not null && ColorTemperatureSlider is not null)
        {
            UpdatePreview();
        }
    }

    private void UpdatePreview()
    {
        double progress = Math.Clamp((ColorTemperatureSlider.Value - ColorTemperatureSlider.Minimum) /
            (ColorTemperatureSlider.Maximum - ColorTemperatureSlider.Minimum), 0, 1);
        byte red = (byte)Math.Round(255 + (224 - 255) * progress);
        byte green = (byte)Math.Round(238 + (244 - 238) * progress);
        byte blue = (byte)Math.Round(216 + (255 - 216) * progress);
        ColorTemperaturePreview.Background = new SolidColorBrush(Color.FromRgb(red, green, blue));
    }

    private async void ApplyTemperature_Click(object sender, RoutedEventArgs e)
    {
        ApplyTemperatureButton.IsEnabled = false;
        try
        {
            await _applyTemperature((int)ColorTemperatureSlider.Value);
        }
        finally
        {
            ApplyTemperatureButton.IsEnabled = _canApply;
        }
    }
}
