using System.Drawing;

using Reloaded.Mod.Interfaces;

using gbfr.qol.buildcard.Core;
using gbfr.qol.buildcard.Export.Outputs;
using gbfr.qol.buildcard.Game;
using gbfr.qol.buildcard.Interop.Game;
using gbfr.qol.buildcard.Model;

namespace gbfr.qol.buildcard.Export;

// Exports the shown card on Save Card.
public class ExportController : IFeature
{
    private readonly Input _input;
    private readonly MenuState _menu;
    private readonly CardSession _session;
    private readonly GameThread _gameThread;
    private readonly SwapChainHooks _swapChain;
    private readonly CardCapture _capture;

    public ExportController(Input input, MenuState menu, CardSession session, UiFrameCapture capture,
        CardFile file, GameThread gameThread, SwapChainHooks swapChain, ILogger logger, params IOverlay[] overlays)
    {
        _input = input;
        _menu = menu;
        _session = session;
        _gameThread = gameThread;
        _swapChain = swapChain;
        _capture = new CardCapture(capture, file, overlays, gameThread.Post,
            message => logger.WriteLine($"[gbfr.qol.buildcard] {message}", Color.Red));
    }

    public Capability[] Requires => [];

    public IFeature[] DependsOn => [_input, _menu, _swapChain];

    public void Start() => _gameThread.Tick += OnTick;

    // On the game thread: starts a capture on a press while the card is open, cancels it on its timeout.
    public void OnTick()
    {
        long now = Environment.TickCount64;
        if (_input.Pressed() && _menu.IsOnStatusPage)
            _capture.Press(_session.Current, now);
        _capture.Tick(now);
    }
}

// A UI element hidden while the card is captured.
public interface IOverlay
{
    // On the game thread
    void Show(bool shown);
}
