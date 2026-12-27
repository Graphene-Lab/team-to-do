namespace TeamToDo.App.Services;

using TeamToDo.Core.Domain;

/// <summary>Small factory of the visual elements, to keep the pages compact.</summary>
public static class Ui
{
    public static readonly Color Background = Color.FromArgb("#F5F5F2");
    public static readonly Color Surface = Colors.White;
    public static readonly Color Primary = Color.FromArgb("#2E7D5B");
    public static readonly Color Danger = Color.FromArgb("#B3261E");
    public static readonly Color Muted = Color.FromArgb("#6B6B6B");

    public static Label Label(string text, double size = 14, bool bold = false, Color color = null) => new()
    {
        Text = text ?? string.Empty,
        FontSize = size,
        FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
        TextColor = color ?? Colors.Black,
        LineBreakMode = LineBreakMode.WordWrap
    };

    public static Label Caption(string text) => Label(text, 12, false, Muted);

    public static Button Button(string text, Action onClick, bool primary = true) => new Button
    {
        Text = text,
        BackgroundColor = primary ? Primary : Colors.Transparent,
        TextColor = primary ? Colors.White : Primary,
        BorderColor = Primary,
        BorderWidth = primary ? 0 : 1,
        CornerRadius = 10,
        HeightRequest = 44,
        Padding = new Thickness(14, 0)
    }.Tap(onClick);

    public static Button Tap(this Button button, Action onClick)
    {
        button.Clicked += (_, _) =>
        {
            try
            {
                onClick();
            }
            catch (Exception exception)
            {
                _ = Alert(exception.Message);
            }
        };
        return button;
    }

    public static Task Alert(string message)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        return page == null ? Task.CompletedTask : page.DisplayAlertAsync("Team To Do", message, "OK");
    }

    public static Entry Entry(string placeholder, string text = null, bool keyboardNumeric = false) => new()
    {
        Placeholder = placeholder,
        Text = text,
        BackgroundColor = Colors.White,
        TextColor = Colors.Black,
        PlaceholderColor = Muted,
        Keyboard = keyboardNumeric ? Keyboard.Numeric : Keyboard.Default
    };

    public static Editor Editor(string placeholder, string text = null) => new()
    {
        Placeholder = placeholder,
        Text = text,
        HeightRequest = 90,
        BackgroundColor = Colors.White,
        TextColor = Colors.Black,
        PlaceholderColor = Muted
    };

    public static Border Card(params View[] children)
    {
        var stack = new VerticalStackLayout { Spacing = 8 };
        foreach (var child in children)
            stack.Children.Add(child);
        return new Border
        {
            BackgroundColor = Surface,
            Stroke = Color.FromArgb("#E3E3DE"),
            StrokeThickness = 1,
            Padding = 14,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Content = stack
        };
    }

    /// <summary>Card painted with the pastel colour of a team (the background of the team's items).</summary>
    public static Border TeamCard(string teamColor, params View[] children)
    {
        var card = Card(children);
        card.BackgroundColor = TeamColor(teamColor);
        return card;
    }

    /// <summary>Team colour to paint with: a legacy saturated colour becomes its pastel.</summary>
    public static Color TeamColor(string teamColor) => ParseColor(TeamColors.Normalize(teamColor));

    public static Color ParseColor(string value)
    {
        try
        {
            return string.IsNullOrWhiteSpace(value) ? Primary : Color.FromArgb(value);
        }
        catch (Exception)
        {
            return Primary;
        }
    }

    public static Picker Picker(IEnumerable<string> items, int selectedIndex, Action<int> onChanged)
    {
        var picker = new Picker { Title = "…", TextColor = Colors.Black };
        foreach (var item in items)
            picker.Items.Add(item);
        picker.SelectedIndex = selectedIndex;
        picker.SelectedIndexChanged += (_, _) =>
        {
            if (picker.SelectedIndex >= 0)
                onChanged(picker.SelectedIndex);
        };
        return picker;
    }

    public static HorizontalStackLayout Row(params View[] children)
    {
        var row = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };
        foreach (var child in children)
            row.Children.Add(child);
        return row;
    }

    public static Grid Grid(params View[] children)
    {
        var grid = new Grid { ColumnSpacing = 10, RowSpacing = 6 };
        for (var i = 0; i < children.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        for (var i = 0; i < children.Length; i += 2)
        {
            var label = children[i];
            var value = i + 1 < children.Length ? children[i + 1] : new BoxView();
            grid.Add(label, 0, i / 2);
            grid.Add(value, 1, i / 2);
        }

        return grid;
    }

    public static string Short(DateTime? value) => value == null
        ? "—"
        : value.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm");

    public static string Relative(DateTime? value, DateTime now)
    {
        if (value == null)
            return "—";
        var delta = value.Value - now;
        var text = Short(value);
        if (delta.TotalMinutes < 0)
            return text;
        if (delta.TotalHours < 1)
            return $"{text} ({Math.Max(1, (int)delta.TotalMinutes)} min)";
        if (delta.TotalDays < 1)
            return $"{text} ({(int)delta.TotalHours} h)";
        return $"{text} ({(int)delta.TotalDays} d)";
    }
}
