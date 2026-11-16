using System.Drawing;

using gbfr.qol.buildcard.Export;
using gbfr.qol.buildcard.Export.Outputs;
using gbfr.qol.buildcard.Model;
using gbfr.qol.buildcard.Sources;

namespace gbfr.qol.buildcard.Tests;

public class CardCaptureTests
{
    private sealed class FakeFrames : IFrameSource
    {
        public CaptureRequest? Last;
        public int Count;

        public void Capture(CaptureRequest request)
        {
            Last = request;
            Count++;
        }
    }

    private sealed class FakeOutput : ICardOutput
    {
        public CapturedFrame? SavedFrame;
        public BuildCard? SavedCard;
        public int Count;
        public Action? Done;

        public void Save(CapturedFrame frame, BuildCard? card, Action done)
        {
            SavedFrame = frame;
            SavedCard = card;
            Count++;
            Done = done;
        }
    }

    private sealed class FakeOverlay : IOverlay
    {
        public List<bool> Calls = [];

        public void Show(bool shown) => Calls.Add(shown);
    }

    private readonly FakeFrames _frames = new();
    private readonly FakeOutput _output = new();
    private readonly FakeOverlay _overlay = new();
    private readonly List<string> _errors = [];
    private readonly CardCapture _capture;

    private static readonly CapturedFrame Frame = new([1, 2, 3], 1, 1);

    public CardCaptureTests()
    {
        _capture = new CardCapture(_frames, _output, [_overlay], action => action(), _errors.Add);
    }

    private static BuildCard NewCard() =>
        BuildCardAssembler.Build(
            new CharaSnapshot(1, 2, 3, false, [], new OverMasteryLine?[4], new SummonSlot?[4]),
            [], null, (_, _) => "", _ => null, "Eng");

    [Fact]
    public void HidesTheOverlaysAndAsksForOneFrame()
    {
        _capture.Press(null, 100);

        Assert.Equal([false], _overlay.Calls);
        Assert.Equal(1, _frames.Count);
        Assert.Equal(2, _frames.Last!.Presents);
        Assert.Equal(2880, _frames.Last.Width);
        Assert.Equal(1440, _frames.Last.Height);
    }

    [Fact]
    public void DropsAPressWhileCapturing()
    {
        _capture.Press(null, 100);
        _capture.Press(null, 200);

        Assert.Equal(1, _frames.Count);
        Assert.Equal([false], _overlay.Calls);
    }

    [Fact]
    public void CancelsOnlyPastTheTimeout()
    {
        _capture.Press(null, 100);

        _capture.Tick(1100);
        Assert.Empty(_errors);
        Assert.Equal([false], _overlay.Calls);

        _capture.Tick(1101);
        Assert.Single(_errors);
        Assert.Equal([false, true], _overlay.Calls);
        Assert.False(_frames.Last!.TryStart());
    }

    [Fact]
    public void KeepsWaitingOnceTheRequestStarted()
    {
        _capture.Press(null, 100);
        Assert.True(_frames.Last!.TryStart());

        _capture.Tick(5000);

        Assert.Empty(_errors);
        Assert.Equal([false], _overlay.Calls);
    }

    [Fact]
    public void CapturesAgainAfterATimeout()
    {
        _capture.Press(null, 100);
        _capture.Tick(1101);
        _capture.Press(null, 2000);

        Assert.Equal(2, _frames.Count);
    }

    [Fact]
    public void SavesTheDeliveredFrameWithTheCard()
    {
        var card = NewCard();
        _capture.Press(card, 100);

        _frames.Last!.Done(Frame);

        Assert.Equal([false, true], _overlay.Calls);
        Assert.Same(Frame, _output.SavedFrame);
        Assert.Same(card, _output.SavedCard);
    }

    [Fact]
    public void SavesNothingWithoutAFrame()
    {
        _capture.Press(null, 100);

        _frames.Last!.Done(null);
        _capture.Press(null, 200);

        Assert.Equal([false, true, false], _overlay.Calls);
        Assert.Equal(0, _output.Count);
        Assert.Equal(2, _frames.Count);
    }

    [Fact]
    public void DropsAPressWhileSaving()
    {
        _capture.Press(null, 100);
        _frames.Last!.Done(Frame);

        _capture.Press(null, 200);
        Assert.Equal(1, _frames.Count);

        _output.Done!();
        _capture.Press(null, 300);
        Assert.Equal(2, _frames.Count);
    }

    [Fact]
    public void ScalesTheCardWithTheFrame()
    {
        var full = CardCapture.CardRect(3840, 2160);
        var half = CardCapture.CardRect(1920, 1080);

        Assert.Equal(new RectangleF(full.Left / 2, full.Top / 2, full.Width / 2, full.Height / 2), half);
    }

    [Fact]
    public void CentersTheCardInATallerFrame()
    {
        var narrow = CardCapture.CardRect(3840, 2160);
        var tall = CardCapture.CardRect(3840, 2400);

        Assert.Equal(narrow.Size, tall.Size);
        Assert.Equal(narrow.Left, tall.Left);
        Assert.Equal(narrow.Top + (2400 - 2160) / 2f, tall.Top);
    }

    [Fact]
    public void CentersTheCardInAWiderFrame()
    {
        var narrow = CardCapture.CardRect(3840, 2160);
        var wide = CardCapture.CardRect(5120, 2160);

        Assert.Equal(narrow.Width, wide.Width);
        Assert.Equal(narrow.Height, wide.Height);
        Assert.Equal(narrow.Top, wide.Top);
        Assert.Equal(narrow.Left + (5120 - 3840) / 2f, wide.Left);
    }
}
