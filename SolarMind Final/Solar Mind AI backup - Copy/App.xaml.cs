namespace Solar_Mind_AI
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(
            IActivationState? activationState)
        {
            return new Window(
                new NavigationPage(new WelcomePage()));
        }
    }
}