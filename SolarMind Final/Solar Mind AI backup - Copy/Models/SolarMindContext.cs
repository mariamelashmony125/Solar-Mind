namespace Solar_Mind_AI.Models;

public class SolarMindContext
{
    // =========================================================
    // MONITOR
    // =========================================================

    public List<SolarPanelData> Panels { get; set; } = new();

    public int TotalPanels { get; set; }

    public int OnlinePanels { get; set; }

    public int WarningPanels { get; set; }

    public int OfflinePanels { get; set; }

    public double TotalPower { get; set; }


    // =========================================================
    // LOCATION
    // =========================================================

    public string? LocationName { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }


    // =========================================================
    // WEATHER
    // =========================================================

    public WeatherData? Weather { get; set; }


    // =========================================================
    // ADVISOR
    // =========================================================

    public SolarAdvisorData Advisor { get; set; } = new();
}