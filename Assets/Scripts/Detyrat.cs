using UnityEngine;

// Detyrat sipër ekranit (si te lojërat e vrapit): një shirit druri i varur me dy litarë tregon detyrën aktuale
// ("Mblidh 50 monedha") dhe një shirit progresi. Shfaqet në fillim të vrapit dhe sa herë që përparon, pastaj ngjitet lart.
// Kur kryhet: "SHUMË MIRË!", shpërblim (gjysmë matësi i fuqisë) dhe kalohet te detyra e radhës (ruhet në PlayerPrefs).
// Progresi llogaritet brenda një vrapi (kalon nëpër portale); pas listës detyrat përsëriten me caqe më të mëdha.
public class Detyrat : MonoBehaviour
{
    public static Detyrat Instance { get; private set; }
    public PlayerController player;

    enum Lloji { Monedha, Distanca, Kercime, Rreshqitje, Kthesa, Fuqi }
    struct Detyre { public Lloji l; public int sa; public Detyre(Lloji l, int sa) { this.l = l; this.sa = sa; } }
    static readonly Detyre[] Lista =
    {
        new Detyre(Lloji.Monedha, 50), new Detyre(Lloji.Kercime, 10), new Detyre(Lloji.Distanca, 500),
        new Detyre(Lloji.Rreshqitje, 10), new Detyre(Lloji.Fuqi, 1), new Detyre(Lloji.Kthesa, 15),
        new Detyre(Lloji.Monedha, 150), new Detyre(Lloji.Distanca, 1500), new Detyre(Lloji.Kercime, 30),
        new Detyre(Lloji.Fuqi, 3), new Detyre(Lloji.Monedha, 300), new Detyre(Lloji.Rreshqitje, 30),
        new Detyre(Lloji.Distanca, 3000), new Detyre(Lloji.Kthesa, 40), new Detyre(Lloji.Monedha, 500),
    };
    const float Shperblimi = 0.5f;   // sa e mbush matësin e fuqisë një detyrë e kryer

    // numëruesit e vrapit aktual (statikë: kalojnë portalet; fillojnë nga zero kur nis vrap i ri)
    static int kercime, rreshqitje, kthesa, fuqi;

    int nr, caku, progresPara = -1, dhjetaPara = -1;
    Lloji lloji;
    string teksti = "", progresTeksti = "";
    float shfaqDeri, kryerKoha = -100f, dukja;
    bool filloi;
    GUIStyle titSt, tekstSt, numSt, mireSt;

    void Awake() { Instance = this; useGUILayout = false; }
    void OnDestroy() { if (Instance == this) Instance = null; if (player != null) player.OnEvent -= Ngjarje; }

    void Start()
    {
        if (Udhetimi.Portale == 0) kercime = rreshqitje = kthesa = fuqi = 0;   // vrap i ri
        nr = PlayerPrefs.GetInt("DetyraNr", 0);
        Merr();
        if (player != null) player.OnEvent += Ngjarje;
    }

    void Merr()
    {
        var d = Lista[nr % Lista.Length];
        int cikli = nr / Lista.Length;
        lloji = d.l;
        caku = d.sa * (cikli + 1);
        teksti = Teksti(lloji, caku);
        progresPara = -1; dhjetaPara = -1;
    }

    static string Teksti(Lloji l, int n)
    {
        switch (l)
        {
            case Lloji.Monedha: return "Mblidh " + n + " monedha";
            case Lloji.Distanca: return "Vrapo " + n + " m";
            case Lloji.Kercime: return "Kërce " + n + " herë";
            case Lloji.Rreshqitje: return "Rrëshqit " + n + " herë";
            case Lloji.Kthesa: return "Merr " + n + " kthesa";
            default: return n == 1 ? "Ndize fuqinë nga matësi" : "Ndize fuqinë " + n + " herë";
        }
    }

    int Progresi()
    {
        switch (lloji)
        {
            case Lloji.Monedha: return player.Coins;
            case Lloji.Distanca: return Mathf.FloorToInt(player.TotalDistance);
            case Lloji.Kercime: return kercime;
            case Lloji.Rreshqitje: return rreshqitje;
            case Lloji.Kthesa: return kthesa;
            default: return fuqi;
        }
    }

    void Ngjarje(string e)
    {
        if (e == "jump") kercime++;
        else if (e == "slide") rreshqitje++;
        else if (e == "turn") kthesa++;
    }

    public void FuqiaUNdez() => fuqi++;

    void Update()
    {
        var gm = GameManager.Instance;
        float dt = Time.unscaledDeltaTime;
        bool kryer = Time.time - kryerKoha < 2.6f;
        bool duket = gm != null && gm.HudVisible && player != null && !player.IsDead && (Time.time < shfaqDeri || kryer);
        dukja = Mathf.MoveTowards(dukja, duket ? 1f : 0f, dt * (duket ? 4f : 2.5f));
        if (player == null || gm == null || !gm.Playing || player.IsDead) return;
        if (!filloi) { filloi = true; shfaqDeri = Time.time + 5f; }
        if (kryer) return;
        if (kryerKoha > 0f)
        {
            // pas "SHUMË MIRË!": detyra e radhës zbret në ekran
            kryerKoha = -100f;
            nr++;
            PlayerPrefs.SetInt("DetyraNr", nr); PlayerPrefs.Save();
            Merr();
            shfaqDeri = Time.time + 4f;
        }
        int p = Mathf.Min(Progresi(), caku);
        if (p != progresPara)
        {
            progresPara = p;
            progresTeksti = p + " / " + caku;
            // shfaqet kur përparon: çdo hap për numërimet e vogla, çdo 10% për monedhat dhe metrat
            int dhjeta = lloji == Lloji.Monedha || lloji == Lloji.Distanca ? p * 10 / Mathf.Max(1, caku) : p;
            if (dhjetaPara >= 0 && dhjeta != dhjetaPara) shfaqDeri = Mathf.Max(shfaqDeri, Time.time + 2.5f);
            dhjetaPara = dhjeta;
        }
        if (p >= caku)
        {
            kryerKoha = Time.time;
            player.OnEvent?.Invoke("detyre");
            if (MatesiFuqise.Instance != null) MatesiFuqise.Instance.Shto(Shperblimi);
            if (player.sparkle) { player.sparkle.transform.position = player.transform.position + Vector3.up * 1.5f; player.sparkle.Emit(30); }
        }
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || dukja <= 0.001f) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height, t = Time.unscaledTime;
        bool portret = H > W;
        float k = 1f - Mathf.Pow(1f - dukja, 3f);
        float bw = (portret ? 330f : 380f) * s, bh = 70f * s;
        float top = HudStili.LartI + 26f * s;
        float y = Mathf.Lerp(-bh - top - 10f * s, top, k);
        // lëkundje e lehtë, si i varur
        float lek = Mathf.Sin(t * 1.6f) * 1.2f * (1f - 0.6f * k) + Mathf.Sin(t * 2.7f) * 0.4f;
        var r = new Rect(W * 0.5f - bw * 0.5f, y, bw, bh);
        bool kryer = Time.time - kryerKoha < 2.6f;
        var oldM = GUI.matrix; var oldC = GUI.color;
        bool iri = Identiteti.On;   // IDENTITETI: kartë majtas nën pikët, hyn nga ana (pa litarë, pa lëkundje)
        if (iri)
        {
            bw = (portret ? 300f : 320f) * s; bh = 80f * s;
            float yk = (GameManager.PiketRect.width > 0f ? GameManager.PiketRect.yMax : HudStili.LartI + 108f * s) + 10f * s;
            r = new Rect(Mathf.Lerp(-bw - 20f * s, HudStili.MajtasI + 14f * s, k), yk, bw, bh);
        }
        else GUIUtility.RotateAroundPivot(lek, new Vector2(W * 0.5f, 0f));

        // litarët nga maja e ekranit
        if (!iri)
        {
            HudStili.Litar(new Vector2(r.x + bw * 0.16f, -4f), new Vector2(r.x + bw * 0.16f, r.y + 6f * s), 4f * s);
            HudStili.Litar(new Vector2(r.xMax - bw * 0.16f, -4f), new Vector2(r.xMax - bw * 0.16f, r.y + 6f * s), 4f * s);
        }
        if (kryer) HudStili.Shkelqim(r.center, bw * 0.65f, iri ? new Color(1f, 0.55f, 0.35f, 0.4f + 0.2f * Mathf.Sin(t * 10f)) : new Color(1f, 0.85f, 0.35f, 0.5f + 0.2f * Mathf.Sin(t * 10f)));
        if (iri) HudStili.Panel(r); else HudStili.PanelDruri(r);

        if (titSt == null)
        {
            titSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
            tekstSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            numSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            mireSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }
        titSt.fontSize = Mathf.RoundToInt(11 * s); titSt.normal.textColor = HudStili.Ari;
        tekstSt.fontSize = Mathf.RoundToInt(20 * s); tekstSt.normal.textColor = Color.white;
        numSt.fontSize = Mathf.RoundToInt(13 * s); numSt.normal.textColor = new Color(1f, 0.93f, 0.8f);
        float oy = iri ? 4f * s : 0f;   // IDENTITETI: pak më poshtë, larg brezit të sipërm
        HudStili.Tekst(new Rect(r.x, r.y + oy + 4f * s, bw, 16f * s), kryer ? "DETYRA U KRYE" : "DETYRA", titSt, s * 0.5f);
        HudStili.Tekst(new Rect(r.x + 10f * s, r.y + oy + 15f * s, bw - 20f * s, 28f * s), teksti, tekstSt, s);
        float pm = Mathf.Clamp01(progresPara / (float)Mathf.Max(1, caku));
        var sr = new Rect(r.x + 18f * s, r.y + oy + 46f * s, bw - 100f * s, 12f * s);
        HudStili.Shirit(sr, kryer ? 1f : pm, kryer ? new Color(1f, 0.82f, 0.3f) : new Color(0.35f, 0.95f, 0.4f));
        HudStili.Tekst(new Rect(sr.xMax, r.y + oy + 41f * s, bw - (sr.xMax - r.x) - 16f * s, 22f * s), progresTeksti, numSt, s * 0.5f);
        GUI.matrix = oldM;

        // "SHUMË MIRË!" poshtë shiritit
        float kk = (Time.time - kryerKoha) / 2.6f;
        if (kk >= 0f && kk < 1f)
        {
            float a = Mathf.Clamp01((1f - kk) * 3f);
            float pop = 1f + Mathf.Max(0f, 0.2f - kk) * 2.5f;
            // madhësia e fontit mbetet fikse (çdo madhësi e re rindërton teksturën e fontit = ngecje); "pop" bëhet me shkallëzim
            mireSt.fontSize = Mathf.RoundToInt((portret ? 44f : 50f) * s);
            mireSt.normal.textColor = new Color(1f, 0.84f, 0.32f);
            var mr = new Rect(0f, r.yMax + 18f * s, W, 70f * s);
            var mM = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), mr.center);
            HudStili.Tekst(mr, "SHUMË MIRË!", mireSt, s * 1.6f, a);
            GUI.matrix = mM;
            numSt.fontSize = Mathf.RoundToInt(18 * s);
            var al = numSt.alignment; numSt.alignment = TextAnchor.MiddleCenter;
            HudStili.Tekst(new Rect(0f, r.yMax + 18f * s + 66f * s * pop, W, 26f * s), "+ fuqi në matës", numSt, s * 0.6f, a);
            numSt.alignment = al;
        }
        GUI.color = oldC;
    }
}
