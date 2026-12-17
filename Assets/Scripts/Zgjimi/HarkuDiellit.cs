using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Tempulli i Humbur - Harku i Diellit: armë e lashtë kundër Dragoit (pjesë e çelësit "Dragoi").
//  - 3 copa harku dalin gjatë vrapit (më shpesh në rrugën e rrezikshme dhe në atë sekrete); merren duke kaluar mbi to
//  - me 3 copa, kur Dragoi shihet: Q / butoni me hark (djathtas) → Arta nxjerr harkun, e tend dhe gjuan një shigjetë drite
//  - ndjekja: Dragoi trembet dhe largohet për "harkuTrembja" sekonda; boss-i: goditja vlen sa një statujë e rrëzuar
//  - pas gjuajtjes copat rinisin nga 0 (copat kalojnë nëpër portale bashkë me Artën)
// Animacioni: IK e duarve të ArtaRig (dora e majtë shtrihet me harkun drejt Dragoit, e djathta tërheq kordën te gjoksi)
// dhe koka shikon Dragoin. Harku dhe shigjeta ndërtohen me kod (pa skedarë).
public class HarkuDiellit : MonoBehaviour
{
    public static HarkuDiellit I { get; private set; }
    public PlayerController player;
    public static int Copat;                      // 0..3
    public static int NrCopa, NrGjuajtje, NrGoditje;   // për testet
    public static Rect ButoniRect;                // koordinata GUI (MatesiFuqise s'e numëron si prekje)
    const int Nevojiten = 3;
    const float Trembja = 20f;                    // sa sekonda largohet Dragoi pas goditjes

    static bool On => Kulshedra.On && TempulliZgjohet.On;
    public static bool Gati => Copat >= Nevojiten;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { I = null; Copat = 0; NrCopa = 0; NrGjuajtje = 0; NrGoditje = 0; ButoniRect = default; aktiveCopa = 0; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<HarkuDiellit>().player = p;
    }

    void Awake()
    {
        I = this; useGUILayout = false;
        if (!Udhetimi.NeUdhetim) Copat = 0;   // vrap i ri (portali i ruan copat)
        aktiveCopa = 0;
    }
    void OnDestroy() { if (I == this) I = null; ArtaRig.HarkW = 0f; }

    // ---------------- copat (i krijon TrackSpawner pas bashkimit të mesh-eve) ----------------
    static int aktiveCopa;
    public static bool DuhetCope(bool rrezik, bool sekret)
    {
        if (!On || I == null || Copat + aktiveCopa >= Nevojiten || aktiveCopa > 0) return false;
        float m = sekret ? 0.5f : rrezik ? 0.3f : (TempulliZgjohet.Shkalla >= 1 ? 0.06f : 0f);
#if UNITY_EDITOR
        if (PlayerController.Autopilot) m = 1f;   // testet automatike: copë në çdo segment të lejuar
#endif
        return Random.value < m;
    }

    static Material matDrite;
    static Material MatDrite()
    {
        if (matDrite != null) return matDrite;
        var sp = TrackSpawner.Instance;
        var baza = sp != null ? (sp.glow != null ? sp.glow : sp.gold) : null;
        matDrite = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matDrite.name = "Harku_Drita";
        var c = new Color(1f, 0.85f, 0.45f);
        if (matDrite.HasProperty("_BaseColor")) matDrite.SetColor("_BaseColor", c);
        if (matDrite.HasProperty("_Color")) matDrite.SetColor("_Color", c);
        matDrite.EnableKeyword("_EMISSION");
        if (matDrite.HasProperty("_EmissionColor")) matDrite.SetColor("_EmissionColor", new Color(3.2f, 2.3f, 0.9f));
        return matDrite;
    }

    public static void KrijoCope(Transform prind, Vector3 pozLokale)
    {
        var g = new GameObject("Copa_Harkut");
        g.transform.SetParent(prind, false);
        g.transform.localPosition = pozLokale;
        var m = MatDrite();
        // copë harku: tre kube të lakuar si një pjesë hark-u, rrotullohet dhe noton
        for (int i = 0; i < 3; i++)
        {
            float a = (i - 1) * 28f * Mathf.Deg2Rad;
            var k = Pjese(g.transform, PrimitiveType.Cube, new Vector3(Mathf.Sin(a) * 0.45f, Mathf.Cos(a) * 0.45f - 0.45f, 0f), new Vector3(0.1f, 0.34f, 0.1f), m);
            k.localRotation = Quaternion.Euler(0f, 0f, -(i - 1) * 28f);
        }
        Pjese(g.transform, PrimitiveType.Sphere, new Vector3(0f, -0.05f, 0f), Vector3.one * 0.22f, m);
        g.AddComponent<CopaHarkut>();
        aktiveCopa++;
    }

    internal static void CopaUZhduk() { aktiveCopa = Mathf.Max(0, aktiveCopa - 1); }

    internal void MerrCopen()
    {
        if (Copat < Nevojiten) { Copat++; NrCopa++; }
        njoftimKoha = Time.unscaledTime;
        if (player != null) player.OnEvent?.Invoke("gati");   // tingulli i fuqisë
    }

    static Transform Pjese(Transform prind, PrimitiveType lloji, Vector3 poz, Vector3 shk, Material m)
    {
        var g = GameObject.CreatePrimitive(lloji);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(prind, false);
        g.transform.localPosition = poz; g.transform.localScale = shk;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    // ---------------- gjuajtja ----------------
    enum Faza { Asgje, Tendosja, Fluturimi, Pas }
    Faza faza = Faza.Asgje;
    float fKoha, njoftimKoha = -100f, goditjaKoha = -100f;
    Transform harku, korda, shigjeta;
    Vector3 shNga, cakuFundit;
    bool neBoss;
    const float KohaTendosjes = 0.38f, KohaFluturimit = 0.32f, KohaPas = 0.35f;

    static bool DragoiShihet => Kulshedra.I != null && Kulshedra.I.Dukshem;
    bool MundTeGjuaje => On && Gati && faza == Faza.Asgje && player != null && !player.IsDead && !player.OnZipline && !player.IsSliding
                         && GameManager.Instance != null && GameManager.Instance.Playing && DragoiShihet;

    void Update()
    {
        if (player == null) return;
        if (faza == Faza.Asgje)
        {
#if UNITY_EDITOR
            if (PlayerController.Autopilot && DragoiShihet && Copat < Nevojiten && Random.value < 0.01f) Copat = Nevojiten;   // testet: provo gjuajtjen
#endif
            if (MundTeGjuaje && (Shtypur() || (PlayerController.Autopilot && Random.value < 0.02f))) Nis();
            return;
        }
        float t = Time.time - fKoha;
        Vector3 caku = Caku();
        switch (faza)
        {
            case Faza.Tendosja:
                ArtaRig.HarkW = Mathf.Clamp01(t / 0.15f);
                if (t >= KohaTendosjes)
                {
                    faza = Faza.Fluturimi; fKoha = Time.time;
                    shNga = harku != null ? harku.position : player.transform.position + Vector3.up * 1.4f;
                    shigjeta.gameObject.SetActive(true);
                    shigjeta.position = shNga;
                    player.OnEvent?.Invoke("whoosh");
                    NrGjuajtje++;
                }
                break;
            case Faza.Fluturimi:
            {
                float k = Mathf.Clamp01(t / KohaFluturimit);
                Vector3 p = Vector3.Lerp(shNga, caku, k * k * (3f - 2f * k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                Vector3 d = p - shigjeta.position;
                if (d.sqrMagnitude > 1e-5f) shigjeta.rotation = Quaternion.LookRotation(d);
                shigjeta.position = p;
                if (k >= 1f) Godit();
                break;
            }
            case Faza.Pas:
                ArtaRig.HarkW = Mathf.Clamp01(1f - t / KohaPas);
                if (t >= KohaPas) Mbaro();
                break;
        }
        if (player.IsDead || player.OnZipline) Mbaro();
    }

    Vector3 Caku()
    {
        if (Kulshedra.I != null) cakuFundit = Kulshedra.I.KokaPoz;
        return cakuFundit;
    }

    void Nis()
    {
        Pergatit();
        faza = Faza.Tendosja; fKoha = Time.time;
        neBoss = Boss.Aktiv;
        Copat = 0;
        cakuFundit = Caku();
        harku.gameObject.SetActive(true);
#if UNITY_EDITOR
        if (PlayerController.Autopilot) Invoke(nameof(Fotografo), 0.3f);   // testet: pamja e tendosjes
#endif
    }

#if UNITY_EDITOR
    void Fotografo()
    {
        try { System.IO.Directory.CreateDirectory("Logs/anim_pamje/harku"); ScreenCapture.CaptureScreenshot("Logs/anim_pamje/harku/gjuajtja_" + NrGjuajtje + ".png"); } catch { }
    }
#endif

    void Godit()
    {
        NrGoditje++;
        goditjaKoha = Time.unscaledTime;
        if (shigjeta != null) shigjeta.gameObject.SetActive(false);
        Shperthim(cakuFundit);
        var gm = GameManager.Instance;
        if (gm != null && gm.cam != null) gm.cam.Shake(0.25f);
        if (neBoss && Boss.I != null && Boss.Aktiv) Boss.I.GoditjeHarku();
        else if (Kulshedra.I != null) { Kulshedra.I.Goditu(); Kulshedra.I.Trembet(Trembja); }
        faza = Faza.Pas; fKoha = Time.time;
    }

    void Mbaro()
    {
        faza = Faza.Asgje;
        ArtaRig.HarkW = 0f;
        if (harku != null) harku.gameObject.SetActive(false);
        if (shigjeta != null) shigjeta.gameObject.SetActive(false);
    }

    ParticleSystem shkendijat;
    void Shperthim(Vector3 ku)
    {
        if (shkendijat == null && player.sparkle != null)
        {
            shkendijat = Instantiate(player.sparkle);
            var main = shkendijat.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
        }
        if (shkendijat == null) return;
        shkendijat.transform.position = ku;
        var ep = new ParticleSystem.EmitParams { startColor = new Color(1f, 0.85f, 0.4f) };
        for (int i = 0; i < 40; i++)
        {
            ep.velocity = Random.insideUnitSphere * 7f;
            ep.startSize = Random.Range(0.15f, 0.4f);
            ep.startLifetime = Random.Range(0.4f, 0.9f);
            shkendijat.Emit(ep, 1);
        }
    }

    void Pergatit()
    {
        if (harku != null) return;
        var m = MatDrite();
        // harku: hark me 9 copa (e lakuar), korda e hollë; qëndron vertikal në dorën e majtë
        harku = new GameObject("Harku_Diellit").transform;
        const int n = 9; const float R = 0.62f, kendi = 110f;
        for (int i = 0; i < n; i++)
        {
            float a = (-kendi * 0.5f + kendi * i / (n - 1)) * Mathf.Deg2Rad;
            var k = Pjese(harku, PrimitiveType.Cube, new Vector3(0f, Mathf.Sin(a) * R, Mathf.Cos(a) * R - R), new Vector3(0.05f, 0.16f, 0.05f), m);
            k.localRotation = Quaternion.Euler(-a * Mathf.Rad2Deg, 0f, 0f);
        }
        float kh = Mathf.Sin(kendi * 0.5f * Mathf.Deg2Rad) * R, kz = Mathf.Cos(kendi * 0.5f * Mathf.Deg2Rad) * R - R;
        korda = Pjese(harku, PrimitiveType.Cube, new Vector3(0f, 0f, kz), new Vector3(0.012f, kh * 2f, 0.012f), m);
        harku.gameObject.SetActive(false);
        // shigjeta e dritës me dritë të vogël
        shigjeta = new GameObject("Shigjeta_Drites").transform;
        Pjese(shigjeta, PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.07f, 1.1f), m);
        Pjese(shigjeta, PrimitiveType.Cube, new Vector3(0f, 0f, 0.58f), new Vector3(0.16f, 0.16f, 0.16f), m).localRotation = Quaternion.Euler(45f, 0f, 45f);
        var l = shigjeta.gameObject.AddComponent<Light>();
        l.type = LightType.Point; l.range = 6f; l.intensity = 3f; l.color = new Color(1f, 0.85f, 0.45f); l.shadows = LightShadows.None;
        shigjeta.gameObject.SetActive(false);
    }

    // harku ndjek dorën e majtë pas animacionit dhe IK-së
    void LateUpdate()
    {
        if (harku == null || !harku.gameObject.activeSelf || player == null || player.animator == null) return;
        var dora = player.animator.GetBoneTransform(HumanBodyBones.LeftHand);
        var gjoksi = player.animator.GetBoneTransform(HumanBodyBones.Chest);
        Vector3 dir = Caku() - (gjoksi != null ? gjoksi.position : player.transform.position + Vector3.up * 1.4f);
        if (dir.sqrMagnitude < 0.01f) dir = player.Forward;
        dir.Normalize();
        if (dora != null) harku.position = dora.position;
        harku.rotation = Quaternion.LookRotation(dir, Vector3.up);
        // korda tërhiqet gjatë tendosjes
        float tend = faza == Faza.Tendosja ? Mathf.Clamp01((Time.time - fKoha) / KohaTendosjes) : 0f;
        if (korda != null) korda.localPosition = new Vector3(0f, 0f, Mathf.Lerp(-0.18f, -0.55f, tend));
        ArtaRig.HarkDrejtimi = dir;
        ArtaRig.HarkCaku = Caku();
    }

    // ---------------- hyrja: Q ose butoni ----------------
    bool Shtypur()
    {
        if (Tastiera.Shtypur(KeyCode.Q)) return true;
        var r = ButoniRect;
        if (r.width <= 0f) return false;
        r.xMin -= r.width * 0.2f; r.yMin -= r.height * 0.2f; r.xMax += r.width * 0.2f; r.yMax += r.height * 0.2f;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null && k.qKey.wasPressedThisFrame) return true;
        var ts = Touchscreen.current;
        if (ts != null)
            foreach (var tc in ts.touches)
                if (tc.press.wasPressedThisFrame)
                {
                    Vector2 p = tc.position.ReadValue();
                    if (r.Contains(new Vector2(p.x, Screen.height - p.y))) return true;
                }
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame)
        {
            Vector2 p = m.position.ReadValue();
            if (r.Contains(new Vector2(p.x, Screen.height - p.y))) return true;
        }
#else
        if (Input.GetKeyDown(KeyCode.Q)) return true;
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 p = Input.mousePosition;
            if (r.Contains(new Vector2(p.x, Screen.height - p.y))) return true;
        }
#endif
        return false;
    }

    // ---------------- HUD: butoni me hark, 3 pikat e copave, njoftimet ----------------
    GUIStyle st, stV;
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (!On || player == null || gm == null || !gm.HudVisible || !gm.Playing || player.IsDead) { ButoniRect = default; return; }
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height, t = Time.unscaledTime;
        if (st == null)
        {
            st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            stV = new GUIStyle(st);
        }
        float R = 32f * s;
        var c = new Vector2(W - HudStili.DjathtasI - 16f * s - R, H * 0.52f);
        ButoniRect = new Rect(c.x - R, c.y - R, R * 2f, R * 2f);
        bool mund = MundTeGjuaje;
        if (mund) HudStili.Shkelqim(c, R * 2.1f, new Color(1f, 0.8f, 0.35f, 0.55f + 0.3f * Mathf.Sin(t * 7f)));
        HudStili.GuriRreth(c, R, Gati ? 1f : 0.6f);
        // ikona: hark (gjysmë unaze) dhe shigjetë
        var ng = Gati ? new Color(1f, 0.86f, 0.4f) : new Color(0.75f, 0.72f, 0.65f, 0.8f);
        HudStili.Unaze(c + new Vector2(-R * 0.15f, 0f), R * 0.5f, 3f * s, 0.5f, ng, 24);
        var gc = GUI.color; GUI.color = ng;
        GUI.DrawTexture(new Rect(c.x - R * 0.55f, c.y - 1.5f * s, R * 1.1f, 3f * s), Texture2D.whiteTexture);
        GUI.color = gc;
        // tri pikat e copave
        for (int i = 0; i < Nevojiten; i++)
        {
            var pc = new Vector2(c.x - R * 0.6f + i * R * 0.6f, c.y + R + 10f * s);
            HudStili.RrethPlot(pc, 6f * s, i < Copat ? new Color(1f, 0.82f, 0.35f) : new Color(0f, 0f, 0f, 0.5f));
        }
        st.fontSize = Mathf.RoundToInt(13 * s); st.normal.textColor = HudStili.Ari;
        string et = mund ? (Application.isMobilePlatform ? "PREK!" : "Q") : Gati ? "GATI" : Copat + "/" + Nevojiten;
        HudStili.Tekst(new Rect(c.x - R * 1.5f, c.y + R + 16f * s, R * 3f, 20f * s), et, st, s * 0.5f);

        // njoftimet në mes
        float kn = t - njoftimKoha, kg = t - goditjaKoha;
        string tx = null; float a = 0f;
        if (kn < 1.6f) { tx = Gati ? "HARKU I DIELLIT GATI!" : "COPË HARKU " + Copat + "/" + Nevojiten; a = Mathf.Clamp01((1.6f - kn) * 2f); }
        if (kg < 1.8f) { tx = neBoss ? "GODITJE!" : "DRAGOI U TREMB!"; a = Mathf.Clamp01((1.8f - kg) * 2f); }
        if (tx != null)
        {
            stV.fontSize = Mathf.RoundToInt(40 * s); stV.normal.textColor = new Color(1f, 0.85f, 0.4f);
            HudStili.Tekst(new Rect(0, H * 0.28f, W, 60 * s), tx, stV, s, a);
        }
    }
}

// copa e harkut në shteg: rrotullohet, noton dhe merret kur Arta kalon pranë
public class CopaHarkut : MonoBehaviour
{
    float y0, faza;
    bool marre;
    void Start() { y0 = transform.localPosition.y; faza = Random.value * 6f; }
    void OnDestroy() { HarkuDiellit.CopaUZhduk(); }
    void Update()
    {
        var lp = transform.localPosition; lp.y = y0 + Mathf.Sin(Time.time * 2.5f + faza) * 0.15f; transform.localPosition = lp;
        transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
        var h = HarkuDiellit.I;
        if (marre || h == null || h.player == null || h.player.IsDead) return;
        Vector3 d = transform.position - (h.player.transform.position + Vector3.up * 1.0f);
        if (d.sqrMagnitude < 1.5f * 1.5f)
        {
            marre = true;
            h.MerrCopen();
            Destroy(gameObject);
        }
    }
}
