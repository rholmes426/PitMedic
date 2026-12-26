using System.Windows;
using System.Windows.Controls;
using PitMedic.Models;
using PitMedic.Services;

namespace PitMedic;

public partial class HardwareOverview : UserControl
{
    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register(nameof(Columns), typeof(int), typeof(HardwareOverview),
            new PropertyMetadata(4), value => value is int count && count is 2 or 4);

    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public HardwareOverview() => InitializeComponent();

    internal void Update(TelemetrySample sample, bool fahrenheit)
    {
        Gauge(CpuBar, CpuValue, sample.CpuLoadPct);
        Gauge(GpuBar, GpuValue, sample.GpuLoadPct);
        Gauge(RamBar, RamValue, HardwarePresentation.Percent(sample.MemoryLoadPct)
            ?? HardwarePresentation.MemoryPercent(sample.MemoryUsedMb, sample.MemoryTotalMb));
        Gauge(VramBar, VramValue, HardwarePresentation.MemoryPercent(sample.GpuMemoryUsedMb, sample.GpuMemoryTotalMb));
        CpuDetail.Text = HardwarePresentation.TemperatureDetail(sample.CpuTempC, fahrenheit);
        GpuDetail.Text = HardwarePresentation.TemperatureDetail(sample.GpuTempC, fahrenheit);
        RamDetail.Text = HardwarePresentation.MemoryDetail(sample.MemoryUsedMb, sample.MemoryTotalMb);
        VramDetail.Text = HardwarePresentation.MemoryDetail(sample.GpuMemoryUsedMb, sample.GpuMemoryTotalMb);
    }

    private static void Gauge(ProgressBar bar, TextBlock text, float? raw)
    {
        var value = HardwarePresentation.Percent(raw);
        bar.Value = value ?? 0;
        bar.Opacity = value.HasValue ? 1 : 0.45;
        text.Text = value.HasValue ? $"{value:0}%" : "—";
        bar.ToolTip = value.HasValue ? $"{value:0}% used" : "Reading unavailable";
        text.ToolTip = bar.ToolTip;
    }
}
