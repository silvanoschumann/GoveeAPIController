using GoveeAPIController.src.Models;
using System.Windows.Media;

namespace GoveeAPIController.View;

public partial class ColorControlView : UserControl
{
    private readonly Func<RgbColor, Task> _applyColor;
    private bool _canApply;

    public ColorControlView(Func<RgbColor, Task> applyColor)
    {
        _applyColor = applyColor;
        InitializeComponent();
        UpdatePreview();
    }

    public void SetColor(RgbColor color)
    {
        RedSlider.Value = color.r;
        GreenSlider.Value = color.g;
        BlueSlider.Value = color.b;
    }

    public void SetCanApply(bool canApply)
    {
        _canApply = canApply;
        ApplyColorButton.IsEnabled = canApply;
    }

    private void ColorSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (RgbColorPreview is not null && RedSlider is not null && GreenSlider is not null && BlueSlider is not null)
        {
            UpdatePreview();
        }
    }

    private void UpdatePreview()
    {
        RgbColorPreview.Background = new SolidColorBrush(Color.FromRgb(
            (byte)RedSlider.Value,
            (byte)GreenSlider.Value,
            (byte)BlueSlider.Value));
    }

    private async void ApplyColor_Click(object sender, RoutedEventArgs e)
    {
        ApplyColorButton.IsEnabled = false;
        try
        {
            await _applyColor(new RgbColor
            {
                r = (short)RedSlider.Value,
                g = (short)GreenSlider.Value,
                b = (short)BlueSlider.Value
            });
        }
        finally
        {
            ApplyColorButton.IsEnabled = _canApply;
        }
    }
}
