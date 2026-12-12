using Plugin.Maui.Calendar.Interfaces;

namespace TeamToDo.App.Services;

/// <summary>Event shown in the internal calendar.</summary>
public sealed class CalendarEvent
{
    public string Name { get; set; }
    public string TaskId { get; set; }
    public Color Color { get; set; }

    public override string ToString() => Name ?? string.Empty;
}

/// <summary>
/// Collection of the events of one day: it carries the dot colours of the day, so a day with tasks of
/// several teams shows one dot per team colour.
/// </summary>
public sealed class DayEventCollection<T> : List<T>, IPersonalizableDayEvent, IMultiEventDay
{
    public DayEventCollection()
    {
    }

    public DayEventCollection(IEnumerable<T> events) : base(events)
    {
    }

    public Color EventIndicatorColor { get; set; }
    public Color EventIndicatorSelectedColor { get; set; }
    public Color EventIndicatorTextColor { get; set; }
    public Color EventIndicatorSelectedTextColor { get; set; }
    public IReadOnlyList<Color> Colors { get; set; }
}
