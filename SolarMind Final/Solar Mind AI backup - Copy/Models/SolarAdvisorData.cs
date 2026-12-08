namespace Solar_Mind_AI.Models;

public class SolarAdvisorData
{
    // =========================================================
    // TODAY'S ADVICE
    // =========================================================

    public string? TodayAdviceTitle { get; set; }

    public string? TodayAdviceMain { get; set; }

    public string? TodayAdviceDescription { get; set; }

    public string? TodayAdviceBestTime { get; set; }


    // =========================================================
    // BEST ENERGY TIME
    // =========================================================

    public string? BestEnergyTimeMessage { get; set; }


    // =========================================================
    // RECOMMENDATIONS
    // =========================================================

    public List<SolarRecommendation> Recommendations { get; set; } = new();


    // =========================================================
    // ALERTS
    // =========================================================

    public List<SolarAlert> Alerts { get; set; } = new();
}