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
    Material qVija, qQesja, qKartoni, qGoma, qReklama, qVerdhe, qZeze;
    // BERLLOKU: materiale më të vërteta (qese me ngjyra, kartoni i errët, shishe, kanaçe, letër, njolla)
    Material[] qQeset;
    Material qKartoniErret, qShishe, qShisheBlu, qKanace, qKanaceArgjend, qLetra, qNjolla, qKoshiMetal, qNdryshk;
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
        qVija = QM("Vija", new Color(0.92f, 0.92f, 0.88f), 0.2f);
        qQesja = QM("Qesja", new Color(0.06f, 0.06f, 0.07f), 0.75f);
        qKartoni = QM("Kartoni", new Color(0.62f, 0.47f, 0.3f), 0.05f);
        qGoma = QM("Goma", new Color(0.08f, 0.08f, 0.08f), 0.2f);
        qReklama = QM("Reklama", new Color(0.16f, 0.36f, 0.72f), 0.4f);
        qVerdhe = QM("Verdhe", new Color(0.95f, 0.78f, 0.12f), 0.3f);
        qZeze = QM("Zeze", new Color(0.05f, 0.05f, 0.05f), 0.3f);
        qQeseset();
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

    // ---------------- materialet e rrugës: asfalt, trotuar, beton (në vend të gurit të tempullit) ----------------
    void QytetiMaterialet()
    {
        QytetiPergatit();
        var asfalt = QM("Asfalti", new Color(0.2f, 0.2f, 0.22f), 0.25f);
        deck = asfalt; deckVariants = new[] { asfalt };
        carved = QM("Trotuari", new Color(0.64f, 0.63f, 0.6f), 0.1f);
        wall = qBeton; stoneDark = qBetonErret; roof = qBetonErret;
    }

    // vijat e bardha të ndërprera mes korsive
    void VijatRruges(Transform t, float z0, float z1)
    {
        for (int s = -1; s <= 1; s += 2)
            for (float z = Mathf.Ceil(z0 / 5f) * 5f + 0.5f; z < z1 - 1f; z += 5f)
                Block(t, "Vija_Rruges", new Vector3(s * laneWidth * 0.5f, 0.006f, z + 1f), new Vector3(0.14f, 0.012f, 2f), qVija, false);
    }

    // trotuari: bordurë betoni me kapak më të çelët; shtylla ndriçimi çdo ~18 m (pa shtyllat e gdhendura të tempullit)
    void TrotuariQytet(Transform t, float x, float z0, float z1)
    {
        float len = z1 - z0, zc = (z0 + z1) / 2;
        Block(t, "Bordura", new Vector3(x, 0.32f, zc), new Vector3(0.7f, 0.64f, len), carved, true);
        Block(t, "Bordura_Kapak", new Vector3(x, 0.68f, zc), new Vector3(0.9f, 0.1f, len), qBeton, false);
        Block(t, "Bordura_Buza", new Vector3(x - Mathf.Sign(x) * 0.36f, 0.02f, zc), new Vector3(0.06f, 0.04f, len), qVija, false);
        for (float z = Mathf.Ceil((z0 + 1f) / 6f) * 6f; z < z1 - 0.8f; z += 6f)
        {
            int k = Mathf.RoundToInt(z / 6f) + count * 4;
            if ((k + (x < 0 ? 0 : 1)) % 3 == 0) LlambaRruge(t, new Vector3(x, 0.74f, z));
        }
    }

    // ---------------- pengesat e qytetit: e njëjta hitbox, pamje tjetër (berllogje, kontejnerë, tabela) ----------------
    void qQeseset()
    {
        qQeset = new[]
        {
            qQesja,
            QM("Qesja_Gri", new Color(0.22f, 0.23f, 0.25f), 0.7f),
            QM("Qesja_Blu", new Color(0.1f, 0.2f, 0.42f), 0.7f),
            QM("Qesja_Bardhe", new Color(0.82f, 0.82f, 0.8f), 0.6f),
            QM("Qesja_Jeshile", new Color(0.12f, 0.26f, 0.14f), 0.65f),
        };
        qKartoniErret = QM("KartoniErret", new Color(0.44f, 0.32f, 0.2f), 0.05f);
        qShishe = QM("Shishe", new Color(0.35f, 0.62f, 0.4f), 0.9f);
        qShisheBlu = QM("ShisheBlu", new Color(0.55f, 0.72f, 0.88f), 0.9f);
        qKanace = QM("Kanace", new Color(0.75f, 0.12f, 0.1f), 0.7f, 0.6f);
        qKanaceArgjend = QM("KanaceArgjend", new Color(0.7f, 0.72f, 0.74f), 0.75f, 0.8f);
        qLetra = QM("Letra", new Color(0.9f, 0.89f, 0.84f), 0.05f);
        qNjolla = QM("Njolla", new Color(0.09f, 0.08f, 0.07f), 0.75f);
        qKoshiMetal = QM("KoshiMetal", new Color(0.42f, 0.44f, 0.45f), 0.45f, 0.5f);
        qNdryshk = QM("Ndryshk", new Color(0.35f, 0.2f, 0.1f), 0.1f);
    }

    // grup i thjeshtë (jo dekor që shtyhet larg vijave të tjera): për copat e berllokut mbi rrugë
    static Transform Nen(Transform t, string emri)
    {
        var g = new GameObject(emri).transform;
        g.SetParent(t, false);
        return g;
    }

    // ---------------- copat e berllokut (të vogla, pa collider; bashkohen sipas materialit) ----------------
    // qese mbeturinash: trup i rrumbullakët me gunga, e lidhur sipër me nyjë dhe dy "veshë"
    void Qese(Transform t, Vector3 p, float r, Material m)
    {
        var g = Nen(t, "Berllog_Qesja");
        g.localPosition = p;
        g.localRotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 360f), Random.Range(-14f, 14f));
        Prim(PrimitiveType.Sphere, g, "Qesja_Trupi", new Vector3(0f, r * 0.4f, 0f), new Vector3(r, r * 0.8f, r * 0.88f), m, false);
        Prim(PrimitiveType.Sphere, g, "Qesja_Gunga", new Vector3(r * 0.22f, r * 0.28f, r * 0.18f), new Vector3(r * 0.62f, r * 0.55f, r * 0.6f), m, false);
        Prim(PrimitiveType.Sphere, g, "Qesja_Gunga", new Vector3(-r * 0.2f, r * 0.3f, -r * 0.16f), new Vector3(r * 0.55f, r * 0.5f, r * 0.58f), m, false);
        Prim(PrimitiveType.Sphere, g, "Qesja_Qafa", new Vector3(0f, r * 0.8f, 0f), new Vector3(r * 0.24f, r * 0.2f, r * 0.24f), m, false);
        for (int s = -1; s <= 1; s += 2)
            Prim(PrimitiveType.Sphere, g, "Qesja_Veshi", new Vector3(s * r * 0.1f, r * 0.9f, 0f), new Vector3(r * 0.09f, r * 0.2f, r * 0.05f), m, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -s * 35f);
    }

    // kuti kartoni e hapur (kapakët e hapur anash), pak e shtypur
    void KutiKartoni(Transform t, Vector3 p, Vector3 s)
    {
        var g = Nen(t, "Berllog_Kartoni");
        g.localPosition = p;
        g.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
        var mat = Random.value < 0.5f ? qKartoni : qKartoniErret;
        Block(g, "Kartoni_Trupi", new Vector3(0f, s.y * 0.5f, 0f), s, mat, false);
        Block(g, "Kartoni_Shiriti", new Vector3(0f, s.y * 0.5f, -s.z * 0.5f - 0.004f), new Vector3(0.06f, s.y * 0.98f, 0.01f), qKartoniErret, false);
        for (int k = -1; k <= 1; k += 2)
        {
            var kap = Nen(g, "Kartoni_Kapaku");
            kap.localPosition = new Vector3(k * s.x * 0.5f, s.y, 0f);
            kap.localRotation = Quaternion.Euler(0f, 0f, k * -Random.Range(95f, 140f));
            Block(kap, "Kartoni_Kapaku", new Vector3(k * s.x * 0.22f, 0f, 0f), new Vector3(s.x * 0.44f, 0.015f, s.z * 0.96f), mat, false);
        }
    }

    // mbeturina të vogla përtokë: shishe plastike, kanaçe, letra të zhubrosura (lartësia < 0.12 m)
    void Mbeturina(Transform t, Vector3 p, float rreze, int sa)
    {
        for (int i = 0; i < sa; i++)
        {
            Vector3 q = p + new Vector3(Random.Range(-rreze, rreze), 0f, Random.Range(-rreze * 0.6f, rreze * 0.6f));
            float yaw = Random.Range(0f, 360f), v = Random.value;
            if (v < 0.3f)
            {
                var sh = Nen(t, "Berllog_Shishe");
                sh.localPosition = q + Vector3.up * 0.045f;
                sh.localRotation = Quaternion.Euler(0f, yaw, 90f);
                var m = Random.value < 0.5f ? qShishe : qShisheBlu;
                Prim(PrimitiveType.Cylinder, sh, "Shishe_Trupi", Vector3.zero, new Vector3(0.085f, 0.11f, 0.085f), m, false);
                Prim(PrimitiveType.Cylinder, sh, "Shishe_Qafa", new Vector3(0f, 0.15f, 0f), new Vector3(0.035f, 0.045f, 0.035f), m, false);
                Prim(PrimitiveType.Cylinder, sh, "Shishe_Kapaku", new Vector3(0f, 0.2f, 0f), new Vector3(0.038f, 0.012f, 0.038f), qKanace, false);
            }
            else if (v < 0.55f)
            {
                var k = Prim(PrimitiveType.Cylinder, t, "Berllog_Kanace", q + Vector3.up * 0.033f, new Vector3(0.066f, 0.06f, 0.066f), Random.value < 0.5f ? qKanace : qKanaceArgjend, false);
                k.transform.localRotation = Quaternion.Euler(Random.Range(70f, 90f), yaw, 0f);
            }
            else if (v < 0.85f)
            {
                var l = Prim(PrimitiveType.Sphere, t, "Berllog_Letra", q + Vector3.up * 0.04f, new Vector3(Random.Range(0.1f, 0.17f), 0.08f, Random.Range(0.1f, 0.15f)), qLetra, false);
                l.transform.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), yaw, Random.Range(-20f, 20f));
            }
            else
            {
                var f = Block(t, "Berllog_KartonShtypur", q + Vector3.up * 0.012f, new Vector3(Random.Range(0.4f, 0.7f), 0.012f, Random.Range(0.3f, 0.5f)), qKartoni, false);
                f.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }
    }

    // njollë e lagur përtokë (lëng mbeturinash)
    void Njolle(Transform t, Vector3 p, float r)
    {
        var n = Prim(PrimitiveType.Cylinder, t, "Berllog_Njolla", p + Vector3.up * 0.013f, new Vector3(r, 0.002f, r * Random.Range(0.55f, 0.85f)), qNjolla, false);
        n.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
    }

    Material QeseRastesishme()
    {
        float v = Random.value;
        return v < 0.45f ? qQeset[0] : v < 0.62f ? qQeset[1] : v < 0.78f ? qQeset[2] : v < 0.9f ? qQeset[3] : qQeset[4];
    }

    // kërce: grumbull berllogu i hedhur mbi rrugë: qese të lidhura në ngjyra të ndryshme, kuti kartoni të hapura,
    // një gomë, shishe/kanaçe/letra të shpërndara dhe njolla të lagura. Lartësia ≤ 0.7 m (sa hitbox-i i kërcimit).
    void GrumbullBerllogu(Transform t, float z)
    {
        if (qQeset == null) qQeseset();
        float w = Wd - 0.9f;
        for (float x = -w * 0.5f; x <= w * 0.5f; x += Random.Range(0.45f, 0.65f))
        {
            float zz = z + Random.Range(-0.22f, 0.22f);
            if (Random.value < 0.72f) Qese(t, new Vector3(x, 0f, zz), Random.Range(0.55f, 0.75f), QeseRastesishme());
            else KutiKartoni(t, new Vector3(x, 0f, zz), new Vector3(Random.Range(0.42f, 0.55f), Random.Range(0.32f, 0.45f), Random.Range(0.36f, 0.48f)));
        }
        // shtresa e dytë: qese të vogla sipër (deri ~0.66 m)
        for (int i = 0; i < 3; i++)
            Qese(t, new Vector3(Random.Range(-w * 0.4f, w * 0.4f), 0.34f, z + Random.Range(-0.1f, 0.1f)), Random.Range(0.34f, 0.42f), QeseRastesishme());
        if (Random.value < 0.6f)
        {
            var goma = Prim(PrimitiveType.Cylinder, t, "Berllog_Goma", new Vector3(Random.Range(-1.6f, 1.6f), 0.36f, z + 0.25f), new Vector3(0.62f, 0.1f, 0.62f), qGoma, false);
            goma.transform.localRotation = Quaternion.Euler(Random.Range(55f, 75f), Random.Range(0f, 180f), 0f);
        }
        // të shpërndara para dhe pas grumbullit, njolla poshtë tij
        Mbeturina(t, new Vector3(0f, 0f, z - 1.1f), w * 0.5f, Random.Range(6, 10));
        Mbeturina(t, new Vector3(0f, 0f, z + 1.0f), w * 0.5f, Random.Range(3, 6));
        for (int i = 0; i < 3; i++) Njolle(t, new Vector3(Random.Range(-w * 0.45f, w * 0.45f), 0f, z + Random.Range(-0.9f, 0.6f)), Random.Range(0.4f, 0.9f));
    }

    // rrëshqit: tabelë reklame e rrëzuar, e varur mes dy trotuareve
    void TabelaERrezuar(Transform t, float z)
    {
        float yaw = Random.Range(-5f, 5f);
        var tab = Block(t, "Tabela", new Vector3(0, 2.1f, z), new Vector3(Wd - 0.4f, 1.6f, 0.18f), qReklama, false);
        tab.transform.localRotation = Quaternion.Euler(0f, yaw, Random.Range(-3f, 3f));
        var vija = Block(t, "Tabela_Vija", new Vector3(0, 2.1f, z - 0.1f), new Vector3(Wd - 1.4f, 0.35f, 0.02f), qVija, false);
        vija.transform.localRotation = tab.transform.localRotation;
        Block(t, "Tabela_Korniza", new Vector3(0, 2.95f, z), new Vector3(Wd - 0.3f, 0.12f, 0.24f), qBetonErret, false).transform.localRotation = tab.transform.localRotation;
        Block(t, "Tabela_Korniza", new Vector3(0, 1.25f, z), new Vector3(Wd - 0.3f, 0.12f, 0.24f), qBetonErret, false).transform.localRotation = tab.transform.localRotation;
        for (int s = -1; s <= 1; s += 2)
            Block(t, "Tabela_Shtylla", new Vector3(s * (H + 0.25f), 1.6f, z), new Vector3(0.16f, 2.4f, 0.16f), qBetonErret, false);
    }

    // rrëshqit: barrierë punimesh, e verdhë me vija të zeza
    void BarrieraPunimesh(Transform t, float z)
    {
        var beam = Block(t, "Porta", new Vector3(0, 2.0f, z), new Vector3(Wd - 0.6f, 1.8f, 0.7f), qVerdhe, true);
        KontrolletEReja.Pengese(beam);
        Theks(t, new Vector3(0, 1.16f, z - 0.37f), new Vector3(Wd - 0.6f, 0.12f, 0.05f));
        for (float x = -(Wd - 0.6f) * 0.5f + 0.4f; x < (Wd - 0.6f) * 0.5f - 0.2f; x += 0.9f)
        {
            var v = Block(t, "Porta_Vija", new Vector3(x, 2.0f, z - 0.36f), new Vector3(0.28f, 2.0f, 0.02f), qZeze, false);
            v.transform.localRotation = Quaternion.Euler(0f, 0f, 40f);
        }
        Block(t, "Porta_Kapak", new Vector3(0, 2.98f, z), new Vector3(Wd + 0.2f, 0.16f, 0.95f), qBeton, false);
        for (int s = -1; s <= 1; s += 2)
        {
            var p = Block(t, "Porta_Shtylla", new Vector3(s * (H - 0.35f), 1.45f, z), new Vector3(0.6f, 2.9f, 0.8f), qBeton, true);
            KontrolletEReja.Pengese(p);
        }
    }

    // korsi e bllokuar: kontejner mbeturinash i gjelbër, i mbushur plot (qese mbi të)
    void Kontejner(Transform t, float x, float z)
    {
        float bw = laneWidth * 0.85f;
        var b = Block(t, "Blloku", new Vector3(x, 1.2f, z), new Vector3(bw, 2.4f, 1.2f), qKoshi, true);
        KontrolletEReja.Pengese(b);
        b.GetComponent<MeshRenderer>().enabled = false;   // hitbox-i; pamja më poshtë
        Theks(t, new Vector3(x, 2.34f, z - 0.66f), new Vector3(bw, 0.08f, 0.05f));
        if (qQeset == null) qQeseset();
        // trupi i kontejnerit: pak më i ngushtë poshtë, me brinjë metalike, ndryshk dhe njolla
        Block(t, "Kontejneri", new Vector3(x, 0.92f, z), new Vector3(bw, 1.42f, 1.2f), qKoshi, false);
        Block(t, "Kontejneri_Fundi", new Vector3(x, 0.22f, z), new Vector3(bw * 0.92f, 0.12f, 1.08f), qBetonErret, false);
        for (int i = -2; i <= 2; i++)
            Block(t, "Kontejneri_Brinja", new Vector3(x + i * bw * 0.2f, 0.92f, z - 0.61f), new Vector3(0.06f, 1.3f, 0.03f), qKoshi, false);
        for (int i = 0; i < 3; i++)
            Block(t, "Kontejneri_Ndryshk", new Vector3(x + Random.Range(-bw * 0.4f, bw * 0.4f), Random.Range(0.4f, 1.3f), z - 0.615f),
                  new Vector3(Random.Range(0.15f, 0.35f), Random.Range(0.1f, 0.3f), 0.01f), qNdryshk, false);
        Block(t, "Kontejneri_Buza", new Vector3(x, 1.65f, z), new Vector3(bw + 0.1f, 0.1f, 1.3f), qBetonErret, false);
        // kapaku plastik i zi i hapur prapa, qeset dalin jashtë
        var kap = Nen(t, "Kontejneri_Kapaku");
        kap.localPosition = new Vector3(x, 1.7f, z + 0.62f);
        kap.localRotation = Quaternion.Euler(-Random.Range(55f, 80f), 0f, 0f);
        Block(kap, "Kontejneri_Kapaku", new Vector3(0f, 0f, -0.6f), new Vector3(bw, 0.06f, 1.2f), qZeze, false);
        for (int i = 0; i < 5; i++)
            Qese(t, new Vector3(x + Random.Range(-bw * 0.32f, bw * 0.32f), 1.52f + Random.Range(0f, 0.2f), z + Random.Range(-0.3f, 0.25f)), Random.Range(0.5f, 0.68f), QeseRastesishme());
        // shtyllat e vogla dhe rrotat
        for (int s = -1; s <= 1; s += 2)
        for (int f = -1; f <= 1; f += 2)
            Prim(PrimitiveType.Cylinder, t, "Kontejneri_Rrota", new Vector3(x + s * bw * 0.38f, 0.09f, z + f * 0.42f), new Vector3(0.18f, 0.04f, 0.18f), qGoma, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        // berllok rreth tij (brenda korsisë së vet): qese përtokë, një kuti, mbeturina, njolla
        Qese(t, new Vector3(x + Random.Range(-bw * 0.3f, bw * 0.3f), 0f, z - 0.85f), Random.Range(0.5f, 0.62f), QeseRastesishme());
        if (Random.value < 0.6f) KutiKartoni(t, new Vector3(x + Random.Range(-bw * 0.3f, bw * 0.3f), 0f, z - 0.95f), new Vector3(0.45f, 0.35f, 0.4f));
        Mbeturina(t, new Vector3(x, 0f, z - 1.2f), bw * 0.4f, Random.Range(3, 6));
        Njolle(t, new Vector3(x + Random.Range(-0.3f, 0.3f), 0f, z - 0.7f), Random.Range(0.5f, 0.8f));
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
                Pallat(g, new Vector3(x, Toka, z), w, d, h, s);
                KeepBeforeTurn(t, g, s);
            }
            // makina të parkuara poshtë, buzë rrugës së qytetit
            int nm = Random.Range(0, 3);
            for (int i = 0; i < nm; i++) Makina(Group(t, "Deko_Makina"), new Vector3(s * 4.1f, Toka, Random.Range(3f, L - 3f)), Random.value < 0.5f ? 0f : 180f);
            // pemë poshtë në trotuar
            for (int i = 0; i < 2; i++)
                if (Random.value < 0.6f) Peme(Group(t, "Deko_Pema"), new Vector3(s * Random.Range(6f, 9f), Toka, Random.Range(2f, L - 2f)), Random.Range(5f, 8f));
            // kioskë ose kosh mbeturinash mbi bordurë (vetëm pamje)
            if (Random.value < 0.45f) Kosh(t, new Vector3(s * (H + 0.25f), 0.74f, Random.Range(2.5f, L - 2.5f)));
            // BERLLOKU: mbeturina të shpërndara mbi bordurë dhe letra/njolla në kanal, buzë saj (të sheshta, s'pengojnë)
            if (qQeset == null) qQeseset();
            for (int i = 0; i < 2; i++)
                if (Random.value < 0.6f) Mbeturina(t, new Vector3(s * (H + 0.25f), 0.73f, Random.Range(2f, L - 2f)), 0.28f, Random.Range(1, 3));
            if (Random.value < 0.5f) Njolle(t, new Vector3(s * (H - 0.35f), 0f, Random.Range(2f, L - 2f)), Random.Range(0.3f, 0.6f));
            if (Random.value < 0.35f)
            {
                var l = Prim(PrimitiveType.Sphere, t, "Berllog_Letra", new Vector3(s * (H - 0.3f), 0.03f, Random.Range(2f, L - 2f)), new Vector3(0.14f, 0.05f, 0.12f), qLetra, false);
                l.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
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
    void Pallat(Transform g, Vector3 baza, float w, float d, float h, int s = 1)
    {
        var fas = qFasadat[Random.Range(0, qFasadat.Length)];
        Block(g, "Pallati", baza + new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), fas, false);
        for (float y = 4.5f; y < h - 1.5f; y += 3f)
            Block(g, "Pallati_Dritaret", baza + new Vector3(0, y, 0), new Vector3(w + 0.06f, 1.2f, d + 0.06f), qXham, false);
        Block(g, "Pallati_Catia", baza + new Vector3(0, h + 0.2f, 0), new Vector3(w + 0.4f, 0.4f, d + 0.4f), qBetonErret, false);
        if (Random.value < 0.5f) Block(g, "Pallati_Antena", baza + new Vector3(w * 0.25f, h + 1.4f, 0), new Vector3(0.08f, 2.2f, 0.08f), qBetonErret, false);
        // dyqanet në katin përdhes (vitrinë + tendë me ngjyrë) në anën nga shtegu
        float fx = -s * (w * 0.5f);
        Block(g, "Pallati_Vitrina", baza + new Vector3(fx - s * 0.04f, 1.5f, 0), new Vector3(0.1f, 2.2f, d * 0.8f), qXham, false);
        var tenda = qFasadat[Random.Range(0, qFasadat.Length)];
        Block(g, "Pallati_Tenda", baza + new Vector3(fx - s * 0.6f, 2.9f, 0), new Vector3(1.2f, 0.12f, d * 0.82f), Random.value < 0.5f ? qKioska : tenda, false);
        // ballkone në anën nga shtegu
        for (float y = 4.5f; y < h - 2f; y += 3f)
            for (float z = -d * 0.3f; z <= d * 0.31f; z += d * 0.3f)
            {
                if (Random.value < 0.3f) continue;
                Block(g, "Pallati_Ballkoni", baza + new Vector3(fx - s * 0.45f, y - 0.75f, z), new Vector3(0.9f, 0.12f, 1.6f), qBeton, false);
                Block(g, "Pallati_Parmaku", baza + new Vector3(fx - s * 0.88f, y - 0.35f, z), new Vector3(0.06f, 0.7f, 1.6f), qBetonErret, false);
            }
        // kondicionerë dhe depo uji mbi çati
        for (int i = 0; i < 2; i++)
            if (Random.value < 0.6f) Block(g, "Pallati_Klima", baza + new Vector3(Random.Range(-w * 0.3f, w * 0.3f), h + 0.7f, Random.Range(-d * 0.3f, d * 0.3f)), new Vector3(1f, 0.6f, 0.8f), qBeton, false);
    }

    void Peme(Transform g, Vector3 p, float h)
    {
        Block(g, "Pema_Trungu", p + new Vector3(0, h * 0.25f, 0), new Vector3(0.35f, h * 0.5f, 0.35f), qDru, false);
        Prim(PrimitiveType.Sphere, g, "Pema_Kurora", p + new Vector3(0, h * 0.68f, 0), new Vector3(h * 0.5f, h * 0.55f, h * 0.5f), qGjethe, false);
    }

    void Kosh(Transform t, Vector3 p)
    {
        if (qQeset == null) qQeseset();
        if (Random.value < 0.6f)
        {
            // kosh rruge metalik, i rrumbullakët, në shtyllë, i mbushur plot; berllok rreth bazës
            Block(t, "Koshi_Shtylla", p + new Vector3(0, 0.3f, 0), new Vector3(0.07f, 0.6f, 0.07f), qBetonErret, false);
            Prim(PrimitiveType.Cylinder, t, "Koshi", p + new Vector3(0, 0.62f, 0), new Vector3(0.44f, 0.27f, 0.44f), qKoshiMetal, false);
            Prim(PrimitiveType.Cylinder, t, "Koshi_Buza", p + new Vector3(0, 0.9f, 0), new Vector3(0.48f, 0.02f, 0.48f), qBetonErret, false);
            Qese(t, p + new Vector3(Random.Range(-0.05f, 0.05f), 0.78f, 0f), 0.36f, QeseRastesishme());
            if (Random.value < 0.6f) Qese(t, p + new Vector3(Random.Range(-0.2f, 0.2f), 0f, Random.Range(-0.3f, 0.3f)), 0.42f, QeseRastesishme());
            Mbeturina(t, p + new Vector3(0f, 0f, 0f), 0.35f, Random.Range(1, 4));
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

    // Biblioteka Kombëtare e stilizuar (sipas përshkrimeve: grup kubesh betoni me lartësi të ndryshme, kupola të bardha
    // me madhësi të ndryshme mbi to dhe rrjetë alumini me motiv gjashtëkëndor që mbulon faqet). Mbi një shesh në lartësinë e shtegut.
    void Biblioteka(Transform g, int s, float L)
    {
        const int N = 3; const float C = 5.6f;             // 3×3 kube, secili 5.6 m
        float B = N * C;
        float x0 = s * (H + 4f), z0 = L * 0.5f - B * 0.5f, y0 = -0.8f;
        if (qBetonBibl == null) qBetonBibl = QM("BetonBibl", new Color(0.6f, 0.59f, 0.56f), 0.1f);
        // sheshi (lidhet me shtegun) dhe këmbët poshtë tij
        Block(g, "Bibl_Sheshi", new Vector3(s * (H + 2f + (B + 4f) * 0.5f), y0 - 0.3f, L * 0.5f), new Vector3(B + 8f, 0.6f, B + 6f), qBeton, false);
        Block(g, "Bibl_Kemba", new Vector3(x0 + s * B * 0.5f, y0 - 6.5f, L * 0.5f), new Vector3(B - 2f, 12f, B - 2f), qBetonErret, false);
        float[] lartesite = { 4.2f, 5.6f, 7f };
        for (int i = 0; i < N; i++)
            for (int k = 0; k < N; k++)
            {
                float h = (i == 1 && k == 1) ? 8.2f : lartesite[Random.Range(0, lartesite.Length)];
                Vector3 qendra = new Vector3(x0 + s * (i + 0.5f) * C, y0, z0 + (k + 0.5f) * C);
                Block(g, "Bibl_Kubi", qendra + Vector3.up * h * 0.5f, new Vector3(C - 0.1f, h, C - 0.1f), qBetonBibl, false);
                Block(g, "Bibl_Kubi_Buza", qendra + Vector3.up * (h + 0.1f), new Vector3(C + 0.1f, 0.2f, C + 0.1f), qBetonErret, false);
                // kupolat mbi kub: një e madhe, ose katër të vogla, ose një e mesme me katër të vockla
                float top = y0 + h + 0.2f;
                int lloji = (i == 1 && k == 1) ? 0 : Random.Range(0, 3);
                if (lloji == 0) Kupola(g, new Vector3(qendra.x, top, qendra.z), C * 0.36f);
                else if (lloji == 1)
                {
                    for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
                        Kupola(g, new Vector3(qendra.x + a * C * 0.24f, top, qendra.z + b * C * 0.24f), C * 0.17f);
                }
                else
                {
                    Kupola(g, new Vector3(qendra.x, top, qendra.z), C * 0.22f);
                    for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
                        Kupola(g, new Vector3(qendra.x + a * C * 0.36f, top, qendra.z + b * C * 0.36f), C * 0.09f);
                }
                // rrjeta vetëm në faqet e jashtme të grupit
                if (i == 0) RrjetaFaqe(g, qendra + new Vector3(-s * C * 0.5f, 0, 0), new Vector3(-s, 0, 0), C, h);
                if (i == N - 1) RrjetaFaqe(g, qendra + new Vector3(s * C * 0.5f, 0, 0), new Vector3(s, 0, 0), C, h);
                if (k == 0) RrjetaFaqe(g, qendra + new Vector3(0, 0, -C * 0.5f), Vector3.back, C, h);
                if (k == N - 1) RrjetaFaqe(g, qendra + new Vector3(0, 0, C * 0.5f), Vector3.forward, C, h);
            }
        // hyrja nga sheshi (xham i errët) dhe shkallët
        Block(g, "Bibl_Hyrja", new Vector3(x0 - s * 0.08f, y0 + 1.3f, L * 0.5f), new Vector3(0.12f, 2.6f, 4f), qXham, false);
        // drita dhe pemë në shesh, stola
        for (int i = -1; i <= 1; i += 2)
        {
            LlambaRruge(g, new Vector3(s * (H + 2.2f), y0, L * 0.5f + i * 6f));
            Peme(g, new Vector3(s * (H + 2.6f), y0, L * 0.5f + i * 9.5f), 5f);
            Block(g, "Bibl_Stoli", new Vector3(s * (H + 3f), y0 + 0.25f, L * 0.5f + i * 3f), new Vector3(0.5f, 0.5f, 1.8f), qDru, false);
        }
        KeepBeforeTurn(g.parent != null ? g.parent : g, g, s);
    }
    Material qBetonBibl;

    // kupolë e bardhë (gjysmë-sferë mbi kub) me unazë rrjete në bazë
    void Kupola(Transform g, Vector3 baza, float r)
    {
        Prim(PrimitiveType.Sphere, g, "Bibl_Kupola", baza, new Vector3(r * 2f, r * 1.75f, r * 2f), qBardhe, false);
        int n = r > 1.2f ? 10 : 6;
        float rr = r + 0.03f, hy = r * 0.22f;
        for (int a = 0; a < n; a++)
        {
            float an = a * Mathf.PI * 2f / n, an2 = (a + 1) * Mathf.PI * 2f / n;
            Vector3 p1 = baza + new Vector3(Mathf.Cos(an) * rr, hy, Mathf.Sin(an) * rr);
            Vector3 p2 = baza + new Vector3(Mathf.Cos(an2) * rr, hy, Mathf.Sin(an2) * rr);
            var seg = Block(g, "Bibl_Rrjeta", (p1 + p2) * 0.5f, new Vector3(0.06f, 0.06f, (p2 - p1).magnitude), qRrjeta, false);
            seg.transform.localRotation = Quaternion.LookRotation(p2 - p1);
        }
    }

    // rrjetë me motiv gjashtëkëndor (zigzag i dyfishtë) mbi një faqe kubi; qendra = mesi i bazës së faqes, n = drejtimi jashtë
    void RrjetaFaqe(Transform g, Vector3 qendra, Vector3 n, float gjeresi, float lart)
    {
        Vector3 tg = new Vector3(-n.z, 0f, n.x);
        Vector3 o = qendra + n * 0.12f;
        const float A = 1.1f, Bh = 0.9f;                    // hapi horizontal dhe vertikal i motivit
        int kol = Mathf.Max(1, Mathf.FloorToInt(gjeresi / A)), rre = Mathf.Max(1, Mathf.FloorToInt((lart - 0.4f) / Bh));
        float u0 = -kol * A * 0.5f;
        for (int r = 0; r < rre; r++)
        {
            float y = 0.3f + r * Bh;
            float zh = (r % 2 == 0) ? 0f : A * 0.5f;        // rreshtat e zhvendosur: gjashtëkëndësha
            for (int c = 0; c < kol; c++)
            {
                float u = u0 + c * A + zh;
                if (u + A > gjeresi * 0.5f + 0.01f) continue;
                Vector3 a = o + tg * u + Vector3.up * y;
                Vector3 m = o + tg * (u + A * 0.5f) + Vector3.up * (y + Bh * 0.5f);
                Vector3 b = o + tg * (u + A) + Vector3.up * y;
                Vector3 m2 = o + tg * (u + A * 0.5f) + Vector3.up * (y + Bh);
                Shufer(g, a, m); Shufer(g, m, b); Shufer(g, m, m2);
            }
        }
    }

    void Shufer(Transform g, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        if (d.sqrMagnitude < 1e-4f) return;
        var s = Block(g, "Bibl_Rrjeta", (a + b) * 0.5f, new Vector3(0.06f, 0.06f, d.magnitude + 0.04f), qRrjeta, false);
        s.transform.localRotation = Quaternion.LookRotation(d);
    }

    // makinë e parkuar poshtë në rrugën e qytetit (trup, kabinë, xhama, rrota)
    static readonly Color[] NgjyratMakinave = { new Color(0.75f, 0.1f, 0.1f), new Color(0.15f, 0.25f, 0.6f), new Color(0.85f, 0.85f, 0.82f), new Color(0.12f, 0.12f, 0.13f), new Color(0.55f, 0.57f, 0.6f) };
    Material[] qMakinat;
    void Makina(Transform g, Vector3 p, float yaw)
    {
        if (qMakinat == null)
        {
            qMakinat = new Material[NgjyratMakinave.Length];
            for (int i = 0; i < qMakinat.Length; i++) qMakinat[i] = QM("Makina_" + i, NgjyratMakinave[i], 0.7f, 0.3f);
        }
        var m = new GameObject("Makina").transform;
        m.SetParent(g, false); m.localPosition = p; m.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var ng = qMakinat[Random.Range(0, qMakinat.Length)];
        Block(m, "Makina_Trupi", new Vector3(0, 0.55f, 0), new Vector3(1.75f, 0.6f, 4.1f), ng, false);
        Block(m, "Makina_Kabina", new Vector3(0, 1.05f, -0.2f), new Vector3(1.55f, 0.5f, 2.2f), ng, false);
        Block(m, "Makina_Xhamat", new Vector3(0, 1.06f, -0.2f), new Vector3(1.58f, 0.38f, 2.1f), qXham, false);
        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
            Prim(PrimitiveType.Cylinder, m, "Makina_Rrota", new Vector3(a * 0.82f, 0.32f, b * 1.3f), new Vector3(0.62f, 0.12f, 0.62f), qGoma, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
    }

}
