namespace Solar_Mind_AI.Models;

public class SolarPanelData
{
    public string PanelId { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public double? Temperature { get; set; }

    public double? Voltage { get; set; }

    public double? Current { get; set; }

    public double? Power { get; set; }

    public string LastCleaned { get; set; } = string.Empty;
}