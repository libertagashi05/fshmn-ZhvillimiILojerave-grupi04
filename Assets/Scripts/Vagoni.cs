using System.Collections.Generic;
using UnityEngine;

// Tempulli i Humbur - vagoni i varrit: Arta udhëton në një vagon mbi shina (tema.vagon).
// Vagoni është vetëm pamje (pa collider): përplasjet i kontrollon PlayerController (anohu për gurët anash, ulu për trarët).
// Shtohet nga BotaAplikuesi; materialet merren nga TrackSpawner (druri, hekuri, ari i botës).
public class Vagoni : MonoBehaviour
{
    public PlayerController player;
    Transform trupi;
    readonly List<Transform> rrotat = new List<Transform>();
    float rrotullimi;

    void Start()
    {
        if (player == null) player = GetComponent<PlayerController>();
        var sp = TrackSpawner.Instance;
        Material hekur = sp != null ? sp.stoneDark : null;
        Material dru = sp != null && sp.wood != null ? sp.wood : hekur;
        Material ar = sp != null && sp.gold != null ? sp.gold : hekur;
        if (Identiteti.On) { Disku(sp, ar); return; }   // IDENTITETI: disku i lashtë në vend të vagonit

        trupi = new GameObject("Vagoni").transform;
        trupi.SetParent(transform, false);
        // trupi i hapur: dyshemeja, dy anët, përpara dhe mbrapa
        Kuti("Vagoni_Dysheme", new Vector3(0, 0.22f, 0), new Vector3(1.25f, 0.1f, 1.7f), hekur);
        // muret e ulëta (deri në 0.66 m), që Arta të shihet nga beli e lart
        Kuti("Vagoni_Majtas", new Vector3(-0.6f, 0.44f, 0), new Vector3(0.08f, 0.44f, 1.7f), dru);
        Kuti("Vagoni_Djathtas", new Vector3(0.6f, 0.44f, 0), new Vector3(0.08f, 0.44f, 1.7f), dru);
        Kuti("Vagoni_Para", new Vector3(0, 0.44f, 0.82f), new Vector3(1.25f, 0.44f, 0.08f), dru);
        Kuti("Vagoni_Mbrapa", new Vector3(0, 0.44f, -0.82f), new Vector3(1.25f, 0.44f, 0.08f), dru);
        // brezat prej hekuri dhe buza e artë
        foreach (float y in new[] { 0.32f, 0.56f })
            for (int s = -1; s <= 1; s += 2)
                Kuti("Vagoni_Brez", new Vector3(s * 0.645f, y, 0), new Vector3(0.02f, 0.07f, 1.72f), hekur);
        for (int s = -1; s <= 1; s += 2)
        {
            Kuti("Vagoni_Buza", new Vector3(s * 0.6f, 0.68f, 0), new Vector3(0.14f, 0.05f, 1.78f), ar);
            Kuti("Vagoni_Buza", new Vector3(0, 0.68f, s * 0.82f), new Vector3(1.33f, 0.05f, 0.14f), ar);
        }
        // rrotat
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                var r = Pjese(PrimitiveType.Cylinder, "Vagoni_Rrota", hekur);
                r.localPosition = new Vector3(sx * 0.5f, 0.15f, sz * 0.55f);
                r.localScale = new Vector3(0.3f, 0.04f, 0.3f);
                r.localRotation = Quaternion.Euler(0, 0, 90f);
                var bosht = Pjese(PrimitiveType.Cube, "Vagoni_Rrota_Kryq", ar);   // kryqi që tregon rrotullimin
                bosht.SetParent(r, false);
                bosht.localPosition = new Vector3(0, -sx * 1.05f, 0);   // në faqen e jashtme të rrotës
                bosht.localScale = new Vector3(0.9f, 0.4f, 0.12f);
                rrotat.Add(r);
            }
    }

    // IDENTITETI: disku i lashtë: disk guri që fluturon pak mbi kanal drite, me buzë ari dhe simbole që rrotullohen
    bool disk;
    Transform unaza;
    void Disku(TrackSpawner sp, Material ar)
    {
        disk = true;
        Material guri = sp != null ? (sp.carved != null ? sp.carved : sp.stone) : null;
        Material drite = sp != null && sp.glow != null ? sp.glow : ar;
        trupi = new GameObject("Disku").transform;
        trupi.SetParent(transform, false);
        var baza = Pjese(PrimitiveType.Cylinder, "Disku_Baza", guri);
        baza.localPosition = new Vector3(0f, 0.3f, 0f); baza.localScale = new Vector3(1.5f, 0.06f, 1.5f);
        var buza = Pjese(PrimitiveType.Cylinder, "Disku_Buza", ar);
        buza.localPosition = new Vector3(0f, 0.3f, 0f); buza.localScale = new Vector3(1.6f, 0.035f, 1.6f);
        var poshte = Pjese(PrimitiveType.Cylinder, "Disku_Drita", drite);
        poshte.localPosition = new Vector3(0f, 0.225f, 0f); poshte.localScale = new Vector3(1.05f, 0.02f, 1.05f);
        var qendra = Pjese(PrimitiveType.Cylinder, "Disku_Qendra", drite);
        qendra.localPosition = new Vector3(0f, 0.362f, 0f); qendra.localScale = new Vector3(0.26f, 0.006f, 0.26f);
        unaza = new GameObject("Disku_Unaza").transform;
        unaza.SetParent(trupi, false);
        unaza.localPosition = new Vector3(0f, 0.362f, 0f);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            var r = Pjese(PrimitiveType.Cube, "Disku_Simboli", drite);
            r.SetParent(unaza, false);
            r.localPosition = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.56f);
            r.localRotation = Quaternion.Euler(0f, a, 0f);
            r.localScale = i % 2 == 0 ? new Vector3(0.16f, 0.012f, 0.05f) : new Vector3(0.07f, 0.012f, 0.07f);
        }
        var lg = new GameObject("Disku_Drita");
        lg.transform.SetParent(trupi, false);
        lg.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.range = 3.5f; l.intensity = 1.6f;
        l.color = new Color(1f, 0.8f, 0.45f); l.shadows = LightShadows.None;
    }

    void LateUpdate()
    {
        if (trupi == null || player == null) return;
        if (disk)   // IDENTITETI: disku lëkundet butë lart-poshtë, anohet me Artën, simbolet rrotullohen
        {
            float v0 = player.IsDead ? 0f : player.Speed;
            float lek = Mathf.Sin(Time.time * 2.3f) * 0.035f;
            trupi.localRotation = Quaternion.Euler(-1.5f * Mathf.Clamp01(v0 / 12f), 0, -player.Prirja * 7f);
            trupi.localPosition = new Vector3(0, lek, 0);
            var md = player.animator != null ? player.animator.transform : null;
            if (md != null && md != player.transform) md.localPosition = new Vector3(0f, 0.37f + lek, 0f);
            if (unaza != null) unaza.localRotation = Quaternion.Euler(0f, Time.time * (30f + v0 * 2f), 0f);
            return;
        }
        // vagoni anohet pak bashkë me Artën dhe dridhet lehtë mbi shina
        float v = player.IsDead ? 0f : player.Speed;
        float dridhje = Mathf.Sin(Time.time * (6f + v * 0.9f)) * 0.012f * Mathf.Clamp01(v / 10f);
        trupi.localRotation = Quaternion.Euler(0, 0, -player.Prirja * 6f);
        trupi.localPosition = new Vector3(0, dridhje, 0);
        // Arta qëndron mbi dyshemenë e vagonit (jo në tokë), që të shihet mbi buzë nga beli e lart
        var model = player.animator != null ? player.animator.transform : null;
        if (model != null && model != player.transform) model.localPosition = new Vector3(0f, 0.32f + dridhje, 0f);
        rrotullimi += v * Time.deltaTime / 0.15f * Mathf.Rad2Deg;
        foreach (var r in rrotat) r.localRotation = Quaternion.Euler(rrotullimi, 0, 0) * Quaternion.Euler(0, 0, 90f);
    }

    Transform Kuti(string emri, Vector3 pos, Vector3 madhesia, Material mat)
    {
        var t = Pjese(PrimitiveType.Cube, emri, mat);
        t.localPosition = pos;
        t.localScale = madhesia;
        return t;
    }

    Transform Pjese(PrimitiveType lloji, string emri, Material mat)
    {
        var g = GameObject.CreatePrimitive(lloji);
        g.name = emri;
        DestroyImmediate(g.GetComponent<Collider>());   // menjëherë: përndryshe CharacterController përplaset me të
        g.transform.SetParent(trupi, false);
        if (mat != null) g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return g.transform;
    }
}
