namespace TeamToDo.App.Pages;

using Microsoft.Maui.Controls.Shapes;
using TeamToDo.App.Services;

/// <summary>
/// Title view of the top bar: the notifications bell with the unread badge on the left, then the
/// page title. The settings gear is the toolbar item on the right, in the same white style.
/// </summary>
internal sealed class TopBar : HorizontalStackLayout
{
    private readonly Label _count;
    private readonly Border _badge;

    public TopBar(Page page)
    {
        Spacing = 10;
        VerticalOptions = LayoutOptions.Center;

        _count = new Label
        {
            FontSize = 10,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            Padding = new Thickness(4, 0),
            MinimumWidthRequest = 16
        };
        _badge = new Border
        {
            BackgroundColor = Ui.Danger,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            IsVisible = false,
            Content = _count
        };
        var bell = new Grid { WidthRequest = 34, HeightRequest = 34, VerticalOptions = LayoutOptions.Center };
        bell.Add(new Image
        {
            Source = "notifications_bell.png",
            WidthRequest = 26,
            HeightRequest = 26,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        });
        bell.Add(_badge);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => _ = Shell.Current.Navigation.PushAsync(new AlertsPage());
        bell.GestureRecognizers.Add(tap);

        var title = Ui.Label(page.Title, 20, true, Colors.White);
        title.VerticalOptions = LayoutOptions.Center;
        title.LineBreakMode = LineBreakMode.TailTruncation;
        title.SetBinding(Label.TextProperty, new Binding(nameof(Page.Title), source: page));

        Children.Add(bell);
        Children.Add(title);
        Refresh();
    }

    /// <summary>Updates the badge with the number of unread notifications.</summary>
    public void Refresh()
    {
        var unread = AppServices.Current.Service.UnreadNotifications();
        _count.Text = unread > 99 ? "99+" : unread.ToString();
        _badge.IsVisible = unread > 0;
    }
}
