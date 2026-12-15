using UnityEngine;
using V = Tempulli.Veshtiresia;

// Tempulli i Humbur - Faza 5 e zgjimit: degëzimet (çelësi Degezimet). Ndërtohet mbi pirunët ekzistues (TrackSpawner.Rruget):
//  - E SIGURT: si më parë (më pak pengesa).
//  - E RREZIKSHME: monedha ×2 si më parë + çdo monedhë mbush më shumë matësin e fuqisë.
//  - SEKRETE: hapet VETËM pas "aferPerSekret" (3) AFËR radhazi pa pengim; atëherë piruni i ardhshëm e ka.
//    (Me çelësin fikur, ose pa Kombo, rruga sekrete del rastësisht ~15% si më parë.)
//    Zona e thesarit (monedha në tri korsi, pak pengesa) dhe bashkimi me shtegun kryesor janë ato ekzistueset.
//  - Shenjat: para pirunit, në ekran shfaqet qartë cila anë është cila (ngjyrat e flamujve).
public class Degezimet : MonoBehaviour
{
    public static Degezimet I { get; private set; }
    public PlayerController player;

    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Degezimet);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    // rruga sekrete u fitua dhe pret pirunin e ardhshëm
    public static bool SekretiGati { get; private set; }
    public static int NrSekrete, NrMbushje;   // për testet
    float hapurKoha = -100f, radhaKoha = -100f;
    GUIStyle st, stVogel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { I = null; SekretiGati = false; NrSekrete = 0; NrMbushje = 0; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<Degezimet>().player = p;
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.Degezimet);
    }

    void Awake() { I = this; useGUILayout = false; if (!Udhetimi.NeUdhetim) SekretiGati = false; }
    void Start() { if (player != null) player.OnEvent += Ngjarja; Kombo.UAfer += UAfer; }
    void OnDestroy() { if (I == this) I = null; if (player != null) player.OnEvent -= Ngjarja; Kombo.UAfer -= UAfer; }

    void UAfer()
    {
        if (!On || SekretiGati) return;
        radhaKoha = Time.unscaledTime;
        if (Kombo.AferRadhazi < C.aferPerSekret) return;
        SekretiGati = true; hapurKoha = Time.unscaledTime;
    }

    // TrackSpawner e pyet kur ndërton pirunin: "pa" = rregulli i vjetër (rastësia llogaritet gjithmonë, që shtegu
    // të mbetet i njëjtë me çelësin fikur)
    public static bool KaSekret(bool pa)
    {
        if (!On || !Kombo.On || TrackSpawner.SekretCdoHere) return pa;
        if (!SekretiGati) return false;
        SekretiGati = false;   // u përdor
        NrSekrete++;
        return true;
    }

    void Ngjarja(string e)
    {
        if (!On) return;
        if (e == "coin" && Rruget.Aktiv == V.Profili.ERrezikshme)
        {
            var m = MatesiFuqise.Instance;
            if (m != null && !m.Gati && C.rrezikMbushja > 0f) { m.Shto(C.rrezikMbushja / MatesiFuqise.MonedhaPerMates); NrMbushje++; }
        }
    }

    void OnGUI()
    {
        if (!On || Event.current.type != EventType.Repaint || player == null || player.IsDead) return;
        var gm = GameManager.Instance;
        if (gm == null || !gm.HudVisible || !gm.Playing) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (st == null)
        {
            st = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            stVogel = new GUIStyle(st) { fontStyle = FontStyle.Italic };
        }
        // nën tekstin "AFËR!": sa mungojnë për rrugën sekrete, pastaj njoftimi që u hap (pak më vonë, që të mos mbulohen)
        st.alignment = TextAnchor.MiddleCenter; stVogel.alignment = TextAnchor.MiddleCenter;
        float y0 = H * 0.24f + 78 * s;
        float kr = (Time.unscaledTime - radhaKoha) / 1.4f;
        if (kr >= 0f && kr < 1f && !SekretiGati && Kombo.AferRadhazi > 0)
        {
            stVogel.fontSize = Mathf.RoundToInt(18 * s); stVogel.normal.textColor = new Color(0.8f, 0.65f, 1f);
            HudStili.Tekst(new Rect(0, y0, W, 28 * s), "rruga sekrete " + Kombo.AferRadhazi + "/" + C.aferPerSekret, stVogel, s, 1f - Mathf.Clamp01((kr - 0.7f) / 0.3f));
        }
        float k = (Time.unscaledTime - hapurKoha - 0.5f) / 2.6f;
        if (k >= 0f && k < 1f)
        {
            float a = Mathf.Clamp01(k / 0.1f) * (1f - Mathf.Clamp01((k - 0.7f) / 0.3f));
            st.fontSize = Mathf.RoundToInt(32 * s); st.normal.textColor = new Color(0.8f, 0.65f, 1f);
            HudStili.Tekst(new Rect(0, y0, W, 42 * s), "RRUGA SEKRETE U HAP!", st, s, a);
            stVogel.fontSize = Mathf.RoundToInt(19 * s); stVogel.normal.textColor = Color.white;
            HudStili.Tekst(new Rect(0, y0 + 38 * s, W, 28 * s), "te piruni i ardhshëm: rrëshqit nën portë", stVogel, s, a);
        }
        // shenjat para pirunit
        var sp = TrackSpawner.Instance;
        var j = sp != null ? sp.NextJunction() : null;
        if (j == null || !j.piruni) return;
        float d = Vector3.Dot(j.center - player.transform.position, player.Forward);
        if (d < 4f || d > C.shenjaLargesia) return;
        float al = Mathf.Clamp01((C.shenjaLargesia - d) / 10f) * Mathf.Clamp01((d - 4f) / 4f);
        st.fontSize = Mathf.RoundToInt(26 * s);
        stVogel.fontSize = Mathf.RoundToInt(17 * s);
        for (int ana = -1; ana <= 1; ana += 2)
        {
            var pr = sp.ProfiliIDeges(ana);
            float x = ana < 0 ? W * 0.04f : W * 0.56f;
            var r = new Rect(x, H * 0.42f, W * 0.40f, 34 * s);
            st.normal.textColor = Ngjyra(pr);
            st.alignment = ana < 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            stVogel.alignment = st.alignment;
            HudStili.Tekst(r, ana < 0 ? "◄ " + Titulli(pr) : Titulli(pr) + " ►", st, s, al);
            stVogel.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
            HudStili.Tekst(new Rect(r.x, r.y + 30 * s, r.width, 26 * s), Pershkrimi(pr), stVogel, s, al);
        }
    }

    static string Titulli(V.Profili p)
    {
        switch (p)
        {
            case V.Profili.ESigurt: return "E SIGURT";
            case V.Profili.ERrezikshme: return "E RREZIKSHME";
            case V.Profili.Sekrete: return "SEKRETE";
            default: return "RRUGA";
        }
    }

    static string Pershkrimi(V.Profili p)
    {
        switch (p)
        {
            case V.Profili.ESigurt: return "më pak pengesa";
            case V.Profili.ERrezikshme: return "monedha ×2 · mbush fuqinë";
            case V.Profili.Sekrete: return "thesar · rrëshqit nën portë";
            default: return "";
        }
    }

    static Color Ngjyra(V.Profili p)
    {
        switch (p)
        {
            case V.Profili.ERrezikshme: return new Color(1f, 0.42f, 0.32f);
            case V.Profili.ESigurt: return new Color(0.5f, 0.95f, 0.55f);
            case V.Profili.Sekrete: return new Color(0.75f, 0.6f, 1f);
            default: return Color.white;
        }
    }
}
