# Sistemi Kur: Verinin Yolculuğu

Bilgisayar sisteminin bileşenlerini ve veri akışını öğreten, tarayıcıda oynanan eğitsel oyun. Eğitimde Modelleme dersi final projesidir.

**[Oyunu oyna](https://hilalsenses1111-lab.github.io/SistemiKur/)**

![Oyun ekranı](ekran.png)

## Kazanım ve hedef oyuncu

- **Hedef oyuncu:** Ortaokul 5. sınıf, Bilişim Teknolojileri ve Yazılım dersi
- **Öğrenme çıktısı:** BTY.5.1.5, bilgisayar sistemlerini çözümleyebilme
- **Kazanım:** Oyuncu parçaları giriş, işlem, geçici bellek, kalıcı depolama ve çıkış olarak sınıflandırır, aralarındaki veri akışını kurar.

## Nasıl oynanır

1. Elektrik kesilince ne olacağını tahmin et, destekli ya da bağımsız yolu seç.
2. Turuncu parçaları doğru mavi alana sürükle.
3. **Çalıştır**'a bas. Yanlışsa geri bildirimi oku ve düzelt.
4. Dört görevi bitir. Son görevde market kasasını ipucusuz kur ve gerekçeni seç.

**Başarı ölçütü:** Son görevde ilk denemede en az 6/7 parça doğru yerde olmalı ve gerekçe sorusu doğru yanıtlanmalı.

## Kontroller

| İşlem | Fare | Klavye |
| --- | --- | --- |
| Parça seçme ve yerleştirme | Sürükle ve bırak | 1–8, ← →, Enter |
| Çalıştır | Düğme | Boşluk |
| İpucu | Düğme | H |
| Kaydet, elektriği kes, aç | Düğme | K, E, A |
| İleri | Düğme | N |
| Cevap seçme | Düğme | Z, X, C |

## Teknik bilgiler

- **Unity sürümü:** Unity 6.6 (6000.6.5f1), Web platformu
- **Test edilen ortam:** Windows bilgisayar; Microsoft Edge ve Google Chrome
- **Telefon:** Denenmedi
- **Ana sahne:** `Assets/Scenes/Main.unity`

## Kaynaklar ve lisanslar

| Varlık | Kaynak | Lisans veya kullanım hakkı |
| --- | --- | --- |
| Öğrenme çıktısı | [MEB öğretim programı](https://mufredat.meb.gov.tr/Dosyalar/202591115327350-bili%C5%9Fim%20d%C3%B6p.pdf) | Kaynak gösterilerek kullanıldı |
| Küp şekilleri | Unity'nin hazır nesneleri | Unity kullanım koşulları |
| Yazı tipi (LegacyRuntime) | Unity ile gelen yerleşik yazı tipi | Unity ile birlikte sunulur |
| Anlatım sesi (`ram_ssd.mp3`) | [TTSMaker](https://ttsmaker.com), "Ahmet" yapay zekâ sesi | Sitede ticari kullanım hakkı belirtilmiştir |
| Kodlar | Claude desteğiyle yazıldı | Proje için üretildi |

## Yapay zekâ kullanımı

Plan, kod ve metinlerde Claude; anlatım sesinde TTSMaker kullanıldı. Ayrıntılı beyan ders portfolyosundadır.
