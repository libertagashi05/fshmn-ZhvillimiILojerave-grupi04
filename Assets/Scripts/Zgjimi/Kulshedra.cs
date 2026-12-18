using UnityEngine;

// Tempulli i Humbur - Faza 4 e zgjimit: Kulshedra (çelësi Kulshedra; del vetëm kur TempulliZgjohet arrin shkallën 2).
//  - Fluturon pas Artës duke ndjekur gjurmën e saj (edhe nëpër kthesa). Me çdo pengim afrohet menjëherë;
//    pa pengime largohet ngadalë. Dy pengime brenda "kulshedraKohaKapjes" = të kap (animacioni i kapjes + CM_Vdekja).
//  - Sa më afër, aq më fort gërhet dhe aq më të kuqe skajet e ekranit; hija e saj zvarritet pas Artës.
//  - Zjarri në korsi: rreth i kuq/portokalli që pulson në korsinë e Artës ≥ 1 s (+ fëshfërimë), pastaj korsia digjet
//    (pengesë e lartë: duhet ndërruar korsia). Kalon nga ZgjimiNgjarjet.Rezervo, që të mos përputhet me ngjarjet e tjera.
// Modeli është placeholder (sfera + kuba). Gjithçka krijohet një herë; pa alokime në çdo frame.
public class Kulshedra : MonoBehaviour
{
    public static Kulshedra I { get; private set; }
    public PlayerController player;

    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Kulshedra);
    // BOTËT: Dragoi (dhe boss-i i tij) del vetëm në Vullkan
    public static bool NeKeteBote => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Bota_Vullkani";
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    // a është Kulshedra në ndjekje (PlayerController e pyet për pengimin e dytë)
    public static bool Aktive => I != null && I.ndjek && !I.largohet && !I.NeBoss;
    public static float DritarjaKapjes(float pa) => Aktive ? C.kulshedraKohaKapjes : pa;
    public static string Arsyeja(string pa) => Aktive ? "u pengua dy herë – të kapi Dragoi"   /* emri në lojë: Dragoi */ : pa;
    // Faza 6: gjatë boss-it Kulshedra fluturon përpara (s'ndjek nga pas)
    [System.NonSerialized] public bool NeBoss;
    // sa afër është (0 = larg, 1 = gati të kap); për HUD-in, zërin dhe testet
    public float Afersia { get; private set; }
    public static int NrZjarre, NrShfaqje;   // për testet

    // ---------------- gjurma (unazë, pa alokime) ----------------
    const int N = 240;
    readonly Vector3[] gjP = new Vector3[N];
    readonly float[] gjD = new float[N];
    int gjKoka = -1, gjSa;

    bool ndjek, largohet, gati;
    float gap = 45f, perm;           // perm: afrimi i përhershëm nga pengimet
    float pengimiFundit = -100f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { I = null; NrZjarre = 0; NrShfaqje = 0; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<Kulshedra>().player = p;
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.Kulshedra);
    }

    void Awake() { I = this; useGUILayout = false; }
    void Start() { if (player != null) player.OnEvent += Ngjarja; }
    void OnDestroy()
    {
        if (I == this) I = null;
        if (player != null) player.OnEvent -= Ngjarja;
    }

    void Ngjarja(string e)
    {
        if (e != "stumble" || !Aktive) return;
        perm = Mathf.Min(perm + C.kulshedraAfrimiPerPengim, Mathf.Max(0f, C.kulshedraLarg - C.kulshedraAfer - 3f));
        pengimiFundit = Time.time;
        Luaj(klipUlerima, 0.9f);
    }

    void Update()
    {
        if (!On || player == null) { if (ndjek) Fshih(); return; }
        bool luan = GameManager.Instance == null || GameManager.Instance.Playing;
        if (!luan && !player.IsDead) return;
        Gjurma();

        bool duhet = NeKeteBote && TempulliZgjohet.On && (TempulliZgjohet.Shkalla >= 2 || NeBoss) && (NeBoss || Time.time >= trembDeri);   // HARKU: i trembur largohet
        if (duhet && (!ndjek || largohet) && !player.IsDead) Shfaq();
        else if (!duhet && ndjek && !largohet) largohet = true;   // cikli rifilloi ose boss-i: largohet
        if (!ndjek) return;

        float dt = Time.deltaTime;
        // largësia: pas pengimit vjen menjëherë afër, pastaj largohet ngadalë
        float pas = Time.time - pengimiFundit;
        float afrimi = 1f - Mathf.Clamp01(pas / Mathf.Max(0.5f, C.kulshedraKohaKapjes));
        if (pas > 1f) perm = Mathf.MoveTowards(perm, 0f, C.kulshedraLargimi * dt);
        float synimi = Mathf.Lerp(C.kulshedraLarg - perm, C.kulshedraAfer, afrimi);
        bool kapi = player.IsDead && player.DeathReason.Contains("Dragoi");
        if (kapi) synimi = 0.6f;
        else if (player.IsDead) synimi = Mathf.Min(gap, 5f);
        if (largohet) synimi = 60f;
        gap = Mathf.MoveTowards(gap, synimi, dt * (synimi < gap ? (kapi ? 30f : 12f) : 2.5f));
        if (largohet && gap >= 59f) { Fshih(); return; }
        Afersia = Mathf.InverseLerp(C.kulshedraLarg + 4f, C.kulshedraAfer, gap);

        // boss-i: kalon butë përpara Artës dhe kthehet pas kur mbaron
        // DUKSHMËRIA: kamera shikon përpara, ndaj Dragoi që ndiqte nga pas s'shihej kurrë. Tani fluturon sipër dhe para Artës
        // (hyn duke kaluar mbi kokën e saj), sa më afër aq më poshtë; kthehet pas vetëm kur largohet ose kur të kap.
        bool para = !player.IsDead && !largohet;
        paraK = Mathf.MoveTowards(paraK, para ? 1f : 0f, dt / 1.6f);
        if (NeBoss) { perm = 0f; gap = Mathf.Max(gap, C.kulshedraLarg); }
        if (NeBoss && paraK > 0f) Afersia = Mathf.Min(Afersia, 1f - paraK);
        Pergatit();
        Trupi(kapi);
        Zjarri_Perditeso();
        if (zeriLoop != null)
        {
            zeriLoop.volume = SoundFX.Muted ? 0f : C.kulshedraZeri * (0.15f + 0.85f * Afersia * Afersia);
            zeriLoop.pitch = 0.9f + 0.25f * Afersia;
        }
        if (!player.IsDead && luan && !largohet && !NeBoss && Time.time >= zjarriTjeter) Zjarri_Nis();
    }

    void Gjurma()
    {
        if (player.IsDead) return;
        float d = player.Distance;
        if (gjKoka >= 0 && d - gjD[gjKoka] < 0.4f && d >= gjD[gjKoka]) return;
        if (gjKoka >= 0 && d < gjD[gjKoka]) gjSa = 0;   // distanca u rinis (botë e re): gjurma e vjetër s'vlen
        gjKoka = (gjKoka + 1) % N;
        gjP[gjKoka] = player.transform.position; gjD[gjKoka] = d;
        if (gjSa < N) gjSa++;
    }

    // pika e gjurmës në distancën d (nëse s'ka aq gjurmë, vazhdon drejt pas)
    Vector3 PikaNe(float d)
    {
        if (gjSa == 0) return player.transform.position - player.Forward * (player.Distance - d);
        int i = gjKoka;
        for (int k = 0; k < gjSa - 1; k++)
        {
            int j = (i - 1 + N) % N;
            if (gjD[j] <= d)
            {
                float t = Mathf.InverseLerp(gjD[j], gjD[i], d);
                return Vector3.Lerp(gjP[j], gjP[i], t);
            }
            i = j;
        }
        // më e vjetër se gjurma: vazhdo nga pika e fundit në drejtim të saj
        int n = (i + 1) % N;
        Vector3 dr = gjSa > 1 ? (gjP[n] - gjP[i]).normalized : player.Forward;
        return gjP[i] - dr * (gjD[i] - d);
    }

    void Shfaq()
    {
        Pergatit();
        // sapo erdhi nga portali (shkalla 2 vazhdon): Dragoi duket menjëherë pas Artës, jo 45 m larg
        if (!ndjek) gap = player.Distance < 40f ? C.kulshedraLarg + 2f : 45f;
        ndjek = true; largohet = false; perm = 0f;
        trupi.gameObject.SetActive(true);
        hija.gameObject.SetActive(true);
        zjarriTjeter = Time.time + Random.Range(5f, 8f);
        if (zeriLoop != null && !zeriLoop.isPlaying) zeriLoop.Play();
        Luaj(klipUlerima, 1f);
        NrShfaqje++;
    }

    void Fshih()
    {
        ndjek = false; largohet = false; Afersia = 0f;
        if (trupi != null) trupi.gameObject.SetActive(false);
        if (hija != null) hija.gameObject.SetActive(false);
        if (zeriLoop != null) zeriLoop.Stop();
        Zjarri_Fshih();
    }

    // =====================================================================
    // Modeli (placeholder) dhe lëvizja
    // =====================================================================
    const int NrSeg = 14;
    const float Shk = 1.6f;   // DUKSHMËRIA: Dragoi 60% më i madh (shihej shumë i vogël nga kamera)
    Transform[] krahet;
    Transform trupi, koka, hija;
    readonly Transform[] seg = new Transform[NrSeg];
    Renderer[] syte;
    Material matLekura, matBarku, matSyte, matSyteNdezur, matHija, matShenja;
    ParticleSystem flaka;
    AudioSource zeri, zeriLoop;
    static AudioClip klipUlerima, klipGerhitja, klipFeshfer, klipFlaka;

    void Pergatit()
    {
        if (gati) return;
        gati = true;
        var sp = TrackSpawner.Instance;
        var baza = sp != null && sp.stoneDark != null ? sp.stoneDark : null;
        matLekura = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Ngjyra(matLekura, new Color(0.22f, 0.07f, 0.06f));
        matBarku = new Material(matLekura); Ngjyra(matBarku, new Color(0.55f, 0.3f, 0.12f));
        matSyte = TheksMaterial(new Color(1.2f, 0.35f, 0.05f));
        matSyteNdezur = TheksMaterial(new Color(4f, 1.2f, 0.2f));
        matHija = TheksMaterial(new Color(0.015f, 0.01f, 0.01f));
        matShenja = TheksMaterial(new Color(3f, 0.6f, 0.08f));

        trupi = new GameObject("Zgjimi_Kulshedra").transform;
        for (int i = 0; i < NrSeg; i++)
        {
            float k = i / (float)(NrSeg - 1);
            seg[i] = new GameObject("Seg" + i).transform;
            seg[i].SetParent(trupi, false);
            float r = Mathf.Lerp(1.25f, 0.35f, k);
            Pjese(seg[i], PrimitiveType.Sphere, Vector3.zero, new Vector3(r, r * 0.9f, r * 1.3f), matLekura);
            Pjese(seg[i], PrimitiveType.Sphere, new Vector3(0, -r * 0.22f, 0), new Vector3(r * 0.8f, r * 0.55f, r * 1.2f), matBarku);
            if (i % 2 == 0 && i < NrSeg - 2)   // kreshtat në shpinë
                Pjese(seg[i], PrimitiveType.Cube, new Vector3(0, r * 0.5f, 0), new Vector3(0.08f, r * 0.55f, r * 0.6f), matLekura).transform.localRotation = Quaternion.Euler(-25f, 0, 0);
        }
        // koka: nofulla, brirët, sytë
        koka = new GameObject("Koka").transform;
        koka.SetParent(trupi, false);
        Pjese(koka, PrimitiveType.Cube, new Vector3(0, 0.1f, 0.35f), new Vector3(1.0f, 0.6f, 1.5f), matLekura);
        Pjese(koka, PrimitiveType.Cube, new Vector3(0, -0.3f, 0.45f), new Vector3(0.85f, 0.22f, 1.3f), matBarku);   // nofulla
        for (int s = -1; s <= 1; s += 2)
        {
            Pjese(koka, PrimitiveType.Cube, new Vector3(s * 0.32f, 0.55f, -0.2f), new Vector3(0.14f, 0.14f, 0.9f), matBarku).transform.localRotation = Quaternion.Euler(-35f, s * 15f, 0);
        }
        syte = new Renderer[2];
        for (int s = 0; s < 2; s++)
            syte[s] = Pjese(koka, PrimitiveType.Cube, new Vector3(s == 0 ? -0.3f : 0.3f, 0.3f, 0.75f), new Vector3(0.2f, 0.1f, 0.12f), matSyte);
        // DUKSHMËRIA: krahë që përplasen (silueta e dragoit dallohet menjëherë) dhe madhësi më e madhe
        krahet = new Transform[2];
        for (int s = 0; s < 2; s++)
        {
            int ana = s == 0 ? -1 : 1;
            var pivot = new GameObject("Krahu").transform;
            pivot.SetParent(seg[2], false);
            pivot.localPosition = new Vector3(ana * 0.5f, 0.35f, 0f);
            var k1 = Pjese(pivot, PrimitiveType.Cube, new Vector3(ana * 1.4f, 0f, -0.1f), new Vector3(2.8f, 0.06f, 1.5f), matLekura).transform;
            Pjese(pivot, PrimitiveType.Cube, new Vector3(ana * 2.6f, 0f, -0.6f), new Vector3(1.4f, 0.05f, 1.1f), matBarku).transform.localRotation = Quaternion.Euler(0f, ana * 25f, 0f);
            krahet[s] = pivot;
        }
        for (int i = 0; i < NrSeg; i++) seg[i].localScale = Vector3.one * Shk;
        koka.localScale = Vector3.one * Shk;
        foreach (var r in trupi.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // hija është e vetë (më e lirë, edhe WebGL)
        trupi.gameObject.SetActive(false);

        hija = Pjese(null, PrimitiveType.Sphere, Vector3.zero, new Vector3(2.4f, 0.01f, 6f), matHija).transform;
        hija.name = "Zgjimi_HijaKulshedres";
        hija.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hija.gameObject.SetActive(false);

        zjarri = Pjese(null, PrimitiveType.Cube, Vector3.zero, Vector3.one, matShenja).transform;
        zjarri.name = "Zgjimi_ShenjaZjarrit";
        zjarri.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        zjarri.gameObject.SetActive(false);
        var gz = new GameObject("Blloku_ZjarriKulshedres");   // emri del te arsyeja e vdekjes; "Blloku" = autopiloti ndërron korsi
        zjarriKutia = gz.AddComponent<BoxCollider>();
        gz.AddComponent<Obstacle>();
        gz.SetActive(false);

        // flakët: një Particle System, Emit me parametra
        var gf = new GameObject("Zgjimi_Flaket");
        flaka = gf.AddComponent<ParticleSystem>();
        flaka.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = flaka.main;
        m.playOnAwake = false; m.loop = false; m.maxParticles = 600;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.gravityModifier = -0.2f;
        var em = flaka.emission; em.enabled = false;
        var col = flaka.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.4f), new GradientColorKey(new Color(0.3f, 0.08f, 0.05f), 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var sz = flaka.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        if (player.dust != null) gf.GetComponent<ParticleSystemRenderer>().sharedMaterial = player.dust.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        flaka.Play();

        zeri = gameObject.AddComponent<AudioSource>(); zeri.playOnAwake = false;
        zeriLoop = gameObject.AddComponent<AudioSource>(); zeriLoop.playOnAwake = false; zeriLoop.loop = true; zeriLoop.volume = 0f;
        Zerat();
        zeriLoop.clip = klipGerhitja;
    }

    static void Ngjyra(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
    }

    static Material TheksMaterial(Color c)
    {
        var sh = C.theksShader != null && C.theksShader.isSupported ? C.theksShader : Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
    }

    static Renderer Pjese(Transform prind, PrimitiveType lloji, Vector3 poz, Vector3 shk, Material m)
    {
        var g = GameObject.CreatePrimitive(lloji);
        if (prind != null) g.transform.SetParent(prind, false);
        g.transform.localPosition = poz; g.transform.localScale = shk;
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
        Destroy(g.GetComponent<Collider>());
        return r;
    }

    void Trupi(bool kapi)
    {
        float koha = Time.time, d0 = player.Distance - gap;
        float h = C.kulshedraLartesia + (zjGj == GjZjarrit.Paralajmerim ? 1.2f : 0f);
        Vector3 up = Vector3.up;
        // segmentet: secili te gjurma, me valë anash dhe lart-poshtë
        for (int i = NrSeg - 1; i >= 0; i--)
        {
            float d = d0 - 0.8f * Shk - i * 0.95f * Shk;
            Vector3 p = PikaNe(d);
            Vector3 p2 = PikaNe(d + 0.5f);   // (krahët përplasen më poshtë)
            Vector3 fw = p2 - p; fw.y = 0f;
            if (fw.sqrMagnitude < 1e-4f) fw = player.Forward;
            fw.Normalize();
            Vector3 side = Vector3.Cross(up, fw);
            float vala = Mathf.Sin(koha * 3.2f - i * 0.55f);
            p += side * (vala * 0.9f * (0.4f + i / (float)NrSeg)) + up * (h + Mathf.Sin(koha * 2.1f - i * 0.45f) * 0.45f);
            p.y = Mathf.Max(p.y, player.GroundY + 0.8f);
            if (paraK > 0f) p = Vector3.Lerp(p, PikaPara(i + 1, koha), Mathf.SmoothStep(0f, 1f, paraK));
            seg[i].position = p;
            if (i < NrSeg - 1) seg[i].rotation = Quaternion.LookRotation(seg[i].position - seg[i + 1].position + fw * 0.01f);
            else seg[i].rotation = Quaternion.LookRotation(fw);
        }
        // koka: para segmentit të parë, shikon Artën
        Vector3 kp = PikaNe(d0);
        kp.y = player.GroundY + h + 0.3f;
        if (kapi) kp = Vector3.Lerp(kp, player.transform.position + up * 1.2f - player.Forward * 0.6f, Mathf.Clamp01((4f - gap) / 3f));
        if (paraK > 0f) kp = Vector3.Lerp(kp, PikaPara(0, koha), Mathf.SmoothStep(0f, 1f, paraK));
        // e goditur nga statuja: koka hidhet lart e mbrapa
        float g = Time.time - goditurKoha;
        if (g < 0.6f) kp += (up * 1.2f + player.Forward * 1.5f) * Mathf.Sin(g / 0.6f * Mathf.PI);
        koka.position = kp;
        if (krahet != null)   // krahët përplasen
            for (int s = 0; s < 2; s++) krahet[s].localRotation = Quaternion.Euler(0f, 0f, (s == 0 ? -1f : 1f) * (10f + 35f * Mathf.Sin(Time.time * 4.5f)));
        Vector3 nga = player.transform.position + up * 1.0f - kp;
        if (nga.sqrMagnitude > 0.01f) koka.rotation = Quaternion.Slerp(koka.rotation, Quaternion.LookRotation(nga), 1f - Mathf.Exp(-8f * Time.deltaTime));
        var ms = zjGj == GjZjarrit.Paralajmerim || Afersia > 0.75f ? matSyteNdezur : matSyte;
        if (syte[0].sharedMaterial != ms) { syte[0].sharedMaterial = ms; syte[1].sharedMaterial = ms; }

        // hija: dielli prapa, hija zgjatet përpara (kur është afër, del pranë Artës në pamje)
        Vector3 hp = kp + player.Forward * (h * 1.3f);
        hp.y = player.GroundY + 0.025f;
        hija.position = hp;
        hija.rotation = koka.rotation; hija.rotation = Quaternion.LookRotation(player.Forward);

        // kur është shumë afër, nxjerr shkëndija nga goja
        if (!player.IsDead && Afersia > 0.6f && Random.value < Afersia * 0.6f)
        {
            ep.position = kp + koka.forward * 1.1f;
            ep.velocity = koka.forward * Random.Range(5f, 9f) + Random.insideUnitSphere;
            ep.startSize = Random.Range(0.25f, 0.5f);
            ep.startColor = new Color(1f, 0.7f, 0.25f);
            flaka.Emit(ep, 1);
        }
    }

    ParticleSystem.EmitParams ep;

    // boss-i: pozicioni i pjesës i (0 = koka) përpara Artës; trupi shtrihet larg saj, me valë
    Vector3 PikaPara(int i, float koha)
    {
        Vector3 fw = player.Forward, side = Vector3.Cross(Vector3.up, fw);
        // ndjekja (jo boss): 16 m para dhe 7 m lart kur është larg, 9 m para dhe 5 m lart kur është gati të kap
        float baseD = NeBoss ? C.bossLargesia : Mathf.Lerp(16f, 9f, Afersia);
        float baseH = NeBoss ? C.bossLartesia : Mathf.Lerp(7f, 5f, Afersia);
        float d = baseD + i * 0.95f * Shk;
        Vector3 p = player.transform.position + fw * d;
        p.y = player.GroundY + baseH + Mathf.Sin(koha * 2.1f - i * 0.45f) * 0.5f;
        p += side * (Mathf.Sin(koha * 0.8f) * 2.2f + Mathf.Sin(koha * 3.2f - i * 0.55f) * 0.8f * (i / (float)NrSeg));
        return p;
    }

    // =====================================================================
    // Zjarri në korsi
    // =====================================================================
    enum GjZjarrit { Asgje, Paralajmerim, Digjet }
    GjZjarrit zjGj = GjZjarrit.Asgje;
    Transform zjarri;
    BoxCollider zjarriKutia;
    float zjKoha, zjarriTjeter;
    Vector3 zjQendra, zjDrejtimi;
    float zjEmeto;

    // Faza 6: boss-i e thërret për sulmin me zjarr (true = nisi)
    public bool SulmoMeZjarr()
    {
        if (!ndjek || zjGj != GjZjarrit.Asgje) return false;
        Pergatit();
        Zjarri_Nis();
        return zjGj != GjZjarrit.Asgje;
    }

    // Faza 6: statuja e rrëzimi e goditi (koka dridhet dhe ulërin)
    public void Goditu() { goditurKoha = Time.time; Luaj(klipUlerima, 1f); }
    // HARKU I DIELLIT: shigjeta e tremb (largohet dhe kthehet pas s sekondash); caku i shigjetës dhe a shihet në ekran
    float trembDeri = -1f;
    public void Trembet(float s) { trembDeri = Time.time + s; }
    public Vector3 KokaPoz => koka != null ? koka.position : (player != null ? player.transform.position + player.Forward * 12f + Vector3.up * 6f : Vector3.zero);
    public bool Dukshem => ndjek && !largohet && paraK > 0.6f && trupi != null && trupi.gameObject.activeSelf;
    float goditurKoha = -100f, paraK;

    void Zjarri_Nis()
    {
        if (zjGj != GjZjarrit.Asgje || ZgjimiNgjarjet.Zene) { zjarriTjeter = Time.time + 1f; return; }
        float v = player.Speed * player.SpeedMultiplier, par = C.paralajmerimi, L = C.zjarriGjatesia;
        float dFillim = v * (par + 0.15f);
        if (!ZgjimiNgjarjet.VendiILire(player, v * 0.5f, dFillim + L - v * 0.5f + 2f, dFillim, dFillim + L)) { zjarriTjeter = Time.time + 1.5f; return; }
        if (!ZgjimiNgjarjet.Rezervo(par + 1f + L / Mathf.Max(5f, v) + 0.6f)) { zjarriTjeter = Time.time + 1f; return; }
        zjDrejtimi = player.Forward;
        zjQendra = player.transform.position + zjDrejtimi * (dFillim + L * 0.5f);
        zjQendra.y = player.GroundY;
        zjarri.position = zjQendra + Vector3.up * 0.02f;
        zjarri.rotation = Quaternion.LookRotation(zjDrejtimi);
        zjarri.localScale = new Vector3(1.9f, 0.03f, L);
        zjarri.gameObject.SetActive(true);
        zjGj = GjZjarrit.Paralajmerim; zjKoha = Time.time;
        Luaj(klipFeshfer, 0.9f);
        NrZjarre++;
        float min = C.zjarriCdoMin / TempulliZgjohet.Veshtiresia, max = C.zjarriCdoMax / TempulliZgjohet.Veshtiresia;
        zjarriTjeter = Time.time + Random.Range(min, max);
    }

    void Zjarri_Perditeso()
    {
        if (zjGj == GjZjarrit.Asgje) return;
        float t = Time.time - zjKoha;
        if (player.IsDead && zjGj == GjZjarrit.Paralajmerim) { Zjarri_Fshih(); return; }
        if (zjGj == GjZjarrit.Paralajmerim)
        {
            // shiriti pulson (sa më afër ndezjes, aq më shpejt)
            float pulsi = 0.75f + 0.25f * Mathf.Sin(t * (14f + 20f * t));
            zjarri.localScale = new Vector3(1.9f * pulsi, 0.03f, C.zjarriGjatesia);
            if (t < C.paralajmerimi) return;
            // ndizet: kutia e lartë (s'kapërcehet), flakë dhe dridhje
            zjarri.localScale = new Vector3(1.9f, 0.03f, C.zjarriGjatesia);
            var kt = zjarriKutia.transform;
            kt.position = zjQendra + Vector3.up * 1.1f;
            kt.rotation = Quaternion.LookRotation(zjDrejtimi);
            zjarriKutia.size = new Vector3(1.45f, 2.2f, C.zjarriGjatesia - 0.6f);   // pak më e vogël se flakët (si pengesat e tjera)
            kt.gameObject.SetActive(true);
            Luaj(klipFlaka, 1f);
            var gm = GameManager.Instance;
            if (gm != null && gm.cam != null) gm.cam.Shake(0.2f);
            for (int i = 0; i < 50; i++) EmetoFlake(4f, 7f);
            zjGj = GjZjarrit.Digjet; zjKoha = Time.time; zjEmeto = 0f;
            return;
        }
        // digjet: flakë të vazhdueshme deri sa Arta ta lërë pas
        zjEmeto += Time.deltaTime * 110f;
        while (zjEmeto >= 1f) { zjEmeto -= 1f; EmetoFlake(2.5f, 5f); }
        if (Vector3.Dot(zjQendra - player.transform.position, zjDrejtimi) < -C.zjarriGjatesia * 0.5f - 8f || t > 6f) Zjarri_Fshih();
    }

    void EmetoFlake(float vMin, float vMax)
    {
        Vector3 side = Vector3.Cross(Vector3.up, zjDrejtimi);
        ep.position = zjQendra + side * Random.Range(-0.85f, 0.85f) + zjDrejtimi * Random.Range(-0.5f, 0.5f) * C.zjarriGjatesia + Vector3.up * 0.2f;
        ep.velocity = Vector3.up * Random.Range(vMin, vMax) + Random.insideUnitSphere * 0.6f;
        ep.startSize = Random.Range(0.6f, 1.1f);
        ep.startColor = Color.white;
        flaka.Emit(ep, 1);
    }

    void Zjarri_Fshih()
    {
        zjGj = GjZjarrit.Asgje;
        if (zjarri != null) zjarri.gameObject.SetActive(false);
        if (zjarriKutia != null) zjarriKutia.gameObject.SetActive(false);
    }

    // =====================================================================
    // Zërat (krijohen me kod) dhe ekrani
    // =====================================================================
    void Luaj(AudioClip k, float vol) { if (!SoundFX.Muted && zeri != null && k != null) zeri.PlayOneShot(k, vol); }

    static void Zerat()
    {
        if (klipUlerima != null) return;
        float lp = 0f; var r = new System.Random(21);
        klipUlerima = ZgjimiZerat.Krijo("ulerima", 1.3f, t =>
        {
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.12f;
            float f = Mathf.Lerp(190f, 70f, t / 1.3f);
            return ZgjimiZerat.Env(t, 0.08f, 1.0f) * (lp * 2.2f * (0.6f + 0.4f * ZgjimiZerat.Sin(31f, t)) + ZgjimiZerat.Sin(f, t) * 0.35f + ZgjimiZerat.Sin(f * 1.5f, t) * 0.15f);
        });
        float lp2 = 0f; var r2 = new System.Random(22);
        klipGerhitja = ZgjimiZerat.Krijo("gerhitja", 2f, t =>
        {
            lp2 += (((float)r2.NextDouble() * 2f - 1f) - lp2) * 0.05f;
            float frymemarrja = Mathf.Pow(Mathf.Sin(Mathf.PI * t / 2f), 0.6f);   // 2 s = një frymëmarrje (loop pa kërcitje)
            return frymemarrja * (lp2 * 3.5f * (0.6f + 0.4f * ZgjimiZerat.Sin(6f, t)) + ZgjimiZerat.Sin(47f, t) * 0.25f);
        });
        float a = 0f, b = 0f; var r3 = new System.Random(23);
        klipFeshfer = ZgjimiZerat.Krijo("feshfer", 1.1f, t =>
        {
            float x = (float)r3.NextDouble() * 2f - 1f;
            float hp = x - a; a = x;   // zhurmë e lartë (fëshfërimë)
            b += (hp - b) * 0.5f;
            return b * 0.9f * Mathf.Clamp01(t / 0.9f) * (t > 1.0f ? (1.1f - t) * 10f : 1f);
        });
        float lp4 = 0f; var r4 = new System.Random(24);
        klipFlaka = ZgjimiZerat.Krijo("flaka", 0.9f, t =>
        {
            lp4 += (((float)r4.NextDouble() * 2f - 1f) - lp4) * (0.35f - 0.3f * t / 0.9f);
            return ZgjimiZerat.Env(t, 0.02f, 0.7f) * lp4 * 2.2f;
        });
    }

    // skajet e kuqe të ekranit (teksturë e krijuar një herë)
    static Texture2D vinjeta;

    void OnGUI()
    {
        if (!On || !ndjek || Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (gm != null && !gm.HudVisible) return;
        float a = C.vinjetaForca * Afersia * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f));
        if (zjGj == GjZjarrit.Paralajmerim) a = Mathf.Max(a, 0.25f);
        if (a < 0.02f) return;
        if (vinjeta == null)
        {
            const int S = 64;
            vinjeta = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Zgjimi_Vinjeta" };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
                    float al = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, r));
                    px[y * S + x] = new Color32(150, 12, 0, (byte)(al * 255));
                }
            vinjeta.SetPixels32(px); vinjeta.Apply();
        }
        var c = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vinjeta, ScaleMode.StretchToFill);
        GUI.color = c;
    }
}
