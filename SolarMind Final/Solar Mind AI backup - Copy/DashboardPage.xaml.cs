using Microsoft.Extensions.DependencyInjection;

namespace Solar_Mind_AI;

public partial class DashboardPage : ContentPage
{
    // ==========================================
    // Constructors
    // ==========================================

    // الكونستركتور الأساسي
    public DashboardPage()
    {
        InitializeComponent();
        LoadDynamicData("Mariam");
    }

    // الكونستركتور اللي بيستقبل الاسم من Login أو Sign Up
    public DashboardPage(string userName) : this()
    {
        if (!string.IsNullOrEmpty(userName))
        {
            LoadDynamicData(userName);
        }
    }

    // ==========================================
    // Dashboard Dynamic Data
    // ==========================================

    private void LoadDynamicData(string userName)
    {
        int currentHour = DateTime.Now.Hour;

        // الترحيب حسب الوقت
        if (currentHour >= 5 && currentHour < 12)
        {
            GreetingLabel.Text = "Good Morning,";
        }
        else if (currentHour >= 12 && currentHour < 17)
        {
            GreetingLabel.Text = "Good Afternoon,";
        }
        else
        {
            GreetingLabel.Text = "Good Evening,";
        }

        string firstName =
          Preferences.Get("UserFirstName", "User ☀️");

        UserNameLabel.Text = $" {firstName}! 👋";

        // الطقس
        WeatherTempLabel.Text = "31°C";

        if (currentHour >= 6 && currentHour < 18)
        {
            WeatherConditionLabel.Text = "Sunny";
        }
        else
        {
            WeatherConditionLabel.Text = "Clear";
        }
    }

    // ==========================================
    // Bottom Navigation
    // ==========================================

    // Dashboard - الصفحة الحالية
    private void OnDashboardClicked(
        object sender,
        TappedEventArgs e)
    {
        // إحنا بالفعل في Dashboard
    }

    // Monitor
    private async void OnMonitorClicked(
        object sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//monitor");
    }

    private async void OnPlannerClicked(
        object sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//planner");
    }

    private async void OnAdvisorClicked(
        object sender,
        TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//advisor");
    }
    // ==========================================
    // Floating Solar Copilot
    // ==========================================

    private async void OnCopilotClicked(
        object sender,
        EventArgs e)
    {
        try
        {
            var services =
                Application.Current?
                    .Handler?
                    .MauiContext?
                    .Services;

            if (services == null)
                return;

            var copilotPage =
                services.GetService<CopilotPage>();

            if (copilotPage != null)
            {
                await Navigation.PushAsync(
                    copilotPage);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Copilot Error: {ex.Message}");
        }
    }
}