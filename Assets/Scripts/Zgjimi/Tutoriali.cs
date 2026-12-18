using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Tempulli i Humbur - Faza 7 e zgjimit: tutoriali i nisjes së parë (çelësi Tutoriali), ~15–20 s.
// Hapat: ndërro korsi → kërce → rrëshqit → AFËR → mos u pengo dy herë. Secili mbaron kur lojtari e bën veprimin
// (ose pas "tutorialiHapi" sekondash). Udhëzimet ndryshojnë sipas pajisjes: prekje (fshi gishtin) ose tastierë.
// Shfaqet vetëm një herë (PlayerPrefs "Zgjimi_TutorialiBere"); autopiloti i testeve s'e sheh.
public class Tutoriali : MonoBehaviour
{
    public PlayerController player;
    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Tutoriali);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;
    const string Celesi = "Zgjimi_TutorialiBere";

    // për panelin e cilësimeve: rinis tutorialin
    public static void Rinis() { PlayerPrefs.DeleteKey(Celesi); PlayerPrefs.Save(); }
    public static int NrHapa;   // për testet

    int hapi = -1;
    float hapiKoha, mbaroiKoha = -100f;
    Vector3 nisjaPoz;
    bool uBe;
    GUIStyle st, stV;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RinisStatiket() { NrHapa = 0; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<Tutoriali>().player = p;
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.Tutoriali);
    }

    void Awake() { useGUILayout = false; }
    void Start() { if (player != null) player.OnEvent += Ngjarja; }
    void OnDestroy() { if (player != null) player.OnEvent -= Ngjarja; }

    static bool Prekje()
    {
#if ENABLE_INPUT_SYSTEM
        if (Application.isMobilePlatform) return true;
        return Touchscreen.current != null && Mouse.current == null;
#else
        return Application.isMobilePlatform;
#endif
    }

    void Ngjarja(string e)
    {
        if (hapi < 0) return;
        if ((hapi == 1 && e == "jump") || (hapi == 2 && e == "slide")) uBe = true;
        if (e == "turn") nisjaPoz = player.transform.position;
    }

    void Update()
    {
        if (!On || player == null || PlayerController.Autopilot || PlayerController.Demo) { hapi = -1; return; }
        var gm = GameManager.Instance;
        if (gm == null || !gm.Playing || player.IsDead) return;
        if (hapi < 0)
        {
            if (PlayerPrefs.GetInt(Celesi, 0) == 1 || Udhetimi.NeUdhetim || player.Distance > 30f) return;
            Fillo(0);
            return;
        }
        if (hapi == 0)
        {
            Vector3 d = player.transform.position - nisjaPoz;
            if (Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, player.Forward))) > 1.2f) uBe = true;
        }
        float t = Time.time - hapiKoha;
        // AFËR dhe pengimi janë vetëm këshilla: 3.5 s; veprimet presin deri në "tutorialiHapi" s
        float max = hapi >= 3 ? 3.5f : C.tutorialiHapi;
        if ((uBe && t > 0.9f) || t > max)
        {
            if (hapi >= 4) { hapi = -1; mbaroiKoha = Time.unscaledTime; PlayerPrefs.SetInt(Celesi, 1); PlayerPrefs.Save(); return; }
            Fillo(hapi + 1);
        }
    }

    void Fillo(int h)
    {
        hapi = h; hapiKoha = Time.time; uBe = false; NrHapa++;
        nisjaPoz = player.transform.position;
    }

    void OnGUI()
    {
        if (!On || Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (gm == null || !gm.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (st == null)
        {
            st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow, wordWrap = true };
            stV = new GUIStyle(st) { fontStyle = FontStyle.Italic };
        }
        if (hapi < 0)
        {
            float k = (Time.unscaledTime - mbaroiKoha) / 1.8f;
            if (k < 0f || k >= 1f) return;
            st.fontSize = Mathf.RoundToInt(30 * s); st.normal.textColor = HudStili.Ari;
            HudStili.Tekst(new Rect(0, H * 0.6f, W, 44 * s), "Gati! Vrapo sa më larg…", st, s, 1f - k);
            return;
        }
        bool prekje = Prekje();
        string titulli, udhezimi;
        switch (hapi)
        {
            case 0: titulli = "Ndërro korsi"; udhezimi = prekje ? "Fshi gishtin majtas ose djathtas" : "← →  ose  A D"; break;
            case 1: titulli = "Kërce"; udhezimi = prekje ? "Fshi gishtin lart" : "↑  W  ose  Space"; break;
            case 2: titulli = "Rrëshqit poshtë"; udhezimi = prekje ? "Fshi gishtin poshtë" : "↓  ose  S"; break;
            case 3: titulli = "AFËR!"; udhezimi = "Kalo shumë pranë pengesave pa i prekur: pikë shtesë dhe shumëzuesi rritet"; break;
            default: titulli = "Kujdes!"; udhezimi = "Pengimi i parë të ngadalëson; dy pengime radhazi dhe " + (Qente.NeKeteBote ? "qentë të kapin" : "rojtari të kap"); break;
        }
        float t = Time.time - hapiKoha;
        float a = Mathf.Clamp01(t / 0.25f) * (uBe ? Mathf.Clamp01(1f - (t - 0.5f) / 0.4f) : 1f);
        var r = new Rect(W * 0.5f - 260 * s, H * 0.58f, 520 * s, 104 * s);
        HudStili.Panel(r, 0.9f * a);
        st.fontSize = Mathf.RoundToInt(30 * s); st.normal.textColor = uBe ? new Color(0.6f, 1f, 0.6f) : HudStili.Ari;
        HudStili.Tekst(new Rect(r.x, r.y + 8 * s, r.width, 38 * s), uBe ? titulli + " - mirë!" : titulli, st, s, a);
        stV.fontSize = Mathf.RoundToInt(20 * s); stV.normal.textColor = Color.white;
        HudStili.Tekst(new Rect(r.x + 16 * s, r.y + 48 * s, r.width - 32 * s, 50 * s), udhezimi, stV, s, a);
        // pikat e hapave
        for (int i = 0; i < 5; i++)
            HudStili.RrethPlot(new Vector2(r.center.x + (i - 2) * 16 * s, r.yMax + 12 * s), 4f * s, i <= hapi ? HudStili.Ari : new Color(1f, 1f, 1f, 0.35f));
    }
}
