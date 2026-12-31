using UnityEngine;

public enum Zone { Giris, Islemci, Ram, Depolama, Cikis }
public enum LevelKind { Build, Save, Final }

[System.Serializable] public class Part {
    public string name; public Zone zone; public string info, missing;
    public Part(string n, Zone z, string i, string m) { name = n; zone = z; info = i; missing = m; }
}

[System.Serializable] public class Level {
    public string title, task; public LevelKind kind; public int preplaced; public int[] parts;
    public Level(string t, string k, LevelKind kd, int pre, params int[] p) { title = t; task = k; kind = kd; preplaced = pre; parts = p; }
}

// Tüm parça ve görev verisi. Inspector'dan düzenlenebilir.
public class GameContent : ScriptableObject {
    public Part[] parts = {
        new Part("Klavye", Zone.Giris, "Bilgisayara veri girer.", "Veri girecek bir birim gerekiyor."),
        new Part("İşlemci", Zone.Islemci, "Komutları yürütür, veriyi işler.", "Veriyi işleyecek birim eksik."),
        new Part("RAM", Zone.Ram, "Çalışırken kullanılan geçici bellektir.", "Program için geçici bellek gerekiyor."),
        new Part("Ekran", Zone.Cikis, "Sonucu gösterir.", "Sonucu dışarı verecek bir birim ekle."),
        new Part("SSD", Zone.Depolama, "Veriyi elektrik yokken de saklar.", "Kalıcı saklama için depolama gerekiyor."),
        new Part("Fare", Zone.Giris, "İmleci hareket ettirir, seçim yapar.", "Fareyi yerleştir."),
        new Part("Hoparlör", Zone.Cikis, "Sesi dışarı verir.", "Hoparlörü yerleştir."),
        new Part("Yazıcı", Zone.Cikis, "Belgeyi kâğıda aktarır.", "Yazıcıyı yerleştir."),
        new Part("Barkod okuyucu", Zone.Giris, "Ürün kodunu okur.", "Ürün kodunu okuyacak birim yok."),
        new Part("Tuş takımı", Zone.Giris, "Sayı girmeye yarar.", "Adet girecek birim yok."),
        new Part("Fiş yazıcısı", Zone.Cikis, "Fişi kâğıda basar.", "Fişi basacak birim yok.")
    };
    public Level[] levels = {
        new Level("Yaz ve gör", "Parçaları yerleştir ve Çalıştır'a bas.", LevelKind.Build, 0, 0,1,2,3),
        new Level("Kaydet ve sakla", "Çalıştır, elektriği kes. Sonra yazını elektrik kesintisinden kurtar ve Aç.", LevelKind.Save, 4, 0,1,2,3,4),
        new Level("Sistemi genişlet", "Yeni parçaları yerleştir.", LevelKind.Build, 5, 0,1,2,3,4,5,6,7),
        new Level("Market kasası", "Kasayı çalışır hâle getir. İpucu yok. Başarı: ilk denemede en az 6/7 doğru ve gerekçe doğru.", LevelKind.Final, 0, 8,9,1,2,4,3,10)
    };
}
