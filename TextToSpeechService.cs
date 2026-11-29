using System.Speech.Synthesis;

namespace SpeechApp;

/// <summary>
/// Metni sesli okuyan servis. System.Speech'in SpeechSynthesizer sınıfını sarmalar;
/// okuma durumunu (okuyor / duraklatıldı) kendisi takip eder.
/// Arayüz kontrollerini bilmez.
/// </summary>
public class TextToSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synth = new();

    public bool IsSpeaking { get; private set; }
    public bool IsPaused { get; private set; }

    /// <summary>Okuma bittiğinde veya durdurulduğunda tetiklenir (arka plan iş parçacığından gelebilir).</summary>
    public event Action? SpeakCompleted;

    public TextToSpeechService()
    {
        _synth.SpeakCompleted += (s, e) =>
        {
            IsSpeaking = false;
            IsPaused = false;
            SpeakCompleted?.Invoke();
        };
    }

    /// <summary>Okuma hızı: -10 (en yavaş) ile 10 (en hızlı) arası.</summary>
    public int Rate
    {
        get => _synth.Rate;
        set => _synth.Rate = Math.Clamp(value, -10, 10);
    }

    public IReadOnlyList<VoiceInfo> GetVoices()
    {
        return _synth.GetInstalledVoices()
            .Where(v => v.Enabled)
            .Select(v => v.VoiceInfo)
            .ToList();
    }

    public void SelectVoice(string name)
    {
        _synth.SelectVoice(name);
    }

    /// <summary>Metni arka planda okumaya başlar. Zaten okunuyorsa bir şey yapmaz.</summary>
    public void Speak(string text)
    {
        if (IsSpeaking) return;

        IsSpeaking = true;
        try
        {
            _synth.SpeakAsync(text);
        }
        catch
        {
            IsSpeaking = false;
            throw;
        }
    }

    public void Pause()
    {
        if (!IsSpeaking || IsPaused) return;

        _synth.Pause();
        IsPaused = true;
    }

    public void Resume()
    {
        if (!IsPaused) return;

        _synth.Resume();
        IsPaused = false;
    }

    public void Stop()
    {
        if (!IsSpeaking) return;

        // Duraklatılmış okumayı iptal etmeden önce devam ettirmek gerekir
        if (IsPaused)
        {
            _synth.Resume();
            IsPaused = false;
        }

        _synth.SpeakAsyncCancelAll();
    }

    public void Dispose()
    {
        _synth.Dispose();
    }
}
