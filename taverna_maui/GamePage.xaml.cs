using taverna_ui;

namespace taverna_maui;

public partial class GamePage : ContentPage
{
    public GamePage(AppSession session)
    {
        InitializeComponent();
        NavigationPage.SetHasBackButton(this, false);
        NavigationPage.SetHasNavigationBar(this, false);
        BindingContext = new GameViewModel(session);
    }
}