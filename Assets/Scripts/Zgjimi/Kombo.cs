using UnityEngine;

// Tempulli i Humbur - Faza 2 e zgjimit: "AFËR!" dhe kombo (çelësi Kombo).
//  - AFËR!: kur Arta vepron (kërcim, rrëshqitje, ndërrim korsie) me pengesën më pak se "aferPragu" sekonda përpara
//    dhe e kalon pa u penguar: bonus pikësh, tekst, slow-motion i shkurtër, tingull, grimca dhe dridhje e lehtë.
//  - Shumëzuesi x1..x5: rritet nga monedhat radhazi dhe nga "AFËR!", kthehet në x1 me pengimin.
//    Shumëzon pikët e distancës dhe të monedhave (bonusi shtohet te GameManager.Score).
//  - Tingulli i monedhave ngjitet gjatë një vargu monedhash.
// Shtohet te Arta nga ZgjimiSistemet; pa çelësin nuk bën asgjë dhe bonusi mbetet 0.
public class Kombo : MonoBehaviour
{
    public static Kombo I { get; private set; }
    public static int PiketBonus { get; private set; }
    public static int NrAfer, MaxShumezuesi = 1;   // matjet e testit (për gjithë Play-in)
    public PlayerController player;

    public int Shumezuesi { get; private set; } = 1;
    int monedhaRadhazi, vargu;              // monedhat që sjellin nivelin tjetër / vargu i tingullit
    float monedhaFundit = -100f;
    float distancaPara;
    float bonusPjese;                        // pjesa thyesore e bonusit të distancës

    // kandidati për "AFËR!"
    Collider kandidati;
    bool uPengua;
    static readonly RaycastHit[] goditjet = new RaycastHit[16];
    Vector3 pozPara; float latShpejtPara; Vector3 drejtimiPara;

    // slow-motion (kohë reale)
    float slowmoDeri = -1f, slowmoShkalla = 1f;

    // HUD
    float aferKoha = -100f, komboKoha = -100f; int aferPiket;
    string aferTekst = "", shumTekst = "x1";
    GUIStyle stAfer, stPike, stShum;

    // grimcat dhe zërat
    ParticleSystem grimcat;
    AudioSource zeri, zeriMonedhes;
    AudioClip klipAfer, klipKombo;

    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Kombo);
    // AFËR radhazi pa pengim (Degezimet: rruga sekrete) dhe eventi i çdo AFËR-i
    public static int AferRadhazi { get; private set; }
    public static event System.Action UAfer;
    // shpërblime nga sistemet e tjera (boss-i); hyn te pikët edhe me Kombo fikur
    public static void ShtoBonus(int pike) => PiketBonus += pike;
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { I = null; PiketBonus = 0; NrAfer = 0; MaxShumezuesi = 1; AferRadhazi = 0; UAfer = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<Kombo>().player = p;
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.Kombo);
    }

    void Awake()
    {
        I = this;
        useGUILayout = false;
        PiketBonus = Udhetimi.NeUdhetim ? PiketBonus : 0;   // portali: bonusi vazhdon; vrap i ri: nga zero
    }

    void Start()
    {
        if (player == null) player = GetComponent<PlayerController>();
        player.OnEvent += Ngjarje;
        distancaPara = player.TotalDistance;
        pozPara = transform.position; drejtimiPara = player.Forward;
    }

    // grimcat dhe zërat krijohen vetëm kur çelësi është ndezur (çelësi ndryshohet në menu, pas Start-it)
    bool gati;
    void Pergatit()
    {
        if (gati) return;
        gati = true;
        KrijoGrimcat();
        zeri = gameObject.AddComponent<AudioSource>(); zeri.playOnAwake = false;
        zeriMonedhes = gameObject.AddComponent<AudioSource>(); zeriMonedhes.playOnAwake = false;
        klipAfer = ZgjimiZerat.Afer();
        klipKombo = ZgjimiZerat.Kombo();
    }

    void OnDestroy()
    {
        if (player != null) player.OnEvent -= Ngjarje;
        if (I == this) I = null;
        if (slowmoDeri > 0f && Mathf.Approximately(Time.timeScale, slowmoShkalla)) Time.timeScale = 1f;
    }

    void Ngjarje(string e)
    {
        if (!On) return;
        Pergatit();
        switch (e)
        {
            case "jump": case "slide": KerkoKandidatin(); break;
            case "coin": Monedha(); break;
            case "stumble":
                uPengua = true; kandidati = null; AferRadhazi = 0;
                if (Shumezuesi > 1) { Shumezuesi = 1; shumTekst = "x1"; komboKoha = Time.unscaledTime; }
                monedhaRadhazi = 0; vargu = 0;
                Emeto(transform.position + Vector3.up * 0.6f, 26, new Color(0.55f, 0.45f, 0.35f), 3f);
                break;
            case "die": kandidati = null; break;
        }
    }

    void Update()
    {
        // slow-motion: kthehet në kohën normale vetëm nëse askush tjetër (pauza) s'e ka ndryshuar
        if (slowmoDeri > 0f && Time.unscaledTime >= slowmoDeri)
        {
            if (Mathf.Approximately(Time.timeScale, slowmoShkalla)) Time.timeScale = 1f;
            slowmoDeri = -1f;
        }
        if (!On || player == null || player.IsDead) { pozPara = transform.position; return; }
        bool luan = GameManager.Instance == null || GameManager.Instance.Playing;
        if (!luan) { pozPara = transform.position; return; }
        Pergatit();

        // bonusi i distancës: (shumëzuesi − 1) pikë për çdo metër
        float d = player.TotalDistance, dd = d - distancaPara;
        distancaPara = d;
        if (dd > 0f && dd < 50f && Shumezuesi > 1)
        {
            bonusPjese += dd * (Shumezuesi - 1);
            int plot = (int)bonusPjese; bonusPjese -= plot; PiketBonus += plot;
        }

        // vargu i monedhave prishet pas një pushimi
        if (Time.time - monedhaFundit > C.vargMonedhashPauza) { monedhaRadhazi = 0; vargu = 0; }

        // ndërrimi i korsisë: fillimi i lëvizjes anash = veprim (kontrollohet korsia ku ishte)
        float dt = Time.deltaTime;
        Vector3 fw = player.Forward;
        if (dt > 0f)
        {
            Vector3 side = Vector3.Cross(Vector3.up, fw);
            float lat = Vector3.Dot((transform.position - pozPara) / dt, side);
            if (Vector3.Dot(fw, drejtimiPara) > 0.99f && Mathf.Abs(lat) > 4f && Mathf.Abs(latShpejtPara) <= 4f && !player.OnZipline)
                KerkoKandidatin(pozPara);
            latShpejtPara = lat;
        }
        pozPara = transform.position; drejtimiPara = fw;

        // kandidati u kalua pa pengim?
        if (kandidati != null)
        {
            if (!kandidati || !kandidati.enabled) { kandidati = null; return; }
            var b = kandidati.bounds;
            float thellesia = Mathf.Abs(fw.x) * b.extents.x + Mathf.Abs(fw.z) * b.extents.z;
            float para = Vector3.Dot(b.center - transform.position, fw) + thellesia;
            if (para < -0.4f)
            {
                kandidati = null;
                if (!uPengua) Afer();
            }
        }
    }

    // a ka pengesë në korsinë ku është (ose ishte) Arta, më afër se aferPragu sekonda?
    void KerkoKandidatin() => KerkoKandidatin(transform.position);
    void KerkoKandidatin(Vector3 nga)
    {
        if (player.Fuqite != null && player.Fuqite.Pathyeshem) return;
        if (Time.time - player.LastStumbleTime < 1f) return;   // shtytja anash pas pengimit s'është shmangie
        float v = player.Speed * player.SpeedMultiplier;
        float larg = v * C.aferPragu;
        if (larg < 0.5f) return;
        Vector3 fw = player.Forward;
        int n = Physics.BoxCastNonAlloc(nga + Vector3.up * 1.0f, new Vector3(0.3f, 0.9f, 0.05f), fw, goditjet,
                                       Quaternion.LookRotation(fw), larg, ~0, QueryTriggerInteraction.Ignore);
        Collider me = null; float min = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var h = goditjet[i];
            if (h.distance <= 0f || h.distance >= min) continue;   // 0 = mbivendosje që në fillim (jo pengesë përpara)
            if (h.collider.GetComponentInParent<Obstacle>() == null) continue;
            if (h.collider.name.StartsWith("Muri")) continue;     // muri i kthesës s'është "shmangie"
            min = h.distance; me = h.collider;
        }
        if (me == null) return;
        kandidati = me; uPengua = false;
    }

    void Afer()
    {
        NrAfer++;
        AferRadhazi++;
        UAfer?.Invoke();
        int pike = C.aferPiket * Shumezuesi;
        PiketBonus += pike;
        aferPiket = pike; aferKoha = Time.unscaledTime;
        aferTekst = "+" + pike;
        RritShumezuesin();
        // slow-motion i shkurtër
        if (C.slowmoKohezgjatja > 0f && Mathf.Approximately(Time.timeScale, 1f))
        {
            slowmoShkalla = Mathf.Clamp(C.slowmoShkalla, 0.05f, 1f);
            Time.timeScale = slowmoShkalla;
            slowmoDeri = Time.unscaledTime + C.slowmoKohezgjatja;
        }
        Luaj(klipAfer, 0.9f, 1f);
        Emeto(transform.position + Vector3.up * 1.1f, 30, new Color(0.6f, 0.95f, 1f), 6f);
        var gm = GameManager.Instance;
        if (gm != null && gm.cam != null) gm.cam.Shake(C.dridhjaAfer);
    }

    void Monedha()
    {
        if (Time.time - monedhaFundit > C.vargMonedhashPauza) { monedhaRadhazi = 0; vargu = 0; }
        monedhaFundit = Time.time;
        vargu++;
        if (Shumezuesi > 1) PiketBonus += 10 * (Shumezuesi - 1);
        if (++monedhaRadhazi >= C.monedhaPerNivel) { monedhaRadhazi = 0; RritShumezuesin(); }
    }

    void RritShumezuesin()
    {
        if (Shumezuesi >= C.maxShumezuesi) return;
        Shumezuesi++;
        if (Shumezuesi > MaxShumezuesi) MaxShumezuesi = Shumezuesi;
        shumTekst = "x" + Shumezuesi;
        komboKoha = Time.unscaledTime;
        Luaj(klipKombo, 0.7f, 0.9f + 0.1f * Shumezuesi);
        Emeto(transform.position + Vector3.up * 1.2f, 18 + 4 * Shumezuesi, new Color(1f, 0.8f, 0.3f), 4f);
        var gm = GameManager.Instance;
        if (gm != null && gm.cam != null) gm.cam.Shake(C.dridhjaKombo);
    }

    // SoundFX e thërret për çdo monedhë (lidhja ZGJIMI): tingulli ngjitet gjatë vargut
    public bool LuajMonedhen(AudioClip klipi)
    {
        if (!On || zeriMonedhes == null || klipi == null) return false;
        zeriMonedhes.pitch = Mathf.Min(C.pitchMax, 1f + C.pitchHapi * Mathf.Max(0, vargu - 1));
        zeriMonedhes.PlayOneShot(klipi, 1f);
        return true;
    }

    void Luaj(AudioClip k, float vol, float pitch)
    {
        if (SoundFX.Muted || k == null || zeri == null) return;
        zeri.pitch = pitch;
        zeri.PlayOneShot(k, vol);
    }

    // ---------------- grimcat (një Particle System i vetëm, Emit me parametra: pa Instantiate) ----------------
    void KrijoGrimcat()
    {
        var g = new GameObject("Kombo_Grimcat");
        grimcat = g.AddComponent<ParticleSystem>();
        grimcat.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = grimcat.main;
        m.playOnAwake = false; m.loop = false; m.maxParticles = 300;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.gravityModifier = 0.6f;
        var em = grimcat.emission; em.enabled = false;
        var sh = grimcat.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.35f;
        var col = grimcat.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var r = g.GetComponent<ParticleSystemRenderer>();
        if (player.sparkle != null) r.sharedMaterial = player.sparkle.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        grimcat.Play();
    }

    void Emeto(Vector3 ku, int sa, Color ngjyra, float shpejt)
    {
        if (grimcat == null) return;
        var p = new ParticleSystem.EmitParams { position = ku, startColor = ngjyra, applyShapeToPosition = true };
        for (int i = 0; i < sa; i++)
        {
            p.velocity = Random.onUnitSphere * Random.Range(shpejt * 0.4f, shpejt) + Vector3.up * shpejt * 0.3f;
            grimcat.Emit(p, 1);
        }
    }

    // ---------------- HUD ----------------
    void OnGUI()
    {
        if (!On || Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (gm == null || !gm.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (stAfer == null)
        {
            stAfer = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            stPike = new GUIStyle(stAfer); stShum = new GUIStyle(stAfer);
        }
        // shumëzuesi: gur i rrumbullakët majtas panelit të pikëve
        float R = 30f * s;
        var c = new Vector2(W - HudStili.DjathtasI - 14 * s - 220 * s - 12 * s - R, HudStili.LartI + 14 * s + 47 * s);
        if (Identiteti.On && GameManager.PiketRect.width > 0f) c = new Vector2(GameManager.PiketRect.xMax + 12 * s + R, GameManager.PiketRect.center.y);   // IDENTITETI: djathtas panelit
        float pulsi = 1f + 0.35f * Mathf.Clamp01(1f - (Time.unscaledTime - komboKoha) / 0.35f);
        HudStili.GuriRreth(c, R * pulsi, Shumezuesi > 1 ? 1f : 0.55f);
        if (Shumezuesi > 1) HudStili.Unaze(c, R * pulsi, 3f * s, monedhaRadhazi / (float)Mathf.Max(1, C.monedhaPerNivel), HudStili.Ari);
        stShum.fontSize = Mathf.RoundToInt(26 * s * pulsi);
        stShum.normal.textColor = Shumezuesi > 1 ? HudStili.Ari : new Color(1f, 1f, 1f, 0.6f);
        HudStili.Tekst(new Rect(c.x - R * 1.5f, c.y - R, R * 3f, R * 2f), shumTekst, stShum, s);

        // "AFËR!" në mes, sipër Artës: zmadhohet dhe zbehet
        float k = (Time.unscaledTime - aferKoha) / 0.9f;
        if (k >= 0f && k < 1f)
        {
            float shk = 1f + 0.5f * (1f - Mathf.Clamp01(k / 0.15f));
            float a = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
            stAfer.fontSize = Mathf.RoundToInt(64 * s * shk);
            stAfer.normal.textColor = new Color(0.65f, 0.95f, 1f);
            HudStili.Tekst(new Rect(0, H * 0.24f - 40 * s, W, 80 * s), "AFËR!", stAfer, s, a);
            stPike.fontSize = Mathf.RoundToInt(30 * s);
            stPike.normal.textColor = HudStili.Ari;
            HudStili.Tekst(new Rect(0, H * 0.24f + 34 * s, W, 40 * s), aferTekst, stPike, s, a);
        }
    }
}
