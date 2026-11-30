namespace Sample.Components;

/// <summary>
/// The notes stay in the card. Opening grows their container to their height.
/// Closing shrinks that container. The sessions under the notes move with it.
/// </summary>
sealed class MotionLayoutPageState
{
    public bool Design { get; set; }

    public bool Build { get; set; }

    public bool Ship { get; set; }
}

sealed class MotionLayoutPage : Component<MotionLayoutPageState>
{
    public override VisualNode Render()
        => ContentPage(
            Grid("auto,*", "*",
                NavigationBar
                    .BackNavigation("Layout")
                    .GridRow(0),
                ScrollView(
                    VStack(
                        Caption("Tap a session and its notes grow to their height. The sessions under it move with that height. Tap again and the notes shrink."),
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
                    State.Design,
                    () => SetState(state => state.Design = !state.Design)),
                Session(
                    "build",
                    "11:30",
                    "Implementation",
                    "Keep the notes in the day. The next session moves as these notes grow and shrink.",
                    Colors.Teal,
                    State.Build,
                    () => SetState(state => state.Build = !state.Build)),
                Session(
                    "ship",
                    "15:00",
                    "Release",
                    "Ship the build, then write down what the day actually changed.",
                    Colors.MediumPurple,
                    State.Ship,
                    () => SetState(state => state.Ship = !state.Ship)),
                Close()
            )
            .Spacing(10);

    static MauiReactor.Border Session(
        string key,
        string when,
        string title,
        string notes,
        Color color,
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
                    new SessionNotes(open, notes)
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
/// Keeps the notes mounted. The open height is measured from the card width.
/// </summary>
sealed class SessionNotesState
{
    public MotionPlayer? Player { get; set; }

    public bool Open { get; set; }

    public bool Watching { get; set; }
}

sealed class SessionNotes : Component<SessionNotesState>
{
    readonly bool _open;
    readonly string _text;

    public SessionNotes(bool open, string text)
    {
        _open = open;
        _text = text;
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
        if (State.Watching)
            return;

        State.Watching = true;
        border.SizeChanged += (_, _) => Bind(border);
    }

    void Bind(MauiControls.Border border)
    {
        if (State.Player is not null)
            return;

        if (border.Parent is not MauiControls.VisualElement parent || parent.Width <= 0)
            return;

        if (border.Content is not MauiControls.Label label)
            return;

        var width = parent.Width - border.Padding.HorizontalThickness;
        if (width <= 0)
            return;

        var height = label.Measure(width, double.PositiveInfinity).Height + border.Padding.VerticalThickness;
        if (height <= 0)
            return;

        State.Player = Motion.Bind(
            motion => motion
                .Height(0, height)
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
