namespace Solar_Mind_AI;

using Microsoft.Extensions.DependencyInjection;
using Solar_Mind_AI.Services;

public partial class MonitoringPage : ContentPage
{
    public MonitoringPage()
    {
        InitializeComponent();

        PanelStatusPicker.SelectedIndex = 0;

        FilterPanels("All Status");
    }


    private void PanelStatusPicker_SelectedIndexChanged(
        object sender,
        EventArgs e)
    {
        string selectedStatus =
            PanelStatusPicker.SelectedItem?.ToString() ?? "All Status";

        // Remove count
        // Example:
        // "Warning (4)" -> "Warning"

        if (selectedStatus.Contains(" ("))
        {
            selectedStatus = selectedStatus.Substring(
                0,
                selectedStatus.IndexOf(" (")
            );
        }

        FilterPanels(selectedStatus);
    }


    private void FilterPanels(string status)
    {
        // ==========================================
        // FIRST: HIDE ALL PANELS
        // ==========================================

        Panel01.IsVisible = false;
        Panel02.IsVisible = false;
        Panel03.IsVisible = false;
        Panel04.IsVisible = false;
        Panel05.IsVisible = false;
        Panel06.IsVisible = false;
        Panel07.IsVisible = false;
        Panel08.IsVisible = false;
        Panel09.IsVisible = false;
        Panel10.IsVisible = false;
        Panel11.IsVisible = false;
        Panel12.IsVisible = false;


        // ==========================================
        // SELECT PANELS
        // ==========================================

        List<Border> visiblePanels = new();


        if (status == "All Status")
        {
            visiblePanels.Add(Panel01);
            visiblePanels.Add(Panel02);
            visiblePanels.Add(Panel03);
            visiblePanels.Add(Panel04);
            visiblePanels.Add(Panel05);
            visiblePanels.Add(Panel06);
            visiblePanels.Add(Panel07);
            visiblePanels.Add(Panel08);
            visiblePanels.Add(Panel09);
            visiblePanels.Add(Panel10);
            visiblePanels.Add(Panel11);
            visiblePanels.Add(Panel12);
        }


        else if (status == "Online")
        {
            visiblePanels.Add(Panel01);
            visiblePanels.Add(Panel02);
            visiblePanels.Add(Panel04);
            visiblePanels.Add(Panel06);
            visiblePanels.Add(Panel09);
        }


        else if (status == "Warning")
        {
            visiblePanels.Add(Panel03);
            visiblePanels.Add(Panel05);
            visiblePanels.Add(Panel07);
            visiblePanels.Add(Panel10);
        }


        else if (status == "Offline")
        {
            visiblePanels.Add(Panel08);
            visiblePanels.Add(Panel11);
            visiblePanels.Add(Panel12);
        }


        // ==========================================
        // SHOW + REARRANGE PANELS
        // ==========================================

        for (int i = 0; i < visiblePanels.Count; i++)
        {
            Border panel = visiblePanels[i];

            panel.IsVisible = true;

            // Every 2 panels = new row
            int row = i / 2;

            // 0 = left
            // 1 = right
            int column = i % 2;

            Grid.SetRow(panel, row);
            Grid.SetColumn(panel, column);
        }
    }
    private async void OnDashboardClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//dashboard");
    }

    private void OnMonitorClicked(object sender, TappedEventArgs e)
    {
        // Already on Monitoring page
    }

    private async void OnPlannerClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//planner");
    }

    private async void OnAdvisorClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//advisor");
    }

    private async void OnCopilotClicked(object sender, EventArgs e)
    {
        try
        {
            // 1. محاولة جلب الخدمات المتاحة من حاوية التطبيق
            var services = Application.Current?.Handler?.MauiContext?.Services;

            if (services != null)
            {
                var stateService = services.GetService<SolarMindStateService>();
                var contextService = services.GetService<SolarMindContextService>();

                if (stateService != null && contextService != null)
                {
                    // 2. إنشاء الصفحة وإرسال البارامترات المطلوبة يدوياً لمنع الإيرور تماماً
                    var copilotPage = new CopilotPage(stateService, contextService);
                    await Shell.Current.Navigation.PushModalAsync(copilotPage);
                    return;
                }
            }

            // كود احتياطي في حال عدم توفر الـ Services
            DisplayAlert("Error", "Could not load Copilot services.", "OK");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Copilot Error: {ex.Message}");
        }
    }
}