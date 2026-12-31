namespace AppBridge.Sample;

public class App(MainPage page) : Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(page)) { Title = AppInfo.Current.Name, Width = 480, Height = 640 };
}
