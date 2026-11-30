using Reactor.Motion;
using Reactor.Motion.Internals;
using Xunit;

namespace MauiMotion.Tests;

public sealed class ContentSizeTests
{
    [Fact]
    public void Missing_width_measures_the_height_as_0()
    {
        var card = new Measured { ContentLength = 48, HeightRequest = 0 };
        var player = Play(card, Motion.None.HeightToContent(12).WithDuration(200).WithReduceMotion(true));

        _ = player.ForwardAsync();

        Assert.Equal(MotionPlaybackStatus.Completed, player.Status);
        Assert.Equal(0, card.HeightRequest, 3);
        Assert.Equal(0, card.Measures);
    }

    [Fact]
    public void Forward_opens_to_the_content_height_and_ignores_a_zero_request()
    {
        var card = Notes(height: 48, width: 180);
        card.Padding = new Thickness(4, 6);
        var (player, clock) = Run(card, Motion.None.HeightToContent(0).WithDuration(100).WithEasing(Easing.Linear));

        _ = player.ForwardAsync();
        clock.Tick(100);

        Assert.Equal(60, card.HeightRequest, 3);
        Assert.Equal(-1, card.SeenRequest, 3);
        Assert.Equal(180, card.SeenCross, 3);
        Assert.True(double.IsPositiveInfinity(card.SeenFree));
    }

    [Fact]
    public void Reduce_motion_finishes_at_the_measured_height()
    {
        var card = Notes(height: 48, width: 180);
        var player = Play(card, Motion.None.HeightToContent(0).WithDuration(400).WithReduceMotion(true));

        _ = player.ForwardAsync();

        Assert.Equal(MotionPlaybackStatus.Completed, player.Status);
        Assert.Equal(48, card.HeightRequest, 3);
        Assert.Equal(-1, card.SeenRequest, 3);
    }

    [Fact]
    public void Reverse_keeps_the_measured_height_and_the_next_forward_measures_again()
    {
        var card = Notes(height: 40, width: 180);
        var (player, clock) = Run(card, Motion.None.HeightToContent(0).WithDuration(100).WithEasing(Easing.Linear));

        _ = player.ForwardAsync();
        clock.Tick(100);
        Assert.Equal(40, card.HeightRequest, 3);
        Assert.Equal(1, card.Measures);

        card.ContentLength = 80;
        _ = player.ReverseAsync();
        clock.Tick(100);
        Assert.Equal(0, card.HeightRequest, 3);
        Assert.Equal(1, card.Measures);

        _ = player.ForwardAsync();
        clock.Tick(100);
        Assert.Equal(80, card.HeightRequest, 3);
        Assert.Equal(2, card.Measures);
    }

    [Fact]
    public void Seek_uses_the_height_the_forward_measured()
    {
        var card = Notes(height: 40, width: 180);
        var (player, clock) = Run(card, Motion.None.HeightToContent(0).WithDuration(100).WithEasing(Easing.Linear));

        _ = player.ForwardAsync();
        clock.Tick(100);
        card.ContentLength = 80;

        player.SeekFraction(0.5);

        Assert.Equal(20, card.HeightRequest, 3);
        Assert.Equal(1, card.Measures);
    }

    [Fact]
    public void Copy_keeps_the_content_height()
    {
        var card = Notes(height: 36, width: 160);
        var recipe = Motion.None.HeightToContent(0).WithDuration(80).WithEasing(Easing.Linear);
        var (player, clock) = Run(card, recipe.WithEasing(Easing.Linear));

        _ = player.ForwardAsync();
        clock.Tick(80);

        Assert.Equal(36, card.HeightRequest, 3);
    }

    [Fact]
    public void Forward_opens_to_the_content_width()
    {
        var card = new Measured
        {
            AlongHeight = false,
            ContentLength = 72,
            WidthRequest = 0,
            Padding = 0,
        };
#pragma warning disable CS0618
        card.Layout(new Rect(0, 0, 0, 40));
#pragma warning restore CS0618
        var (player, clock) = Run(card, Motion.None.WidthToContent(0).WithDuration(80).WithEasing(Easing.Linear));

        _ = player.ForwardAsync();
        clock.Tick(80);

        Assert.Equal(72, card.WidthRequest, 3);
        Assert.Equal(-1, card.SeenRequest, 3);
        Assert.Equal(40, card.SeenCross, 3);
        Assert.True(double.IsPositiveInfinity(card.SeenFree));
    }

    static Measured Notes(double height, double width)
    {
        var card = new Measured
        {
            ContentLength = height,
            HeightRequest = 0,
            Padding = 0,
        };
#pragma warning disable CS0618
        card.Layout(new Rect(0, 0, width, 0));
#pragma warning restore CS0618
        return card;
    }

    static MotionPlayer Play(VisualElement view, Motion motion)
        => Run(view, motion).Player;

    static (MotionPlayer Player, MotionClock Clock) Run(VisualElement view, Motion motion)
    {
        var clock = new MotionClock(manual: true);
        return (MotionPlayer.Create(motion, [view], clock), clock);
    }

    /// <summary>
    /// A request of 0 clamps the measure. A cleared request returns the content size.
    /// </summary>
    sealed class Measured : Border
    {
        public double ContentLength { get; set; }

        public bool AlongHeight { get; init; } = true;

        public int Measures { get; private set; }

        public double SeenCross { get; private set; }

        public double SeenFree { get; private set; }

        public double SeenRequest { get; private set; }

        protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
        {
            Measures++;
            var request = AlongHeight ? HeightRequest : WidthRequest;
            SeenCross = AlongHeight ? widthConstraint : heightConstraint;
            SeenFree = AlongHeight ? heightConstraint : widthConstraint;
            SeenRequest = request;

            if (request >= 0)
            {
                return AlongHeight
                    ? new Size(widthConstraint, request)
                    : new Size(request, heightConstraint);
            }

            var padding = AlongHeight ? Padding.VerticalThickness : Padding.HorizontalThickness;
            var length = ContentLength + padding;
            return AlongHeight
                ? new Size(10, length)
                : new Size(length, 10);
        }
    }
}
