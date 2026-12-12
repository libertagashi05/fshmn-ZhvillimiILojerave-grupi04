using System.Collections.Generic;
using UnityEngine;

// Tempulli i Humbur - streha: kthinë guri anash shtegut (mbi korsinë e jashtme) ku Arta fshihet kur lodhet.
// Krijohet nga TrackSpawner.SpawnStraight në një segment pa pengesa. Ka VETËM një trigger (asnjë collider i fortë),
// prandaj nuk pengon as lojtarin, as kamerën. Kur Arta e lodhur hyn në trigger (PlayerController.Fshihu), ndalet,
// ulet brenda dhe pushon (Lodhja mbushet); rojtari humb gjurmët dhe kthehet pas (Chaser).
// Pamja: muri me pllakë të gdhendur dhe rune që shkëlqejnë, dy shtylla, çati që del mbi korsi, hardhi që varen,
// fener i vogël, rreth drite në dysheme dhe një diamant që noton sipër (duket nga larg). Në botën e akullit:
// çati akulli me kristale që varen dhe borë sipër; në festën e dimrit: borë sipër.
public class Streha : MonoBehaviour
{
    public static readonly Color Ngjyra = new Color(0.35f, 1f, 0.72f);   // jeshile e qetë: "pusho këtu"
    public static readonly List<Streha> Te = new List<Streha>();        // strehët aktive (HUD-i tregon më të afërtën)

    public int ana;               // -1 majtas, 1 djathtas
    public bool perdorur;
    public Vector3 Qendra => transform.position;

    Transform diamanti, rrethi;
    Light drita;
    float fara, driteBaza, shuarja = 1f;
    static Material matDrite, matFener, matAkull, matBore;

    void OnEnable() { Te.Add(this); }
    void OnDisable() { Te.Remove(this); }

    public static Streha Krijo(Transform parent, TrackSpawner sp, Vector3 localPos, int ana)
    {
        var go = new GameObject("Streha");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var s = go.AddComponent<Streha>();
        s.ana = ana;
        s.Nderto(sp);
        return s;
    }

    static Material Baza(TrackSpawner sp) => sp.gold != null ? sp.gold : sp.stone;

    static Material Ndrites(Material baza, Color c, float fuqia, float smooth = 0.6f)
    {
        var m = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (fuqia > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * fuqia); }
        else { m.DisableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); }
        return m;
    }

    void Nderto(TrackSpawner sp)
    {
        fara = Random.value * 10f;
        bool akull = sp.teposhte, bore = akull || sp.dimer;
        if (matDrite == null) matDrite = Ndrites(Baza(sp), Ngjyra, 2.2f);                                    // HDR: bloom
        if (matFener == null) matFener = Ndrites(Baza(sp), new Color(1f, 0.78f, 0.45f), 3f);
        if (akull && matAkull == null) matAkull = Ndrites(Baza(sp), new Color(0.72f, 0.9f, 1f), 0.25f, 0.95f);
        if (bore && matBore == null) matBore = Ndrites(Baza(sp), new Color(0.96f, 0.98f, 1f), 0.05f, 0.25f);

        Material gur = sp.carved != null ? sp.carved : sp.stone;
        Material cati = akull ? matAkull : (sp.roof != null ? sp.roof : gur);
        Material kapak = sp.deck != null ? sp.deck : gur;
        Material hardhi = sp.moss != null ? sp.moss : sp.leaves;
        float a = ana;

        // trigger-i: mbulon korsinë e jashtme (Arta hyn duke u anuar në atë anë)
        var tr = gameObject.AddComponent<BoxCollider>();
        tr.isTrigger = true;
        tr.center = new Vector3(-a * 0.1f, 1.2f, 0f);
        tr.size = new Vector3(1.7f, 2.4f, 3.8f);

        // muri mbrapa (mbi bordurë) dhe dy shtyllat
        Kuti("Streha_Muri", new Vector3(a * 1.3f, 2.15f, 0f), new Vector3(0.45f, 2.8f, 4.0f), gur);
        Kuti("Streha_Pllaka", new Vector3(a * 1.06f, 2.0f, 0f), new Vector3(0.06f, 1.7f, 2.4f), kapak);
        // runet që shkëlqejnë mbi pllakë (tri vija dhe një rreth)
        for (int i = -1; i <= 1; i++)
            Kuti("Streha_Runa", new Vector3(a * 1.02f, 2.0f + i * 0.42f, 0f), new Vector3(0.03f, 0.06f, 1.5f - Mathf.Abs(i) * 0.5f), matDrite, false);
        Kuti("Streha_Runa", new Vector3(a * 1.02f, 2.0f, 0f), new Vector3(0.03f, 1.1f, 0.06f), matDrite, false);
        for (int s = -1; s <= 1; s += 2)
        {
            Kuti("Streha_Shtylla", new Vector3(a * 1.2f, 2.1f, s * 2.15f), new Vector3(0.7f, 2.8f, 0.6f), gur);
            Kuti("Streha_Shtylla_Kapak", new Vector3(a * 1.2f, 3.55f, s * 2.15f), new Vector3(0.85f, 0.14f, 0.75f), kapak);
            Kuti("Streha_Shtylla_Baza", new Vector3(a * 1.2f, 0.82f, s * 2.15f), new Vector3(0.85f, 0.18f, 0.75f), kapak);
        }

        // çatia: pllakë që del mbi korsi, pak e pjerrët nga jashtë; trau i përparmë
        var c = Kuti("Streha_Catia", new Vector3(-a * 0.05f, 3.82f, 0f), new Vector3(3.3f, 0.26f, 5.0f), cati);
        c.localRotation = Quaternion.Euler(0f, 0f, a * 7f);
        Kuti("Streha_Trau", new Vector3(-a * 1.45f, 3.52f, 0f), new Vector3(0.28f, 0.3f, 4.9f), gur);
        if (bore)
        {
            var b = Kuti("Streha_Bora", new Vector3(-a * 0.05f, 4.0f, 0f), new Vector3(3.15f, 0.16f, 4.8f), matBore, false);
            b.localRotation = c.localRotation;
        }

        // hardhi (ose kristale akulli) që varen nga trau: e fshehin pak Artën kur ulet brenda
        int n = akull ? 13 : 9;
        for (int i = 0; i < n; i++)
        {
            float z = Mathf.Lerp(-2.3f, 2.3f, i / (float)(n - 1)) + Random.Range(-0.12f, 0.12f);
            if (akull)
            {
                float l = Random.Range(0.35f, 0.95f);
                var k = Pjese(PrimitiveType.Sphere, "Streha_Kristal", new Vector3(-a * 1.45f, 3.37f - l * 0.5f, z), new Vector3(0.11f, l, 0.11f), matAkull, false);
                k.localRotation = Quaternion.Euler(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
            }
            else if (hardhi != null)
            {
                float l = Random.Range(0.5f, 1.15f);
                var h = Kuti("Streha_Hardhia", new Vector3(-a * 1.48f, 3.37f - l * 0.5f, z), new Vector3(0.05f, l, 0.13f), hardhi, false);
                h.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(-20f, 20f), 0f);
                Pjese(PrimitiveType.Sphere, "Streha_Gjethe", new Vector3(-a * 1.48f, 3.37f - l, z), new Vector3(0.2f, 0.16f, 0.2f), hardhi, false);
            }
        }

        // feneri i vogël që varet nën çati (dritë e ngrohtë)
        Kuti("Streha_Zinxhiri", new Vector3(-a * 0.3f, 3.66f, 0f), new Vector3(0.025f, 0.2f, 0.025f), sp.gold != null ? sp.gold : gur, false);
        Kuti("Streha_Feneri_Kapak", new Vector3(-a * 0.3f, 3.57f, 0f), new Vector3(0.24f, 0.06f, 0.24f), sp.gold != null ? sp.gold : gur, false);
        Pjese(PrimitiveType.Sphere, "Streha_Feneri", new Vector3(-a * 0.3f, 3.44f, 0f), new Vector3(0.18f, 0.2f, 0.18f), matFener, false);
        drita = new GameObject("Streha_Drita").AddComponent<Light>();
        drita.transform.SetParent(transform, false);
        drita.transform.localPosition = new Vector3(-a * 0.3f, 3.1f, 0f);
        drita.type = LightType.Point;
        drita.color = Color.Lerp(new Color(1f, 0.8f, 0.55f), Ngjyra, 0.35f);
        drita.range = 7f; drita.intensity = driteBaza = 2.4f; drita.shadows = LightShadows.None;

        // rrethi i dritës në dysheme dhe diamanti që noton sipër (shenja që duket nga larg)
        rrethi = new GameObject("Streha_Rrethi").transform;
        rrethi.SetParent(transform, false);
        rrethi.localPosition = Vector3.zero;
        for (int i = 0; i < 24; i++)
        {
            float k = i * Mathf.PI * 2f / 24f;
            var seg = Pjese(PrimitiveType.Cube, "Streha_Rrethi_Pjese", new Vector3(Mathf.Cos(k) * 0.85f, 0.015f, Mathf.Sin(k) * 0.85f), new Vector3(0.07f, 0.02f, 0.2f), matDrite, false);
            seg.SetParent(rrethi, true);
            seg.localRotation = Quaternion.Euler(0f, -k * Mathf.Rad2Deg, 0f);
        }
        diamanti = Pjese(PrimitiveType.Cube, "Streha_Diamanti", new Vector3(-a * 0.2f, 4.75f, 0f), new Vector3(0.34f, 0.34f, 0.34f), matDrite, false);
    }

    Transform Kuti(string emri, Vector3 pos, Vector3 madhesia, Material m, bool hije = true)
    {
        var t = Pjese(PrimitiveType.Cube, emri, pos, madhesia, m, hije);
        return t;
    }

    Transform Pjese(PrimitiveType lloji, string emri, Vector3 pos, Vector3 madhesia, Material m, bool hije)
    {
        var g = GameObject.CreatePrimitive(lloji);
        g.name = emri;
        DestroyImmediate(g.GetComponent<Collider>());   // menjëherë: asnjë përplasje me Artën ose kamerën
        g.transform.SetParent(transform, false);
        g.transform.localPosition = pos;
        g.transform.localScale = madhesia;
        var r = g.GetComponent<Renderer>();
        if (m != null) r.sharedMaterial = m;
        if (!hije) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    void Update()
    {
        float t = Time.time + fara;
        // pasi përdoret, shenjat shuhen butë (streha mbetet si dekor)
        shuarja = Mathf.MoveTowards(shuarja, perdorur ? 0f : 1f, Time.deltaTime * 0.8f);
        if (diamanti != null)
        {
            diamanti.localRotation = Quaternion.Euler(45f, t * 90f, 45f);
            diamanti.localPosition = new Vector3(-ana * 0.2f, 4.75f + Mathf.Sin(t * 2.4f) * 0.15f, 0f);
            float d = shuarja;
            diamanti.localScale = Vector3.one * 0.34f * d;
            if (d <= 0.001f && diamanti.gameObject.activeSelf) diamanti.gameObject.SetActive(false);
        }
        if (rrethi != null)
        {
            float p = 1f + Mathf.Sin(t * 3f) * 0.06f;
            rrethi.localScale = new Vector3(p, 1f, p) * Mathf.Max(0.6f, shuarja);
            rrethi.localRotation = Quaternion.Euler(0f, t * 20f, 0f);
        }
        if (drita != null)
        {
            // drita fiket kur është larg (si pishtarët), për performancë
            var pl = TrackSpawner.Instance != null ? TrackSpawner.Instance.player : null;
            bool afer = pl == null || (pl.transform.position - transform.position).sqrMagnitude < Cilesia.LargesiaPishtareve * Cilesia.LargesiaPishtareve;
            if (drita.enabled != afer) drita.enabled = afer;
            drita.intensity = driteBaza * (0.85f + 0.15f * Mathf.Sin(t * 7.3f) * Mathf.Sin(t * 3.1f)) * Mathf.Lerp(0.55f, 1f, shuarja);
        }
    }
}
