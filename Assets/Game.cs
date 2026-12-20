using UnityEngine;

public class Game : MonoBehaviour
{
    public static Game I;
    Camera cam;
    Transform log;
    float logSpeed = 90f;
    int score, knives, maxKnives = 6, level = 1, best;
    bool over, throwing;
    System.Collections.Generic.List<float> stuck = new System.Collections.Generic.List<float>();
    Transform knife;
    float knifeSpeed = 25f, logR = 3f;

    void Awake() { I = this; }

    void Start()
    {
        best = PlayerPrefs.GetInt("Best", 0);
        cam = Camera.main;
        if (cam == null)
        {
            var cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            cam = cg.AddComponent<Camera>();
        }
        cam.transform.position = new Vector3(0, 0, -10);
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color(0.94f, 0.89f, 0.78f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.5f;
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);

        var logGo = new GameObject("Log");
        log = logGo.transform;

        MakeCyl(log, 1f, new Color(0.55f, 0.38f, 0.2f), 0.5f);
        MakeCyl(log, 0.7f, new Color(0.42f, 0.28f, 0.15f), 0.51f);
        MakeCyl(log, 0.35f, new Color(0.42f, 0.28f, 0.15f), 0.52f);

        SpawnKnife();
    }

    void MakeCyl(Transform parent, float scale, Color col, float thickness)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        c.transform.SetParent(parent, false);
        c.transform.localScale = new Vector3(logR * 2 * scale, thickness, logR * 2 * scale);
        c.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Destroy(c.GetComponent<Collider>());
        var m = new Material(Shader.Find("Standard"));
        m.color = col;
        c.GetComponent<Renderer>().material = m;
    }

    void SpawnKnife()
    {
        var k = new GameObject("Knife");
        k.transform.position = new Vector3(0, -5.5f, 0);

        AddPart(k.transform, new Vector3(0, 0.2f, 0), new Vector3(0.12f, 0.9f, 0.06f), new Color(0.88f, 0.88f, 0.92f), 0);
        AddPart(k.transform, new Vector3(0, 0.75f, 0), new Vector3(0.08f, 0.15f, 0.06f), new Color(0.88f, 0.88f, 0.92f), 45);
        AddPart(k.transform, new Vector3(0, -0.55f, 0), new Vector3(0.25f, 0.4f, 0.15f), new Color(0.28f, 0.18f, 0.12f), 0);
        AddPart(k.transform, new Vector3(0, -0.3f, 0), new Vector3(0.35f, 0.08f, 0.15f), new Color(0.28f, 0.18f, 0.12f), 0);

        knife = k.transform;
    }

    void AddPart(Transform parent, Vector3 pos, Vector3 scale, Color col, float rotZ)
    {
        var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        p.transform.localRotation = Quaternion.Euler(0, 0, rotZ);
        Destroy(p.GetComponent<Collider>());
        var m = new Material(Shader.Find("Standard"));
        m.color = col;
        p.GetComponent<Renderer>().material = m;
    }

    void Update()
    {
        if (!over && log != null)
            log.Rotate(0, 0, -logSpeed * Time.deltaTime, Space.World);

        if (throwing && knife != null)
        {
            knife.position += Vector3.up * knifeSpeed * Time.deltaTime;
            float d = Vector2.Distance(
                new Vector2(knife.position.x, knife.position.y),
                new Vector2(log.position.x, log.position.y));
            if (d <= logR + 0.3f) StickKnife();
            else if (knife.position.y > 8f)
            {
                Destroy(knife.gameObject);
                knife = null;
                throwing = false;
                SpawnKnife();
            }
        }

        bool tap = Input.GetMouseButtonDown(0);
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began) tap = true;

        if (tap)
        {
            if (over) Restart();
            else if (!throwing && knife != null) throwing = true;
        }
    }

    void StickKnife()
    {
        var k = knife; knife = null; throwing = false;
        Vector2 rel = new Vector2(k.position.x - log.position.x, k.position.y - log.position.y);
        float worldA = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg;
        float localA = Mathf.Repeat(worldA - log.eulerAngles.z, 360f);

        bool hit = false;
        foreach (float a in stuck)
            if (Mathf.Abs(Mathf.DeltaAngle(localA, a)) < 20f) { hit = true; break; }

        float edge = logR + 0.3f;
        k.position = log.position + new Vector3(
            Mathf.Cos(worldA * Mathf.Deg2Rad),
            Mathf.Sin(worldA * Mathf.Deg2Rad), 0) * edge;
        k.rotation = Quaternion.Euler(0, 0, worldA + 90);

        if (hit) { over = true; return; }

        k.SetParent(log, true);
        stuck.Add(localA);
        score++; knives++;

        if (knives >= maxKnives) NextLevel();
        else SpawnKnife();
    }

    void NextLevel()
    {
        level++;
        logSpeed += 20f;
        knives = 0;
        ClearKnives();
        stuck.Clear();
        SpawnKnife();
    }

    void ClearKnives()
    {
        var list = new System.Collections.Generic.List<GameObject>();
        foreach (Transform t in log) if (t.name == "Knife") list.Add(t.gameObject);
        foreach (var g in list) Destroy(g);
    }

    void Restart()
    {
        if (score > best) { best = score; PlayerPrefs.SetInt("Best", best); PlayerPrefs.Save(); }
        score = 0; level = 1; logSpeed = 90f; knives = 0;
        over = false; throwing = false;
        stuck.Clear();
        ClearKnives();
        if (knife != null) Destroy(knife.gameObject);
        SpawnKnife();
    }

    void OnGUI()
    {
        var s = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
        s.normal.textColor = new Color(0.2f, 0.15f, 0.1f);
        GUI.Label(new Rect(20, 20, 400, 40), "Очки: " + score, s);
        GUI.Label(new Rect(20, 60, 400, 40), "Рекорд: " + Mathf.Max(score, best), s);
        GUI.Label(new Rect(20, 100, 400, 40), "Уровень: " + level, s);

        if (over)
        {
            var c = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            c.normal.textColor = new Color(0.85f, 0.15f, 0.15f);
            GUI.Label(new Rect(0, Screen.height / 2 - 60, Screen.width, 60), "ИГРА ОКОНЧЕНА", c);

            var sm = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            sm.normal.textColor = new Color(0.3f, 0.25f, 0.2f);
            GUI.Label(new Rect(0, Screen.height / 2 + 10, Screen.width, 40), "Тапни для рестарта", sm);
        }
    }
}
