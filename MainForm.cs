using System.Drawing;
using System.Speech.Recognition;
using System.Text;
using System.Windows.Forms;

namespace SpeechApp;

/// <summary>
/// Ana pencere. Üst bölümde yazıyı sese (Text-to-Speech), alt bölümde konuşmayı
/// yazıya (Speech-to-Text) çevirir. Hangi işlemin aktif olduğu en altta gösterilir.
/// </summary>
public class MainForm : Form
{
    private readonly TextToSpeechService _tts = new();
    private readonly SpeechToTextService _stt = new();

    // ---- Text-to-Speech kontrolleri ----
    private readonly TextBox _inputTextBox = new()
    {
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 11F)
    };
    private readonly ComboBox _voiceComboBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly TrackBar _rateTrackBar = new()
    {
        Minimum = -10, Maximum = 10, Value = 0, Width = 130, Height = 28,
        AutoSize = false, TickStyle = TickStyle.None
    };
    private readonly Label _rateLabel = new() { Text = "0", AutoSize = true, Margin = new Padding(3, 8, 0, 0) };
    private readonly Button _speakButton = new() { Text = "Başlat (Oku)", Size = new Size(110, 30) };
    private readonly Button _pauseButton = new() { Text = "Duraklat", Size = new Size(100, 30) };
    private readonly Button _stopSpeakButton = new() { Text = "Durdur", Size = new Size(90, 30) };
    private readonly Button _clearTextButton = new() { Text = "Temizle", Size = new Size(90, 30) };

    // ---- Speech-to-Text kontrolleri ----
    private readonly ComboBox _recognizerComboBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly Button _listenButton = new() { Text = "Dinlemeyi Başlat", Size = new Size(130, 30) };
    private readonly Button _stopListenButton = new() { Text = "Dinlemeyi Durdur", Size = new Size(130, 30) };
    private readonly Button _clearResultsButton = new() { Text = "Temizle", Size = new Size(90, 30) };
    private readonly Button _saveButton = new() { Text = "Kaydet (.txt)", Size = new Size(110, 30) };
    private readonly RichTextBox _resultsBox = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        BackColor = Color.White,
        Font = new Font("Segoe UI", 11F)
    };

    // ---- Durum çubuğu ----
    private readonly Label _statusLabel = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", 10F, FontStyle.Bold)
    };

    public MainForm()
    {
        Text = "Speech-to-Text / Text-to-Speech";
        ClientSize = new Size(760, 660);
        MinimumSize = new Size(700, 600);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUi();
        LoadVoices();
        LoadRecognizers();

        _speakButton.Click += SpeakButton_Click;
        _pauseButton.Click += PauseButton_Click;
        _stopSpeakButton.Click += (s, e) => _tts.Stop();
        _clearTextButton.Click += (s, e) => _inputTextBox.Clear();
        _voiceComboBox.SelectedIndexChanged += VoiceComboBox_SelectedIndexChanged;
        _rateTrackBar.Scroll += RateTrackBar_Scroll;

        _listenButton.Click += ListenButton_Click;
        _stopListenButton.Click += (s, e) => { _stt.Stop(); UpdateUi(); };
        _clearResultsButton.Click += (s, e) => { _resultsBox.Clear(); UpdateUi(); };
        _saveButton.Click += SaveButton_Click;

        // Servis olayları arka plan iş parçacığından gelebilir; arayüze güvenle taşınır
        _tts.SpeakCompleted += () => RunOnUi(UpdateUi);
        _stt.TextRecognized += (text, confidence) => RunOnUi(() => AppendResult(text, confidence));
        _stt.ErrorOccurred += message => RunOnUi(() =>
        {
            ShowError("Dinleme sırasında bir sorun oluştu (mikrofon çıkarılmış olabilir): " + message);
            UpdateUi();
        });

        FormClosing += (s, e) =>
        {
            _stt.Dispose();
            _tts.Dispose();
        };

        UpdateUi();
    }

    // ---------------- Arayüz oluşturma ----------------

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(10)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        root.Controls.Add(BuildTextToSpeechGroup(), 0, 0);
        root.Controls.Add(BuildSpeechToTextGroup(), 0, 1);
        root.Controls.Add(_statusLabel, 0, 2);
        Controls.Add(root);
    }

    private GroupBox BuildTextToSpeechGroup()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        options.Controls.Add(MakeLabel("Ses:"));
        options.Controls.Add(_voiceComboBox);
        options.Controls.Add(MakeLabel("Hız:"));
        options.Controls.Add(_rateTrackBar);
        options.Controls.Add(_rateLabel);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        buttons.Controls.Add(_speakButton);
        buttons.Controls.Add(_pauseButton);
        buttons.Controls.Add(_stopSpeakButton);
        buttons.Controls.Add(_clearTextButton);

        layout.Controls.Add(_inputTextBox, 0, 0);
        layout.Controls.Add(options, 0, 1);
        layout.Controls.Add(buttons, 0, 2);

        var group = new GroupBox { Text = "Yazıdan Sese (Text-to-Speech)", Dock = DockStyle.Fill };
        group.Controls.Add(layout);
        return group;
    }

    private GroupBox BuildSpeechToTextGroup()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        options.Controls.Add(MakeLabel("Tanıma dili:"));
        options.Controls.Add(_recognizerComboBox);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        buttons.Controls.Add(_listenButton);
        buttons.Controls.Add(_stopListenButton);
        buttons.Controls.Add(_clearResultsButton);
        buttons.Controls.Add(_saveButton);

        layout.Controls.Add(options, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        layout.Controls.Add(_resultsBox, 0, 2);

        var group = new GroupBox { Text = "Sesten Yazıya (Speech-to-Text)", Dock = DockStyle.Fill };
        group.Controls.Add(layout);
        return group;
    }

    private static Label MakeLabel(string text)
    {
        return new Label { Text = text, AutoSize = true, Margin = new Padding(6, 8, 2, 0) };
    }

    // ---------------- Ses ve dil listelerini doldurma ----------------

    private void LoadVoices()
    {
        try
        {
            var voices = _tts.GetVoices();
            foreach (var voice in voices)
            {
                _voiceComboBox.Items.Add(voice.Name);
            }

            if (voices.Count == 0) return;

            // Varsa Türkçe sesi, yoksa ilk sesi seç
            var turkish = voices.FirstOrDefault(v => v.Culture.Name.StartsWith("tr", StringComparison.OrdinalIgnoreCase));
            _voiceComboBox.SelectedItem = turkish?.Name ?? voices[0].Name;
        }
        catch (Exception ex)
        {
            ShowError("Yüklü sesler okunamadı: " + ex.Message);
        }
    }

    private void LoadRecognizers()
    {
        try
        {
            var recognizers = SpeechToTextService.GetRecognizers();
            foreach (var info in recognizers)
            {
                _recognizerComboBox.Items.Add(new RecognizerItem(info));
            }

            if (_recognizerComboBox.Items.Count == 0) return;

            // Varsa Türkçe tanıyıcıyı, yoksa ilkini seç
            int index = 0;
            for (int i = 0; i < _recognizerComboBox.Items.Count; i++)
            {
                var item = _recognizerComboBox.Items[i] as RecognizerItem;
                if (item != null && item.Info.Culture.Name.StartsWith("tr", StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }
            _recognizerComboBox.SelectedIndex = index;
        }
        catch (Exception ex)
        {
            ShowError("Konuşma tanıma dilleri okunamadı: " + ex.Message);
        }
    }

    // ---------------- Text-to-Speech olayları ----------------

    private void SpeakButton_Click(object? sender, EventArgs e)
    {
        string text = _inputTextBox.Text.Trim();
        if (text.Length == 0)
        {
            MessageBox.Show("Okutmak için önce bir metin yazın.", "Metin Yok",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_voiceComboBox.Items.Count == 0)
        {
            ShowError("Bilgisayarda yüklü bir ses bulunamadı. Windows Ayarları > Zaman ve Dil > Konuşma bölümünden ses ekleyin.");
            return;
        }

        try
        {
            _tts.Speak(text);
        }
        catch (Exception ex)
        {
            ShowError("Metin seslendirilemedi: " + ex.Message);
        }

        UpdateUi();
    }

    private void PauseButton_Click(object? sender, EventArgs e)
    {
        if (_tts.IsPaused)
        {
            _tts.Resume();
        }
        else
        {
            _tts.Pause();
        }

        UpdateUi();
    }

    private void VoiceComboBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_voiceComboBox.SelectedItem is not string name) return;

        try
        {
            _tts.SelectVoice(name);
        }
        catch (Exception ex)
        {
            ShowError("Ses seçilemedi: " + ex.Message);
        }
    }

    private void RateTrackBar_Scroll(object? sender, EventArgs e)
    {
        _tts.Rate = _rateTrackBar.Value;
        _rateLabel.Text = _rateTrackBar.Value.ToString();
    }

    // ---------------- Speech-to-Text olayları ----------------

    private void ListenButton_Click(object? sender, EventArgs e)
    {
        if (_recognizerComboBox.SelectedItem is not RecognizerItem item)
        {
            ShowError("Bilgisayarda yüklü bir konuşma tanıma dili bulunamadı. " +
                      "Windows Ayarları > Zaman ve Dil > Konuşma bölümünden dil ekleyin.");
            return;
        }

        try
        {
            _stt.Start(item.Info);
        }
        catch (InvalidOperationException)
        {
            ShowError("Mikrofon bulunamadı veya erişilemiyor. Mikrofonun takılı olduğundan ve " +
                      "Windows Ayarları > Gizlilik > Mikrofon bölümünde uygulamalara izin verildiğinden emin olun.");
        }
        catch (Exception ex)
        {
            ShowError("Konuşma tanıma başlatılamadı: " + ex.Message);
        }

        UpdateUi();
    }

    private void AppendResult(string text, float confidence)
    {
        _resultsBox.AppendText($"[{DateTime.Now:HH:mm:ss}] ({confidence:P0}) {text}{Environment.NewLine}");
        _resultsBox.SelectionStart = _resultsBox.TextLength;
        _resultsBox.ScrollToCaret();
        UpdateUi();
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Metin Dosyası (*.txt)|*.txt",
            DefaultExt = "txt",
            FileName = $"konusma_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllText(dialog.FileName, _resultsBox.Text, Encoding.UTF8);
            MessageBox.Show("Metin dosyaya kaydedildi.", "Başarılı",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (UnauthorizedAccessException)
        {
            ShowError("Bu konuma yazma izniniz yok. Başka bir klasör seçin.");
        }
        catch (IOException ex)
        {
            ShowError("Dosya yazılamadı: " + ex.Message);
        }
    }

    // ---------------- Arayüz güncelleme ----------------

    // Olay başka bir iş parçacığından gelirse arayüz iş parçacığına taşır
    private void RunOnUi(Action action)
    {
        if (IsDisposed) return;

        if (InvokeRequired)
        {
            BeginInvoke(action);
        }
        else
        {
            action();
        }
    }

    private void ShowError(string message)
    {
        MessageBox.Show(message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    // Aynı anda hem okuma hem dinleme yapılmaz (hoparlör sesi mikrofona karışmasın diye)
    private void UpdateUi()
    {
        bool speaking = _tts.IsSpeaking;
        bool paused = _tts.IsPaused;
        bool listening = _stt.IsListening;

        _speakButton.Enabled = !speaking && !listening;
        _pauseButton.Enabled = speaking;
        _pauseButton.Text = paused ? "Devam Et" : "Duraklat";
        _stopSpeakButton.Enabled = speaking;
        _clearTextButton.Enabled = !speaking;
        _voiceComboBox.Enabled = !speaking;
        _rateTrackBar.Enabled = !speaking;

        _listenButton.Enabled = !listening && !speaking;
        _stopListenButton.Enabled = listening;
        _recognizerComboBox.Enabled = !listening;
        _clearResultsButton.Enabled = _resultsBox.TextLength > 0;
        _saveButton.Enabled = _resultsBox.TextLength > 0;

        if (speaking)
        {
            _statusLabel.Text = paused ? "Aktif işlem: Okuma DURAKLATILDI" : "Aktif işlem: Metin sesli okunuyor...";
            _statusLabel.ForeColor = paused ? Color.DarkOrange : Color.SeaGreen;
        }
        else if (listening)
        {
            _statusLabel.Text = "Aktif işlem: Mikrofon dinleniyor, konuşabilirsiniz...";
            _statusLabel.ForeColor = Color.RoyalBlue;
        }
        else
        {
            _statusLabel.Text = "Aktif işlem: Yok (beklemede)";
            _statusLabel.ForeColor = Color.Gray;
        }
    }

    // Tanıma dilini ComboBox'ta okunur adıyla (ör. "Türkçe (Türkiye)") göstermek için küçük yardımcı sınıf
    private sealed class RecognizerItem
    {
        public RecognizerInfo Info { get; }

        public RecognizerItem(RecognizerInfo info)
        {
            Info = info;
        }

        public override string ToString()
        {
            return Info.Culture.DisplayName;
        }
    }
}
