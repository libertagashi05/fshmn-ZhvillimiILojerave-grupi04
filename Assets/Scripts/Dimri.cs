using UnityEngine;

// Festa e dimrit: dekori festiv mbi shtegun e tempullit. E thërret TrackSpawner kur tema e botës ka "dimer":
//  - borë mbi bordura, mbi kapakët e shtyllave dhe grumbuj të ulët anash shtegut
//  - fenerë hekuri me xham që ndriçon, fjongo të kuqe dhe kapak bore (në vend të pishtarëve)
//  - girlanda me llamba me ngjyra mes fenerëve dhe mbi portat e mëdha
//  - dhurata dhe shkopinj karameleje mbi bordura, ishuj shkëmbi me pisha me borë anash urës
// Gjithçka është statike: TrackSpawner i bashkon mesh-et sipas materialit (pak thirrje vizatimi edhe në telefon).
// IDENTITETI (Faza 8): kur çelësi "Identiteti i ri" është PO, bota bëhet "Pylli i dimrit", pa motive festash:
//  fenerë pa fjongo, litarë me akullore në vend të girlandave, dru zjarri në vend të dhuratave,
//  grumbuj gurësh shenje (si në shtigjet e maleve) në vend të karameleve.
public static class Dimri
{
    static Material baza, bora, hekuri, xhami, kuqe, bardhe, shirit, pisha, trungu;
    static Material akulli, guri;   // IDENTITETI
    static Material[] dhurata, llamba;
    static Mesh kon;

    public static Material Bora => bora;

    // materialet krijohen një herë (mbi materialin "glow" të shtegut, që ka emetim: varianti i shader-it ekziston edhe në build)
    public static void Pergatit(TrackSpawner s)
    {
        if (bora != null) return;
        baza = s.glow != null ? s.glow : (s.gold != null ? s.gold : s.stone);
        bora = M("Bora", new Color(0.93f, 0.96f, 1f), 0.35f, new Color(0.06f, 0.08f, 0.13f));
        hekuri = M("Hekuri", new Color(0.07f, 0.075f, 0.09f), 0.55f, Color.black, 0.7f);
        xhami = M("Xhami", new Color(1f, 0.86f, 0.55f), 0.9f, new Color(3.2f, 2.1f, 0.9f));
        kuqe = M("Kuqe", new Color(0.78f, 0.04f, 0.05f), 0.6f, new Color(0.18f, 0f, 0f));
        bardhe = M("Bardhe", new Color(0.97f, 0.96f, 0.94f), 0.6f, new Color(0.08f, 0.08f, 0.08f));
        shirit = M("Shirit", new Color(1f, 0.8f, 0.3f), 0.75f, new Color(0.35f, 0.25f, 0.05f), 0.6f);
        pisha = M("Pisha", new Color(0.05f, 0.2f, 0.13f), 0.2f, Color.black);
        trungu = M("Trungu", new Color(0.22f, 0.14f, 0.08f), 0.2f, Color.black);
        akulli = M("Akulli", new Color(0.72f, 0.88f, 1f), 0.92f, new Color(0.25f, 0.45f, 0.7f));
        guri = M("Guri", new Color(0.42f, 0.42f, 0.44f), 0.15f, new Color(0.02f, 0.02f, 0.025f));
        dhurata = new[]
        {
            M("Dhurata_Kuqe", new Color(0.75f, 0.06f, 0.08f), 0.5f, new Color(0.08f, 0f, 0f)),
            M("Dhurata_Gjelber", new Color(0.05f, 0.5f, 0.2f), 0.5f, new Color(0f, 0.06f, 0.02f)),
            M("Dhurata_Kalter", new Color(0.12f, 0.3f, 0.85f), 0.5f, new Color(0f, 0.03f, 0.1f)),
            M("Dhurata_Vjollce", new Color(0.5f, 0.15f, 0.7f), 0.5f, new Color(0.05f, 0f, 0.08f)),
            M("Dhurata_Bardhe", new Color(0.92f, 0.92f, 0.95f), 0.5f, Color.black),
        };
        llamba = new[]
        {
            M("Llamba_Kuqe", new Color(1f, 0.2f, 0.15f), 0.8f, new Color(3f, 0.3f, 0.2f)),
            M("Llamba_Gjelber", new Color(0.2f, 1f, 0.35f), 0.8f, new Color(0.3f, 2.6f, 0.5f)),
            M("Llamba_Ari", new Color(1f, 0.8f, 0.3f), 0.8f, new Color(3f, 2.1f, 0.5f)),
            M("Llamba_Kalter", new Color(0.3f, 0.55f, 1f), 0.8f, new Color(0.4f, 0.9f, 3.2f)),
        };
    }

    static Material M(string emri, Color c, float lemimi, Color emetimi, float metal = 0f)
    {
        var m = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Dimri_" + emri;
        foreach (var tex in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_OcclusionMap" })
            if (m.HasProperty(tex)) m.SetTexture(tex, null);
        m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP");
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lemimi);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emetimi);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // ---------------- primitivët ----------------
    static Transform P(PrimitiveType tipi, Transform prind, string emri, Vector3 pos, Vector3 shkalla, Material m, Quaternion? rot = null)
    {
        var g = GameObject.CreatePrimitive(tipi);
        g.name = emri;
        Object.Destroy(g.GetComponent<Collider>());
        var t = g.transform;
        t.SetParent(prind, false);
        t.localPosition = pos;
        t.localRotation = rot ?? Quaternion.identity;
        t.localScale = shkalla;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        return t;
    }
    static Transform Kuti(Transform p, string n, Vector3 pos, Vector3 sh, Material m, Quaternion? rot = null) => P(PrimitiveType.Cube, p, n, pos, sh, m, rot);
    static Transform Sfere(Transform p, string n, Vector3 pos, Vector3 sh, Material m, Quaternion? rot = null) => P(PrimitiveType.Sphere, p, n, pos, sh, m, rot);
    // cilindri i Unity-t ka lartësi 2: "gjat" është gjatësia e vërtetë
    static Transform Cilinder(Transform p, string n, Vector3 pos, float trash, float gjat, Material m, Quaternion? rot = null)
        => P(PrimitiveType.Cylinder, p, n, pos, new Vector3(trash, gjat * 0.5f, trash), m, rot);

    // copë e drejtë nga a te b (tel, degë)
    static void Segment(Transform p, string n, Vector3 a, Vector3 b, float trash, Material m)
    {
        Vector3 d = b - a;
        if (d.sqrMagnitude < 1e-6f) return;
        Kuti(p, n, (a + b) * 0.5f, new Vector3(trash, trash, d.magnitude + trash * 0.5f), m, Quaternion.LookRotation(d));
    }

    // kon me bazë (rrezja 0.5 në y = 0, maja në y = 1), për pishat
    static Mesh Kon()
    {
        if (kon != null) return kon;
        const int n = 14;
        var v = new Vector3[n * 2 + 2];
        var tr = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            v[i] = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            v[n + i] = v[i];
        }
        v[2 * n] = new Vector3(0f, 1f, 0f);
        v[2 * n + 1] = Vector3.zero;
        for (int i = 0, k = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            tr[k++] = i; tr[k++] = 2 * n; tr[k++] = j;                  // anët
            tr[k++] = n + j; tr[k++] = 2 * n + 1; tr[k++] = n + i;      // baza
        }
        kon = new Mesh { name = "Dimri_Kon", vertices = v, triangles = tr };
        kon.RecalculateNormals();
        kon.RecalculateBounds();
        return kon;
    }

    static void Kon(Transform p, string n, Vector3 pos, Vector3 sh, Material m, Quaternion? rot = null)
    {
        var g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot ?? Quaternion.identity;
        g.transform.localScale = sh;
        g.AddComponent<MeshFilter>().sharedMesh = Kon();
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    // ---------------- bora ----------------
    // shtresë bore mbi kapakun e bordurës + grumbuj të butë
    public static void BoraBordure(Transform t, float x, float z0, float z1)
    {
        float len = z1 - z0, zc = (z0 + z1) * 0.5f;
        if (len < 0.3f) return;
        Kuti(t, "Bora_Bordure", new Vector3(x, 0.8f, zc), new Vector3(0.9f, 0.07f, len), bora);
        for (float z = z0 + Random.Range(0.4f, 1.8f); z < z1 - 0.8f; z += Random.Range(1.8f, 3.4f))
            Sfere(t, "Bora_Grumbull", new Vector3(x + Random.Range(-0.12f, 0.12f), 0.83f, z),
                  new Vector3(Random.Range(0.6f, 0.92f), Random.Range(0.12f, 0.22f), Random.Range(1.2f, 2.4f)), bora);
    }

    // grumbuj të ulët bore në të dy skajet e shtegut (si dëbora e shtyrë anash)
    public static void BoraShtegu(Transform t, float H, float z0, float z1)
    {
        for (int s = -1; s <= 1; s += 2)
            for (float z = z0 + Random.Range(0f, 1.4f); z < z1 - 0.8f; z += Random.Range(1.3f, 2.6f))
                Sfere(t, "Bora_Shtegu", new Vector3(s * (H - Random.Range(0.1f, 0.28f)), 0f, z),
                      new Vector3(Random.Range(0.5f, 0.95f), Random.Range(0.08f, 0.16f), Random.Range(1.6f, 3.2f)), bora);
    }

    // kapak bore mbi shtyllat e bordurës
    public static void KapakBore(Transform t, Vector3 pos) => Sfere(t, "Bora_Kapak", pos, new Vector3(0.8f, 0.16f, 0.8f), bora);

    // ---------------- feneri ----------------
    public static void Fener(Transform t, Vector3 pos, float fuqia)
    {
        var root = new GameObject("Feneri").transform;
        root.SetParent(t, false);
        root.localPosition = pos;
        Kuti(root, "Feneri_Baza", new Vector3(0f, 0.09f, 0f), new Vector3(0.34f, 0.18f, 0.34f), hekuri);
        Cilinder(root, "Feneri_Shtylla", new Vector3(0f, 1.15f, 0f), 0.12f, 2.1f, hekuri);
        Kuti(root, "Feneri_Kapak_Poshte", new Vector3(0f, 2.24f, 0f), new Vector3(0.5f, 0.07f, 0.5f), hekuri);
        Kuti(root, "Feneri_Xhami", new Vector3(0f, 2.52f, 0f), new Vector3(0.36f, 0.5f, 0.36f), xhami);
        for (int i = 0; i < 4; i++)
        {
            float cx = (i % 2 == 0 ? -1f : 1f) * 0.2f, cz = (i < 2 ? -1f : 1f) * 0.2f;
            Kuti(root, "Feneri_Korniza", new Vector3(cx, 2.52f, cz), new Vector3(0.05f, 0.52f, 0.05f), hekuri);
        }
        Kuti(root, "Feneri_Kapak", new Vector3(0f, 2.8f, 0f), new Vector3(0.58f, 0.07f, 0.58f), hekuri);
        Kuti(root, "Feneri_Maja", new Vector3(0f, 2.9f, 0f), new Vector3(0.32f, 0.16f, 0.32f), hekuri, Quaternion.Euler(0f, 45f, 0f));
        Sfere(root, "Feneri_Bora", new Vector3(0f, 2.88f, 0f), new Vector3(0.66f, 0.13f, 0.66f), bora);
        if (!Identiteti.On) Fjongo(root, new Vector3(0f, 1.92f, -0.08f), 1f);   // IDENTITETI: pa fjongo

        var lg = new GameObject("Drita");
        lg.transform.SetParent(root, false);
        lg.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.range = 9.5f; l.intensity = 3.2f * fuqia;
        l.color = new Color(1f, 0.74f, 0.42f);
        l.shadows = LightShadows.None;
        root.gameObject.AddComponent<Feneri>().drita = l;
    }

    // fjongo e kuqe: dy laqe, nyja dhe dy bishta (përballë kamerës, -z)
    public static void Fjongo(Transform p, Vector3 pos, float sh)
    {
        var g = new GameObject("Fjongo").transform;
        g.SetParent(p, false);
        g.localPosition = pos;
        g.localScale = Vector3.one * sh;
        Sfere(g, "Fjongo_Nyja", new Vector3(0f, 0f, -0.1f), new Vector3(0.14f, 0.14f, 0.1f), kuqe);
        Sfere(g, "Fjongo_Laku", new Vector3(-0.17f, 0.05f, -0.1f), new Vector3(0.3f, 0.19f, 0.08f), kuqe, Quaternion.Euler(0f, 0f, 20f));
        Sfere(g, "Fjongo_Laku", new Vector3(0.17f, 0.05f, -0.1f), new Vector3(0.3f, 0.19f, 0.08f), kuqe, Quaternion.Euler(0f, 0f, -20f));
        Kuti(g, "Fjongo_Bishti", new Vector3(-0.08f, -0.2f, -0.1f), new Vector3(0.07f, 0.32f, 0.02f), kuqe, Quaternion.Euler(0f, 0f, -18f));
        Kuti(g, "Fjongo_Bishti", new Vector3(0.08f, -0.2f, -0.1f), new Vector3(0.07f, 0.32f, 0.02f), kuqe, Quaternion.Euler(0f, 0f, 18f));
    }

    // ---------------- girlanda ----------------
    // degë e gjelbër që varet nga a te b, me llamba me ngjyra
    public static void Girlanda(Transform t, Vector3 a, Vector3 b, float varja, int n)
    {
        if (Identiteti.On) { LitarAkulli(t, a, b, varja, n); return; }   // IDENTITETI
        var g = new GameObject("Girlanda").transform;
        g.SetParent(t, false);
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float k = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, k) + Vector3.down * (varja * 4f * k * (1f - k));
            Segment(g, "Girlanda_Dega", prev, p, 0.11f, pisha);
            if (i < n) Sfere(g, "Girlanda_Llamba", p + Vector3.down * 0.1f, new Vector3(0.13f, 0.17f, 0.13f), llamba[(i + Random.Range(0, 2)) % llamba.Length]);
            prev = p;
        }
    }

    // porta e madhe e tempullit: girlandë e varur mes kullave (mbi kokën e Artës edhe kur kërcen) dhe fjongo mbi to
    public static void Porta(Transform g, float H, float lart, float z)
    {
        bool harku = lart < 5f;
        // porta me hark: girlanda lart nën hark, që kamera të kalojë poshtë saj (jo nëpër llamba)
        float y = lart + (harku ? 1.25f : -0.3f), varja = harku ? 0.3f : 1.1f;
        Girlanda(g, new Vector3(-(H + 0.45f), y, z - 0.85f), new Vector3(H + 0.45f, y, z - 0.85f), varja, 18);
        if (Identiteti.On) return;   // IDENTITETI: pa fjongo mbi portë
        Fjongo(g, new Vector3(-(H + 1.1f), lart - 0.6f, z - 0.78f), 1.7f);
        Fjongo(g, new Vector3(H + 1.1f, lart - 0.6f, z - 0.78f), 1.7f);
    }

    // IDENTITETI: litar i varur me akullore (në vend të girlandës me llamba)
    static void LitarAkulli(Transform t, Vector3 a, Vector3 b, float varja, int n)
    {
        var g = new GameObject("Litari_Akullit").transform;
        g.SetParent(t, false);
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float k = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, k) + Vector3.down * (varja * 4f * k * (1f - k));
            Segment(g, "Litari_Pjese", prev, p, 0.06f, trungu);
            if (i < n)
            {
                float gjat = Random.Range(0.18f, 0.5f);
                Kon(g, "Akullorja", p + Vector3.down * 0.02f, new Vector3(0.1f, gjat, 0.1f), akulli, Quaternion.Euler(180f, 0f, 0f));   // e kthyer: maja poshtë
            }
            prev = p;
        }
    }

    // IDENTITETI: dru zjarri të grumbulluara (në vend të dhuratave)
    static void Dru(Transform t, Vector3 pos, float madh)
    {
        var g = new GameObject("Drute").transform;
        g.SetParent(t, false);
        g.localPosition = pos;
        g.localRotation = Quaternion.Euler(0f, Random.Range(-15f, 15f), 0f);
        float r = madh * 0.26f, gjat = madh * 2.1f;
        int poshte = 3;
        for (int rr = 0; rr < 3; rr++)
            for (int i = 0; i < poshte - rr; i++)
            {
                float x = (i - (poshte - rr - 1) * 0.5f) * r * 1.95f;
                Cilinder(g, "Druri", new Vector3(x, r + rr * r * 1.7f, 0f), r * 2f, gjat * Random.Range(0.9f, 1.05f), trungu, Quaternion.Euler(90f, 0f, 0f));
            }
        Kuti(g, "Drute_Bora", new Vector3(0f, r * 4.5f, 0f), new Vector3(r * 2.4f, r * 0.35f, gjat * 0.9f), bora);
    }

    // IDENTITETI: grumbull gurësh shenje: gurë të sheshtë njëri mbi tjetrin (shenjë shtegu në male), me pak borë në majë
    static void Murane(Transform t, Vector3 pos, float lart)
    {
        var g = new GameObject("Murana").transform;
        g.SetParent(t, false);
        g.localPosition = pos;
        int n = Random.Range(4, 7);
        float y = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = 1f - i / (float)(n + 1);
            float w = 0.55f * k + 0.12f, h = lart / n * Random.Range(0.85f, 1.1f);
            Sfere(g, "Murana_Guri", new Vector3(Random.Range(-0.04f, 0.04f), y + h * 0.5f, Random.Range(-0.04f, 0.04f)),
                  new Vector3(w * Random.Range(0.9f, 1.15f), h, w * Random.Range(0.85f, 1.1f)), guri, Quaternion.Euler(0f, Random.Range(0f, 180f), Random.Range(-6f, 6f)));
            y += h * 0.82f;
        }
        Sfere(g, "Murana_Bora", new Vector3(0f, y + 0.02f, 0f), new Vector3(0.22f, 0.08f, 0.22f), bora);
    }

    // ---------------- dhurata dhe karamele ----------------
    public static void Dhurate(Transform t, Vector3 pos, float madh, float rotY)
    {
        var g = new GameObject("Dhurata").transform;
        g.SetParent(t, false);
        g.localPosition = pos;
        g.localRotation = Quaternion.Euler(0f, rotY, 0f);
        var m = dhurata[Random.Range(0, dhurata.Length)];
        float h = madh * Random.Range(0.8f, 1.25f);
        Kuti(g, "Dhurata_Kutia", new Vector3(0f, h * 0.5f, 0f), new Vector3(madh, h, madh), m);
        Kuti(g, "Dhurata_Shirit", new Vector3(0f, h * 0.5f, 0f), new Vector3(madh * 1.03f, h * 1.02f, madh * 0.18f), shirit);
        Kuti(g, "Dhurata_Shirit", new Vector3(0f, h * 0.5f, 0f), new Vector3(madh * 0.18f, h * 1.02f, madh * 1.03f), shirit);
        Sfere(g, "Dhurata_Laku", new Vector3(-madh * 0.14f, h + 0.03f, 0f), new Vector3(madh * 0.3f, madh * 0.17f, madh * 0.12f), shirit, Quaternion.Euler(0f, 0f, 25f));
        Sfere(g, "Dhurata_Laku", new Vector3(madh * 0.14f, h + 0.03f, 0f), new Vector3(madh * 0.3f, madh * 0.17f, madh * 0.12f), shirit, Quaternion.Euler(0f, 0f, -25f));
    }

    // grumbull dhuratash (2-3 kuti, njëra mbi tjetrën ose pranë)
    public static void Dhurata(Transform t, Vector3 pos, float madh)
    {
        if (Identiteti.On) { Dru(t, pos, madh); return; }   // IDENTITETI
        Dhurate(t, pos, madh, Random.Range(-25f, 25f));
        if (Random.value < 0.6f) Dhurate(t, pos + new Vector3(0f, 0f, madh * 1.05f), madh * 0.75f, Random.Range(-30f, 30f));
        if (Random.value < 0.4f) Dhurate(t, pos + new Vector3(0f, madh * 0.95f, 0f), madh * 0.55f, Random.Range(-40f, 40f));
    }

    // shkop karameleje me vija të kuqe e të bardha dhe grep në majë
    public static void Karamele(Transform t, Vector3 pos, float lart, float rotY)
    {
        if (Identiteti.On) { Murane(t, pos, lart * 0.8f); return; }   // IDENTITETI
        var g = new GameObject("Karamelja").transform;
        g.SetParent(t, false);
        g.localPosition = pos;
        g.localRotation = Quaternion.Euler(0f, rotY, 0f);
        int n = Mathf.Max(3, Mathf.RoundToInt(lart / 0.2f));
        float seg = lart / n;
        for (int i = 0; i < n; i++)
            Cilinder(g, "Karamelja_Pjese", new Vector3(0f, seg * (i + 0.5f), 0f), 0.16f, seg * 1.02f, i % 2 == 0 ? kuqe : bardhe);
        const float r = 0.24f;
        const int m = 7;
        var c = new Vector3(r, lart, 0f);
        for (int i = 0; i < m; i++)
        {
            float a = Mathf.PI * (i + 0.5f) / m;
            var p = c + new Vector3(-Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            var tg = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
            Cilinder(g, "Karamelja_Grepi", p, 0.16f, Mathf.PI * r / m * 1.15f, (n + i) % 2 == 0 ? kuqe : bardhe, Quaternion.FromToRotation(Vector3.up, tg));
        }
    }

    // ---------------- pishat ----------------
    // pishë me tri kate gjelbërimi dhe borë mbi secilin
    public static void Pishe(Transform t, Vector3 pos, float lart)
    {
        var g = new GameObject("Pisha").transform;
        g.SetParent(t, false);
        g.localPosition = pos;
        Cilinder(g, "Pisha_Trungu", new Vector3(0f, lart * 0.12f, 0f), lart * 0.08f, lart * 0.24f, trungu);
        for (int i = 0; i < 3; i++)
        {
            float y = lart * (0.16f + i * 0.24f), w = lart * (0.62f - i * 0.15f), h = lart * (0.42f - i * 0.04f);
            Kon(g, "Pisha_Kati", new Vector3(0f, y, 0f), new Vector3(w, h, w), pisha);
            Kon(g, "Pisha_Bora", new Vector3(0f, y + h * 0.42f, 0f), new Vector3(w * 0.62f, h * 0.6f, w * 0.62f), bora);
        }
    }

    // ishull shkëmbi me borë dhe 1-3 pisha (anash urës, mbi detin e reve)
    public static void Ishull(Transform g, Vector3 pos, Material shkembi)
    {
        float r = Random.Range(2.2f, 3.6f);
        Sfere(g, "Ishulli_Shkembi", pos + new Vector3(0f, -r * 0.55f, 0f), new Vector3(r * 2f, r * 1.6f, r * 2f), shkembi);
        Sfere(g, "Ishulli_Bora", pos + new Vector3(0f, 0.05f, 0f), new Vector3(r * 1.85f, 0.45f, r * 1.85f), bora);
        int n = Random.Range(1, 4);
        for (int i = 0; i < n; i++)
        {
            var o = Random.insideUnitCircle * r * 0.55f;
            Pishe(g, pos + new Vector3(o.x, 0.1f, o.y), Random.Range(3.2f, 5.6f));
        }
        if (Random.value < 0.5f) Dhurata(g, pos + new Vector3(Random.Range(-0.6f, 0.6f), 0.15f, -r * 0.4f), 0.55f);
    }
}
