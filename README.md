# Yerel Hat

Aynı bilgisayarda veya yerel ağda çalışan istemci-sunucu sohbeti.

## Teknolojiler

C# ve .NET 10. Windows Forms, TcpListener, TcpClient, async/await, JSON ve akış okuyucu/yazıcı.

## Kurulum ve çalıştırma

Windows'ta .NET 10 SDK ve Git kurulu olmalı. PowerShell'de şu komutları çalıştır.

```powershell
git clone https://github.com/nedim512/YMH219-ChatApp.git
cd YMH219-ChatApp
dotnet restore
dotnet run --project ChatApp.csproj
```

Visual Studio'da çalıştırmak için .NET masaüstü geliştirme iş yüküyle `ChatApp.csproj` dosyasını aç ve F5'e bas.

## Temel özellikler

1. İlk pencerede portu seç ve **Sunucu başlat** düğmesine bas.
2. İlk ve ikinci pencerede aynı portu ve ayrı kullanıcı adlarını gir. Aynı cihaz için adres `127.0.0.1`, yerel ağ için sunucu bilgisayarının yerel IP adresidir.
3. İki pencerede **Bağlan** düğmesine bas. Mesaj yazıp **Gönder** ya da Enter kullan.
4. **Bağlantıyı kes** ile istemciyi ayır. **Bağlan** ile tekrar katıl. Sunucu penceresinde istemci adları ve adresleri listelenir.

`ChatServer` bağlantıları ve mesaj dağıtımını yönetir. `MainForm` istemcinin bağlantı durumunu ve mesajları gösterir. Kendi mesajların sağda ve yeşil, diğer mesajlar solda ve mavi görünür.

## Ekran görüntüleri

![Bağlantı öncesi arayüz](docs/01.png)

![İki istemci bağlı ve iki yönlü mesajlaşma](docs/02.png)

## Bilinen sınırlamalar ve geliştirme notları

Ders uygulaması güvenilen bir yerel ağ için tasarlandı. Trafik TCP üzerinden açık metin gider ve geçmiş bellekte kalır. Yerel ağ testi için Windows güvenlik duvarında yalnızca Özel ağ erişimi gerekebilir. Aynı cihazdaki iki istemcide iki yönlü mesajlaşma, istemci listesi, bağlantı kesme ve yeniden bağlanma doğrulandı.

## Öğrenci

Nedim İSA · 250541621

