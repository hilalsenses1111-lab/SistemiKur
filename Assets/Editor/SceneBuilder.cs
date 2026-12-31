using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class SceneBuilder {
    static Font font;

    [MenuItem("Sistemi Kur/Sahneyi Oluştur")]
    static void Build() {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var content = AssetDatabase.LoadAssetAtPath<GameContent>("Assets/GameContent.asset");
        if (content == null) {
            content = ScriptableObject.CreateInstance<GameContent>();
            AssetDatabase.CreateAsset(content, "Assets/GameContent.asset");
        }
        var cam = Camera.main;
        cam.transform.SetPositionAndRotation(new Vector3(0, 9, -9), Quaternion.Euler(45, 0, 0));
        cam.fieldOfView = 50;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.1f, .12f, .16f);

        var game = new GameObject("GameManager").AddComponent<GameManager>();
        game.content = content; game.cam = cam;
        string[] zones = { "GİRİŞ", "İŞLEMCİ", "RAM", "DEPOLAMA", "ÇIKIŞ" };
        game.zoneObjects = new Transform[5];
        for (int i = 0; i < 5; i++)
            game.zoneObjects[i] = Box("Yuva " + zones[i], zones[i], new Vector3((i - 2) * 3, 0, 1.7f), new Vector3(2.6f, .1f, 4), new Vector3(0, .2f, 2.4f));
        game.partObjects = new Transform[content.parts.Length];
        for (int i = 0; i < content.parts.Length; i++)
            game.partObjects[i] = Box(content.parts[i].name, content.parts[i].name.Replace(' ', '\n'), Vector3.zero, new Vector3(1.6f, .5f, .9f), new Vector3(0, .35f, -.2f));

        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        Transform c = canvas.transform;
        game.header = Label(c, new Vector2(0, 290), new Vector2(1200, 130), 26);
        game.feedback = Label(c, new Vector2(0, -255), new Vector2(1200, 80), 24);
        game.run = Btn(c, "Çalıştır (Boşluk)", -500); game.save = Btn(c, "Kaydet (K)", -300);
        game.power = Btn(c, "Elektriği Kes (E)", -100); game.open = Btn(c, "Aç (A)", 100);
        game.hint = Btn(c, "İpucu (H)", 300); game.next = Btn(c, "İleri (N)", 500);
        game.options = new Button[3];
        for (int i = 0; i < 3; i++) {
            game.options[i] = Btn(c, "", (i - 1) * 380);
            var r = (RectTransform)game.options[i].transform;
            r.anchoredPosition = new Vector2((i - 1) * 380, 0); r.sizeDelta = new Vector2(360, 90);
            var label = game.options[i].GetComponentInChildren<Text>();
            label.rectTransform.sizeDelta = r.sizeDelta; label.fontSize = 28;
        }
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // GitHub Pages için
        AssetDatabase.SaveAssets();
    }

    static Transform Box(string name, string label, Vector3 pos, Vector3 size, Vector3 labelPos) {
        var root = new GameObject(name).transform; root.position = pos;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        cube.SetParent(root, false); cube.localScale = size;
        var t = new GameObject("Etiket").AddComponent<TextMesh>();
        t.transform.SetParent(root, false); t.transform.localPosition = labelPos;
        t.transform.localRotation = Quaternion.Euler(45, 0, 0);
        t.text = label; t.font = font; t.fontSize = 48; t.characterSize = .07f;
        t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
        t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return root;
    }
    static Text Label(Transform parent, Vector2 pos, Vector2 size, int fontSize) {
        var t = new GameObject("Metin", typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        t.rectTransform.anchoredPosition = pos; t.rectTransform.sizeDelta = size;
        t.font = font; t.fontSize = fontSize; t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white; t.raycastTarget = false;
        t.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return t;
    }
    static Button Btn(Transform parent, string label, float x) {
        var go = new GameObject("Düğme " + label, typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform; r.anchoredPosition = new Vector2(x, -325); r.sizeDelta = new Vector2(190, 50);
        var t = Label(go.transform, Vector2.zero, r.sizeDelta, 20);
        t.text = label; t.color = Color.black; Object.DestroyImmediate(t.GetComponent<Outline>());
        return go.GetComponent<Button>();
    }
}
