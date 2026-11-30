# YMH219-SpeechApp

Nesne Tabanlı Programlama (YMH 219) dersi için hazırlanmış, ses ve metin arasında **çift yönlü dönüşüm** yapan bir Windows Forms uygulamasıdır. Yazdığınız metni sesli okutabilir, mikrofondan konuştuklarınızı metne çevirebilirsiniz.

## Kullanılan Teknolojiler
- C# / .NET 8
- Windows Forms
- NuGet: `System.Speech` 8.0.0 (Windows SAPI tabanlı konuşma sentezi ve tanıma)

## Gereksinimler
- Windows 10 / 11
- Konuşma tanıma için bir mikrofon
- Konuşma tanıma dili yüklü olmalıdır (Türkçe için: Ayarlar > Zaman ve Dil > Dil ve bölge > Türkçe dilini ekleyip konuşma özelliğini yükleyin)
- Türkçe okuma için Türkçe bir ses (ör. Microsoft Tolga) yüklü olmalıdır; yoksa yüklü başka bir ses kullanılır
- Mikrofon izni: Ayarlar > Gizlilik > Mikrofon bölümünde masaüstü uygulamalarına izin verilmelidir

## Kurulum ve Çalıştırma
1. Windows'ta Visual Studio 2022'yi (".NET desktop development" iş yüküyle) kurun.
2. Depoyu klonlayın:
   ```
   git clone https://github.com/sevvalduran0/YMH219-SpeechApp.git
   ```
3. `YMH219-SpeechApp.csproj` dosyasını Visual Studio ile açın ve **F5** ile çalıştırın. İlk açılışta NuGet paketi indirileceği için internet bağlantısı gerekir.

## Temel Özellikler
**Yazıdan Sese (Text-to-Speech)**
- Metin kutusundaki yazıyı **Başlat (Oku)** ile sesli okutma
- **Duraklat / Devam Et** ve **Durdur** işlevleri, **Temizle** ile metni silme
- Ses seçimi ve okuma hızı ayarı (-10 ile +10)

**Sesten Yazıya (Speech-to-Text)**
- Mikrofon üzerinden konuşmayı sürekli dinleyip metne çevirme
- Tanıma dili seçimi (bilgisayarda yüklü diller listelenir)
- Her sonuç zaman damgası ve güven skoruyla listelenir
- **Temizle** ve **Kaydet (.txt)** işlevleri

**Genel**
- Pencerenin altında hangi işlemin aktif olduğu (okuma / duraklatıldı / dinleme / beklemede) açıkça gösterilir
- Aynı anda hem okuma hem dinleme yapılmaz (hoparlör sesi mikrofona karışmasın diye)
- Mikrofon bulunamazsa, ses ya da tanıma dili yüklü değilse veya dosya yazılamazsa uygulama kapanmadan anlaşılır bir hata mesajı gösterilir

## Sınıf Yapısı
| Sınıf | Görevi |
|-------|--------|
| `TextToSpeechService` | `SpeechSynthesizer` sarmalayıcısı: okuma, duraklatma, durdurma, ses ve hız seçimi |
| `SpeechToTextService` | `SpeechRecognitionEngine` sarmalayıcısı: dil seçimi, dinleme, tanıma olayları |
| `MainForm` | Arayüz; servislerin olaylarına abone olur ve ekranı günceller |

Servis sınıfları arayüz kontrollerini bilmez; arayüz bu sınıfların olaylarına (`event`) abone olarak kendini günceller.

## Ekran Görüntüleri
<!-- Windows'ta alınan en az 2 görüntüyü screenshots/ klasörüne koyup aşağıya ekleyin -->
<img width="763" height="692" alt="speech2" src="https://github.com/user-attachments/assets/f9e608df-3ca7-4350-99d9-7fe6dff58609" />
<img width="756" height="341" alt="speech" src="https://github.com/user-attachments/assets/6d2b756a-17b3-484a-8b86-e8274c8685db" />


## Bilinen Sınırlamalar / Geliştirme Notları
- Yalnızca Windows'ta çalışır (System.Speech Windows'a özgüdür).
- Tanıma doğruluğu mikrofon kalitesine, ortam gürültüsüne ve yüklü dil paketine bağlıdır.
- Noktalama işaretleri otomatik eklenmez.
- Tanıma, internet gerektirmeyen yerel Windows motoruyla yapılır.

## Öğrenci Bilgileri
- Ad Soyad: **Şevval Duran**
- Öğrenci No: **240541088**
