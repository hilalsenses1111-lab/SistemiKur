using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour {
    public GameContent content;
    public Camera cam;
    public Transform[] partObjects, zoneObjects;
    public Text header, feedback;
    public Button run, save, power, open, hint, next;
    public Button[] options;

    int level = -1, selected, zoneCursor, hints, firstScore;
    int[] placed;                       // -1: tepsi, 0-4: yuva
    bool support = true, powerCut, lost, asking, dragging;
    string ramText, diskText, prediction;
    static readonly string[] zoneNames = { "Giriş", "İşlemci", "RAM", "Depolama", "Çıkış" };
    System.Action<int> onOption;

    Level L => content.levels[level];

    void Start() {
        Bind(run, Run); Bind(save, Save); Bind(power, Power); Bind(open, Open); Bind(hint, Hint); Bind(next, Next);
        for (int i = 0; i < options.Length; i++) { int k = i; Bind(options[i], () => Choose(k)); }
        for (int i = 0; i < zoneObjects.Length; i++) zoneObjects[i].GetComponentInChildren<Renderer>().material.color = new Color(.35f, .5f, .7f);
        foreach (var p in partObjects) p.GetComponentInChildren<Renderer>().material.color = new Color(.6f, .3f, .05f);
        Show(false);
        var guesses = new[] { "Yazı kaybolur", "Yazı bilgisayarda kalır", "Emin değilim" };
        header.verticalOverflow = VerticalWrapMode.Overflow;
        Ask("NASIL OYNANIR?\nTuruncu parçayı fareyle tutup doğru mavi alana bırak, sonra Çalıştır'a bas.\nSarı \"ŞİMDİ\" satırı sıradaki adımı söyler.\nKlavye: 1-8 parça, ← → alan, Enter yerleştir, Boşluk çalıştır.", new[] { "Başla" }, _ =>
        Ask("Amaç: bilgisayar sistemini doğru kurmak. Fareyle veya Z/X/C ile seç.\nÖdevini yazarken, kaydetmeden elektrik gitti. Ne olur?", guesses, g => {
            prediction = guesses[g];
            Ask("Nasıl ilerlemek istersin?", new[] { "Destekli", "Bağımsız" }, c => { support = c == 0; LoadLevel(0); });
        }));
    }

    // Tıklamadan sonra seçimi bırak; yoksa Enter/Boşluk düğmeyi tekrar çalıştırır.
    void Bind(Button b, System.Action a) => b.onClick.AddListener(() => { a(); EventSystem.current.SetSelectedGameObject(null); });

    void Ask(string question, string[] answers, System.Action<int> then) {
        header.text = question; onOption = then; asking = true;
        for (int i = 0; i < options.Length; i++) {
            options[i].gameObject.SetActive(i < answers.Length);
            ((RectTransform)options[i].transform).anchoredPosition = new Vector2((i - (answers.Length - 1) / 2f) * 380, 0);
            if (i < answers.Length) options[i].GetComponentInChildren<Text>().text = $"{"ZXC"[i]}: {answers[i]}";
        }
    }
    void Choose(int i) {
        if (!asking || !options[i].gameObject.activeSelf) return;
        asking = false; foreach (var o in options) o.gameObject.SetActive(false);
        onOption(i);
    }
    void Show(bool on) {
        foreach (var b in new[] { run, save, power, open, hint, next }) b.gameObject.SetActive(on);
        foreach (var t in partObjects.Concat(zoneObjects)) t.gameObject.SetActive(on);
        foreach (var o in options) o.gameObject.SetActive(false);
    }

    void LoadLevel(int n) {
        level = n; hints = 0; firstScore = -1; powerCut = lost = false; ramText = diskText = null;
        if (L.kind == LevelKind.Final) support = false;
        Show(true);
        save.gameObject.SetActive(L.kind == LevelKind.Save);
        power.gameObject.SetActive(L.kind == LevelKind.Save);
        open.gameObject.SetActive(L.kind == LevelKind.Save);
        hint.gameObject.SetActive(support);
        next.gameObject.SetActive(false);
        foreach (var p in partObjects) p.gameObject.SetActive(false);
        placed = Enumerable.Repeat(-1, content.parts.Length).ToArray();
        for (int i = 0; i < L.parts.Length; i++) {
            int id = L.parts[i];
            partObjects[id].gameObject.SetActive(true);
            if (i < L.preplaced) placed[id] = (int)content.parts[id].zone;
        }
        selected = L.parts[L.preplaced];
        header.text = $"{L.title}\n{L.task}\nAkış: Giriş → İşlemci ↔ RAM → Çıkış   |   RAM ↔ Depolama";
        feedback.text = $"Parçayı sürükle veya 1-{L.parts.Length} ile seç, ok tuşlarıyla alan seç, Enter ile yerleştir.";
        Arrange();
    }

    void Arrange() {
        var count = new int[5];
        for (int i = 0; i < L.parts.Length; i++) {
            int id = L.parts[i], z = placed[id];
            partObjects[id].position = z < 0 ? new Vector3(-7 + i * 2, .4f, -2)
                : new Vector3(zoneObjects[z].position.x, .4f, 3 - 1.3f * count[z]++);
            partObjects[id].localScale = Vector3.one * (id == selected ? 1.25f : 1);
        }
    }
    void Place(int id, int zone) {
        placed[id] = zone; Arrange();
        var p = content.parts[id];
        feedback.text = zone < 0 ? $"{p.name} tepside. " + (support ? p.info : "") : $"{p.name} → {zoneNames[zone]} alanı. " + (support ? p.info : "");
    }

    bool Correct(int id) => placed[id] == (int)content.parts[id].zone;

    bool SystemWorks() {
        foreach (int id in L.parts) {
            var p = content.parts[id];
            // Kaydet görevinde SSD olmadan da yazı yazılabilir.
            if (L.kind == LevelKind.Save && p.zone == Zone.Depolama && placed[id] < 0) continue;
            if (Correct(id)) continue;
            if (placed[id] < 0) feedback.text = "YANLIŞ: " + p.missing;
            else if ((p.zone == Zone.Ram && placed[id] == (int)Zone.Depolama) || (p.zone == Zone.Depolama && placed[id] == (int)Zone.Ram))
                feedback.text = "YANLIŞ: RAM geçicidir, elektrik gidince silinir. Saklamak istediğin dosya nereye gitmeli? Tekrar dene.";
            else feedback.text = $"YANLIŞ: Veri burada takıldı: {p.name} {zoneNames[placed[id]]} alanında olamaz. {p.info}";
            return false;
        }
        return true;
    }

    void Run() {
        if (L.kind == LevelKind.Final && firstScore < 0) firstScore = L.parts.Count(Correct);
        if (!SystemWorks()) return;
        ramText = "Ödevim";
        feedback.text = "DOĞRU: Sistem çalışıyor." + (L.kind == LevelKind.Save ? " Ekranda \"Ödevim\" yazıyor (RAM'de)." : "");
        if (L.kind == LevelKind.Build) next.gameObject.SetActive(true);
        if (L.kind == LevelKind.Final)
            Ask("Elektrik gidip gelince kasadaki fiyat listesi neden duruyor?",
                new[] { "RAM'de saklandığı için", "SSD'de kalıcı saklandığı için", "Ekranda gösterildiği için" }, Finish);
    }
    void Save() {
        int ssd = L.parts.First(i => content.parts[i].zone == Zone.Depolama);
        if (ramText == null) feedback.text = "YANLIŞ: RAM'de kaydedilecek yazı yok. Önce Çalıştır.";
        else if (!Correct(ssd)) feedback.text = "YANLIŞ: " + content.parts[ssd].missing;
        else { diskText = ramText; feedback.text = "DOĞRU: Yazı SSD'ye kaydedildi."; }
    }
    void Power() {
        if (diskText == null && ramText != null) lost = true;
        ramText = null; powerCut = diskText != null;
        feedback.text = "Elektrik gitti ve geldi. RAM boşaldı. " + (diskText != null ? "SSD'deki dosya duruyor." : "Kaydedilmeyen yazı kayboldu!") + $" İlk tahminin: {prediction}.";
    }
    void Open() {
        if (diskText == null) { feedback.text = "YANLIŞ: SSD'de kayıtlı dosya yok."; return; }
        if (!SystemWorks()) return;
        ramText = diskText; feedback.text = "DOĞRU: Dosya SSD'den RAM'e yüklendi ve ekranda görünüyor.";
        if (powerCut) next.gameObject.SetActive(true);
        else feedback.text += " Elektrik kesilse de kalır mı? Dene.";
    }
    void Hint() {
        var wrong = L.parts.Where(i => !Correct(i)).ToArray();
        if (wrong.Length == 0) { feedback.text = "Parçalar doğru yerde. Düğmeleri dene."; return; }
        var p = content.parts[wrong[0]];
        feedback.text = hints++ == 0 ? $"İpucu: {p.name} veri alır mı, işler mi, saklar mı, dışarı mı verir?" : $"İpucu: {p.name} → {zoneNames[(int)p.zone]} alanı.";
    }
    void Next() { hints = 0; LoadLevel(level + 1); }

    void Finish(int answer) {
        bool ok = firstScore >= 6 && answer == 1;
        Show(false);
        header.text = $"{(ok ? "Başardın!" : "Henüz olmadı.")}\nİlk denemede {firstScore}/7 doğru. Gerekçe: {(answer == 1 ? "doğru" : "yanlış, SSD veriyi elektrik yokken de saklar")}.";
        feedback.text = "";
        Ask(header.text, new[] { "Son görevi tekrar dene" }, _ => LoadLevel(content.levels.Length - 1));
    }

    // Oyuncuya o anda ne yapacağını söyler.
    string NextStep() {
        if (next.gameObject.activeSelf) return "İleri'ye bas.";
        if (L.kind == LevelKind.Save) {
            int ssd = L.parts.First(i => content.parts[i].zone == Zone.Depolama);
            if (diskText != null) return powerCut ? "Aç'a bas." : "Elektriği Kes'e bas.";
            if (lost && !Correct(ssd)) return "Yazıyı saklamak için SSD'yi doğru mavi alana sürükle.";
            if (ramText == null) return "Çalıştır'a bas, yazı ekrana gelsin.";
            return lost ? "Kaydet'e bas." : "Elektriği Kes'e bas, yazıya ne olacağını gör.";
        }
        int left = L.parts.Count(i => placed[i] < 0);
        return left > 0 ? $"Turuncu parçaları mavi alanlara sürükle (kalan: {left})." : "Çalıştır'a bas. Yanlış varsa alttaki yazıyı oku.";
    }

    void LateUpdate() {
        if (level < 0 || asking || !run.gameObject.activeSelf) return;
        header.text = $"{L.title}: {L.task}\n<color=yellow>ŞİMDİ: {NextStep()}</color>\nAkış: Giriş → İşlemci ↔ RAM → Çıkış   |   RAM ↔ Depolama";
    }

    void Update() {
        var k = Keyboard.current; var m = Mouse.current;
        if (k != null && asking) {
            if (k.zKey.wasPressedThisFrame) Choose(0);
            else if (k.xKey.wasPressedThisFrame) Choose(1);
            else if (k.cKey.wasPressedThisFrame) Choose(2);
            return;
        }
        if (level < 0 || !run.gameObject.activeSelf) return;
        if (k != null) {
            for (int i = 0; i < L.parts.Length; i++)
                if (k[Key.Digit1 + i].wasPressedThisFrame) { selected = L.parts[i]; Arrange(); feedback.text = content.parts[selected].name + " seçildi. " + (support ? content.parts[selected].info : ""); }
            int step = (k.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (k.leftArrowKey.wasPressedThisFrame ? 1 : 0);
            if (step != 0) { zoneCursor = (zoneCursor + step + 5) % 5; feedback.text = "Alan: " + zoneNames[zoneCursor]; }
            if (k.enterKey.wasPressedThisFrame) Place(selected, zoneCursor);
            if (k.spaceKey.wasPressedThisFrame) Run();
            if (k.hKey.wasPressedThisFrame && support) Hint();
            if (k.kKey.wasPressedThisFrame && save.gameObject.activeSelf) Save();
            if (k.eKey.wasPressedThisFrame && power.gameObject.activeSelf) Power();
            if (k.aKey.wasPressedThisFrame && open.gameObject.activeSelf) Open();
            if (k.nKey.wasPressedThisFrame && next.gameObject.activeSelf) Next();
        }
        if (m == null || asking || !run.gameObject.activeSelf) return;
        var ray = cam.ScreenPointToRay(m.position.ReadValue());
        if (!new Plane(Vector3.up, new Vector3(0, .4f, 0)).Raycast(ray, out float d)) return;
        Vector3 point = ray.GetPoint(d);
        if (m.leftButton.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject())
            foreach (int id in L.parts)
                if (Vector3.Distance(point, partObjects[id].position) < .8f) { selected = id; dragging = true; Arrange(); break; }
        if (dragging) partObjects[selected].position = point;
        if (dragging && m.leftButton.wasReleasedThisFrame) {
            dragging = false;
            int z = Mathf.Clamp(Mathf.RoundToInt(point.x / 3) + 2, 0, 4);
            Place(selected, point.z > -.8f ? z : -1);
        }
    }
}
