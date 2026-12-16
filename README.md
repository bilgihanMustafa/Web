# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci numarası** — b221210088  
**Adı soyadı** — Bilgihan Mustafa Kılıç  
**Ders grubu** — 1-A  
**GitHub** — [bilgihanMustafa/Web](https://github.com/bilgihanMustafa/Web)

## Proje Raporu

Web Programlama · 2026–2027 Güz Dönemi · Bireysel proje

## 1. Projenin amacı ve kapsamı

Bu uygulamada hayvan sahibi, kliniğin sunduğu hizmetleri ve ücretlerini inceleyebilir, hayvanına uygun bir hekim ve saat seçip randevu talebi gönderebilir. Veteriner, talebi değerlendirdikten sonra muayene notunu kaydedebilir. Hayvan sahibi de hayvanının aşı geçmişini ve sonraki doz tarihlerini takip edebilir.

Uygulamayı tek bir klinik için geliştirdim. Randevu takvimi, kliniğin açık olduğu saatlerle hekimin çalışma saatlerini birlikte dikkate alır. Randevu ekranı ve MCP araçları aynı uygunluk ve kayıt kurallarını kullanır.

![Üye ana sayfasında Pamuk’un yaklaşan randevusu, hizmet araması ve klinik hizmetleri](docs/ekranlar/ana-sayfa.webp)

### Kullanıcı rolleri

| Rol | Yapabildiği işlemler |
| --- | --- |
| Üye | Kendi hayvanlarını ve aşı takvimini görüntüler. Uygun saatlerden randevu alır, gelecekteki bekleyen talebini düzenler ve uygun durumdaki randevusunu iptal eder. |
| Veteriner | Kendisine atanmış randevuları görür. Talepleri onaylar veya reddeder. Başlangıç saati gelen onaylı randevuyu muayene notu girerek tamamlar. |
| Yönetici | Hizmetleri, veterinerleri, çalışma saatlerini ve hizmet atamalarını yönetir. Klinik genelindeki talepleri değerlendirir ve raporları inceler. |

### Teknik yapı

- **ASP.NET Core MVC ve C#** ile .NET 10 üzerinde çalışan sayfalar ve denetleyiciler oluşturdum. Arayüzde Razor, Bootstrap 5, CSS, JavaScript ve jQuery kullandım.
- **ASP.NET Core Identity** kullanıcı ve rol yönetimini sağlar. Randevu sorguları, oturum açan üyenin hayvanları veya veterinerin kendisine atanmış kayıtlarıyla sınırlanır.
- **Entity Framework Core ve SQLite** verileri saklar. Code First modelindeki değişiklikler migration dosyalarıyla veritabanına uygulanır.
- **REST API** verileri LINQ ile filtreler ve istemciye gereken alanları DTO olarak döndürür.
- **ModelContextProtocol.AspNetCore** paketi, uygulamanın dört aracını Streamable HTTP üzerinden MCP istemcisine sunar.

## 2. Veritabanı modeli ve ER diyagramı

Diyagram uygulamadaki temel ilişkileri gösterir. Okunabilirlik için Identity'nin yardımcı tabloları ile bazı sütunlar gösterilmedi. Tek klinik kullanıldığı için klinik çalışma saatleri haftanın günlerine göre ayrı tutulur.

![Kullanıcı, hayvan, aşı, veteriner, hizmet ve randevu ilişkileri](docs/sekiller/er.png)

**Şekil 1.** Her çizginin ucundaki sayı, karşı taraftaki tek bir kayda kaç kayıt bağlanabileceğini gösterir. Örneğin bir hayvanın hiç randevusu olmayabilir veya birden çok randevusu olabilir. Her randevu tek bir hayvana bağlıdır.

| İlişki | Uygulamadaki anlamı |
| --- | --- |
| Kullanıcı ve evcil hayvan | Hayvanın `SahipId` alanı üye hesabını gösterir. Bu ilişki, üyeye ait kayıtları filtrelemeyi sağlar. |
| Kullanıcı ve veteriner | Veterinerin `KullaniciId` alanı oturum açan hekim ile veteriner kaydını eşleştirir. |
| Hayvan ve aşı kaydı | Geçmiş dozlar ve bir sonraki uygulama tarihi ilgili hayvan için sorgulanır. |
| Veteriner ve hizmet | Ara tablodaki her eşleşme bir hekimin sunabildiği hizmeti belirtir. |
| Klinik ve hekim saatleri | Sistem iki zaman aralığını haftanın gününe göre karşılaştırır. Gün üzerinden yapılan bu hesap için iki tablo arasında doğrudan yabancı anahtar gerekmez. |
| Randevu | Hayvan, veteriner ve hizmet numaraları tek kayıtta birleşir. Muayene notu da aynı kayıtta saklanır. |

Bir üye birden fazla hayvana sahip olabilir. Her hayvanın kendi aşı ve randevu geçmişi vardır. Bir veteriner birden fazla hizmet sunabilir ve aynı hizmeti farklı hekimler verebilir. Bu çoktan çoğa ilişkiyi veteriner ve hizmet numaralarını eşleyen ara tablo kurar.

Randevu kaydedilirken hizmet süresi ve ücreti randevuya kopyalanır. Böylece hizmetin güncel fiyatı daha sonra değişse de önceki randevunun kayıt anındaki ücreti korunur.

## 3. Randevu uygunluğu ve onay süreci

![Randevu talebinin üyeden hekime ve muayeneye uzanan akışı](docs/sekiller/akis.png)

**Şekil 2.** Üyenin talep oluşturması ve kliniğin bu talebi değerlendirmesi iki ayrı adımdır.

1. Üye hayvan, hizmet ve tarih seçer. Uygulama hayvanın üyeye ait olduğunu kontrol eder.
2. Seçilen hizmeti veren hekimler bulunur. Klinik ve hekim çalışma aralıklarının kesişiminde 15 dakika aralıklarla başlangıç saatleri denenir. Hizmetin tamamı çalışma aralığına sığmalıdır.
3. Aynı hayvana veya aynı hekime ait bekleyen ve onaylı randevularla çakışan saatler elenir. Kayıt öncesinde uygunluk veritabanı işlemi içinde tekrar denetlenir.
4. Talep `Bekliyor` durumuyla kaydedilir. İlgili veteriner veya yönetici talebi değerlendirir. İptal edilen ve reddedilen randevular takvimde yer tutmaz.

Örneğin 09.15'te başlayan 15 dakikalık aşı randevusu 09.30'da biter. Aynı hekimin 09.00'da başlayan 30 dakikalık bir muayenesi bu kayıtla çakışır. Saat 09.30'da başlayan bir işlem ise önceki randevuyla çakışmaz.

```csharp
bool cakisma = yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic;
```

## 4. REST API uçları ve örnek istek

Aşağıdaki uçlar oturum açmış kullanıcılar içindir. Rapor yöneticilere, uygun saat sorgusu üyelere açıktır.

| Yöntem ve yol | Sonuç |
| --- | --- |
| `GET /api/hizmetler` | Hizmet numarası, ad, süre ve ücret |
| `GET /api/veterinerler` | Hekimlerin adları ve uzmanlıkları |
| `GET /api/veterinerler?hizmetId=4` | Yalnızca seçilen hizmeti veren hekimler |
| `GET /api/hayvanlar` | Kullanıcının erişebildiği hayvanlar |
| `GET /api/asilar/1` | Seçilen hayvanın geçmiş aşıları ve yaklaşan dozları |
| `GET /api/randevu/saatler?hayvanId=1&hizmetId=4&tarih=2026-12-17` | Uygun hekimler ve başlangıç saatleri |
| `GET /api/raporlar?baslangic=2026-12-01&bitis=2026-12-31` | Hizmete göre randevu sayıları ve tamamlanan randevuların toplam ücreti |

### Örnek istek ve yanıt

Test verisinde aşı hizmetinin numarası 4'tür. `KlinikSorgu.Veterinerler`, LINQ sorgusunda `Any` kullanarak veterinerin bu hizmete atanmış olup olmadığını denetler. `Select` ile yalnızca numara, ad soyad ve uzmanlık alanlarını döndürür.

```http
GET /api/veterinerler?hizmetId=4 HTTP/1.1
Host: localhost:7173
Accept: application/json
```

Başarılı yanıt örneği (`200 OK`)

```json
[
  { "id": 2, "adSoyad": "Abdullah Kahveci", "uzmanlik": "Cerrahi " },
  { "id": 1, "adSoyad": "İsmail Kaymak", "uzmanlik": "küçük hayvan" }
]
```

![Aşı hizmetine göre filtrelenen veterinerlerin JSON yanıtı](docs/ekranlar/rest-veterinerler.webp)

Geçersiz bir hizmet numarası (`hizmetId=0`) için API `400` döndürür. Kullanıcının erişemediği bir hayvanın aşı takvimi için `404` döner. Geçerli bir sorguda müsait saat bulunamazsa yanıt boş listedir.

Yönetici raporunda toplam randevu sayısı seçilen tarih aralığındaki tüm durumları kapsar. Ciro hesabında sadece tamamlanan randevuların ücretleri toplanır. Uygulama ayrıca ödeme takibi yapmaz.

## 5. MCP araçları ve Inspector testi

Üye, `/McpBaglanti` sayfasından 15 dakika geçerli bir anahtar oluşturur. MCP Inspector'da sunucu adresi `https://localhost:7173/mcp`, bağlantı türü `streamable-http` olarak seçilir. İstekler `Authorization` başlığında Bearer anahtarıyla gönderilir. Anahtarın özeti geçici bellekte tutulur. Test bittiğinde üye bağlantı sayfasından erişimi iptal edebilir.

| Araç | Girdiler | İşlev |
| --- | --- | --- |
| `secenekler` | Parametre almaz | Üyenin hayvanlarını ve klinik hizmetlerini listeler. |
| `asi_takvimi` | `hayvanId` | Seçilen hayvanın geçmiş aşılarını ve yaklaşan dozlarını getirir. |
| `uygun_saatler` | `hayvanId`, `hizmetId`, `tarih` | Randevuya uygun hekim ve saatleri listeler. |
| `randevu_olustur` | `hayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `onay` | Üyenin onayıyla yeni bir talep kaydeder. Klinik onayı daha sonra verilir. |

### Pamuk için randevu oluşturma

MCP Inspector'da önce `secenekler` ile Pamuk'un numarasını (1) ve aşı hizmetini (4) buldum. Ardından `asi_takvimi` ile Pamuk'un kayıtlarını sorguladım. `uygun_saatler` sonucunda İsmail Kaymak için 09.15 saati listelendi.



**1. Hayvan ve hizmet seçimi**

`secenekler` aracı parametre almadan çalışır. Çıktıdaki numaraları sonraki çağrılarda kullandım.

![MCP Inspector secenekler sonucu](docs/ekranlar/mcp-secenekler.webp)

**2. Aşı geçmişi ve sonraki dozlar**

`asi_takvimi` aracına `hayvanId=1` değerini verdim. Test kaydında kuduz aşısının sonraki doz tarihi 16 Nisan 2027 olarak göründü.

![MCP Inspector asi_takvimi sonucu](docs/ekranlar/mcp-asi.webp)

**3. Uygun randevu saatleri**

`uygun_saatler` aracına `hayvanId=1`, `hizmetId=4` ve `tarih=2026-12-17` değerlerini gönderdim. Sonuçta her hekimin uygun saatleri ayrı listelendi.

![MCP Inspector uygun_saatler sonucunda veteriner ve saatler](docs/ekranlar/mcp-saatler.webp)

**4. Randevu talebinin kaydedilmesi**

Son adımda `randevu_olustur` aracını aşağıdaki değerlerle çağırdım. Bunlar test sırasında kullanılan kayıtlardır. Yeniden denerken gelecekteki uygun bir tarih ve saat seçilmelidir.

```json
{
  "hayvanId": 1,
  "hizmetId": 4,
  "veterinerId": 1,
  "tarih": "2026-12-17",
  "saat": "09:15",
  "onay": true
}
```

MCP Inspector, 3 numaralı talebin `Bekliyor` durumunda oluştuğunu gösterdi.

![MCP Inspector randevu oluşturma işleminin başarılı sonucu](docs/ekranlar/mcp-randevu.webp)

Üye hesabındaki **Randevularım** ekranında aynı talebi 09.15–09.30 aralığında, 500 TL ücretle ve **Onay bekliyor** durumunda gördüm.

![Üye ekranında MCP üzerinden oluşturulan aşı randevusu](docs/ekranlar/randevular.webp)

MVC formu ve MCP aracı kayıt için `RandevuService.KaydetAsync` metodunu çağırır. REST ve MCP üzerinden yapılan saat sorguları `UygunSaatlerAsync` metodunu kullanır. Bu sayede aynı çalışma saati ve çakışma kuralları her iki arayüzde de geçerlidir.

### Test sonucu

Pamuk için MCP üzerinden oluşturulan talebi web uygulamasında ayrıca kaydetmem gerekmedi. İki ekrandaki tarih ve başlangıç saati eşleşti. Üyenin araca verdiği `onay=true` değeri yalnızca talebin kaydedilmesine izin verdi. Hekim veya yönetici henüz karar vermediği için kayıt beklemede kaldı.

## 6. Yerel çalıştırma

.NET 10 SDK ve EF Core 10 ile uyumlu `dotnet-ef` aracı gerekir. MCP Inspector testi için ayrıca Node.js ve npm kullanılır. Yönetici hesabının e-posta ve parola bilgileri geliştirme ortamında .NET User Secrets ile tanımlanır. Parolalar, erişim anahtarları ve kişisel veritabanı dosyaları paylaşılmaz.

Depo kökünde PowerShell açarak aşağıdaki komutları çalıştırın.

```powershell
Set-Location .\VeterinerKlinigi
dotnet restore
dotnet ef database update
dotnet build
dotnet run --launch-profile https
```

Tarayıcıda terminaldeki HTTPS adresini açın. Yeni bir veritabanında randevu testi için önce hizmet, veteriner, hekim hizmet ataması ve çalışma saatleri tanımlayın. Üye hesabında bir hayvan oluşturun.

MCP testinde site çalışırken ikinci bir PowerShell penceresinde Inspector'ı başlatın.

```powershell
$env:NODE_USE_SYSTEM_CA = "1"
npx.cmd -y @modelcontextprotocol/inspector
```
