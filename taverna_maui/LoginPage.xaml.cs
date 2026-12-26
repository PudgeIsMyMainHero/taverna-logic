using taverna_ui;

namespace taverna_maui;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();

        // события клиента приходят из фонового потока - переносим в основной
        var session = new AppSession(action => MainThread.BeginInvokeOnMainThread(action));
        var vm = new LoginViewModel(session);
        BindingContext = vm;

        vm.GameStarted += () => Navigation.PushAsync(new GamePage(session));
    }
}