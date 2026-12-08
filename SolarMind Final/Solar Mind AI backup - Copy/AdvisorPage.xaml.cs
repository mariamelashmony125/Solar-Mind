using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;

using Solar_Mind_AI.Models;
using Solar_Mind_AI.Services;

using Microsoft.Extensions.DependencyInjection;

namespace Solar_Mind_AI;

public partial class AdvisorPage : ContentPage
{
    private readonly WeatherService _weatherService;
    //private readonly NotificationService _notificationService;
    private readonly SolarMindStateService _stateService;
    private IDispatcherTimer? _dateTimeTimer;

    private bool _notificationPermissionChecked = false;
    private WeatherData? _lastWeatherData;
    private int _lastWeatherCode;
    private double _lastTemperature;
    private double _lastUvIndex;
    private readonly SolarAdvisorData _advisorData = new();

    // ============================================================
    // LOCATIONS
    // ============================================================

    private readonly Dictionary<string, (double Latitude, double Longitude)> _locations =
        new()
        {
            { "Cairo, Egypt", (30.0444, 31.2357) },
            { "Giza, Egypt", (30.0131, 31.2089) },
            { "Alexandria, Egypt", (31.2001, 29.9187) },
            { "Port Said, Egypt", (31.2653, 32.3019) },
            { "Suez, Egypt", (29.9668, 32.5498) },
            { "Luxor, Egypt", (25.6872, 32.6396) },
            { "Aswan, Egypt", (24.0889, 32.8998) }
        };

    // ============================================================
    // CONSTRUCTOR
    // ============================================================

    public AdvisorPage(
     WeatherService weatherService,
    // NotificationService notificationService,
     SolarMindStateService stateService)
    {
        InitializeComponent();

        _weatherService = weatherService;
        //_notificationService = notificationService;
        _stateService = stateService;

        // ================= USER NAME =================

        string firstName =
            Preferences.Get("UserFirstName", "User");

        UserNameLabel.Text = firstName;

        // ================= WEEKLY SAVINGS =================

        SavingsChart.Drawable =
            new WeeklySavingsDrawable();

        // ================= LOCATION =================

        LocationPicker.SelectedIndex = -1;

        // ================= DATE + TIME =================

        _dateTimeTimer =
            Dispatcher.CreateTimer();

        _dateTimeTimer.Interval =
            TimeSpan.FromMinutes(1);

        _dateTimeTimer.Tick +=
            DateTimeTimer_Tick;

        UpdateDateTime();

        // ========================================================
        // NOTIFICATION PERMISSION
        // ========================================================

        _ = RequestNotificationsOnceAsync();
    }

    // ============================================================
    // NOTIFICATION PERMISSION - ONCE ONLY
    // ============================================================

    private async Task RequestNotificationsOnceAsync()
    {
        try
        {
            const string permissionKey =
                "NotificationPermissionRequested";

            if (Preferences.Get(permissionKey, false))
            {
                _notificationPermissionChecked = true;
                return;
            }

            bool permission =
              //  await _notificationService.RequestPermissionAsync();

           // Preferences.Set(
               // permissionKey,
             //   true);

            _notificationPermissionChecked = true;

            System.Diagnostics.Debug.WriteLine(
                $"Notification permission result: {permission}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Notification permission error: {ex.Message}");
        }
    }

    // ============================================================
    // SMART NOTIFICATION
    //
    // IMPORTANT:
    // No daily limit.
    // No "once per day".
    //
    // The notification is sent only when the condition becomes
    // active. If the same condition remains active, it will not
    // be sent again.
    //
    // If the condition becomes inactive and later becomes active
    // again, a new notification can be sent.
    // ============================================================

    private async Task<bool> SendNotificationOnceAsync(
        string key,
        string title,
        string message,
        int notificationId,
        bool conditionIsActive)
    {
        string location =
            LocationPicker.SelectedItem?.ToString()
            ?? "Default";

        string safeLocation =
            location
                .Replace(" ", "_")
                .Replace(",", "_");

        string preferenceKey =
            $"SmartNotificationActive_{safeLocation}_{key}";

        bool wasAlreadyActive =
            Preferences.Get(preferenceKey, false);

        // ========================================================
        // CONDITION IS NOT ACTIVE
        //
        // Reset the state so that if the condition appears again
        // later, a new notification can be sent.
        // ========================================================

        if (!conditionIsActive)
        {
            if (wasAlreadyActive)
            {
                Preferences.Set(
                    preferenceKey,
                    false);

                System.Diagnostics.Debug.WriteLine(
                    $"Notification condition reset: {key}");
            }

            return false;
        }

        // ========================================================
        // CONDITION IS ACTIVE AND ALREADY NOTIFIED
        //
        // Do NOT repeat the notification.
        // ========================================================

        if (wasAlreadyActive)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Notification already active: {key}");

            return false;
        }

        // ========================================================
        // SEND NEW NOTIFICATION
        // ========================================================

        try
        {
           // await _notificationService.SendNotificationAsync(
                //title,
              //  message,
             //   notificationId);

            Preferences.Set(
                preferenceKey,
                true);

            System.Diagnostics.Debug.WriteLine(
                $"Smart notification sent: {title}");

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Notification error: {ex.Message}");

            return false;
        }
    }

    // ============================================================
    // SMART NOTIFICATIONS
    // ============================================================

    private async Task GenerateSmartNotificationsAsync(
        WeatherData weather,
        int weatherCode,
        double temperature,
        double uvIndex)
    {
        // ========================================================
        // SAVE LAST WEATHER DATA
        // ========================================================

        _lastWeatherData = weather;
        _lastWeatherCode = weatherCode;
        _lastTemperature = temperature;
        _lastUvIndex = uvIndex;

        // ========================================================
        // CURRENT TIME
        // ========================================================

        int currentHour =
            DateTime.Now.Hour;

        // ========================================================
        // TOMORROW DATA
        // ========================================================

        int tomorrowCode = -1;

        int tomorrowRainProbability = 0;

        double tomorrowMaxTemperature = 0;

        double tomorrowUVIndex = 0;

        if (HasDailyData(weather, 1))
        {
            tomorrowCode =
                weather.Daily!.WeatherCode[1];

            if (weather.Daily.PrecipitationProbabilityMax != null &&
                weather.Daily.PrecipitationProbabilityMax.Count > 1)
            {
                tomorrowRainProbability =
                    weather.Daily
                        .PrecipitationProbabilityMax[1];
            }

            if (weather.Daily.TemperatureMax != null &&
                weather.Daily.TemperatureMax.Count > 1)
            {
                tomorrowMaxTemperature =
                    weather.Daily.TemperatureMax[1];
            }

            if (weather.Daily.UVIndexMax != null &&
                weather.Daily.UVIndexMax.Count > 1)
            {
                tomorrowUVIndex =
                    weather.Daily.UVIndexMax[1];
            }
        }

        // ========================================================
        // 1. STORM TODAY
        // ========================================================

        bool stormToday =
            IsStormWeather(weatherCode);

        await SendNotificationOnceAsync(
            "storm-today",
            "Stormy weather today ⚡",
            "Solar production may be reduced. Keep your battery reserve ready and avoid unnecessary high-energy usage.",
            2001,
            stormToday);

        // ========================================================
        // 2. RAIN TODAY
        // ========================================================

        bool rainToday =
            IsRainyWeather(weatherCode);

        await SendNotificationOnceAsync(
            "rain-today",
            "Rain may reduce solar production 🌧️",
            "Solar production may be limited today. Use stored battery energy wisely and avoid unnecessary consumption.",
            2002,
            rainToday);

        // ========================================================
        // 3. CLOUDY TODAY
        // ========================================================

        bool cloudyToday =
            weatherCode == 2 ||
            weatherCode == 3;

        bool cloudyTodayNotification =
            cloudyToday;

        string bestTime =
            "Solar production is decreasing for the evening.";

        if (currentHour < 12)
        {
            bestTime =
                "Best time for solar usage is around noon.";
        }
        else if (currentHour < 15)
        {
            bestTime =
                "Now is one of the better available solar hours.";
        }

        await SendNotificationOnceAsync(
            "cloudy-today",
            "Cloudy conditions today ☁️",
            $"Solar production may be lower. {bestTime}",
            2003,
            cloudyTodayNotification);

        // ========================================================
        // 4. STRONG SOLAR OPPORTUNITY
        // ========================================================

        bool strongSolar =
            uvIndex >= 6 &&
            currentHour >= 10 &&
            currentHour < 15 &&
            !rainToday &&
            !stormToday;

        await SendNotificationOnceAsync(
            "strong-solar",
            "Great time to use solar energy ☀️",
            "Solar conditions are strong right now. Run high-energy appliances, charge devices, and use solar energy directly when possible.",
            2004,
            strongSolar);

        // ========================================================
        // 5. HIGH TEMPERATURE
        // ========================================================

        bool highTemperature =
            temperature >= 35 &&
            currentHour >= 9 &&
            currentHour < 17;

        await SendNotificationOnceAsync(
            "high-temperature",
            "High temperature today 🌡️",
            "Use important high-energy appliances during daylight while solar energy is available, and reduce unnecessary battery usage later.",
            2005,
            highTemperature);

        // ========================================================
        // 6. STORM TOMORROW
        // ========================================================

        bool stormTomorrow =
            tomorrowCode != -1 &&
            IsStormWeather(tomorrowCode);

        await SendNotificationOnceAsync(
            "storm-tomorrow",
            "Storm expected tomorrow ⚡",
            "Today is a good time to use available solar energy and prepare your battery reserve for tomorrow.",
            2006,
            stormTomorrow);

        // ========================================================
        // 7. RAIN TOMORROW
        // ========================================================

        bool rainTomorrow =
            tomorrowRainProbability >= 60;

        await SendNotificationOnceAsync(
            "rain-tomorrow",
            "Rain expected tomorrow 🌧️",
            $"{tomorrowRainProbability}% chance of rain tomorrow. Use today's solar energy for important tasks and save battery energy for tomorrow.",
            2007,
            rainTomorrow);

        // ========================================================
        // 8. CLOUDY TOMORROW
        // ========================================================

        bool cloudyTomorrow =
            tomorrowCode == 2 ||
            tomorrowCode == 3;

        await SendNotificationOnceAsync(
            "cloudy-tomorrow",
            "Cloudy weather expected tomorrow ☁️",
            "Tomorrow may have lower solar production. Complete important high-energy tasks today when possible.",
            2008,
            cloudyTomorrow);

        // ========================================================
        // 9. GOOD SOLAR CONDITIONS TOMORROW
        // ========================================================

        bool goodSolarTomorrow =
            tomorrowCode != -1 &&
            !IsRainyWeather(tomorrowCode) &&
            !IsStormWeather(tomorrowCode) &&
            tomorrowCode != 2 &&
            tomorrowCode != 3 &&
            tomorrowUVIndex >= 5;

        await SendNotificationOnceAsync(
            "good-solar-tomorrow",
            "Good solar conditions expected tomorrow ☀️",
            "Tomorrow looks favorable for solar production. Plan high-energy activities during daylight hours.",
            2009,
            goodSolarTomorrow);

        // ========================================================
        // 10. MORNING SOLAR OPPORTUNITY
        // ========================================================

        bool morningSolar =
            currentHour >= 9 &&
            currentHour < 11 &&
            uvIndex >= 3 &&
            !rainToday &&
            !stormToday;

        await SendNotificationOnceAsync(
            "morning-solar",
            "Solar energy is building up ☀️",
            "Solar production is increasing. Plan high-energy tasks for the stronger solar hours later today.",
            2010,
            morningSolar);

        // ========================================================
        // 11. NORMAL SOLAR WINDOW
        // ========================================================

        bool normalSolarWindow =
            currentHour >= 11 &&
            currentHour < 15 &&
            uvIndex >= 3 &&
            !rainToday &&
            !stormToday &&
            !cloudyToday;

        await SendNotificationOnceAsync(
            "normal-solar-window",
            "Good solar hours today ☀️",
            "Take advantage of daylight for energy-intensive tasks and reduce unnecessary use of stored battery energy.",
            2011,
            normalSolarWindow);
    }

    // ============================================================
    // RECOMMENDATIONS
    // ============================================================

    private void UpdateRecommendations(
        WeatherData weather,
        int weatherCode,
        double temperature,
        double uvIndex)
    {
        int tomorrowCode = -1;
        int tomorrowRainProbability = 0;

        if (HasDailyData(weather, 1))
        {
            tomorrowCode =
                weather.Daily!.WeatherCode[1];

            if (weather.Daily.PrecipitationProbabilityMax != null &&
                weather.Daily.PrecipitationProbabilityMax.Count > 1)
            {
                tomorrowRainProbability =
                    weather.Daily.PrecipitationProbabilityMax[1];
            }
        }

        bool rainyToday =
            IsRainyWeather(weatherCode);

        bool stormToday =
            IsStormWeather(weatherCode);

        bool cloudyToday =
            weatherCode == 2 ||
            weatherCode == 3;

        bool rainyTomorrow =
            tomorrowRainProbability >= 60;

        bool stormTomorrow =
            tomorrowCode != -1 &&
            IsStormWeather(tomorrowCode);

        bool cloudyTomorrow =
            tomorrowCode == 2 ||
            tomorrowCode == 3;

        if (stormTomorrow)
        {
            RecommendationAction1TitleLabel.Text =
                "Run important appliances today.";

            RecommendationAction1DescriptionLabel.Text =
                "Make the most of today's solar energy.";

            RecommendationAction2TitleLabel.Text =
                "Charge essential devices.";

            RecommendationAction2DescriptionLabel.Text =
                "Prepare before tomorrow's storm.";

            RecommendationAction3TitleLabel.Text =
                "Protect your battery reserve.";

            RecommendationAction3DescriptionLabel.Text =
                "Keep stored energy for tomorrow.";

            RecommendationAction4TitleLabel.Text =
                "Avoid unnecessary usage.";

            RecommendationAction4DescriptionLabel.Text =
                "Reduce demand before low production.";
            SaveRecommendations();

            return;
        }

        if (rainyTomorrow)
        {
            RecommendationAction1TitleLabel.Text =
                "Run washing machine or dishwasher.";

            RecommendationAction1DescriptionLabel.Text =
                "Use today's solar energy while available.";

            RecommendationAction2TitleLabel.Text =
                "Run other high-energy appliances.";

            RecommendationAction2DescriptionLabel.Text =
                "Finish important tasks before tomorrow.";

            RecommendationAction3TitleLabel.Text =
                "Save your battery for tomorrow.";

            RecommendationAction3DescriptionLabel.Text =
                "Rain may reduce solar production.";

            RecommendationAction4TitleLabel.Text =
                "Avoid unnecessary battery usage.";

            RecommendationAction4DescriptionLabel.Text =
                "Keep stored energy for essential needs.";

            SaveRecommendations();
            return;
        }

        if (cloudyTomorrow)
        {
            RecommendationAction1TitleLabel.Text =
                "Use high-energy appliances today.";

            RecommendationAction1DescriptionLabel.Text =
                "Take advantage of better solar conditions.";

            RecommendationAction2TitleLabel.Text =
                "Finish important energy tasks.";

            RecommendationAction2DescriptionLabel.Text =
                "Tomorrow's production may be lower.";

            RecommendationAction3TitleLabel.Text =
                "Conserve your battery.";

            RecommendationAction3DescriptionLabel.Text =
                "Keep stored energy for tomorrow.";

            RecommendationAction4TitleLabel.Text =
                "Avoid unnecessary usage tomorrow.";

            RecommendationAction4DescriptionLabel.Text =
                "Use energy only when needed.";

            SaveRecommendations();
            return;
        }

        if (rainyToday)
        {
            RecommendationAction1TitleLabel.Text =
                "Limit high-energy appliances.";

            RecommendationAction1DescriptionLabel.Text =
                "Rain may reduce solar production.";

            RecommendationAction2TitleLabel.Text =
                "Use essential appliances only.";

            RecommendationAction2DescriptionLabel.Text =
                "Reduce unnecessary energy demand.";

            RecommendationAction3TitleLabel.Text =
                "Conserve your battery.";

            RecommendationAction3DescriptionLabel.Text =
                "Stored energy may be needed today.";

            RecommendationAction4TitleLabel.Text =
                "Avoid unnecessary charging.";

            RecommendationAction4DescriptionLabel.Text =
                "Save energy for essential use.";

            SaveRecommendations();
            return;
        }

        if (cloudyToday)
        {
            RecommendationAction1TitleLabel.Text =
                "Use appliances around noon.";

            RecommendationAction1DescriptionLabel.Text =
                "Solar production may be better then.";

            RecommendationAction2TitleLabel.Text =
                "Reduce unnecessary usage.";

            RecommendationAction2DescriptionLabel.Text =
                "Clouds may limit solar production.";

            RecommendationAction3TitleLabel.Text =
                "Protect your battery reserve.";

            RecommendationAction3DescriptionLabel.Text =
                "Keep stored energy for later.";

            RecommendationAction4TitleLabel.Text =
                "Delay non-essential tasks.";

            RecommendationAction4DescriptionLabel.Text =
                "Wait for better solar conditions.";

            SaveRecommendations();
            return;
        }

        if (uvIndex >= 6)
        {
            RecommendationAction1TitleLabel.Text =
                "Run washing machine or dishwasher.";

            RecommendationAction1DescriptionLabel.Text =
                "Use high solar production today.";

            RecommendationAction2TitleLabel.Text =
                "Charge your EV.";

            RecommendationAction2DescriptionLabel.Text =
                "Ideal time for clean solar energy.";

            RecommendationAction3TitleLabel.Text =
                "Use your solar energy directly.";

            RecommendationAction3DescriptionLabel.Text =
                "Reduce reliance on stored energy.";

            RecommendationAction4TitleLabel.Text =
                "Pre-cool your home with AC.";

            RecommendationAction4DescriptionLabel.Text =
                "Reduce peak-time energy usage.";

            SaveRecommendations();
            return;
        }

        RecommendationAction1TitleLabel.Text =
            "Use appliances during daylight.";

        RecommendationAction1DescriptionLabel.Text =
            "Make better use of available solar energy.";

        RecommendationAction2TitleLabel.Text =
            "Prefer solar-powered usage.";

        RecommendationAction2DescriptionLabel.Text =
            "Reduce unnecessary battery consumption.";

        RecommendationAction3TitleLabel.Text =
            "Keep your battery ready.";

        RecommendationAction3DescriptionLabel.Text =
            "Save stored energy for later.";

        RecommendationAction4TitleLabel.Text =
            "Monitor your energy usage.";

        RecommendationAction4DescriptionLabel.Text =
            "Avoid unnecessary high-energy consumption.";
        SaveRecommendations();
    }
    private void SaveRecommendations()
    {
        _advisorData.Recommendations.Clear();

        _advisorData.Recommendations.Add(new SolarRecommendation
        {
            Title = RecommendationAction1TitleLabel.Text ?? "",
            Description = RecommendationAction1DescriptionLabel.Text ?? ""
        });

        _advisorData.Recommendations.Add(new SolarRecommendation
        {
            Title = RecommendationAction2TitleLabel.Text ?? "",
            Description = RecommendationAction2DescriptionLabel.Text ?? ""
        });

        _advisorData.Recommendations.Add(new SolarRecommendation
        {
            Title = RecommendationAction3TitleLabel.Text ?? "",
            Description = RecommendationAction3DescriptionLabel.Text ?? ""
        });

        _advisorData.Recommendations.Add(new SolarRecommendation
        {
            Title = RecommendationAction4TitleLabel.Text ?? "",
            Description = RecommendationAction4DescriptionLabel.Text ?? ""
        });
    }

    // ============================================================
    // TIMER
    // ============================================================

    private void DateTimeTimer_Tick(
        object? sender,
        EventArgs e)
    {
        UpdateDateTime();

        if (_lastWeatherData != null)
        {
            UpdateBestEnergyTime(
                _lastWeatherCode,
                _lastUvIndex);

            UpdateBestEnergyTimeHighlight(
                _lastWeatherCode,
                _lastUvIndex);
        }
    }

    // ============================================================
    // PAGE APPEARING
    // ============================================================

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // تعيين القاهرة افتراضياً إذا لم يتم اختيار أي مكان بعد
        if (LocationPicker.SelectedItem == null)
        {
            // يجب أن تطابق القيمة تماماً النص الموجود في الـ Dictionary والـ Picker في الواجهة
            LocationPicker.SelectedItem = "Cairo, Egypt";
        }
    }

    // ============================================================
    // PAGE DISAPPEARING
    // ============================================================

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _dateTimeTimer?.Stop();
    }

    // ============================================================
    // LOCATION CHANGED
    // ============================================================

    private async void LocationPicker_SelectedIndexChanged(
        object sender,
        EventArgs e)
    {
        if (LocationPicker.SelectedItem == null)
            return;

        string selectedLocation =
            LocationPicker.SelectedItem.ToString() ?? "";

        if (!_locations.TryGetValue(
                selectedLocation,
                out var coordinates))
        {
            return;
        }

        await LoadWeatherAsync(
            coordinates.Latitude,
            coordinates.Longitude);
    }

    // ============================================================
    // DATE + TIME
    // ============================================================

    private void UpdateDateTime()
    {
        DateTime now =
            DateTime.Now;

        string greeting;

        if (now.Hour < 12)
        {
            greeting = "Good Morning,";
        }
        else if (now.Hour < 18)
        {
            greeting = "Good Afternoon,";
        }
        else
        {
            greeting = "Good Evening,";
        }

        GreetingLabel.Text =
            greeting;

        DateTimeLabel.Text =
            now.ToString(
                "MMM dd, yyyy  •  h:mm tt");
    }

    // ============================================================
    // LOAD WEATHER
    // ============================================================

    private async Task LoadWeatherAsync(
        double latitude,
        double longitude)
    {
        try
        {
            var weather =
                await _weatherService.GetWeatherAsync(
                    latitude,
                    longitude);

            if (weather == null)
            {
                System.Diagnostics.Debug.WriteLine(
                    "Weather data could not be loaded.");

                return;
            }

            // ====================================================
            // CURRENT WEATHER
            // ====================================================

            double temperature =
                weather.Current.Temperature;

            double humidity =
                weather.Current.Humidity;

            double windSpeed =
                weather.Current.WindSpeed;

            double uvIndex =
                weather.Current.UVIndex;

            int weatherCode =
                weather.Current.WeatherCode;
            _stateService.LocationName =
    LocationPicker.SelectedItem?.ToString();

            _stateService.Latitude =
                latitude;

            _stateService.Longitude =
                longitude;

            _stateService.Weather =
                weather;

            // ====================================================
            // CURRENT WEATHER UI
            // ====================================================

            CurrentTemperatureLabel.Text =
                $"{temperature:F0}°C";

            HumidityLabel.Text =
                $"{humidity:F0}%";

            WindLabel.Text =
                $"{windSpeed:F0} km/h";

            UVIndexLabel.Text =
                $"{uvIndex:F0}";

            // ====================================================
            // CONDITION
            // ====================================================

            string currentCondition =
                GetWeatherCondition(weatherCode);

            CurrentWeatherConditionLabel.Text =
                currentCondition;

            // ====================================================
            // CURRENT ICON
            // ====================================================

            string currentIcon =
                GetWeatherIcon(weatherCode);

            CurrentWeatherIcon.Source =
                currentIcon;

            GreetingWeatherIcon.Source =
                currentIcon;

            // ====================================================
            // TODAY'S ADVICE
            // ====================================================

            UpdateTodayAdvice(
                weatherCode,
                temperature,
                uvIndex);

            // ====================================================
            // BEST ENERGY TIME
            // ====================================================

            UpdateBestEnergyTime(
                weatherCode,
                uvIndex);

            UpdateBestEnergyTimeHighlight(
                weatherCode,
                uvIndex);

            // ====================================================
            // TOMORROW
            // ====================================================

            if (HasDailyData(weather, 1))
            {
                UpdateTomorrowWeather(weather);
            }

            // ====================================================
            // 3-DAY OUTLOOK
            // ====================================================

            if (HasDailyData(weather, 3))
            {
                UpdateDayWeather(
                    weather,
                    1,
                    Day1Label,
                    Day1WeatherIcon,
                    Day1TemperatureLabel,
                    Day1ConditionLabel);

                UpdateDayWeather(
                    weather,
                    2,
                    Day2Label,
                    Day2WeatherIcon,
                    Day2TemperatureLabel,
                    Day2ConditionLabel);

                UpdateDayWeather(
                    weather,
                    3,
                    Day3Label,
                    Day3WeatherIcon,
                    Day3TemperatureLabel,
                    Day3ConditionLabel);

                UpdateWeatherWarning(weather);
            }

            // ====================================================
            // RECENT ALERTS
            // ====================================================

            UpdateRecentAlerts(
                weather,
                weatherCode,
                temperature,
                uvIndex);

            // ====================================================
            // SMART NOTIFICATIONS
            // ====================================================

            await GenerateSmartNotificationsAsync(
                weather,
                weatherCode,
                temperature,
                uvIndex);

            // ====================================================
            // RECOMMENDATIONS
            // ====================================================

            UpdateRecommendations(
                weather,
                weatherCode,
                temperature,
                uvIndex);

            _stateService.Advisor.TodayAdviceTitle =
    _advisorData.TodayAdviceTitle;

            _stateService.Advisor.TodayAdviceMain =
                _advisorData.TodayAdviceMain;

            _stateService.Advisor.TodayAdviceDescription =
                _advisorData.TodayAdviceDescription;

            _stateService.Advisor.TodayAdviceBestTime =
                _advisorData.TodayAdviceBestTime;

            _stateService.Advisor.BestEnergyTimeMessage =
                _advisorData.BestEnergyTimeMessage;

            _stateService.Advisor.Recommendations =
                _advisorData.Recommendations
                    .Select(r => new SolarRecommendation
                    {
                        Title = r.Title,
                        Description = r.Description
                    })
                    .ToList();

            _stateService.Advisor.Alerts =
                _advisorData.Alerts
                    .Select(a => new SolarAlert
                    {
                        Title = a.Title,
                        Time = a.Time,
                        Icon = a.Icon,
                        Background = a.Background,
                        Border = a.Border,
                        IconBackground = a.IconBackground,
                        IconColor = a.IconColor
                    })
                    .ToList();

            // ====================================================
            // DEBUG
            // ====================================================

            System.Diagnostics.Debug.WriteLine(
                $"Location: {LocationPicker.SelectedItem}");

            System.Diagnostics.Debug.WriteLine(
                $"Latitude: {latitude}");

            System.Diagnostics.Debug.WriteLine(
                $"Longitude: {longitude}");

            System.Diagnostics.Debug.WriteLine(
                $"Temperature: {temperature:F1}°C");

            System.Diagnostics.Debug.WriteLine(
                $"Weather Code: {weatherCode}");

            System.Diagnostics.Debug.WriteLine(
                $"Condition: {currentCondition}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Weather loading error: {ex.Message}");
        }
    }

    // ============================================================
    // NOTIFICATION BUTTON
    // ============================================================

    private async void NotificationButton_Tapped(
        object sender,
        TappedEventArgs e)
    {
        await MainScrollView.ScrollToAsync(
            RecentAlertsSection,
            ScrollToPosition.Start,
            true);
    }

    // ============================================================
    // CHECK DAILY DATA
    // ============================================================

    private bool HasDailyData(
        WeatherData weather,
        int index)
    {
        if (weather.Daily?.Time == null)
            return false;

        if (index < 0 ||
            index >= weather.Daily.Time.Count)
            return false;

        if (weather.Daily.WeatherCode == null ||
            index >= weather.Daily.WeatherCode.Count)
            return false;

        if (weather.Daily.TemperatureMax == null ||
            index >= weather.Daily.TemperatureMax.Count)
            return false;

        if (weather.Daily.TemperatureMin == null ||
            index >= weather.Daily.TemperatureMin.Count)
            return false;

        return true;
    }

    // ============================================================
    // TODAY'S ADVICE
    // ============================================================

    private void UpdateTodayAdvice(
     int weatherCode,
     double temperature,
     double uvIndex)
    {
        bool rainy =
            IsRainyWeather(weatherCode);

        bool cloudy =
            weatherCode == 2 ||
            weatherCode == 3;

        bool storm =
            IsStormWeather(weatherCode);

        int currentHour =
            DateTime.Now.Hour;

        if (storm)
        {
            TodayAdviceTitleLabel.Text =
                "Be careful with solar usage";

            TodayAdviceMainLabel.Text =
                "Stormy weather expected.";

            TodayAdviceDescriptionLabel.Text =
                "Solar production may be reduced.";

            TodayAdviceBestTimeLabel.Text =
                "Keep your battery prepared.";

            TodayAdviceHouseImage.Source =
                "solar_house_rainy.png";

            _advisorData.TodayAdviceTitle =
                TodayAdviceTitleLabel.Text;

            _advisorData.TodayAdviceMain =
                TodayAdviceMainLabel.Text;

            _advisorData.TodayAdviceDescription =
                TodayAdviceDescriptionLabel.Text;

            _advisorData.TodayAdviceBestTime =
                TodayAdviceBestTimeLabel.Text;

            return;
        }

        if (rainy)
        {
            TodayAdviceTitleLabel.Text =
                "Today's Advice";

            TodayAdviceMainLabel.Text =
                "Rain may reduce solar production.";

            TodayAdviceDescriptionLabel.Text =
                "Consider using stored battery energy.";

            TodayAdviceBestTimeLabel.Text =
                "Avoid unnecessary heavy usage.";

            TodayAdviceHouseImage.Source =
                "solar_house_rainy.png";

            _advisorData.TodayAdviceTitle =
                TodayAdviceTitleLabel.Text;

            _advisorData.TodayAdviceMain =
                TodayAdviceMainLabel.Text;

            _advisorData.TodayAdviceDescription =
                TodayAdviceDescriptionLabel.Text;

            _advisorData.TodayAdviceBestTime =
                TodayAdviceBestTimeLabel.Text;

            return;
        }

        if (cloudy)
        {
            TodayAdviceTitleLabel.Text =
                "Today's Advice";

            TodayAdviceMainLabel.Text =
                "Cloudy conditions today.";

            TodayAdviceDescriptionLabel.Text =
                "Solar production may be moderate.";

            if (currentHour < 17)
            {
                TodayAdviceBestTimeLabel.Text =
                    "Use high-energy appliances around noon.";
            }
            else
            {
                TodayAdviceBestTimeLabel.Text =
                    "Solar production is decreasing for the evening.";
            }

            TodayAdviceHouseImage.Source =
                "solar_house_sunny.png";

            _advisorData.TodayAdviceTitle =
                TodayAdviceTitleLabel.Text;

            _advisorData.TodayAdviceMain =
                TodayAdviceMainLabel.Text;

            _advisorData.TodayAdviceDescription =
                TodayAdviceDescriptionLabel.Text;

            _advisorData.TodayAdviceBestTime =
                TodayAdviceBestTimeLabel.Text;

            return;
        }

        if (currentHour >= 18 ||
            currentHour < 7)
        {
            TodayAdviceTitleLabel.Text =
                "Today's Advice";

            TodayAdviceMainLabel.Text =
                "Solar production is low right now.";

            TodayAdviceDescriptionLabel.Text =
                "Sunlight is limited during the evening.";

            TodayAdviceBestTimeLabel.Text =
                "Use stored battery energy if needed.";

            TodayAdviceHouseImage.Source =
                "solar_house_sunny.png";

            _advisorData.TodayAdviceTitle =
                TodayAdviceTitleLabel.Text;

            _advisorData.TodayAdviceMain =
                TodayAdviceMainLabel.Text;

            _advisorData.TodayAdviceDescription =
                TodayAdviceDescriptionLabel.Text;

            _advisorData.TodayAdviceBestTime =
                TodayAdviceBestTimeLabel.Text;

            return;
        }

        if (currentHour >= 16)
        {
            TodayAdviceTitleLabel.Text =
                "Today's Advice";

            TodayAdviceMainLabel.Text =
                "Solar production is decreasing.";

            TodayAdviceDescriptionLabel.Text =
                "The strongest sunlight has passed for today.";

            TodayAdviceBestTimeLabel.Text =
                "4 PM is the last good time for solar usage.";

            TodayAdviceHouseImage.Source =
                "solar_house_sunny.png";

            _advisorData.TodayAdviceTitle =
                TodayAdviceTitleLabel.Text;

            _advisorData.TodayAdviceMain =
                TodayAdviceMainLabel.Text;

            _advisorData.TodayAdviceDescription =
                TodayAdviceDescriptionLabel.Text;

            _advisorData.TodayAdviceBestTime =
                TodayAdviceBestTimeLabel.Text;

            return;
        }

        TodayAdviceTitleLabel.Text =
            "Today's Advice";

        TodayAdviceMainLabel.Text =
            "Great day for solar energy!";

        TodayAdviceDescriptionLabel.Text =
            "Solar production is good right now.";

        TodayAdviceBestTimeLabel.Text =
            uvIndex >= 7
                ? "11 AM - 2 PM"
                : uvIndex >= 5
                    ? "10 AM - 3 PM"
                    : uvIndex >= 3
                        ? "11 AM - 2 PM"
                        : "Solar production is currently low.";

        TodayAdviceHouseImage.Source =
            "solar_house_sunny.png";

        _advisorData.TodayAdviceTitle =
            TodayAdviceTitleLabel.Text;

        _advisorData.TodayAdviceMain =
            TodayAdviceMainLabel.Text;

        _advisorData.TodayAdviceDescription =
            TodayAdviceDescriptionLabel.Text;

        _advisorData.TodayAdviceBestTime =
            TodayAdviceBestTimeLabel.Text;
    }
    // ============================================================
    // BEST ENERGY TIME
    // ============================================================

    private void UpdateBestEnergyTime(
        int weatherCode,
        double uvIndex)
    {
        bool storm =
            IsStormWeather(weatherCode);

        bool rainy =
            IsRainyWeather(weatherCode);

        bool cloudy =
            weatherCode == 2 ||
            weatherCode == 3;

        int currentHour =
            DateTime.Now.Hour;

        if (storm)
        {
            SetBestEnergyTimeMessage(
                "Avoid heavy appliances until conditions improve.");

            return;
        }

        if (rainy)
        {
            SetBestEnergyTimeMessage(
                "Solar production may be low today. Keep your battery prepared.");

            return;
        }

        if (cloudy)
        {
            if (currentHour >= 18 ||
                currentHour < 6)
            {
                SetBestEnergyTimeMessage(
                    "Solar production is currently low. Use stored battery energy.");

                return;
            }

            SetBestEnergyTimeMessage(
                "Best available time is around noon when sunlight is strongest.");

            return;
        }

        if (currentHour >= 18 ||
            currentHour < 6)
        {
            SetBestEnergyTimeMessage(
                "Solar production is currently low. Consider using stored battery energy.");

            return;
        }

        if (currentHour < 10)
        {
            SetBestEnergyTimeMessage(
                "Solar production is building up. Best available time is around noon.");

            return;
        }

        if (currentHour >= 16)
        {
            SetBestEnergyTimeMessage(
                "Solar production is decreasing. Use high-energy appliances earlier when possible.");

            return;
        }

        if (uvIndex >= 7)
        {
            SetBestEnergyTimeMessage(
                "Best time for high-energy appliances: 11 AM - 2 PM.");

            return;
        }

        if (uvIndex >= 5)
        {
            SetBestEnergyTimeMessage(
                "Good time for high-energy appliances: 10 AM - 3 PM.");

            return;
        }

        if (uvIndex >= 3)
        {
            SetBestEnergyTimeMessage(
                "Best available solar time: 11 AM - 2 PM.");

            return;
        }

        SetBestEnergyTimeMessage(
            "Solar production may be moderate. Consider saving battery energy.");
    }

    // ============================================================
    // BEST ENERGY TIME HIGHLIGHT
    // ============================================================

    private void UpdateBestEnergyTimeHighlight(
        int weatherCode,
        double uvIndex)
    {
        EnergyTime8Label.TextColor =
            Color.FromArgb("#64748B");

        EnergyTime10Label.TextColor =
            Color.FromArgb("#64748B");

        EnergyTime12Label.TextColor =
            Color.FromArgb("#64748B");

        EnergyTime2Label.TextColor =
            Color.FromArgb("#64748B");

        EnergyTime4Label.TextColor =
            Color.FromArgb("#64748B");

        int currentHour =
            DateTime.Now.Hour;

        bool storm =
            IsStormWeather(weatherCode);

        bool rainy =
            IsRainyWeather(weatherCode);

        bool cloudy =
            weatherCode == 2 ||
            weatherCode == 3;

        if (storm)
        {
            EnergyTime8Label.TextColor =
                Color.FromArgb("#E58A20");

            return;
        }

        if (rainy)
        {
            EnergyTime10Label.TextColor =
                Color.FromArgb("#20A86B");

            return;
        }

        if (cloudy)
        {
            if (currentHour < 12)
            {
                EnergyTime10Label.TextColor =
                    Color.FromArgb("#20A86B");
            }
            else if (currentHour < 15)
            {
                EnergyTime12Label.TextColor =
                    Color.FromArgb("#20A86B");
            }
            else
            {
                EnergyTime2Label.TextColor =
                    Color.FromArgb("#20A86B");
            }

            return;
        }

        if (currentHour < 9)
        {
            EnergyTime8Label.TextColor =
                Color.FromArgb("#20A86B");

            return;
        }

        if (currentHour < 11)
        {
            EnergyTime10Label.TextColor =
                Color.FromArgb("#20A86B");

            return;
        }

        if (currentHour < 13)
        {
            EnergyTime12Label.TextColor =
                Color.FromArgb("#20A86B");

            return;
        }

        if (currentHour < 15)
        {
            EnergyTime2Label.TextColor =
                Color.FromArgb("#20A86B");

            return;
        }

        EnergyTime4Label.TextColor =
            Color.FromArgb("#20A86B");
    }
    private void SetBestEnergyTimeMessage(string message)
    {
        BestEnergyMessageLabel.Text = message;
        _advisorData.BestEnergyTimeMessage = message;
    }

    // ============================================================
    // TOMORROW WEATHER
    // ============================================================

    private void UpdateTomorrowWeather(
        WeatherData weather)
    {
        int index = 1;

        int tomorrowWeatherCode =
            weather.Daily!.WeatherCode[index];

        double tomorrowMax =
            weather.Daily.TemperatureMax[index];

        double tomorrowMin =
            weather.Daily.TemperatureMin[index];

        int tomorrowRainProbability = 0;

        if (weather.Daily.PrecipitationProbabilityMax != null &&
            index < weather.Daily.PrecipitationProbabilityMax.Count)
        {
            tomorrowRainProbability =
                weather.Daily.PrecipitationProbabilityMax[index];
        }

        TomorrowTemperatureLabel.Text =
            $"{tomorrowMax:F0}° / {tomorrowMin:F0}°";

        TomorrowRainProbabilityLabel.Text =
            $"{tomorrowRainProbability}%";

        TomorrowWeatherTitleLabel.Text =
            GetWeatherCondition(
                tomorrowWeatherCode);

        if (IsStormWeather(tomorrowWeatherCode))
        {
            TomorrowWeatherDescriptionLabel.Text =
                "Stormy weather may occur tomorrow.";

            TomorrowWeatherAdviceLabel.Text =
                "Keep your battery prepared.";
        }
        else if (tomorrowRainProbability >= 60)
        {
            TomorrowWeatherDescriptionLabel.Text =
                "Rain is expected tomorrow.";

            TomorrowWeatherAdviceLabel.Text =
                "Plan high-energy tasks for today.";
        }
        else if (tomorrowRainProbability >= 30)
        {
            TomorrowWeatherDescriptionLabel.Text =
                "There may be some rain tomorrow.";

            TomorrowWeatherAdviceLabel.Text =
                "Monitor the weather before heavy usage.";
        }
        else
        {
            TomorrowWeatherDescriptionLabel.Text =
                "Low chance of rain tomorrow.";

            TomorrowWeatherAdviceLabel.Text =
                "Tomorrow should be suitable for solar production.";
        }

        string tomorrowIcon =
            GetWeatherIcon(
                tomorrowWeatherCode);

        TomorrowWeatherIcon.Source =
            tomorrowIcon;

        TomorrowAlertIcon.Source =
            tomorrowIcon;
    }

    // ============================================================
    // UPDATE 3-DAY WEATHER CARD
    // ============================================================

    private void UpdateDayWeather(
        WeatherData weatherData,
        int index,
        Label dayLabel,
        Image weatherIcon,
        Label temperatureLabel,
        Label conditionLabel)
    {
        if (!HasDailyData(weatherData, index))
            return;

        DateTime date;

        if (DateTime.TryParse(
                weatherData.Daily!.Time[index],
                out DateTime parsedDate))
        {
            date = parsedDate;
        }
        else
        {
            date =
                DateTime.Now.AddDays(index);
        }

        dayLabel.Text =
            date.ToString("ddd");

        double max =
            weatherData.Daily.TemperatureMax[index];

        double min =
            weatherData.Daily.TemperatureMin[index];

        temperatureLabel.Text =
            $"{max:F0}° / {min:F0}°";

        int code =
            weatherData.Daily.WeatherCode[index];

        conditionLabel.Text =
            GetWeatherCondition(code);

        weatherIcon.Source =
            GetWeatherIcon(code);
    }

    // ============================================================
    // WEATHER WARNING
    // ============================================================

    private void UpdateWeatherWarning(
        WeatherData weatherData)
    {
        if (weatherData?.Daily?.Time == null)
            return;

        int availableDays =
            Math.Min(
                3,
                weatherData.Daily.Time.Count - 1);

        if (availableDays <= 0)
            return;

        int badDays = 0;

        for (int i = 1;
             i <= availableDays;
             i++)
        {
            if (!HasDailyData(
                    weatherData,
                    i))
            {
                continue;
            }

            int code =
                weatherData.Daily.WeatherCode[i];

            int rain = 0;

            if (weatherData.Daily.PrecipitationProbabilityMax != null &&
                i < weatherData.Daily.PrecipitationProbabilityMax.Count)
            {
                rain =
                    weatherData.Daily.PrecipitationProbabilityMax[i];
            }

            bool badWeather =
                rain >= 50 ||
                IsRainyWeather(code) ||
                IsStormWeather(code);

            if (badWeather)
                badDays++;
        }

        if (badDays == 0)
        {
            WeatherWarningTitleLabel.Text =
                "Weather looks good";

            WeatherWarningDescriptionLabel.Text =
                "Good conditions are expected over the next 3 days.";

            WeatherWarningAdviceLabel.Text =
                "Solar production should remain favorable.";

            return;
        }

        if (badDays == 1)
        {
            WeatherWarningTitleLabel.Text =
                "Weather may be bad for 1 day";

            WeatherWarningDescriptionLabel.Text =
                "One of the next 3 days may have unfavorable weather.";

            WeatherWarningAdviceLabel.Text =
                "Consider charging your battery in advance.";

            return;
        }

        if (badDays == 2)
        {
            WeatherWarningTitleLabel.Text =
                "Weather may be bad for 2 days";

            WeatherWarningDescriptionLabel.Text =
                "Two of the next 3 days may have unfavorable weather.";

            WeatherWarningAdviceLabel.Text =
                "Reduce usage and keep your battery charged.";

            return;
        }

        WeatherWarningTitleLabel.Text =
            "Weather will be bad for 3 days";

        WeatherWarningDescriptionLabel.Text =
            "Solar production may be low during these days.";

        WeatherWarningAdviceLabel.Text =
            "Reduce usage or charge devices in advance.";
    }

    // ============================================================
    // RECENT ALERTS
    // ============================================================

    private void UpdateRecentAlerts(
        WeatherData weather,
        int weatherCode,
        double temperature,
        double uvIndex)
    {
        RecentAlertsContainer.Children.Clear();

        var alerts = new List<AdvisorAlert>();

        int tomorrowCode = -1;
        int tomorrowRainProbability = 0;

        if (HasDailyData(weather, 1))
        {
            tomorrowCode =
                weather.Daily!.WeatherCode[1];

            if (weather.Daily.PrecipitationProbabilityMax != null &&
                weather.Daily.PrecipitationProbabilityMax.Count > 1)
            {
                tomorrowRainProbability =
                    weather.Daily.PrecipitationProbabilityMax[1];
            }
        }

        if (IsStormWeather(weatherCode))
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Stormy weather expected",
                    Time = "Keep your battery prepared",
                    Icon = "⚠",
                    Background = "#FFF8F8",
                    Border = "#F2DDDD",
                    IconBackground = "#FFE8E8",
                    IconColor = "#D92727"
                });
        }
        else if (IsRainyWeather(weatherCode))
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Rain may reduce solar production",
                    Time = "Use stored battery energy wisely",
                    Icon = "☁",
                    Background = "#FFF8F8",
                    Border = "#F2DDDD",
                    IconBackground = "#FFE8E8",
                    IconColor = "#5B7FA8"
                });
        }
        else if (weatherCode == 2 ||
                 weatherCode == 3)
        {
            int currentHour = DateTime.Now.Hour;

            string bestTime;

            if (currentHour < 12)
            {
                bestTime = "Best time: around noon";
            }
            else if (currentHour < 15)
            {
                bestTime = "Best time: now";
            }
            else
            {
                bestTime = "Solar production is decreasing";
            }

            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Cloudy conditions today",
                    Time = bestTime,
                    Icon = "☁",
                    Background = "#F4F8FF",
                    Border = "#DDE7F4",
                    IconBackground = "#E6EFFB",
                    IconColor = "#5B7FA8"
                });
        }
        else if (uvIndex >= 6 &&
                 DateTime.Now.Hour >= 10 &&
                 DateTime.Now.Hour < 15)
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Great time to use solar energy",
                    Time = "Run high-energy appliances now",
                    Icon = "☀",
                    Background = "#F3FBF7",
                    Border = "#DDEFE6",
                    IconBackground = "#DDF5E8",
                    IconColor = "#20A86B"
                });
        }
        else if (!IsRainyWeather(weatherCode) &&
                 !IsStormWeather(weatherCode) &&
                 weatherCode != 2 &&
                 weatherCode != 3)
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Sunny conditions today",
                    Time = uvIndex >= 6
                        ? "Good solar production"
                        : "Solar energy is available",
                    Icon = "☀",
                    Background = "#F3FBF7",
                    Border = "#DDEFE6",
                    IconBackground = "#DDF5E8",
                    IconColor = "#20A86B"
                });
        }

        if (temperature >= 35)
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "High temperature detected",
                    Time = "Run important appliances during daylight",
                    Icon = "☀",
                    Background = "#FFF9F3",
                    Border = "#F2E1D1",
                    IconBackground = "#FFEBD8",
                    IconColor = "#E58A20"
                });
        }

        if (tomorrowCode != -1 &&
            IsStormWeather(tomorrowCode))
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Storm expected tomorrow",
                    Time = "Prepare and save battery energy",
                    Icon = "⚠",
                    Background = "#FFF8F8",
                    Border = "#F2DDDD",
                    IconBackground = "#FFE8E8",
                    IconColor = "#D92727"
                });
        }
        else if (tomorrowRainProbability >= 60)
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Rain expected tomorrow",
                    Time = $"{tomorrowRainProbability}% chance — use solar energy today",
                    Icon = "☁",
                    Background = "#FFF8F8",
                    Border = "#F2DDDD",
                    IconBackground = "#FFE8E8",
                    IconColor = "#5B7FA8"
                });
        }
        else if (tomorrowCode == 2 ||
                 tomorrowCode == 3)
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Cloudy weather expected tomorrow",
                    Time = "Use high-energy appliances today",
                    Icon = "☁",
                    Background = "#F4F8FF",
                    Border = "#DDE7F4",
                    IconBackground = "#E6EFFB",
                    IconColor = "#5B7FA8"
                });
        }
        else if (tomorrowCode != -1)
        {
            alerts.Add(
                new AdvisorAlert
                {
                    Title = "Good conditions expected tomorrow",
                    Time = $"{tomorrowRainProbability}% rain probability",
                    Icon = "☀",
                    Background = "#F3FBF7",
                    Border = "#DDEFE6",
                    IconBackground = "#DDF5E8",
                    IconColor = "#20A86B"
                });
        }

        _advisorData.Alerts.Clear();

        foreach (AdvisorAlert alert in alerts.Take(5))
        {
            _advisorData.Alerts.Add(new SolarAlert
            {
                Title = alert.Title,
                Time = alert.Time,
                Icon = alert.Icon,
                Background = alert.Background,
                Border = alert.Border,
                IconBackground = alert.IconBackground,
                IconColor = alert.IconColor
            });

            AddAlertToUI(alert);
        }

        NotificationCountLabel.Text =
            Math.Min(alerts.Count, 5).ToString();
    }

    // ============================================================
    // ADD ALERT UI
    // ============================================================

    private void AddAlertToUI(
        AdvisorAlert alert)
    {
        Border alertBorder =
            new Border
            {
                BackgroundColor =
                    Color.FromArgb(alert.Background),

                Stroke =
                    Color.FromArgb(alert.Border),

                StrokeThickness = 1,

                StrokeShape =
                    new RoundRectangle
                    {
                        CornerRadius = 12
                    },

                Padding =
                    new Thickness(9, 7)
            };

        Grid grid =
            new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition
                    {
                        Width = 42
                    },

                    new ColumnDefinition
                    {
                        Width = GridLength.Star
                    }
                },

                ColumnSpacing = 9
            };

        Border iconBorder =
            new Border
            {
                WidthRequest = 34,
                HeightRequest = 34,

                BackgroundColor =
                    Color.FromArgb(
                        alert.IconBackground),

                StrokeThickness = 0,

                StrokeShape =
                    new RoundRectangle
                    {
                        CornerRadius = 17
                    },

                VerticalOptions =
                    LayoutOptions.Center
            };

        Label iconLabel =
            new Label
            {
                Text = alert.Icon,
                FontSize = 18,

                TextColor =
                    Color.FromArgb(
                        alert.IconColor),

                HorizontalTextAlignment =
                    TextAlignment.Center,

                VerticalTextAlignment =
                    TextAlignment.Center
            };

        iconBorder.Content =
            iconLabel;

        Grid.SetColumn(
            iconBorder,
            0);

        grid.Add(iconBorder);

        VerticalStackLayout textLayout =
            new VerticalStackLayout
            {
                Spacing = 0,

                VerticalOptions =
                    LayoutOptions.Center
            };

        Label titleLabel =
            new Label
            {
                Text = alert.Title,

                FontSize = 12,

                FontAttributes =
                    FontAttributes.Bold,

                TextColor =
                    Color.FromArgb("#263B55"),

                LineBreakMode =
                    LineBreakMode.WordWrap,

                HorizontalOptions =
                    LayoutOptions.Fill,

                VerticalOptions =
                    LayoutOptions.Center
            };

        Label timeLabel =
            new Label
            {
                Text = alert.Time,

                FontSize = 10,

                TextColor =
                    Color.FromArgb("#64748B"),

                LineBreakMode =
                    LineBreakMode.WordWrap,

                HorizontalOptions =
                    LayoutOptions.Fill
            };

        textLayout.Add(titleLabel);
        textLayout.Add(timeLabel);

        Grid.SetColumn(
            textLayout,
            1);

        grid.Add(textLayout);

        alertBorder.Content =
            grid;

        RecentAlertsContainer.Children.Add(
            alertBorder);
    }

    // ============================================================
    // CHECK RAIN
    // ============================================================

    private bool IsRainyWeather(
        int weatherCode)
    {
        return weatherCode switch
        {
            51 or 53 or 55 or
            56 or 57 or
            61 or 63 or 65 or
            66 or 67 or
            80 or 81 or 82 => true,

            _ => false
        };
    }

    // ============================================================
    // CHECK STORM
    // ============================================================

    private bool IsStormWeather(
        int weatherCode)
    {
        return weatherCode switch
        {
            95 or 96 or 99 => true,

            _ => false
        };
    }

    // ============================================================
    // WEATHER CONDITION
    // ============================================================

    private string GetWeatherCondition(
        int weatherCode)
    {
        return weatherCode switch
        {
            0 => "Sunny",

            1 => "Mainly Sunny",

            2 => "Partly Cloudy",

            3 => "Cloudy",

            45 or 48 => "Foggy",

            51 or 53 or 55 or
            56 or 57 => "Drizzle",

            61 or 63 or 65 or
            66 or 67 => "Rain",

            71 or 73 or 75 or
            77 => "Snow",

            80 or 81 or 82 => "Rain Showers",

            85 or 86 => "Snow Showers",

            95 or 96 or 99 => "Thunderstorm",

            _ => "Unknown"
        };
    }

    // ============================================================
    // WEATHER ICON
    // ============================================================

    private string GetWeatherIcon(
        int weatherCode)
    {
        return weatherCode switch
        {
            0 =>
                "weather_sunny_01.png",

            1 or 2 =>
                "weather_sunny_01.png",

            3 =>
                "weather_partly_cloudy_01.png",

            45 or 48 =>
                "weather_wind_01.png",

            51 or 53 or 55 or
            56 or 57 =>
                "weather_rain_01.png",

            61 or 63 or 65 or
            66 or 67 =>
                "weather_rain_02.png",

            71 or 73 or 75 or
            77 =>
                "weather_snow_02.png",

            80 or 81 or 82 =>
                "weather_rain_02.png",

            85 or 86 =>
                "weather_snow_02.png",

            95 or 96 or 99 =>
                "weather_snow_01.png",

            _ =>
                "weather_sunny_01.png"
        };
    }

    // ============================================================
    // ADVISOR ALERT MODEL
    // ============================================================

    public class AdvisorAlert
    {
        public string Title { get; set; } = "";

        public string Time { get; set; } = "";

        public string Icon { get; set; } = "";

        public string Background { get; set; } = "#FFFFFF";

        public string Border { get; set; } = "#E5E8ED";

        public string IconBackground { get; set; } = "#E3F7EF";

        public string IconColor { get; set; } = "#20A86B";
    }

    // ============================================================
    // WEEKLY SAVINGS CHART
    // ============================================================

    public class WeeklySavingsDrawable : IDrawable
    {
        private readonly float[] savings =
        {
            2.10f,
            3.40f,
            3.80f,
            4.90f,
            5.60f,
            3.70f,
            1.10f
        };

        private readonly string[] days =
        {
            "Sun",
            "Mon",
            "Tue",
            "Wed",
            "Thu",
            "Fri",
            "Sat"
        };

        public void Draw(
            ICanvas canvas,
            RectF dirtyRect)
        {
            float width =
                dirtyRect.Width;

            float height =
                dirtyRect.Height;

            if (width <= 0 ||
                height <= 0)
            {
                return;
            }

            float left = 28;

            float right =
                width - 28;

            float top = 30;

            float bottom =
                height - 42;

            float chartWidth =
                right - left;

            float chartHeight =
                bottom - top;

            float maxValue = 6.0f;

            float minValue = 0.0f;

            PointF[] points =
                new PointF[savings.Length];

            for (int i = 0;
                 i < savings.Length;
                 i++)
            {
                float x =
                    left +
                    (chartWidth /
                    (savings.Length - 1)) * i;

                float normalized =
                    (savings[i] - minValue) /
                    (maxValue - minValue);

                float y =
                    bottom -
                    normalized * chartHeight;

                points[i] =
                    new PointF(x, y);
            }

            PathF area =
                new PathF();

            area.MoveTo(
                points[0].X,
                bottom);

            area.LineTo(
                points[0].X,
                points[0].Y);

            for (int i = 1;
                 i < points.Length;
                 i++)
            {
                area.LineTo(
                    points[i].X,
                    points[i].Y);
            }

            area.LineTo(
                points[^1].X,
                bottom);

            area.Close();

            canvas.FillColor =
                Color.FromArgb("#EEF9F4");

            canvas.FillPath(
                area);

            PathF line =
                new PathF();

            line.MoveTo(
                points[0]);

            for (int i = 1;
                 i < points.Length;
                 i++)
            {
                line.LineTo(
                    points[i]);
            }

            canvas.StrokeColor =
                Color.FromArgb("#39B982");

            canvas.StrokeSize =
                3.5f;

            canvas.DrawPath(
                line);

            for (int i = 0;
                 i < points.Length;
                 i++)
            {
                canvas.FillColor =
                    Colors.White;

                canvas.FillCircle(
                    points[i].X,
                    points[i].Y,
                    6.5f);

                canvas.FillColor =
                    Color.FromArgb("#39B982");

                canvas.FillCircle(
                    points[i].X,
                    points[i].Y,
                    4);
            }

            canvas.FontColor =
                Color.FromArgb("#163452");

            canvas.Font =
                Microsoft.Maui.Graphics.Font.Default;

            canvas.FontSize =
                11.5f;

            for (int i = 0;
                 i < savings.Length;
                 i++)
            {
                string value =
                    $"${savings[i]:0.00}";

                float labelWidth =
                    70;

                float x =
                    points[i].X -
                    (labelWidth / 2);

                float y =
                    points[i].Y -
                    31;

                canvas.DrawString(
                    value,
                    x,
                    y,
                    labelWidth,
                    18,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);
            }

            canvas.FontColor =
                Color.FromArgb("#687B95");

            canvas.Font =
                Microsoft.Maui.Graphics.Font.Default;

            canvas.FontSize =
                13;

            for (int i = 0;
                 i < days.Length;
                 i++)
            {
                float textWidth =
                    45;

                float x =
                    points[i].X -
                    (textWidth / 2);

                float y =
                    bottom + 8;

                canvas.DrawString(
                    days[i],
                    x,
                    y,
                    textWidth,
                    22,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);
            }
        }
    }
    private async void OnDashboardClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//dashboard");
    }

    private async void OnMonitorClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//monitor");
    }

    private async void OnPlannerClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//planner");
    }

    private void OnAdvisorClicked(object sender, TappedEventArgs e)
    {
        // Already on Advisor page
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