using Firebase.Auth;

namespace Solar_Mind_AI;

public partial class WelcomePage : ContentPage
{
    public WelcomePage()
    {
        InitializeComponent();
    }

    private async void OnLogInClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new LoginPage(MauiProgram.AuthClient));
    }

    private async void OnGetStartedClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new SignUpPage(MauiProgram.AuthClient));
    }
}