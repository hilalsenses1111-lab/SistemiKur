using System.Collections;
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
    Transform packet, ramMark, diskMark;
    bool moving, narrated;
    Text caption;
    AudioSource voice;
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
        packet = DataCube("VERİ", Color.yellow, 0);
        ramMark = DataCube("RAM'DE", Color.yellow, 2);
        diskMark = DataCube("KAYITLI", Color.green, 3);
        // Altyazı: alt yazı satırının bir kopyası. Ses: Assets/Resources/ram_ssd dosyası.
        caption = Instantiate(feedback, feedback.transform.parent);
        caption.rectTransform.anchoredPosition = new Vector2(0, -170);
        caption.verticalOverflow = VerticalWrapMode.Overflow; caption.color = Color.yellow;
        caption.text = "SES: Elektrik gidince RAM boşalır. RAM çalışma masan gibidir, masadakiler geçicidir. SSD ise çekmecen gibidir, elektrik olmasa da dosyanı saklar. Yazın kaybolmasın diye kaydet.";
        HideCaption();
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.clip = Resources.Load<AudioClip>("ram_ssd");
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
        StopFlow();
        foreach (var b in new[] { run, save, power, open, hint, next }) b.gameObject.SetActive(on);
        foreach (var t in partObjects.Concat(zoneObjects)) t.gameObject.SetActive(on);
        foreach (var o in options) o.gameObject.SetActive(false);
    }

    void LoadLevel(int n) {
        level = n; hints = 0; firstScore = -1; powerCut = lost = false; ramText = diskText = null;
        CancelInvoke(); HideCaption(); voice.Stop(); narrated = false;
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
        bool works = SystemWorks();
        // Ana yol: Giriş → İşlemci → RAM → Çıkış. Veri ilk bozuk alanda durur.
        int[] path = { 0, 1, 2, 4 };
        int bad = System.Array.FindIndex(path, z => L.parts.Any(id => ((int)content.parts[id].zone == z) != (placed[id] == z)));
        if (!works) {
            // Ana yol sağlamsa sorun depolamadadır.
            Animate(null, false, bad < 0 ? new[] { 0, 1, 2, 3 } : path.Take(bad + 1).ToArray());
            return;
        }
        ramText = "Ödevim";
        feedback.text = "DOĞRU: Sistem çalışıyor." + (L.kind == LevelKind.Save ? " Ekranda \"Ödevim\" yazıyor (RAM'de)." : "");
        Animate(() => {
            if (L.kind == LevelKind.Build) next.gameObject.SetActive(true);
            if (L.kind == LevelKind.Final)
                Ask("Elektrik gidip gelince kasadaki fiyat listesi neden duruyor?",
                    new[] { "RAM'de saklandığı için", "SSD'de kalıcı saklandığı için", "Ekranda gösterildiği için" }, Finish);
        }, true, path);
    }

    // Veri küpü: sahnedeki küp ve yazıyı kopyalar (Web derlemesinde güvenli).
    Transform DataCube(string text, Color color, int zone) {
        var root = new GameObject(text).transform;
        var cube = Instantiate(zoneObjects[0].GetComponentInChildren<Renderer>().gameObject, root);
        cube.transform.localPosition = Vector3.zero; cube.transform.localScale = Vector3.one * .5f;
        cube.GetComponent<Renderer>().material.color = color;
        var label = Instantiate(zoneObjects[0].GetComponentInChildren<TextMesh>(), root);
        label.text = text; label.transform.localPosition = new Vector3(0, .6f, 0);
        root.position = DataPoint(zone); root.gameObject.SetActive(false);
        return root;
    }
    Vector3 DataPoint(int zone) => new Vector3(zoneObjects[zone].position.x, .7f, -.5f);

    void Animate(System.Action then, bool ok, params int[] route) {
        StopFlow(); StartCoroutine(Flow(then, ok, route));
    }
    void StopFlow() { StopAllCoroutines(); moving = false; packet.gameObject.SetActive(false); }

    // Küp alandan alana atlar; sorun varsa o alanda kırmızı olup durur.
    IEnumerator Flow(System.Action then, bool ok, int[] route) {
        moving = true; packet.gameObject.SetActive(true);
        var material = packet.GetComponentInChildren<Renderer>().material;
        var label = packet.GetComponentInChildren<TextMesh>();
        material.color = Color.yellow; label.text = "VERİ"; packet.position = DataPoint(route[0]);
        for (int i = 1; i < route.Length; i++) {
            for (float t = 0; t < 1; t += Time.deltaTime / .7f) {
                packet.position = Vector3.Lerp(DataPoint(route[i - 1]), DataPoint(route[i]), t) + Vector3.up * Mathf.Sin(t * Mathf.PI);
                yield return null;
            }
            packet.position = DataPoint(route[i]);
        }
        if (!ok) { material.color = Color.red; label.text = "TAKILDI"; }
        moving = false; then?.Invoke();
    }
    void Save() {
        int ssd = L.parts.First(i => content.parts[i].zone == Zone.Depolama);
        if (ramText == null) feedback.text = "YANLIŞ: RAM'de kaydedilecek yazı yok. Önce Çalıştır.";
        else if (!Correct(ssd)) feedback.text = "YANLIŞ: " + content.parts[ssd].missing;
        else { diskText = ramText; feedback.text = "DOĞRU: Yazı SSD'ye kaydedildi."; Animate(null, true, 2, 3); }
    }
    // İlk elektrik kesintisinde anlatım; ses dosyası yoksa da altyazı görünür.
    void Narrate() {
        if (narrated) return;
        narrated = true; caption.gameObject.SetActive(true);
        if (voice.clip != null) voice.Play();
        Invoke(nameof(HideCaption), voice.clip != null ? voice.clip.length + 2 : 15);
    }
    void HideCaption() => caption.gameObject.SetActive(false);

    void Power() {
        StopFlow();
        if (diskText == null && ramText != null) lost = true;
        ramText = null; powerCut = diskText != null;
        feedback.text = "Elektrik gitti ve geldi. RAM boşaldı. " + (diskText != null ? "SSD'deki dosya duruyor." : "Kaydedilmeyen yazı kayboldu!") + $" İlk tahminin: {prediction}.";
        Narrate();
    }
    void Open() {
        if (diskText == null) { feedback.text = "YANLIŞ: SSD'de kayıtlı dosya yok."; return; }
        if (!SystemWorks()) return;
        ramText = diskText; feedback.text = "DOĞRU: Dosya SSD'den RAM'e yüklendi ve ekranda görünüyor.";
        if (!powerCut) feedback.text += " Elektrik kesilse de kalır mı? Dene.";
        Animate(() => { if (powerCut) next.gameObject.SetActive(true); }, true, 3, 2, 4);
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
        if (moving) return "Veriyi izle.";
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
        bool playing = level >= 0 && run.gameObject.activeSelf;
        ramMark.gameObject.SetActive(playing && !moving && ramText != null);
        diskMark.gameObject.SetActive(playing && !moving && diskText != null);
        if (!playing || asking) return;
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
