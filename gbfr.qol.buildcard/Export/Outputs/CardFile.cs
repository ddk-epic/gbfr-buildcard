using System.Drawing;
using System.Text.Json;

using Reloaded.Mod.Interfaces;

using gbfr.qol.buildcard.Configuration;
using gbfr.qol.buildcard.Export;
using gbfr.qol.buildcard.Export.Encoders;
using gbfr.qol.buildcard.Core;
using gbfr.qol.buildcard.Model;

namespace gbfr.qol.buildcard.Export.Outputs;

// Writes the card as a 2880x1440 PNG or JPEG with its BuildCard JSON in Pictures on a worker thread.
public class CardFile : ICardOutput
{
    public const int Width = 2880;
    public const int Height = 1440;
    public const string JsonKeyword = "BuildCard";

    // Steam's screenshot quality
    public const int JpegQuality = 90;

    private readonly Func<CardFormat> _format;
    private readonly ILogger _logger;
    private readonly string _folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures, Environment.SpecialFolderOption.DoNotVerify),
        "GBFR Character Build Cards");

    // Raised on the worker thread after the file is written.
    public event Action<string, int, int>? Saved;

    public CardFile(Func<CardFormat> format, ILogger logger)
    {
        _format = format;
        _logger = logger;
    }

    // On the game thread: resizes the frame to 2880x1440 and writes it on a worker thread, named after the card's chara.
    public void Save(CapturedFrame frame, BuildCard? card, Action done)
    {
        CardFormat format = _format();
        Task.Run(() => Write(frame, card, format, done));
    }

    private void Write(CapturedFrame frame, BuildCard? card, CardFormat format, Action done)
    {
        try
        {
            byte[] rgb = frame.Rgb;
            if (frame.Width != Width || frame.Height != Height)
                rgb = Resample.Resize(rgb, frame.Width, frame.Height, Width, Height);
            (string, string)[] texts = card == null ? [] : [(JsonKeyword, JsonSerializer.Serialize(card, BuildCardJson.Default.BuildCard))];

            Directory.CreateDirectory(_folder);
            string path = Path.Combine(_folder, $"{FileNamePrefix(card?.CharaName ?? "")}{DateTime.Now:yyyyMMdd_HHmmss}{(format == CardFormat.Jpeg ? ".jpg" : ".png")}");
            try
            {
                if (format == CardFormat.Jpeg)
                    Jpeg.Write(path, rgb, Width, Height, JpegQuality, texts);
                else
                    Png.Write(path, rgb, Width, Height, texts);
            }
            catch
            {
                File.Delete(path);
                throw;
            }
            _logger.WriteLine($"[gbfr.qol.buildcard] Card saved to {path}");
            Dispatch.Raise(_logger, nameof(Saved), Saved, path, Width, Height);
        }
        catch (Exception e)
        {
            _logger.WriteLine($"[gbfr.qol.buildcard] Card export failed: {e.Message}", Color.Red);
        }
        finally
        {
            done();
        }
    }

    // Invalid file name characters dropped and _ appended; empty for an empty name
    private static string FileNamePrefix(string charaName)
    {
        string cleaned = string.Concat(charaName.Split(Path.GetInvalidFileNameChars())).Trim();
        return cleaned.Length == 0 ? "" : cleaned + "_";
    }
}
