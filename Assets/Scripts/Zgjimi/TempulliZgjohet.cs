using UnityEngine;

// Tempulli i Humbur - Faza 3 e zgjimit: shkallët e zgjimit (çelësi TempulliZgjohet).
//  0 "Gjumi" (0–500 m)  →  1 "Tempulli lëviz" (~500 m)  →  2 "Kulshedra zgjohet" (~1000 m)  →  3 "Zemërimi" (~2000 m)
// Shkalla llogaritet nga distanca që nga fillimi i ciklit. Kur boss-i mposhtet (Faza 6) cikli rifillon nga shkalla 1,
// por më i vështirë (Cikli++). Kur ndryshon shkalla: dridhje e kamerës, dritë më e kuqe, gjëmim dhe tekst në ekran.
// Sistemet e tjera e dëgjojnë me eventin NdryshoiShkalla. Shtohet nga ZgjimiSistemet.
public class TempulliZgjohet : MonoBehaviour
{
    public static TempulliZgjohet I { get; private set; }
    public static int Shkalla { get; private set; }
    public static int Cikli { get; private set; }            // 0 = cikli i parë; rritet pas çdo boss-i
    public static event System.Action<int> NdryshoiShkalla;
    static float fillimiCiklit;                              // TotalDistance ku nisi cikli
    public static int MaxShkalla { get; private set; }       // për testet
    static float shkurtimi = 1f;                             // vetëm testet në Editor ("distanca=")

    public PlayerController player;

    static readonly string[] Titujt = { "", "TEMPULLI ZGJOHET…", "DRAGOI ZGJOHET…", "ZEMËRIMI I TEMPULLIT!" };
    static readonly string[] Nentitujt = { "", "Urat shemben, statujat shohin", "Mos u pengo: ai të ndjek", "Dragoi del përpara" };
    // BOTËT: titujt e shkallëve 2 dhe 3 sipas botës (Dragoi vetëm në Vullkan, qentë në Prishtinë)
    static readonly string[] TitujtQytet = { "", "QYTETI ZGJOHET…", "QENTË U TËRBUAN…", "KAOS NË RRUGË!" };
    static readonly string[] NentitujtQytet = { "", "Kujdes nga rruga", "Ata hedhin berllog në rrugë", "Mos u ndal!" };
    static readonly string[] NentitujtTjeter = { "", "Urat shemben, statujat shohin", "Statujat zemërohen", "Mos u ndal!" };
    static string Titulli(int s) => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Bota_Prishtina" ? TitujtQytet[s]
        : Kulshedra.NeKeteBote || s != 2 ? Titujt[s] : "TEMPULLI SHQETËSOHET…";
    static string Nentitulli(int s) => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Bota_Prishtina" ? NentitujtQytet[s]
        : Kulshedra.NeKeteBote ? Nentitujt[s] : NentitujtTjeter[s];

    float tekstKoha = -100f; int tekstShkalla;
    GUIStyle stTitulli, stNentitulli;
    Light dielli; Color dielliNgjyra; float dielliForca; bool kaDiell;
    float ndezja;                                            // vezullimi i dritës në kalim (1 → 0)
    AudioSource zeri;

    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.TempulliZgjohet);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis()
    {
        I = null; Shkalla = 0; Cikli = 0; fillimiCiklit = 0f; NdryshoiShkalla = null; MaxShkalla = 0;
#if UNITY_EDITOR
        shkurtimi = PlayerPrefs.GetFloat("Zgjimi_TestDistanca", 1f);
#endif
    }

    void Awake()
    {
        I = this;
        useGUILayout = false;
        if (!Udhetimi.NeUdhetim) { Shkalla = 0; Cikli = 0; fillimiCiklit = 0f; }   // vrap i ri (portali e ruan shkallën)
    }

    void OnDestroy()
    {
        if (I == this) I = null;
        if (kaDiell && dielli != null) { dielli.color = dielliNgjyra; dielli.intensity = dielliForca; }
    }

    // pragjet në metra që nga fillimi i ciklit; pas boss-it cikli nis te shkalla 1
    public static int ShkallaPer(float d, int cikli)
    {
        if (d >= C.shkalla3Distanca * shkurtimi) return 3;
        if (d >= C.shkalla2Distanca * shkurtimi) return 2;
        if (d >= C.shkalla1Distanca * shkurtimi || cikli > 0) return 1;
        return 0;
    }

    // Faza 6: boss-i u mposht → cikli i ri nga shkalla 1
    public static void MbaroCiklin()
    {
        if (I == null || I.player == null) return;
        Cikli++;
        fillimiCiklit = I.player.TotalDistance - C.shkalla1Distanca * shkurtimi;
        I.Ndrysho(1, true);
    }

    // sa më e vështirë sipas ciklit (1, 1.15, 1.3…): intervalet e ngjarjeve ndahen me këtë
    public static float Veshtiresia => 1f + 0.15f * Cikli;

    void Update()
    {
        if (!On || player == null || player.IsDead) return;
        if (GameManager.Instance != null && !GameManager.Instance.Playing) return;
        int s = ShkallaPer(player.TotalDistance - fillimiCiklit, Cikli);
        if (s != Shkalla) Ndrysho(s, false);
        if (ndezja > 0f) { ndezja = Mathf.Max(0f, ndezja - Time.deltaTime); Drita(); }
    }

    void Ndrysho(int s, bool qetesim)
    {
        Shkalla = s;
        if (s > MaxShkalla) MaxShkalla = s;
        if (s > 0 && !qetesim)
        {
            tekstKoha = Time.unscaledTime; tekstShkalla = s;
            var gm = GameManager.Instance;
            if (gm != null && gm.cam != null) gm.cam.Shake(C.dridhjaShkalles);
            if (!SoundFX.Muted)
            {
                if (zeri == null) { zeri = gameObject.AddComponent<AudioSource>(); zeri.playOnAwake = false; }
                zeri.PlayOneShot(ZgjimiNgjarjet.Gjemim(), 0.9f);
            }
            ndezja = 1f;
        }
        Drita();
        NdryshoiShkalla?.Invoke(s);
    }

    // dielli: sa më e lartë shkalla, aq më e kuqe drita; në kalim një vezullim i shkurtër
    void Drita()
    {
        if (!kaDiell)
        {
            dielli = RenderSettings.sun;
            if (dielli == null) return;
            kaDiell = true; dielliNgjyra = dielli.color; dielliForca = dielli.intensity;
        }
        if (dielli == null) return;
        dielli.color = Color.Lerp(dielliNgjyra, new Color(1f, 0.45f, 0.32f), C.ngjyraESkalles * Shkalla);
        dielli.intensity = dielliForca * (1f + 0.7f * ndezja * Mathf.Abs(Mathf.Sin(ndezja * 18f)));
    }

    void OnGUI()
    {
        if (!On || Event.current.type != EventType.Repaint) return;
        float k = (Time.unscaledTime - tekstKoha) / 2.8f;
        if (k < 0f || k >= 1f || tekstShkalla <= 0) return;
        var gm = GameManager.Instance;
        if (gm == null || !gm.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (stTitulli == null)
        {
            stTitulli = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            stNentitulli = new GUIStyle(stTitulli) { fontStyle = FontStyle.BoldAndItalic };
        }
        float a = Mathf.Clamp01(k / 0.08f) * (1f - Mathf.Clamp01((k - 0.7f) / 0.3f));
        stTitulli.fontSize = Mathf.RoundToInt(54 * s * (1f + 0.15f * (1f - Mathf.Clamp01(k / 0.2f))));
        stTitulli.normal.textColor = new Color(1f, 0.42f, 0.25f);
        HudStili.Tekst(new Rect(0, H * 0.36f - 40 * s, W, 80 * s), Titulli(tekstShkalla), stTitulli, s, a);
        stNentitulli.fontSize = Mathf.RoundToInt(24 * s);
        stNentitulli.normal.textColor = new Color(1f, 0.9f, 0.75f);
        HudStili.Tekst(new Rect(0, H * 0.36f + 36 * s, W, 40 * s), Nentitulli(tekstShkalla), stNentitulli, s, a);
    }
}
