# YMH219 — Not Defteri

Başlık, içerik ve kategoriyle not oluşturup düzenleyen; notları JSON ile bu bilgisayarda saklayan bir Windows Forms uygulaması. Metin değişiklikleri otomatik kaydedilir ve seçilen not `.txt` olarak dışa aktarılabilir.

## Teknoloji

- C# / .NET 10, Windows Forms
- `System.Text.Json` ve `System.IO`
- Dış NuGet paketi yok

## Özellikler

- Not ekleme, listeleme, düzenleme ve silme
- Başlık, metin ve kategori üzerinden anlık arama
- Kişisel, ders, fikir ve iş kategorileri; yeni kategori adı da yazılabilir
- Değişikliklerden kısa süre sonra otomatik JSON kaydı ve açılışta geri yükleme
- Oluşturma/düzenleme tarihleri
- Seçili notu başlık, kategori ve tarihlerle düz metin `.txt` olarak dışa aktarma
- Eksik kayıt dosyasında yeni dosya ile devam etme; bozuk JSON'u ayırıp açıklayıcı durum mesajı gösterme

## Kurulum ve çalıştırma

Windows 10/11 ve .NET 10 SDK gerekir.

```powershell
git clone https://github.com/Halit1elnehsen/YMH219-NotepadApp.git
cd YMH219-NotepadApp
dotnet restore
dotnet run
```

Visual Studio'da `YMH219-NotepadApp.csproj` dosyasını açıp **Başlat** düğmesiyle de çalıştırabilirsiniz.

## Veri ve gizlilik

Notlar yalnızca yerel cihazda `%LOCALAPPDATA%\YMH219\NotepadApp\notes.json` dosyasında tutulur. Depoya not verisi veya dışa aktarılan metin eklenmez. JSON okunamıyorsa bozuk dosya zaman damgalı bir yedek adına taşınır; yedekleme izni yoksa durum alanında hata gösterilir.

## Ekran görüntüleri

![Not listesi ve arama](Screenshots/01-baslangic.png)

![Not düzenleme ve otomatik kayıt](Screenshots/02-ozellik.png)

## Bilinen sınırlamalar

- Not içeriği düz metindir; biçimlendirilmiş RTF içerik saklanmaz.
- Arama başlık, içerik ve kategori içinde yerel olarak yapılır.
- Depolama bu cihazla sınırlıdır; eşitleme veya şifreleme özelliği yoktur.

## Öğrenci

**Halid Elnehsen — 250541617**
