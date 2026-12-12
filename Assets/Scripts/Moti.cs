using UnityEngine;

// Tempulli i Humbur - moti dhe koha e ditës që ndryshojnë gjatë vrapit (ideja 7).
// Herë pas here vjen një ngjarje moti që zgjat ~25 s dhe e ndryshon lojën:
//  - STUHI: qiell i errët, shi (borë në botët e ftohta), vetëtima dhe bubullima; era e shtyn Artën anash
//    (lojtari duhet ta kundërshtojë me ← →). Drejtimi i erës ndryshon çdo 6-9 s; shigjeta në HUD e tregon.
//  - MJEGULL: shihet vetëm ~50 m përpara: pengesat dalin papritur.
//  - NATA: dielli dhe qielli errësohen; Arta mban një fanar që ndriçon shtegun përpara.
// Ndryshimet hyjnë dhe dalin butë (3 s). Në fund gjithçka kthehet si ishte (tema e botës nuk preket).
// Me autopilot, testet dhe demon moti nuk ndryshon. Në varr (brenda) ka vetëm mjegull.
// Shtohet nga TrackSpawner.Start (një për skenë).
public class Moti : MonoBehaviour
{
    public enum Lloji { Asnje, Stuhi, Mjegull, Nata }

    public static Moti Instance { get; private set; }
    public static float Era { get; private set; }          // m/s anash (PlayerController e shton te caku anash)
    public Lloji Aktual { get; private set; } = Lloji.Asnje;
    public float Pesha => pesha;

    PlayerController player;
    float tjetra, fundi, pesha, eraCak, eraNderrim, vetetimaKoha = -100f, bubullimaKoha = -1f, njoftimKoha = -100f;
    bool brenda, ftohte;

    // gjendja bazë (para ngjarjes)
    Color fogC, ambSky, ambEq, ambGr, ambC, sunC;
    float fogStart, fogEnd, fogDens, sunI, ambI, skyExp = -1f;
    Light sun;
    Material skyOrig, skyKopje;
    bool kapur;

    ParticleSystem shiu;
    Light fanari;
    GUIStyle titSt, vogSt;

    void Awake() { Instance = this; Era = 0f; useGUILayout = false; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Era = 0f;
        if (kapur) Rikthe();
        if (skyKopje != null) Destroy(skyKopje);
    }

    void Start()
    {
        player = TrackSpawner.Instance != null ? TrackSpawner.Instance.player : FindAnyObjectByType<PlayerController>();
        var ba = FindAnyObjectByType<BotaAplikuesi>();
        if (ba != null && ba.tema != null)
        {
            brenda = ba.tema.brenda;
            ftohte = ba.tema.uji == LlojiUjit.Akull || ba.tema.teposhteAkulli || ba.tema.dimer || ba.tema.grimcat == LlojiGrimcave.Bore;
        }
        tjetra = Random.Range(40f, 60f);
    }

    static bool Test => PlayerController.Autopilot || PlayerController.StressTest || PlayerController.Demo || PamjaKontrolli.TestAktiv;

    float koha;   // sekonda loje (vetëm kur luhet)

    void Update()
    {
        if (player == null) return;
        bool luhet = (GameManager.Instance == null || GameManager.Instance.Playing) && !player.IsDead;
        if (luhet && !Test) koha += Time.deltaTime;

        // nis / mbyll ngjarjen
        if (Aktual == Lloji.Asnje)
        {
            if (luhet && !Test && koha >= tjetra && pesha <= 0f) Nis();
        }
        else if (koha >= fundi || Test) Aktual = Lloji.Asnje;

        float cak = Aktual != Lloji.Asnje ? 1f : 0f;
        float para = pesha;
        pesha = Mathf.MoveTowards(pesha, cak, Time.deltaTime / 3f);
        if (pesha > 0f || para > 0f) Zbato();
        else if (kapur) { Rikthe(); kapur = false; }

        // era (vetëm në stuhi dhe kur luhet)
        if (Aktual == Lloji.Stuhi && luhet)
        {
            if (koha >= eraNderrim)
            {
                eraNderrim = koha + Random.Range(6f, 9f);
                eraCak = (Random.value < 0.5f ? -1f : 1f) * Random.Range(1.1f, 1.7f);
            }
        }
        else eraCak = 0f;
        float eraPlote = eraCak * (0.75f + 0.25f * Mathf.Sin(Time.time * 1.7f)) * pesha;   // fryn me vale
        Era = (player.Fshehur || player.OnZipline || player.vagon || !luhet) ? 0f : eraPlote;

        // vetëtima dhe bubullima
        if (Aktual == Lloji.Stuhi && pesha > 0.6f && luhet && Random.value < Time.deltaTime / 5f)
        {
            vetetimaKoha = Time.time;
            bubullimaKoha = Time.time + Random.Range(0.35f, 1.3f);
        }
        if (bubullimaKoha > 0f && Time.time >= bubullimaKoha)
        {
            bubullimaKoha = -1f;
            player.OnEvent?.Invoke("bubullime");
        }

        // shiu dhe fanari ndjekin Artën
        if (shiu != null)
        {
            shiu.transform.position = player.transform.position + player.Forward * 12f;
            shiu.transform.rotation = Quaternion.LookRotation(player.Forward);
            var em = shiu.emission;
            em.rateOverTime = (Aktual == Lloji.Stuhi || (pesha > 0f && shiuNdezur) ? pesha : 0f) * (ftohte ? 700f : 1400f) * Cilesia.Grimcat;
            var vel = shiu.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(Era * 4f);
        }
        if (fanari != null)
        {
            float nata = Aktual == Lloji.Nata || natePara ? pesha : 0f;
            fanari.enabled = nata > 0.01f;
            fanari.intensity = nata * (3.2f + Mathf.PerlinNoise(Time.time * 3f, 0f) * 0.6f);
            fanari.transform.position = player.transform.position + Vector3.up * 2.4f + player.Forward * 1.2f;
            fanari.transform.rotation = Quaternion.LookRotation(player.Forward * 3f + Vector3.down);
        }
    }

    bool shiuNdezur, natePara;   // ngjarja e fundit (që zbehja në dalje të vazhdojë me të njëjtin efekt)
    Lloji fundit = Lloji.Asnje;

    void Nis()
    {
        // në varr (brenda) s'ka qiell: vetëm mjegull
        Lloji l = brenda ? Lloji.Mjegull : (Lloji)Random.Range(1, 4);
        if (l == fundit && !brenda) l = (Lloji)(((int)l % 3) + 1);   // jo e njëjta dy herë radhazi
        Aktual = fundit = l;
        fundi = koha + Random.Range(22f, 30f);
        tjetra = fundi + Random.Range(35f, 60f);
        eraNderrim = koha + 2f;
        njoftimKoha = Time.time;
        shiuNdezur = l == Lloji.Stuhi;
        natePara = l == Lloji.Nata;
        Kap();
        if (l == Lloji.Stuhi && shiu == null) KrijoShiun();
        if (l == Lloji.Nata && fanari == null) KrijoFanarin();
        player.OnEvent?.Invoke("moti");
    }

    // ---------------- gjendja bazë ----------------
    void Kap()
    {
        if (kapur) return;
        kapur = true;
        fogC = RenderSettings.fogColor; fogStart = RenderSettings.fogStartDistance; fogEnd = RenderSettings.fogEndDistance; fogDens = RenderSettings.fogDensity;
        ambSky = RenderSettings.ambientSkyColor; ambEq = RenderSettings.ambientEquatorColor; ambGr = RenderSettings.ambientGroundColor;
        ambC = RenderSettings.ambientLight; ambI = RenderSettings.ambientIntensity;
        sun = RenderSettings.sun;
        if (sun == null)
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional && l.enabled) { sun = l; break; }
        if (sun != null) { sunI = sun.intensity; sunC = sun.color; }
        // qielli: kopje e materialit (që asseti origjinal të mos ndryshojë në Editor)
        if (skyOrig == null && RenderSettings.skybox != null)
        {
            skyOrig = RenderSettings.skybox;
            if (skyOrig.HasProperty("_Exposure"))
            {
                skyKopje = new Material(skyOrig) { name = skyOrig.name + "_Moti" };
                skyExp = skyOrig.GetFloat("_Exposure");
            }
        }
        if (skyKopje != null) RenderSettings.skybox = skyKopje;
    }

    void Rikthe()
    {
        RenderSettings.fogColor = fogC; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd; RenderSettings.fogDensity = fogDens;
        RenderSettings.ambientSkyColor = ambSky; RenderSettings.ambientEquatorColor = ambEq; RenderSettings.ambientGroundColor = ambGr;
        RenderSettings.ambientLight = ambC; RenderSettings.ambientIntensity = ambI;
        if (sun != null) { sun.intensity = sunI; sun.color = sunC; }
        if (skyOrig != null) RenderSettings.skybox = skyOrig;
    }

    // ---------------- efektet (pesha 0..1) ----------------
    void Zbato()
    {
        float w = Mathf.SmoothStep(0f, 1f, pesha);
        Lloji l = Aktual != Lloji.Asnje ? Aktual : fundit;
        float drita = 1f, ambient = 1f, mjegullaFund = 1f, mjegullaFill = 1f, qielli = 1f;
        Color mjegullaNgjyra = fogC;
        switch (l)
        {
            case Lloji.Stuhi:
                drita = 0.3f; ambient = 0.55f; mjegullaFund = 0.45f; mjegullaFill = 0.3f; qielli = 0.35f;
                mjegullaNgjyra = Color.Lerp(fogC, new Color(0.25f, 0.27f, 0.32f), 0.75f);
                break;
            case Lloji.Mjegull:
                drita = 0.6f; ambient = 0.9f; mjegullaFund = 0.17f; mjegullaFill = 0.09f; qielli = 0.8f;
                mjegullaNgjyra = Color.Lerp(fogC, new Color(0.78f, 0.8f, 0.82f), 0.6f);
                break;
            case Lloji.Nata:
                drita = 0.12f; ambient = 0.35f; mjegullaFund = 0.6f; mjegullaFill = 0.5f; qielli = 0.12f;
                mjegullaNgjyra = Color.Lerp(fogC, new Color(0.04f, 0.06f, 0.12f), 0.85f);
                break;
        }
        // vetëtima: ndriçim i shkurtër i bardhë-blu
        float v = Time.time - vetetimaKoha;
        float blic = l == Lloji.Stuhi && v < 0.35f ? (v < 0.08f ? 1f : v > 0.14f && v < 0.22f ? 0.7f : 0.15f) : 0f;

        RenderSettings.fogColor = Color.Lerp(fogC, mjegullaNgjyra, w) + new Color(0.5f, 0.55f, 0.7f) * blic * 0.4f;
        RenderSettings.fogStartDistance = Mathf.Lerp(fogStart, fogStart * mjegullaFill, w);
        RenderSettings.fogEndDistance = Mathf.Lerp(fogEnd, Mathf.Max(45f, fogEnd * mjegullaFund), w);
        RenderSettings.fogDensity = fogDens / Mathf.Lerp(1f, Mathf.Max(0.12f, mjegullaFund), w);
        float a = Mathf.Lerp(1f, ambient, w) + blic * 1.2f;
        RenderSettings.ambientSkyColor = ambSky * a; RenderSettings.ambientEquatorColor = ambEq * a; RenderSettings.ambientGroundColor = ambGr * a;
        RenderSettings.ambientLight = ambC * a;
        if (sun != null)
        {
            sun.intensity = sunI * Mathf.Lerp(1f, drita, w) + blic * 2.5f;
            sun.color = l == Lloji.Nata ? Color.Lerp(sunC, new Color(0.55f, 0.65f, 1f), w) : sunC;
        }
        if (skyKopje != null && skyExp >= 0f) skyKopje.SetFloat("_Exposure", skyExp * Mathf.Lerp(1f, qielli, w) + blic * 1.5f);
    }

    // ---------------- shiu / bora ----------------
    void KrijoShiun()
    {
        Material mat = null;
        var sp = TrackSpawner.Instance;
        if (player.sparkle != null) mat = player.sparkle.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        if (mat == null && sp != null) mat = sp.flame;
        if (mat == null) return;
        var go = new GameObject(ftohte ? "Moti_Bora" : "Moti_Shiu");
        shiu = go.AddComponent<ParticleSystem>();
        shiu.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = shiu.main;
        main.loop = true; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = ftohte ? 3.5f : 1.1f;
        main.startSpeed = 0f;
        main.startSize = ftohte ? new ParticleSystem.MinMaxCurve(0.06f, 0.14f) : new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
        main.startColor = ftohte ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.7f, 0.78f, 0.9f, 0.45f);
        main.maxParticles = Mathf.RoundToInt(3000 * Cilesia.Grimcat);
        var sh = shiu.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 1f, 40f); sh.position = new Vector3(0, 14f, 0);
        var vel = shiu.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(ftohte ? -4f : -22f);
        vel.z = new ParticleSystem.MinMaxCurve(0f);
        if (ftohte) { var n = shiu.noise; n.enabled = true; n.strength = 0.8f; n.frequency = 0.3f; }
        var em = shiu.emission; em.rateOverTime = 0f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (!ftohte) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f; }
        shiu.Play();
    }

    // ---------------- fanari i Artës natën ----------------
    void KrijoFanarin()
    {
        var go = new GameObject("Moti_Fanari");
        fanari = go.AddComponent<Light>();
        fanari.type = LightType.Spot;
        fanari.spotAngle = 75f; fanari.innerSpotAngle = 40f;
        fanari.range = 26f;
        fanari.color = new Color(1f, 0.82f, 0.55f);
        fanari.shadows = LightShadows.None;
        fanari.intensity = 0f;
        fanari.enabled = false;
    }

    // ---------------- HUD ----------------
    void OnGUI()
    {
        if (player == null || player.IsDead || pesha <= 0f) return;
        if (GameManager.Instance != null && !GameManager.Instance.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (titSt == null)
        {
            titSt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            vogSt = new GUIStyle(titSt);
        }
        titSt.fontSize = Mathf.RoundToInt(40 * s);
        vogSt.fontSize = Mathf.RoundToInt(20 * s);
        Lloji l = Aktual != Lloji.Asnje ? Aktual : fundit;

        // njoftimi në fillim të ngjarjes
        float n = Time.time - njoftimKoha;
        if (n < 3.2f && Aktual != Lloji.Asnje)
        {
            float a = Mathf.Clamp01(n * 4f) * Mathf.Clamp01((3.2f - n) * 2f);
            string t1 = l == Lloji.Stuhi ? "STUHI!" : l == Lloji.Mjegull ? "MJEGULL" : "RA NATA";
            string t2 = l == Lloji.Stuhi ? "Era të shtyn anash: mbaje drejt me ← →" : l == Lloji.Mjegull ? "Shihet pak përpara: kujdes pengesat" : "Fanari ndriçon shtegun përpara";
            titSt.normal.textColor = l == Lloji.Nata ? new Color(0.7f, 0.8f, 1f) : new Color(0.85f, 0.92f, 1f);
            vogSt.normal.textColor = new Color(1f, 0.95f, 0.85f);
            HudStili.Tekst(new Rect(0, H * 0.3f, W, 50 * s), t1, titSt, s, a);
            HudStili.Tekst(new Rect(0, H * 0.3f + 48 * s, W, 30 * s), t2, vogSt, s, a);
        }

        // shigjeta e erës (sa fort dhe nga cila anë)
        if (l == Lloji.Stuhi && Mathf.Abs(Era) > 0.15f)
        {
            float f = Mathf.Clamp01(Mathf.Abs(Era) / 1.7f);
            string shig = Era > 0 ? "ERA  ⟶" : "⟵  ERA";
            vogSt.normal.textColor = new Color(0.8f, 0.9f, 1f);
            HudStili.Tekst(new Rect(W * 0.5f - 120 * s + Mathf.Sign(Era) * 30 * s * f, H * 0.78f, 240 * s, 30 * s), shig, vogSt, s, 0.5f + 0.5f * f);
        }
    }
}
