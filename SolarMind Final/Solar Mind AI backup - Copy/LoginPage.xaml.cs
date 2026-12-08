using Firebase.Auth;

namespace Solar_Mind_AI;

public partial class LoginPage : ContentPage
{
    private readonly FirebaseAuthClient _authClient;

    public LoginPage(FirebaseAuthClient authClient)
    {
        InitializeComponent();
        _authClient = authClient;
    }

    // زرار Login
    private async void OnLogInClicked(object sender, EventArgs e)
    {
        string email = EmailEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";

        ErrorLabel.IsVisible = false;
        ErrorLabel.Text = "";

        // التأكد من البيانات
        if (string.IsNullOrWhiteSpace(email))
        {
            ErrorLabel.Text = "Please enter your email.";
            ErrorLabel.IsVisible = true;
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ErrorLabel.Text = "Please enter your password.";
            ErrorLabel.IsVisible = true;
            return;
        }

        try
        {
            // تسجيل الدخول باستخدام Firebase
            var userCredential =
                await _authClient.SignInWithEmailAndPasswordAsync(
                    email,
                    password);

            if (userCredential?.User != null)
            {
                // الحصول على الاسم الكامل من Firebase
                string fullName = userCredential.User.Info.DisplayName ?? "";

                // أخذ أول اسم فقط
                string firstName = fullName
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .FirstOrDefault() ?? "User";

                // حفظ الاسم لاستخدامه داخل صفحات التطبيق
                Preferences.Set("UserFirstName", firstName);

                // الانتقال الآمن للـ AppShell وتجنب خطأ الـ NullReference
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MainThread.BeginInvokeOnMainThread(async () =>
                    {
                        Application.Current.Windows[0].Page = new AppShell();

                        await Shell.Current.GoToAsync("//dashboard");
                    });
                });
            }
        }
        catch (FirebaseAuthException ex)
        {
            ErrorLabel.Text = $"Login failed: {ex.Reason}";
            ErrorLabel.IsVisible = true;

            System.Diagnostics.Debug.WriteLine($"Firebase Login Error Reason: {ex.Reason}");
            System.Diagnostics.Debug.WriteLine($"Firebase Login Error Message: {ex.Message}");
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = "Something went wrong. Please try again.";
            ErrorLabel.IsVisible = true;

            System.Diagnostics.Debug.WriteLine($"Login Error: {ex.Message}");
        }
    }

    // زرار العين
    private void OnEyeClicked(object sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
    }

    // زرار الرجوع
    protected override bool OnBackButtonPressed()
    {
        Shell.Current.GoToAsync("//welcomePage");
        return true;
    }

    // Forgot Password
    private async void OnForgotPasswordTapped(object sender, EventArgs e)
    {
        await DisplayAlert(
            "Forgot Password",
            "Please contact support or check your email for reset instructions.",
            "OK");
    }

    // Sign Up
    private async void OnSignUpTextTapped(object sender, EventArgs e)
    {
        // التأكد من تعيين AppShell كصفحة رئيسية للتطبيق أولاً لو لم تكن متعينة
        if (Application.Current != null)
        {
            Application.Current.MainPage = new AppShell();
        }

        // ثم الانتقال بالمسار الصحيح
        await Shell.Current.GoToAsync("//signupPage");
    }
}