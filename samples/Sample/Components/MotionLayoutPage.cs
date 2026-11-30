namespace Sample.Components;

/// <summary>
/// The notes stay in the card. Opening grows their container to their height.
/// Closing shrinks that container. The line under the card moves with it.
/// </summary>
sealed class MotionLayoutPageState
{
    public bool Open { get; set; }
}

sealed class MotionLayoutPage : Component<MotionLayoutPageState>
{
    const double NotesHeight = 88;

    public override VisualNode Render()
        => ContentPage(
            Grid("auto,*", "*",
                NavigationBar
                    .BackNavigation("Layout")
                    .GridRow(0),
                ScrollView(
                    VStack(
                        Caption("Tap the session and its notes grow to their height. The line under the card moves with them. Tap again and the notes shrink."),
                        Schedule()
                    )
                    .Spacing(16)
                    .Padding(24, 24, 24, 48)
                )
                .GridRow(1)
                .VerticalScrollBarVisibility(ScrollBarVisibility.Never)
            )
        )
        .HideNavigationBar();

    static MauiReactor.Label Caption(string text)
        => Label(text)
            .FontSize(14)
            .HCenter()
            .HorizontalTextAlignment(TextAlignment.Center)
            .TextColor(Colors.Gray);

    MauiReactor.VStack Schedule()
        => VStack(
                Session(
                    "design",
                    "09:00",
                    "Design review",
                    "Walk the empty states, then the path from the list to the detail.",
                    Colors.OrangeRed,
                    NotesHeight,
                    State.Open,
                    () => SetState(state => state.Open = !state.Open)),
                Close()
            )
            .Spacing(10);

    static MauiReactor.Border Session(
        string key,
        string when,
        string title,
        string notes,
        Color color,
        double notesHeight,
        bool open,
        Action toggle)
        => Border(
                VStack(
                    Grid(
                        "auto",
                        "auto,*",
                        Label(when)
                            .FontSize(13)
                            .TextColor(Colors.White.WithAlpha(0.75f))
                            .VCenter()
                            .Margin(0, 0, 12, 0),
                        Label(title)
                            .FontSize(18)
                            .TextColor(Colors.White)
                            .VCenter()
                            .GridColumn(1)
                    ),
                    new SessionNotes(open, notes, notesHeight)
                )
                .Spacing(0)
            )
            .Padding(16)
            .BackgroundColor(color)
            .Stroke(Colors.Transparent)
            .StrokeCornerRadius(16)
            .OnTapped(toggle)
            .WithKey(key);

    static MauiReactor.Label Close()
        => Label("End of Thursday. This line moves by the height of every note that opened.")
            .FontSize(14)
            .TextColor(Colors.Gray)
            .HorizontalTextAlignment(TextAlignment.Center);
}

/// <summary>
/// Keeps the notes mounted and grows or shrinks the container height.
/// </summary>
sealed class SessionNotesState
{
    public MotionPlayer? Player { get; set; }

    public bool Open { get; set; }
}

sealed class SessionNotes : Component<SessionNotesState>
{
    readonly bool _open;
    readonly string _text;
    readonly double _height;

    public SessionNotes(bool open, string text, double height)
    {
        _open = open;
        _text = text;
        _height = height;
    }

    protected override void OnMounted()
        => State.Open = _open;

    protected override void OnPropsChanged()
    {
        if (State.Open == _open)
            return;

        State.Open = _open;
        Play();
    }

    protected override void OnWillUnmount()
    {
        State.Player?.Dispose();
        State.Player = null;
        base.OnWillUnmount();
    }

    public override VisualNode Render()
        => Border(
                Attach,
                Label(_text)
                    .FontSize(14)
                    .TextColor(Colors.White)
                    .VStart()
            )
            .Padding(12)
            .BackgroundColor(Colors.White.WithAlpha(0.16f))
            .Stroke(Colors.Transparent)
            .StrokeThickness(0)
            .StrokeCornerRadius(12)
            .VStart();

    void Attach(MauiControls.Border? border)
    {
        if (border is null || State.Player is not null)
            return;

        border.HeightRequest = 0;
        State.Player = Motion.Bind(
            motion => motion
                .Height(0, _height)
                .WithDuration(320)
                .WithEasing(Easing.CubicOut),
            border);
        Play();
    }

    void Play()
    {
        if (State.Open)
            State.Player?.Forward();
        else
            State.Player?.Reverse();
    }
}
