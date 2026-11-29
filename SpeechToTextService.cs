using System.Speech.Recognition;

namespace SpeechApp;

/// <summary>
/// Mikrofondan konuşmayı dinleyip metne çeviren servis. System.Speech'in
/// SpeechRecognitionEngine sınıfını sarmalar. Arayüz kontrollerini bilmez.
/// </summary>
public class SpeechToTextService : IDisposable
{
    private SpeechRecognitionEngine? _engine;

    public bool IsListening { get; private set; }

    /// <summary>Bir cümle tanındığında (metin, güven skoru 0-1) tetiklenir. Arka plan iş parçacığından gelebilir.</summary>
    public event Action<string, float>? TextRecognized;

    /// <summary>Dinleme sırasında beklenmedik bir hata olursa (ör. mikrofon çıkarıldı) tetiklenir.</summary>
    public event Action<string>? ErrorOccurred;

    /// <summary>Bilgisayarda yüklü konuşma tanıma dillerini verir.</summary>
    public static IReadOnlyList<RecognizerInfo> GetRecognizers()
    {
        return SpeechRecognitionEngine.InstalledRecognizers().ToList();
    }

    /// <summary>
    /// Seçilen dille mikrofonu dinlemeye başlar. Mikrofon yoksa InvalidOperationException,
    /// başka bir sorun varsa ilgili istisna fırlatır; çağıran taraf kullanıcıya bildirir.
    /// </summary>
    public void Start(RecognizerInfo recognizer)
    {
        Stop();   // Önceki bir oturum açık kaldıysa temizle

        var engine = new SpeechRecognitionEngine(recognizer);
        try
        {
            engine.LoadGrammar(new DictationGrammar());     // Serbest konuşma
            engine.SetInputToDefaultAudioDevice();          // Mikrofon yoksa InvalidOperationException
            engine.SpeechRecognized += OnSpeechRecognized;
            engine.RecognizeCompleted += OnRecognizeCompleted;
            engine.RecognizeAsync(RecognizeMode.Multiple);  // Sürekli dinle
        }
        catch
        {
            engine.Dispose();
            throw;
        }

        _engine = engine;
        IsListening = true;
    }

    public void Stop()
    {
        if (_engine == null) return;

        _engine.SpeechRecognized -= OnSpeechRecognized;
        _engine.RecognizeCompleted -= OnRecognizeCompleted;

        try
        {
            _engine.RecognizeAsyncCancel();
        }
        catch (InvalidOperationException)
        {
            // Motor zaten durmuş olabilir
        }

        _engine.Dispose();
        _engine = null;
        IsListening = false;
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        TextRecognized?.Invoke(e.Result.Text, e.Result.Confidence);
    }

    private void OnRecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
    {
        if (e.Error != null)
        {
            IsListening = false;
            ErrorOccurred?.Invoke(e.Error.Message);
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
