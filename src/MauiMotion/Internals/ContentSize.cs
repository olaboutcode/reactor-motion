namespace Reactor.Motion.Internals;

/// <summary>
/// Measures the size a view's content wants. A request of 0 does not clamp the
/// free axis. The other axis stays the size the view already has.
/// </summary>
internal static class ContentSize
{
    public static double Along(VisualElement view, BindableProperty property)
    {
        var height = property == VisualElement.HeightRequestProperty;
        if (!height && property != VisualElement.WidthRequestProperty)
            return 0;

        var cross = height ? view.Width : view.Height;
        if (cross <= 0 || !double.IsFinite(cross))
            return 0;

        var saved = view.GetValue(property);
        var clamped = saved is double request && request >= 0;
        if (clamped)
            view.SetValue(property, -1d);

        try
        {
            var size = height
                ? view.Measure(cross, double.PositiveInfinity)
                : view.Measure(double.PositiveInfinity, cross);
            var length = height ? size.Height : size.Width;
            return double.IsFinite(length) && length > 0 ? length : 0;
        }
        finally
        {
            if (clamped)
                view.SetValue(property, saved);
        }
    }
}
