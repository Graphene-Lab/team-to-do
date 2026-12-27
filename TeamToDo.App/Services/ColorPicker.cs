namespace TeamToDo.App.Services;

using TeamToDo.Core.Domain;
using TeamToDo.Core.Localization;

/// <summary>Chooses a team colour among the pastel swatches.</summary>
public static class ColorPicker
{
    public static async Task<string> PickAsync(Page page, Localizer texts)
    {
        var colors = TeamColors.Palette;
        var completion = new TaskCompletionSource<string>();

        var grid = new Grid { ColumnSpacing = 16, RowSpacing = 16, HorizontalOptions = LayoutOptions.Center };
        for (var i = 0; i < 4; i++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (var i = 0; i < 2; i++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (var i = 0; i < colors.Count; i++)
        {
            var hex = colors[i];
            var swatch = new Border
            {
                BackgroundColor = Ui.TeamColor(hex),
                WidthRequest = 64,
                HeightRequest = 64,
                Stroke = Color.FromArgb("#B0BEC5"),
                StrokeThickness = 2,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 32 }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
            {
                completion.TrySetResult(hex);
                await page.Navigation.PopModalAsync();
            };
            swatch.GestureRecognizers.Add(tap);
            grid.Add(swatch, i % 4, i / 4);
        }

        var modal = new ContentPage
        {
            BackgroundColor = Ui.Background,
            Title = texts.Get(L.TeamColor),
            Content = new VerticalStackLayout
            {
                Spacing = 24,
                Padding = 24,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    Ui.Label(texts.Get(L.TeamColor), 20, true),
                    grid,
                    Ui.Button(texts.Get(L.Cancel), async () =>
                    {
                        completion.TrySetResult(null);
                        await page.Navigation.PopModalAsync();
                    }, false)
                }
            }
        };
        modal.Disappearing += (_, _) => completion.TrySetResult(null);

        await page.Navigation.PushModalAsync(modal);
        return await completion.Task;
    }
}
