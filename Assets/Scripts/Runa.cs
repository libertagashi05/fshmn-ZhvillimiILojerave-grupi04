using UnityEngine;

// Tempulli i Humbur - runat e portalit (sfida A): para çdo portali dalin runa guri që shkëlqejnë mbi shteg.
// Portali (ose portalet me zgjedhje) hapet vetëm kur Arta ka mbledhur TË GJITHA (Nevojiten); vorbulla rritet me çdo runë.
// Nëse Arta arrin te portali pa i mbledhur, portalet mbyllen dhe ajo vazhdon në të njëjtën botë, por runat e
// mbledhura RUHEN: para portalit të ardhshëm dalin prapë të 5-at dhe numri vazhdon nga aty ku mbeti.
// Runat e marra mbi 5 kalojnë për portalin pasardhës (edhe në botën e re).
// Krijohen nga TrackSpawner (në segmentet e drejta para portalit); numri dhe HUD-i janë te Sfidat.
public class Runa : MonoBehaviour
{
    // Nevojiten: sa runa duhen për portalin. Gjithsej > 0 vetëm kur sfida është aktive (zona e runave para portalit).
    // Mbledhur ruhet edhe kur portali mbyllet; kur portali kalohet zbriten 5 dhe teprica mbetet; pastrohet kur loja rinis.
    // Mbledhur mund të kalojë Nevojiten (deri në dyfish): teprica vlen për portalin pasardhës.
    public const int Nevojiten = 5;
    public static int Gjithsej, Mbledhur;
    public static int Mungojne => Mathf.Max(0, Nevojiten - Mbledhur);
    // me autopilot, testet dhe demo portali mbetet i hapur (testet dhe videoja kalojnë nëpër botë si më parë)
    public static bool Hapur => Gjithsej <= 0 || Mbledhur >= Gjithsej
                                || PlayerController.Autopilot || PlayerController.StressTest || PlayerController.Demo;
    public static float Pjesa => Gjithsej <= 0 ? 1f : Mathf.Clamp01(Mbledhur / (float)Gjithsej);
    public static void Rinis() { Gjithsej = 0; Mbledhur = 0; }
    // zona e runave nis: sfida bëhet aktive me numrin e plotë, runat e mbledhura më parë numërohen
    public static void NisSfiden() { Gjithsej = Nevojiten; }
    // portali u kalua: runat e përdorura zbriten, teprica ruhet për portalin pasardhës
    public static void Kalo() { Mbledhur = Mathf.Max(0, Mbledhur - Nevojiten); Gjithsej = 0; }
    public static int Teprica => Mathf.Max(0, Mbledhur - Nevojiten);
    // portali u mbyll pa runa të mjaftueshme: sfida çaktivizohet, por runat e mbledhura mbeten
    public static void Ruaj() { Gjithsej = 0; }

    public static readonly Color Ngjyra = new Color(0.45f, 0.85f, 1f);
    static Material matGuri, matDrite;
    Transform modeli;
    float fara;
    bool marre;

    public static Runa Krijo(Transform parent, Vector3 localPos, Material guri, Material baza)
    {
        var go = new GameObject("Runa");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var r = go.AddComponent<Runa>();
        r.Nderto(guri, baza);
        return r;
    }

    void Nderto(Material guri, Material baza)
    {
        fara = Random.value * 10f;
        var sc = gameObject.AddComponent<SphereCollider>();
        sc.isTrigger = true; sc.radius = 1.1f;
        if (matDrite == null)
        {
            matDrite = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            matDrite.name = "Runa_Drita";
            if (matDrite.HasProperty("_BaseMap")) matDrite.SetTexture("_BaseMap", null);
            matDrite.SetColor("_BaseColor", Ngjyra);
            matDrite.EnableKeyword("_EMISSION");
            matDrite.SetColor("_EmissionColor", Ngjyra * 3f);   // HDR: bloom
        }
        if (matGuri == null) matGuri = guri;
        modeli = new GameObject("Modeli").transform;
        modeli.SetParent(transform, false);
        // pllakë guri e rrumbullakosur me shenjën e runës që shkëlqen në të dyja faqet
        Pjese(PrimitiveType.Cube, Vector3.zero, new Vector3(0.62f, 0.82f, 0.16f), matGuri != null ? matGuri : matDrite);
        Pjese(PrimitiveType.Cube, new Vector3(0f, 0.43f, 0f), new Vector3(0.48f, 0.08f, 0.17f), matGuri != null ? matGuri : matDrite);
        for (int f = -1; f <= 1; f += 2)
        {
            float z = f * 0.085f;
            Pjese(PrimitiveType.Cube, new Vector3(0f, 0f, z), new Vector3(0.06f, 0.6f, 0.02f), matDrite);
            Pjese(PrimitiveType.Cube, new Vector3(0.1f, 0.12f, z), new Vector3(0.06f, 0.3f, 0.02f), matDrite, new Vector3(0, 0, -40f));
            Pjese(PrimitiveType.Cube, new Vector3(-0.1f, -0.1f, z), new Vector3(0.06f, 0.3f, 0.02f), matDrite, new Vector3(0, 0, -40f));
        }
        // unaza drite rreth runës
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            Pjese(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.62f, Mathf.Sin(a) * 0.62f, 0f), new Vector3(0.05f, 0.16f, 0.05f), matDrite, new Vector3(0, 0, a * Mathf.Rad2Deg));
        }
        var l = new GameObject("Drita").AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.type = LightType.Point; l.color = Ngjyra; l.range = 4f; l.intensity = 2f; l.shadows = LightShadows.None;
    }

    void Pjese(PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3 rot = default)
    {
        var g = GameObject.CreatePrimitive(type);
        DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(modeli, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(rot);
        g.transform.localScale = scale;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        float t = Time.time + fara;
        modeli.localRotation = Quaternion.Euler(0f, t * 110f, 0f);
        modeli.localPosition = new Vector3(0f, Mathf.Sin(t * 2.6f) * 0.14f, 0f);
    }

    public void Merre(PlayerController p)
    {
        if (marre || p == null || p.IsDead || Gjithsej <= 0) return;
        marre = true;
        Mbledhur = Mathf.Min(Nevojiten * 2, Mbledhur + 1);
        if (p.sparkle) { p.sparkle.transform.position = transform.position; p.sparkle.Emit(22); }
        p.OnEvent?.Invoke(Mbledhur == Gjithsej ? "runat_plot" : "runa");
        if (Sfidat.Instance != null) Sfidat.Instance.RunaUMor();
        Destroy(gameObject);
    }
}
