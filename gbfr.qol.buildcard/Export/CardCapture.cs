using System.Drawing;

using gbfr.qol.buildcard.Export.Outputs;
using gbfr.qol.buildcard.Model;

namespace gbfr.qol.buildcard.Export;

// One card capture at a time on the game thread, from the press to the saved file.
public sealed class CardCapture
{
    private const int HiddenFrames = 2;

    // milliseconds
    private const long CaptureTimeout = 1000;

    private readonly IFrameSource _frames;
    private readonly ICardOutput _output;
    private readonly IOverlay[] _overlays;
    private readonly Action<Action> _post;
    private readonly Action<string> _logError;
    private CaptureRequest? _request;
    private long _requestedAt;
    private bool _saving;

    public CardCapture(IFrameSource frames, ICardOutput output, IOverlay[] overlays, Action<Action> post, Action<string> logError)
    {
        _frames = frames;
        _output = output;
        _overlays = overlays;
        _post = post;
        _logError = logError;
    }

    // Starts a capture unless one is running or saving
    public void Press(BuildCard? card, long now)
    {
        if (_request != null || _saving)
            return;
        ShowOverlays(false);
        _request = new CaptureRequest(CardRect, CardFile.Width, CardFile.Height, HiddenFrames,
            frame => _post(() => OnCaptured(frame, card)));
        _requestedAt = now;
        _frames.Capture(_request);
    }

    // Cancels a capture still waiting after the timeout
    public void Tick(long now)
    {
        if (_request == null || now - _requestedAt <= CaptureTimeout || !_request.TryCancel())
            return;
        _request = null;
        ShowOverlays(true);
        _logError("Card export failed: no frame was captured");
    }

    private void OnCaptured(CapturedFrame? frame, BuildCard? card)
    {
        _request = null;
        ShowOverlays(true);
        if (frame == null)
            return;
        _saving = true;
        _output.Save(frame, card, () => _post(() => _saving = false));
    }

    private void ShowOverlays(bool shown)
    {
        foreach (var overlay in _overlays)
            overlay.Show(shown);
    }

    public static RectangleF CardRect(int width, int height)
    {
        float scale = Math.Min((float)width / CardLayout.Canvas.Width, (float)height / CardLayout.Canvas.Height);
        float left = (width - CardLayout.Canvas.Width * scale) / 2 + (CardLayout.Canvas.Width - CardLayout.Card.Width) / 2f * scale;
        float top = (height - CardLayout.Canvas.Height * scale) / 2 + (CardLayout.Canvas.Height - CardLayout.Card.Height) / 2f * scale - CardLayout.Card.Y * scale;
        return new RectangleF(left, top, CardLayout.Card.Width * scale, CardLayout.Card.Height * scale);
    }
}

public interface IFrameSource
{
    void Capture(CaptureRequest request);
}

public interface ICardOutput
{
    // done runs on any thread once the save ends
    void Save(CapturedFrame frame, BuildCard? card, Action done);
}
