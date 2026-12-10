using GoveeAPIController.src.Models;
using GoveeAPIController.src.Services.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace GoveeAPIController.View;

public partial class SegmentControlView : MahApps.Metro.Controls.MetroWindow
{
    private readonly IHttpService _httpService;

    public SegmentControlView(IHttpService httpService)
    {
        _httpService = httpService;
        InitializeComponent();
        UpdateColorPreview();
    }

    private void ColorSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (ColorPreview is not null &&
            RedSlider is not null &&
            GreenSlider is not null &&
            BlueSlider is not null)
        {
            UpdateColorPreview();
        }
    }

    private void UpdateColorPreview()
    {
        ColorPreview.Background = new SolidColorBrush(Color.FromRgb(
            (byte)RedSlider.Value,
            (byte)GreenSlider.Value,
            (byte)BlueSlider.Value));
    }

    private async void Apply_Click(object sender, RoutedEventArgs e)
    {
        int[] selectedSegments = FindVisualChildren<ToggleButton>(this)
            .Where(button => button.Tag is not null && button.IsChecked == true)
            .Select(button => System.Convert.ToInt32(button.Tag))
            .ToArray();

        if (selectedSegments.Length == 0)
        {
            StatusText.Text = "Bitte wähle mindestens ein Segment aus.";
            return;
        }

        ApplyButton.IsEnabled = false;
        StatusText.Text = "Farbe wird übertragen …";

        try
        {
            bool succeeded = await _httpService.SetSegmentColor(selectedSegments, new RgbColor
            {
                r = (short)RedSlider.Value,
                g = (short)GreenSlider.Value,
                b = (short)BlueSlider.Value
            });

            StatusText.Text = succeeded ? "Farbe wurde angewendet." : "Übertragung fehlgeschlagen.";
        }
        finally
        {
            ApplyButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typedChild)
            {
                yield return typedChild;
            }

            foreach (T descendant in FindVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
