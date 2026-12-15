using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.VFX;

// Cilësia e grafikës, që loja të shkojë mirë edhe në laptopë të dobët (grafikë Intel/AMD e integruar).
//   E lartë - si më parë: cilësia "PC" (SSAO, Forward+, hije të buta, SMAA, bloom)
//   Mesme   - renderer-i "Mobile" (pa SSAO), hije më të afërta e të forta, FXAA, pishtarë më pak larg
//   E ulët  - si Mesme + rezolucion 75%, pa HDR/bloom/VFX, tekstura gjysmë-rezolucioni, shteg më i shkurtër,
//             më pak grimca e drita pishtarësh
//   Auto    - (parazgjedhja) hamendëson nga karta grafike; gjatë lojës, nëse FPS bien nën ~38, e ul vetë
//             nivelin dhe e mban mend për herën tjetër.
// Asetet e URP-së nuk ndryshohen: përdoren kopje gjatë lojës dhe në fund rikthehen origjinalet.
public static class Cilesia
{
    public const int Ulet = 0, Mesme = 1, Larte = 2, Auto = -1;
    public static readonly string[] Emrat = { "E ulët", "Mesme", "E lartë" };
    const string CelesiZgjedhjes = "Tempulli_Grafika", CelesiAuto = "Tempulli_GrafikaAuto";
    const float FpsMin = 38f;

    public static int Zgjedhur { get; private set; } = Auto;   // ç'ka zgjedhur lojtari
    public static int Aktiv { get; private set; } = Larte;      // niveli që po përdoret
    public static bool ShfaqFPS;

    // vlerat që lexojnë skriptet e tjera
    public static float Grimcat => Aktiv == Larte ? 1f : Aktiv == Mesme ? 0.6f : 0.35f;
    public static float LargesiaPishtareve => Aktiv == Larte ? 70f : Aktiv == Mesme ? 45f : 28f;
    public static float ShtegiPara => Aktiv == Larte ? 200f : Aktiv == Mesme ? 175f : 145f;
    public static bool DofBokeh => Aktiv == Larte;

    static int nivelOrigjinal = -1;
    static readonly Dictionary<int, RenderPipelineAsset> origjinalet = new Dictionary<int, RenderPipelineAsset>();
    static UniversalRenderPipelineAsset kopja;
    static int kopjaNiveli;
    static bool lidhur;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Nis()
    {
        Zgjedhur = PlayerPrefs.GetInt(CelesiZgjedhjes, Auto);
        Aktiv = Zgjedhur >= 0 ? Zgjedhur : PlayerPrefs.GetInt(CelesiAuto, Hamendeso());
        if (!lidhur) { Application.quitting += Rikthe; lidhur = true; }
        Zbato();
    }

    // hamendësim nga karta grafike (vetëm për Auto, herën e parë)
    static int Hamendeso()
    {
        if (Application.isMobilePlatform) return Mesme;
        string g = SystemInfo.graphicsDeviceName.ToLowerInvariant();
        int vram = SystemInfo.graphicsMemorySize;
        bool integruar = g.Contains("intel") || g.Contains("uhd") || g.Contains("iris") || g.Contains("radeon(tm) graphics")
                         || g.Contains("radeon graphics") || g.Contains("vega") || g.Contains("microsoft basic");
        int niv = integruar ? (g.Contains("iris xe") || g.Contains("arc") || g.Contains("780m") || g.Contains("680m") ? Mesme : Ulet)
                            : (vram > 0 && vram < 2500 ? Mesme : Larte);
        Debug.Log("Tempulli: karta grafike \"" + SystemInfo.graphicsDeviceName + "\" (" + vram + " MB) -> grafika " + Emrat[niv] + " (Auto)");
        return niv;
    }

    public static void Zgjidh(int niveli)
    {
        Zgjedhur = niveli;
        PlayerPrefs.SetInt(CelesiZgjedhjes, niveli);
        Aktiv = niveli >= 0 ? niveli : PlayerPrefs.GetInt(CelesiAuto, Hamendeso());
        PlayerPrefs.Save();
        Zbato();
        ZbatoSkenen();
    }

    // Auto: FPS të ulëta -> një nivel më poshtë (mbahet mend)
    public static bool Ul()
    {
        if (Zgjedhur != Auto || Aktiv <= Ulet) return false;
        Aktiv--;
        PlayerPrefs.SetInt(CelesiAuto, Aktiv);
        PlayerPrefs.Save();
        Zbato();
        ZbatoSkenen();
        return true;
    }

    static int Indeksi(string emri)
    {
        var n = QualitySettings.names;
        for (int i = 0; i < n.Length; i++) if (n[i] == emri) return i;
        return -1;
    }

    // ---------- cilësimet globale: niveli i cilësisë dhe kopja e asetit të URP ----------
    static void Zbato()
    {
        if (nivelOrigjinal < 0) nivelOrigjinal = QualitySettings.GetQualityLevel();
        int pc = Indeksi("PC"), mob = Indeksi("Mobile");
        if (Application.isMobilePlatform) pc = -1;   // në telefon mbetet niveli i tij
        int cak = Aktiv == Larte ? (pc >= 0 ? pc : nivelOrigjinal) : (mob >= 0 ? mob : nivelOrigjinal);

        // kopja e mëparshme: hiqet nga niveli ku ishte vendosur (rikthehet origjinali i atij niveli)
        if (kopja != null)
        {
            if (QualitySettings.GetQualityLevel() != kopjaNiveli) QualitySettings.SetQualityLevel(kopjaNiveli, false);
            QualitySettings.renderPipeline = origjinalet.TryGetValue(kopjaNiveli, out var o) ? o : null;
            Object.Destroy(kopja); kopja = null;
        }
        if (QualitySettings.GetQualityLevel() != cak) QualitySettings.SetQualityLevel(cak, true);

        // aseti origjinal i këtij niveli (ruhet një herë; kopja jonë s'merret kurrë për origjinal)
        if (!origjinalet.TryGetValue(cak, out var orig))
        {
            orig = QualitySettings.renderPipeline;
            if (orig != null && orig.name.EndsWith("(Tempulli)")) orig = null;
            origjinalet[cak] = orig;
        }

        var baza = (orig != null ? orig : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if (Aktiv < Larte && baza != null)
        {
            kopja = Object.Instantiate(baza);
            kopja.name = baza.name + " (Tempulli)";
            kopja.msaaSampleCount = 1;
            if (Aktiv == Mesme)
            {
                kopja.renderScale = 1f;
                kopja.shadowDistance = 45f;
                kopja.shadowCascadeCount = 2;
                kopja.mainLightShadowmapResolution = 1024;
            }
            else
            {
                kopja.renderScale = 0.75f;
                kopja.upscalingFilter = UpscalingFilterSelection.Linear;
                kopja.supportsHDR = false;
                kopja.shadowDistance = 25f;
                kopja.shadowCascadeCount = 1;
                kopja.mainLightShadowmapResolution = 512;
            }
            QualitySettings.renderPipeline = kopja;
            kopjaNiveli = cak;
        }
        QualitySettings.globalTextureMipmapLimit = Aktiv == Ulet ? 1 : 0;
        QualitySettings.anisotropicFiltering = Aktiv == Ulet ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
        QualitySettings.lodBias = Aktiv == Ulet ? 0.7f : Aktiv == Mesme ? 1f : 2f;
        // skin-i i Artës: 2 kocka për kulm në grafikën e ulët (animacioni kushton më pak; dallimi s'shihet nga kamera)
        QualitySettings.skinWeights = Aktiv == Ulet ? SkinWeights.TwoBones : SkinWeights.FourBones;
        // VSync: ritëm i qetë, pa çarje të figurës. Në monitorë 120/144 Hz CilesiaMatesi e fik nëse loja s'e mban dot
        // ritmin e monitorit (përndryshe frame-t kërcejnë 7 -> 14 ms dhe vrapi duket me "lag")
        if (!Application.isMobilePlatform)
        {
            QualitySettings.vSyncCount = VSyncFikur ? 0 : 1;
            Application.targetFrameRate = VSyncFikur ? Rifreskimi : -1;
        }
    }

    // VSync-u u fik për këtë sesion (monitor i shpejtë që loja s'e arrin)
    public static bool VSyncFikur;
    public static int Rifreskimi
    {
        get
        {
            double hz = Screen.currentResolution.refreshRateRatio.value;
            return hz > 1.0 ? Mathf.RoundToInt((float)hz) : 60;
        }
    }

    // ---------- skena: kamera, dielli, VFX, bloom, gjatësia e shtegut ----------
    static GameObject vellim;

    public static void ZbatoSkenen()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
                data.antialiasing = Aktiv == Larte ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                                  : Aktiv == Mesme ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            cam.farClipPlane = Aktiv == Ulet ? 280f : 400f;
        }
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l.shadows != LightShadows.None)
                l.shadows = Aktiv == Larte ? LightShadows.Soft : LightShadows.Hard;
        foreach (var v in Object.FindObjectsByType<VisualEffect>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            v.gameObject.SetActive(Aktiv != Ulet);   // pluhuri/mjegulla VFX Graph (compute) - vetëm kur ka fuqi
        var sp = Object.FindAnyObjectByType<TrackSpawner>();
        if (sp != null) sp.viewDistance = ShtegiPara;

        // bloom-i fiket në nivelin e ulët (Volume me përparësi mbi atë të skenës)
        if (vellim != null) { Object.Destroy(vellim); vellim = null; }
        if (Aktiv == Ulet)
        {
            vellim = new GameObject("Grafika_EUlet");
            var v = vellim.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 60f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.Add<Bloom>(true).intensity.Override(0f);
            v.sharedProfile = p;
        }
    }

    // në fund (edhe kur ndalet Play në Editor): rikthe asetet dhe nivelin origjinal
    static void Rikthe()
    {
        foreach (var kv in origjinalet)
        {
            if (QualitySettings.GetQualityLevel() != kv.Key) QualitySettings.SetQualityLevel(kv.Key, false);
            QualitySettings.renderPipeline = kv.Value;
        }
        if (nivelOrigjinal >= 0) QualitySettings.SetQualityLevel(nivelOrigjinal, false);
        if (kopja != null) Object.Destroy(kopja);
        kopja = null;
        origjinalet.Clear();
        nivelOrigjinal = -1;
        QualitySettings.globalTextureMipmapLimit = 0;
    }
}

// Matësi i FPS-ve (Auto ul cilësinë kur loja s'ecën mirë), numri i FPS-ve (tasti F) dhe zgjedhja te menuja.
// Shtohet nga GameManager.
public class CilesiaMatesi : MonoBehaviour
{
    float shuma, koha, pritje = 4f, mesazhKoha = -10f, fpsShfaq, fpsKoha;
    int frame, fpsFrame;
    string fpsTeksti = "";
    static readonly string[] fpsNumrat = new string[241];
    GUIStyle st, stVogel;

    // ---- regjistri i ngecjeve: çdo frame shumë më i ngadaltë se mesatarja, me lëvizjen e fundit dhe GC ----
    // shkruhet në Logs/tempulli_ngecjet.txt (editor) ose persistentDataPath (build) kur mbyllet loja
    readonly System.Text.StringBuilder ngecjet = new System.Text.StringBuilder();
    int ngecjeSa, gcPara;
    float mesatarja = 1f / 60f;
    string ngjarjaFundit = "-"; float ngjarjaKoha = -10f;
    bool degjon;

    void Awake()
    {
        useGUILayout = false;
        gameObject.AddComponent<FrameKoha>();
        gameObject.AddComponent<FrameKohaFundi>();
    }

    void Ngjarje(string e) { ngjarjaFundit = e; ngjarjaKoha = Time.unscaledTime; }

    void RegjistroNgecjen(float dt, GameManager gm)
    {
        if (!degjon && gm != null && gm.player != null) { gm.player.OnEvent += Ngjarje; degjon = true; }
        int gc = System.GC.CollectionCount(0);
        bool ngecje = gm != null && gm.Playing && Time.frameCount > 30 && dt > Mathf.Max(0.045f, mesatarja * 2.5f);
        if (ngecje && ngecjeSa < 300)
        {
            ngecjeSa++;
            float paraSa = Time.unscaledTime - ngjarjaKoha;
            ngecjet.Append(Time.realtimeSinceStartup.ToString("0.00")).Append(" s  frame ").Append((dt * 1000f).ToString("0"))
                   .Append(" ms (mesatarja ").Append((mesatarja * 1000f).ToString("0")).Append(" ms)");
            if (paraSa < 0.6f) ngjarjet(paraSa);
            if (gc != gcPara) ngecjet.Append("  GC!");
            // ku shkoi koha e frame-it të kaluar: skriptet+animacioni, ndërtimi i shtegut; pjesa tjetër = vizatimi / Editor-i
            var fk = FrameKoha.Para;
            ngecjet.Append("  | skriptet+anim ").Append(fk.skriptet.ToString("0")).Append(" ms");
            if (fk.ndertimi > 0.5f) ngecjet.Append(", shtegu ").Append(fk.ndertimi.ToString("0")).Append(" ms (").Append(fk.emri).Append(fk.rindertime > 0 ? " +" + fk.rindertime + " rindërtime" : "").Append(')');
            if (fk.fshirja > 0.5f) ngecjet.Append(", fshirja ").Append(fk.fshirja.ToString("0")).Append(" ms");
            ngecjet.Append(", vizatimi/tjetër ").Append(Mathf.Max(0f, dt * 1000f - fk.skriptet).ToString("0")).Append(" ms");
            ngecjet.Append("  grafika ").Append(Cilesia.Emrat[Cilesia.Aktiv]).Append('\n');
        }
        gcPara = gc;
        if (!ngecje) mesatarja = Mathf.Lerp(mesatarja, dt, 0.05f);

        void ngjarjet(float sa) => ngecjet.Append("  pas '").Append(ngjarjaFundit).Append("' (").Append((sa * 1000f).ToString("0")).Append(" ms)");
    }

    // Monitor 120/144 Hz me VSync: nëse loja jep p.sh. 100 FPS, VSync-u e shfaq çdo frame herë 7 ms e herë 14 ms
    // (gjysma e ritmit) -> lëvizja dridhet edhe pse FPS-të janë të larta. Atëherë VSync fiket dhe kufiri
    // bëhet ritmi i monitorit: frame-t dalin të njëtrajtshme (me G-Sync/FreeSync pa asnjë çarje).
    float vsKoha; int vsFrame;
    void KontrolloVSync(float dt, GameManager gm)
    {
        if (Application.isMobilePlatform || Application.isEditor || Cilesia.VSyncFikur || QualitySettings.vSyncCount == 0) return;
        int hz = Cilesia.Rifreskimi;
        if (hz < 90 || gm == null || !gm.Playing) { vsKoha = 0f; vsFrame = 0; return; }
        vsKoha += dt; vsFrame++;
        if (vsKoha < 3f) return;
        float fps = vsFrame / vsKoha;
        vsKoha = 0f; vsFrame = 0;
        if (fps < hz * 0.93f)
        {
            Cilesia.VSyncFikur = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = hz;
            Debug.Log("Tempulli: monitor " + hz + " Hz, loja jep ~" + fps.ToString("0") + " FPS me VSync - VSync u fik (frame të njëtrajtshme)");
        }
    }

    void OnDestroy() => ShkruajNgecjet();
    void OnApplicationPause(bool p) { if (p) ShkruajNgecjet(); }

    void ShkruajNgecjet()
    {
        if (ngecjeSa == 0) return;
        try
        {
            string dir = Application.isEditor ? System.IO.Path.Combine(Application.dataPath, "..", "Logs") : Application.persistentDataPath;
            System.IO.Directory.CreateDirectory(dir);
            string f = System.IO.Path.Combine(dir, "tempulli_ngecjet.txt");
            System.IO.File.AppendAllText(f, "==== " + System.DateTime.Now + "  " + SystemInfo.graphicsDeviceName + " / " + SystemInfo.processorType + "\n" + ngecjet);
            Debug.Log("Tempulli: " + ngecjeSa + " ngecje u shkruan te " + System.IO.Path.GetFullPath(f));
        }
        catch (System.Exception e) { Debug.LogWarning("Tempulli: s'u shkrua regjistri i ngecjeve: " + e.Message); }
        ngecjet.Clear(); ngecjeSa = 0;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        float dt = Time.unscaledDeltaTime;
        RegjistroNgecjen(dt, gm);
        KontrolloVSync(dt, gm);
        // numri i FPS-ve në ekran (2 herë në sekondë, pa string të ri)
        fpsFrame++; fpsKoha += dt;
        if (fpsKoha >= 0.5f)
        {
            int f = Mathf.Clamp(Mathf.RoundToInt(fpsFrame / fpsKoha), 0, 240);
            if (fpsNumrat[f] == null) fpsNumrat[f] = "FPS " + f;
            fpsTeksti = fpsNumrat[f]; fpsShfaq = f;
            fpsFrame = 0; fpsKoha = 0f;
        }
#if ENABLE_INPUT_SYSTEM
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null && k.fKey.wasPressedThisFrame) Cilesia.ShfaqFPS = !Cilesia.ShfaqFPS;
#endif
        if (Tastiera.Shtypur(KeyCode.F)) Cilesia.ShfaqFPS = !Cilesia.ShfaqFPS;

        // Auto: mesatarja e FPS-ve në 4 s gjatë vrapit; nën ~38 -> një nivel më poshtë
        if (gm == null || !gm.Playing || Cilesia.Zgjedhur != Cilesia.Auto || Cilesia.Aktiv == Cilesia.Ulet) { shuma = 0; frame = 0; return; }
        if (pritje > 0f) { pritje -= dt; return; }   // pas nisjes/ndryshimit: pa matje (ngarkimi i shaderëve)
        shuma += dt; frame++;
        if (shuma < 4f) return;
        float fps = frame / shuma;
        shuma = 0; frame = 0;
        if (fps < 38f && Cilesia.Ul())
        {
            pritje = 6f;
            mesazhKoha = Time.unscaledTime;
            Debug.Log("Tempulli: FPS " + fps.ToString("0") + " - grafika u ul automatikisht në " + Cilesia.Emrat[Cilesia.Aktiv]);
        }
    }

    void OnGUI()
    {
        if (Event.current.type == EventType.Layout) return;
        var gm = GameManager.Instance;
        float s = HudStili.Shkalla;
        if (st == null)
        {
            st = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            stVogel = new GUIStyle(st) { fontStyle = FontStyle.Normal };
        }
        st.normal.textColor = Color.white; stVogel.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
        var old = GUI.color;

        // FPS (tasti F)
        if (Cilesia.ShfaqFPS && Event.current.type == EventType.Repaint)
        {
            st.fontSize = Mathf.RoundToInt(15 * s);
            var r = new Rect(HudStili.MajtasI + 16 * s, Screen.height - HudStili.PoshteI - 40 * s, 150 * s, 28 * s);
            if (Identiteti.On) r.x = Screen.width * 0.5f - 75 * s;   // IDENTITETI: poshtë majtas është matësi i fuqisë
            HudStili.Panel(r, 0.85f);
            GUI.color = fpsShfaq >= 55 ? new Color(0.6f, 1f, 0.6f) : fpsShfaq >= 35 ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.5f, 0.45f);
            GUI.Label(r, fpsTeksti, st);
            GUI.color = old;
        }

        // njoftimi kur Auto e ul cilësinë
        float m = Time.unscaledTime - mesazhKoha;
        if (m < 3f && Event.current.type == EventType.Repaint)
        {
            st.fontSize = Mathf.RoundToInt(18 * s);
            var r = new Rect(Screen.width * 0.5f - 210 * s, Screen.height * 0.12f, 420 * s, 36 * s);
            float a = Mathf.Clamp01((3f - m) * 2f);
            HudStili.Panel(r, a);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(r, "Grafika u ul në: " + Cilesia.Emrat[Cilesia.Aktiv], st);
            GUI.color = old;
        }

        // zgjedhja e grafikës: poshtë panelit të menusë / pauzës
        if (gm != null && gm.MenuOrPause) Zgjedhja(s);
    }

    static readonly string[] butonat = { "Auto", "E ulët", "Mesme", "E lartë" };
    static readonly string[] autoTeksti = { "Auto zgjodhi: E ulët", "Auto zgjodhi: Mesme", "Auto zgjodhi: E lartë" };

    void Zgjedhja(float s)
    {
        float W = Screen.width, H = Screen.height;
        float rowW = 600 * s, bh = 36 * s;
        float x = W * 0.5f - rowW * 0.5f;
        float y = Mathf.Min(H * 0.5f + 230 * s + 10 * s, H - HudStili.PoshteI - bh - (Cilesia.Zgjedhur == Cilesia.Auto ? 22 * s : 4 * s));
        st.fontSize = Mathf.RoundToInt(17 * s);
        stVogel.fontSize = Mathf.RoundToInt(13 * s);
        var old = GUI.color;

        float lw = 104 * s, gap = 6 * s, bw = (rowW - lw - 70 * s - gap * 5) / 4f;
        var lr = new Rect(x, y, lw, bh);
        if (Event.current.type == EventType.Repaint) { GUI.color = HudStili.Ari; GUI.Label(lr, "Grafika", st); GUI.color = old; }
        float bx = x + lw + gap;
        for (int i = 0; i < 4; i++)
        {
            int niv = i - 1;   // -1 Auto, 0 E ulët, 1 Mesme, 2 E lartë
            var r = new Rect(bx, y, bw, bh);
            bool zgjedhur = Cilesia.Zgjedhur == niv;
            if (Event.current.type == EventType.Repaint)
            {
                HudStili.Panel(r, zgjedhur ? 1f : 0.75f);
                if (zgjedhur) { GUI.color = new Color(HudStili.Ari.r, HudStili.Ari.g, HudStili.Ari.b, 0.35f); HudStili.Panel(r); }
                GUI.color = zgjedhur ? HudStili.Ari : Color.white;
                GUI.Label(r, butonat[i], st);
                GUI.color = old;
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !zgjedhur) { Cilesia.Zgjidh(niv); pritje = 6f; }
            bx += bw + gap;
        }
        // FPS (ndez/fik)
        var fr = new Rect(bx, y, 70 * s, bh);
        if (Event.current.type == EventType.Repaint)
        {
            HudStili.Panel(fr, Cilesia.ShfaqFPS ? 1f : 0.75f);
            GUI.color = Cilesia.ShfaqFPS ? HudStili.Ari : Color.white;
            GUI.Label(fr, "FPS", st);
            GUI.color = old;
        }
        if (GUI.Button(fr, GUIContent.none, GUIStyle.none)) Cilesia.ShfaqFPS = !Cilesia.ShfaqFPS;

        if (Cilesia.Zgjedhur == Cilesia.Auto && Event.current.type == EventType.Repaint)
            GUI.Label(new Rect(x + lw, y + bh + 2 * s, rowW - lw, 18 * s), autoTeksti[Cilesia.Aktiv], stVogel);
    }
}

// Matja e kohës brenda frame-it (për regjistrin e ngecjeve): nga Update-i i parë deri te LateUpdate-i i fundit
// (= skriptet + animacioni). Gjithçka tjetër në frame është vizatimi (CPU/GPU) ose Editor-i.
[DefaultExecutionOrder(-10000)]
public class FrameKoha : MonoBehaviour
{
    public struct Te { public float skriptet, ndertimi, fshirja; public int rindertime; public string emri; }
    public static Te Para;            // vlerat e frame-it të kaluar (lexohen në frame-in pasues)
    internal static double fillimi;
    void Update() { fillimi = Time.realtimeSinceStartupAsDouble; }
}

[DefaultExecutionOrder(10000)]
public class FrameKohaFundi : MonoBehaviour
{
    void LateUpdate()
    {
        FrameKoha.Para = new FrameKoha.Te
        {
            skriptet = (float)((Time.realtimeSinceStartupAsDouble - FrameKoha.fillimi) * 1000.0),
            ndertimi = TrackSpawner.PunaMs, fshirja = TrackSpawner.FshirjaMs,
            rindertime = TrackSpawner.RindertimeSa, emri = TrackSpawner.PunaEmri
        };
    }
}
