using Firebase.Auth;
using Firebase.Auth.Providers;
using Microsoft.Extensions.Logging;

using Solar_Mind_AI.Services;
using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Media;

namespace Solar_Mind_AI
{
    public static class MauiProgram
    {
        public static FirebaseAuthClient AuthClient { get; private set; }

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            var firebaseConfig = new FirebaseAuthConfig
            {
                ApiKey = "AIzaSyD-eZc9CEPzGaK8HuJtCLfZQJVBLtmksPI",
                AuthDomain = "solarmind-5bcf1.firebaseapp.com",
                Providers = new FirebaseAuthProvider[]
                {
                    new EmailProvider()
                }
            };

            AuthClient = new FirebaseAuthClient(firebaseConfig);

            builder.Services.AddSingleton(AuthClient);
            builder.Services.AddSingleton<WeatherService>();
           // builder.Services.AddSingleton<NotificationService>();

            builder.Services.AddSingleton<SolarMindStateService>();
            builder.Services.AddSingleton<SolarMindContextService>();
            builder.Services.AddTransient<CopilotPage>();

            builder
     .UseMauiApp<App>()
     .UseMauiCommunityToolkit()
     //.UseLocalNotification()
            
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}