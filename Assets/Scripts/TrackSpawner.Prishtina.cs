using UnityEngine;

// Tempulli i Humbur - bota "Prishtina" (tema.qytet): shtegu bëhet mbikalim mbi një qytet të stilizuar.
//  - poshtë: toka e qytetit, blloqe banimi me breza dritaresh në ngjyra të ndryshme, pemë
//  - anash shtegut: shtylla ndriçimi në vend të pishtarëve, kioska dhe kosha mbeturinash (vetëm dekor, pa collider)
//  - çdo ~8 segmente: Biblioteka Kombëtare e stilizuar (low-poly, e ndërtuar me kod) mbi një shesh në lartësinë e shtegut:
//    bazament katror, kupola të bardha me madhësi të ndryshme dhe rrjeta metalike rreth tyre
// Pengesat mbeten ato të zakonshme (modeli i vështirësisë PBT nuk preket). Gjithçka statike: mesh-et bashkohen sipas materialit.
public partial class TrackSpawner
{
    [System.NonSerialized] public bool qytet;   // nga tema e botës (BotaAplikuesi)
    Material qBeton, qBetonErret, qXham, qToka, qBari, qBardhe, qRrjeta, qLlamba, qKioska, qKoshi, qDru, qGjethe;
    Material[] qFasadat;
    int qBiblioteka = 3;   // segmenti i parë me bibliotekë

    void QytetiPergatit()
    {
        if (qBeton != null) return;
        qBeton = QM("Beton", new Color(0.72f, 0.72f, 0.7f), 0.1f);
        qBetonErret = QM("BetonErret", new Color(0.42f, 0.42f, 0.42f), 0.1f);
        qXham = QM("Xham", new Color(0.16f, 0.24f, 0.33f), 0.85f);
        qToka = QM("Toka", new Color(0.36f, 0.38f, 0.33f), 0.05f);
        qBari = QM("Bari", new Color(0.3f, 0.48f, 0.24f), 0.05f);
        qBardhe = QM("Biblioteka", new Color(0.94f, 0.94f, 0.91f), 0.35f);
        qRrjeta = QM("Rrjeta", new Color(0.24f, 0.26f, 0.29f), 0.6f, 0.8f);
        qKioska = QM("Kioska", new Color(0.75f, 0.18f, 0.16f), 0.3f);
        qKoshi = QM("Koshi", new Color(0.2f, 0.42f, 0.26f), 0.3f);
        qDru = QM("Trungu", new Color(0.3f, 0.22f, 0.14f), 0.1f);
        qGjethe = QM("Gjethet", new Color(0.24f, 0.45f, 0.2f), 0.1f);
        qFasadat = new[]
        {
            QM("Fasada_Krem", new Color(0.86f, 0.8f, 0.68f), 0.15f),
            QM("Fasada_Gri", new Color(0.7f, 0.73f, 0.78f), 0.15f),
            QM("Fasada_Terrakote", new Color(0.78f, 0.5f, 0.4f), 0.15f),
            QM("Fasada_Blu", new Color(0.55f, 0.66f, 0.78f), 0.15f),
        };
        var b = glow != null ? glow : gold;
        qLlamba = b != null ? new Material(b) { name = "Qyteti_Llamba" } : QM("Llamba", Color.white, 0.5f);
        if (qLlamba.HasProperty("_BaseColor")) qLlamba.SetColor("_BaseColor", new Color(1f, 0.92f, 0.75f));
        if (qLlamba.HasProperty("_EmissionColor")) qLlamba.SetColor("_EmissionColor", new Color(2.4f, 2.1f, 1.5f));
    }

    Material QM(string emri, Color c, float lemimi, float metal = 0f)
    {
        var baza = stone != null ? stone : carved;
        var m = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Qyteti_" + emri;
        foreach (var tex in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_OcclusionMap" })
            if (m.HasProperty(tex)) m.SetTexture(tex, null);
        m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP"); m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lemimi);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        return m;
    }

    // ---------------- pamja e qytetit (në vend të portave, kullave dhe natyrës) ----------------
    void Qyteti(Transform t, float L)
    {
        QytetiPergatit();
        const float Toka = QytetiTokaY;

        bool biblioteka = count >= qBiblioteka && count % 8 == qBiblioteka % 8;
        int anaBibl = biblioteka ? (keepOutSide != 0 ? -keepOutSide : (Random.value < 0.5f ? -1 : 1)) : 0;
        for (int s = -1; s <= 1; s += 2)
        {
            if (s == anaBibl) { Biblioteka(Group(t, "Deko_Biblioteka"), s, L); continue; }
            // 1-2 blloqe banimi në çdo anë
            int n = Random.value < 0.6f ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                var g = Group(t, "Deko_Pallati");
                float w = Random.Range(7f, 12f), d = Random.Range(7f, Mathf.Min(13f, L * 0.5f)), h = Random.Range(12f, 30f);
                float x = s * (H + Random.Range(8f, 14f) + w * 0.5f);
                float z = n == 1 ? L * 0.5f : (i == 0 ? L * 0.27f : L * 0.73f);
                Pallat(g, new Vector3(x, Toka, z), w, d, h);
                KeepBeforeTurn(t, g, s);
            }
            // pemë poshtë në trotuar
            for (int i = 0; i < 2; i++)
                if (Random.value < 0.6f) Peme(Group(t, "Deko_Pema"), new Vector3(s * Random.Range(6f, 9f), Toka, Random.Range(2f, L - 2f)), Random.Range(5f, 8f));
            // kioskë ose kosh mbeturinash mbi bordurë (vetëm pamje)
            if (Random.value < 0.35f) Kosh(t, new Vector3(s * (H + 0.25f), 0.84f, Random.Range(2.5f, L - 2.5f)));
        }
    }

    // toka e qytetit poshtë mbikalimit (larg pragut të rënies: GroundY - 5). E thërret Underside dhe kthesa,
    // që toka të mos ketë vrima mes pjesëve.
    const float QytetiTokaY = -12f;
    void QytetiToka(Transform t, float z0, float z1, float gjeresi = 150f)
    {
        QytetiPergatit();
        float len = z1 - z0;
        if (len < 0.1f) return;
        Block(t, "Qyteti_Toka", new Vector3(0, QytetiTokaY - 0.5f, (z0 + z1) * 0.5f), new Vector3(gjeresi, 1f, len + 0.2f), qToka, false);
        Block(t, "Qyteti_Rruga", new Vector3(0, QytetiTokaY + 0.02f, (z0 + z1) * 0.5f), new Vector3(10f, 0.04f, len + 0.2f), qBetonErret, false);
    }

    // bllok banimi: trupi, breza dritaresh çdo kat, buzë çatie dhe antenë
    void Pallat(Transform g, Vector3 baza, float w, float d, float h)
    {
        var fas = qFasadat[Random.Range(0, qFasadat.Length)];
        Block(g, "Pallati", baza + new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), fas, false);
        for (float y = 3f; y < h - 1.5f; y += 3f)
            Block(g, "Pallati_Dritaret", baza + new Vector3(0, y, 0), new Vector3(w + 0.06f, 1.2f, d + 0.06f), qXham, false);
        Block(g, "Pallati_Catia", baza + new Vector3(0, h + 0.2f, 0), new Vector3(w + 0.4f, 0.4f, d + 0.4f), qBetonErret, false);
        if (Random.value < 0.5f) Block(g, "Pallati_Antena", baza + new Vector3(w * 0.25f, h + 1.4f, 0), new Vector3(0.08f, 2.2f, 0.08f), qBetonErret, false);
    }

    void Peme(Transform g, Vector3 p, float h)
    {
        Block(g, "Pema_Trungu", p + new Vector3(0, h * 0.25f, 0), new Vector3(0.35f, h * 0.5f, 0.35f), qDru, false);
        Prim(PrimitiveType.Sphere, g, "Pema_Kurora", p + new Vector3(0, h * 0.68f, 0), new Vector3(h * 0.5f, h * 0.55f, h * 0.5f), qGjethe, false);
    }

    void Kosh(Transform t, Vector3 p)
    {
        if (Random.value < 0.5f)
        {
            Block(t, "Koshi", p + new Vector3(0, 0.35f, 0), new Vector3(0.45f, 0.7f, 0.45f), qKoshi, false);
            Block(t, "Koshi_Kapak", p + new Vector3(0, 0.73f, 0), new Vector3(0.5f, 0.06f, 0.5f), qBetonErret, false);
        }
        else
        {
            // kioskë e vogël: kuti e kuqe me tendë
            Block(t, "Kioska", p + new Vector3(0, 0.55f, 0), new Vector3(0.6f, 1.1f, 0.9f), qKioska, false);
            Block(t, "Kioska_Tenda", p + new Vector3(0, 1.15f, 0), new Vector3(0.75f, 0.08f, 1.05f), qBardhe, false);
        }
    }

    // shtyllë ndriçimi mbi bordurë (në vend të pishtarit): shtyllë, krah drejt shtegut dhe llambë që shkëlqen
    void LlambaRruge(Transform t, Vector3 p)
    {
        QytetiPergatit();
        float ana = p.x < 0 ? 1f : -1f;
        Block(t, "Llamba_Shtylla", p + new Vector3(0, 1.6f, 0), new Vector3(0.1f, 3.2f, 0.1f), qBetonErret, false);
        Block(t, "Llamba_Krahu", p + new Vector3(ana * 0.45f, 3.15f, 0), new Vector3(0.9f, 0.07f, 0.07f), qBetonErret, false);
        Block(t, "Llamba_Koka", p + new Vector3(ana * 0.85f, 3.05f, 0), new Vector3(0.35f, 0.12f, 0.22f), qLlamba, false);
    }

    // Biblioteka Kombëtare e stilizuar: shesh në lartësinë e shtegut, bazament katror i bardhë, kupola me madhësi
    // të ndryshme (një e madhe në mes, katër të mesme, të vogla anash) dhe rrjetë metalike rreth bazamentit dhe kupolave
    void Biblioteka(Transform g, int s, float L)
    {
        const float B = 16f;                       // gjerësia e bazamentit
        float x = s * (H + 4f + B * 0.5f), z = L * 0.5f, y0 = -0.8f;
        // sheshi (lidhet me shtegun) dhe këmbët poshtë tij
        Block(g, "Bibl_Sheshi", new Vector3(s * (H + 2f + (B + 4f) * 0.5f), y0 - 0.3f, z), new Vector3(B + 8f, 0.6f, B + 6f), qBeton, false);
        Block(g, "Bibl_Kemba", new Vector3(x, y0 - 6.5f, z), new Vector3(B - 2f, 12f, B - 2f), qBetonErret, false);
        // bazamenti
        Block(g, "Bibl_Bazamenti", new Vector3(x, y0 + 2f, z), new Vector3(B, 4f, B), qBardhe, false);
        Block(g, "Bibl_Hyrja", new Vector3(x - s * (B * 0.5f + 0.05f), y0 + 1.2f, z), new Vector3(0.12f, 2.4f, 4f), qXham, false);
        float top = y0 + 4f;
        // kupolat (gjysmë-sfera mbi bazament)
        void Kupole(float dx, float dz, float r)
        {
            Prim(PrimitiveType.Sphere, g, "Bibl_Kupola", new Vector3(x + dx, top, z + dz), new Vector3(r * 2f, r * 1.7f, r * 2f), qBardhe, false);
            // rrjeta rreth kupolës: tre unaza horizontale
            for (int k = 0; k < 3; k++)
            {
                float hy = r * 0.85f * (0.15f + 0.3f * k), rr = r * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(hy / (r * 0.85f), 2f))) + 0.05f;
                for (int a = 0; a < 8; a++)
                {
                    float an = a * Mathf.PI / 4f, an2 = (a + 1) * Mathf.PI / 4f;
                    Vector3 p1 = new Vector3(x + dx + Mathf.Cos(an) * rr, top + hy, z + dz + Mathf.Sin(an) * rr);
                    Vector3 p2 = new Vector3(x + dx + Mathf.Cos(an2) * rr, top + hy, z + dz + Mathf.Sin(an2) * rr);
                    var seg = Block(g, "Bibl_Rrjeta", (p1 + p2) * 0.5f, new Vector3(0.07f, 0.07f, (p2 - p1).magnitude), qRrjeta, false);
                    seg.transform.localRotation = Quaternion.LookRotation(p2 - p1);
                }
            }
        }
        Kupole(0f, 0f, 4.2f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
            Kupole(Mathf.Cos(a) * 5f, Mathf.Sin(a) * 5f, 2.4f);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f;
            Kupole(Mathf.Cos(a) * 6.2f, Mathf.Sin(a) * 6.2f, 1.4f);
        }
        // rrjeta metalike mbi faqet e bazamentit: shufra vertikale dhe horizontale
        for (int f = 0; f < 4; f++)
        {
            Vector3 n = f == 0 ? Vector3.right : f == 1 ? Vector3.left : f == 2 ? Vector3.forward : Vector3.back;
            Vector3 tg = new Vector3(-n.z, 0f, n.x);
            Vector3 qendra = new Vector3(x, y0 + 2f, z) + n * (B * 0.5f + 0.12f);
            for (float u = -B * 0.5f + 0.8f; u < B * 0.5f; u += 1.6f)
            {
                var v = Block(g, "Bibl_Rrjeta", qendra + tg * u, new Vector3(0.07f, 4f, 0.07f), qRrjeta, false);
                v.transform.localRotation = Quaternion.LookRotation(n);
            }
            for (float yy = -1.2f; yy <= 1.3f; yy += 1.2f)
            {
                var hb = Block(g, "Bibl_Rrjeta", qendra + Vector3.up * yy, new Vector3(0.07f, 0.07f, B), qRrjeta, false);
                hb.transform.localRotation = Quaternion.LookRotation(tg);
            }
        }
        // drita dhe pemë në shesh
        for (int i = -1; i <= 1; i += 2)
        {
            LlambaRruge(g, new Vector3(s * (H + 2.2f), y0, z + i * 6f));
            Peme(g, new Vector3(s * (H + 2.6f), y0, z + i * 9.5f), 5f);
        }
        KeepBeforeTurn(g.parent != null ? g.parent : g, g, s);
    }
}
