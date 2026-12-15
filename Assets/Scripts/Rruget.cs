using UnityEngine;
using V = Tempulli.Veshtiresia;

// Tempulli i Humbur - rruga me zgjedhje: profili aktiv pas pirunit, mesazhi në HUD dhe regjistri.
// TrackSpawner (TrackSpawner.Rruget.cs) e nis me Fillo() kur lojtari zgjedh degën; mbaron pas 150-250 m,
// kur Arta vdes ose kur ndërrohet bota (portali). Çdo profil shkruhet te Logs/tempulli_rruget.csv
// (në build: persistentDataPath): profili, ana, metri i fillimit/fundit dhe monedhat e marra në atë profil.
public class Rruget : MonoBehaviour
{
    // monedha për çdo monedhë të marrë (PlayerController.CollectCoin): 2 në rrugën e rrezikshme
    public static int ShumezuesiMonedhave = 1;

    // autopiloti (dhe vrapi i shpejtë) te piruni: Rastesisht ose gjithmonë i njëjti profil (për testim)
    public enum Zgjedhja { Rastesisht, ESigurt, ERrezikshme, Sekrete }
    public static Zgjedhja AutoZgjedhja = Zgjedhja.Rastesisht;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Riniso() { ShumezuesiMonedhave = 1; AutoZgjedhja = Zgjedhja.Rastesisht; instanca = null; }

    // krijohet një herë dhe mbetet mes skenave (F7/F8 funksionojnë që në fillim; botët e reja e gjejnë gati)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Krijo() { if (instanca == null) Instanca(); }

    static Rruget Instanca()
    {
        if (instanca == null) { var g = new GameObject("Rruget"); DontDestroyOnLoad(g); instanca = g.AddComponent<Rruget>(); }
        return instanca;
    }

    public static V.Profili? AutoProfili()
    {
        switch (AutoZgjedhja)
        {
            case Zgjedhja.ESigurt: return V.Profili.ESigurt;
            case Zgjedhja.ERrezikshme: return V.Profili.ERrezikshme;
            case Zgjedhja.Sekrete: return V.Profili.Sekrete;
            default: return null;
        }
    }

    public static V.Profili Aktiv => instanca != null && instanca.aktiv ? instanca.profili : V.Profili.Normal;

    static Rruget instanca;
    PlayerController player;
    V.Profili profili;
    int ana, monedhaFillimi;
    float deri, mFillimi, mFillimiBota;
    bool aktiv;
    float mFundit; int monedhaFundit;   // vlerat e fundit (lojtari mund të fshihet bashkë me skenën)
    string mesazh = "";
    float mesazhNga = -100f;

    public static void Fillo(PlayerController p, V.Profili profili, int ana, float deri)
    {
        if (p == null) return;
        Instanca().Nis(p, profili, ana, deri);
    }

    void Nis(PlayerController p, V.Profili pr, int a, float d)
    {
        if (aktiv) Mbyll("nderprere");
        player = p; profili = pr; ana = a; deri = d;
        mFillimi = p.TotalDistance; mFillimiBota = p.Distance;
        monedhaFillimi = p.Coins;
        mFundit = mFillimi; monedhaFundit = monedhaFillimi;
        ShumezuesiMonedhave = V.Profilet.ShumezuesiMonedhave(pr);
        aktiv = true;
        mesazh = Mesazhi(pr);
        mesazhNga = Time.unscaledTime;
        Debug.Log("Tempulli: " + V.Profilet.Emri(pr) + " (" + (a < 0 ? "majtas" : "djathtas") + ") te " + (int)mFillimi + " m, deri te " + (int)d + " m e botës");
    }

    static string Mesazhi(V.Profili p)
    {
        switch (p)
        {
            case V.Profili.ERrezikshme: return "Rruga e rrezikshme · monedha ×2";
            case V.Profili.ESigurt: return "Rruga e sigurt · më pak pengesa";
            case V.Profili.Sekrete: return "Rruga sekrete · thesari!";
            default: return V.Profilet.Emri(p);
        }
    }

    void Update()
    {
        if (!aktiv) return;
        if (player != null) { mFundit = player.TotalDistance; monedhaFundit = player.Coins; }
        if (player == null) { Mbyll("nderprere"); return; }
        if (player.IsDead) { Mbyll("vdiq"); return; }
        if (player.Distance >= deri) Mbyll("perfundoi");
    }

    void OnDestroy()
    {
        if (aktiv) Mbyll("nderprere");
        ShumezuesiMonedhave = 1;
        if (instanca == this) instanca = null;
    }

    void Mbyll(string fundi)
    {
        aktiv = false;
        ShumezuesiMonedhave = 1;
        float mFundi = player != null ? player.TotalDistance : mFundit;
        int monedha = (player != null ? player.Coins : monedhaFundit) - monedhaFillimi;
        Debug.Log("Tempulli: " + V.Profilet.Emri(profili) + " mbaroi (" + fundi + ") te " + (int)mFundi + " m, monedha " + monedha);
        Shkruaj(fundi, mFundi, monedha);
    }

    void Shkruaj(string fundi, float mFundi, int monedha)
    {
        try
        {
            string dir = Application.isEditor ? System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Logs")
                                              : Application.persistentDataPath;
            System.IO.Directory.CreateDirectory(dir);
            string path = System.IO.Path.Combine(dir, "tempulli_rruget.csv");
            bool iRi = !System.IO.File.Exists(path);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            using (var w = new System.IO.StreamWriter(path, true))
            {
                if (iRi) w.WriteLine("koha,bota,profili,ana,m_fillimi,m_fundi,metra,monedha,shumezuesi,fundi,autopilot");
                w.WriteLine(string.Join(",", System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, profili, ana < 0 ? "majtas" : "djathtas",
                    mFillimi.ToString("0.0", c), mFundi.ToString("0.0", c), (mFundi - mFillimi).ToString("0.0", c), monedha,
                    V.Profilet.ShumezuesiMonedhave(profili), fundi, PlayerController.Autopilot ? 1 : 0));
            }
        }
        catch (System.Exception e) { Debug.LogWarning("Tempulli: regjistri i rrugëve: " + e.Message); }
    }

    // ---------------- HUD ----------------
    GUIStyle stil, stilVogel;
    int lartesiaStilit;

    void OnGUI()
    {
        // F7 / F8 (vetëm Editor ose build zhvillimi): pirun në çdo kthesë / dega sekrete në çdo pirun
        var e = Event.current;
        if ((Application.isEditor || Debug.isDebugBuild) && e.type == EventType.KeyDown)
        {
            if (e.keyCode == KeyCode.F7) { TrackSpawner.PirunCdoKthese = !TrackSpawner.PirunCdoKthese; Njofto("Pirun në çdo kthesë: " + (TrackSpawner.PirunCdoKthese ? "PO" : "JO")); e.Use(); }
            if (e.keyCode == KeyCode.F8) { TrackSpawner.SekretCdoHere = !TrackSpawner.SekretCdoHere; Njofto("Rrugë sekrete në çdo pirun: " + (TrackSpawner.SekretCdoHere ? "PO" : "JO")); e.Use(); }
        }
        if (e.type != EventType.Repaint) return;

        float s = HudStili.Shkalla;
        // madhësia e shkronjave ndryshon vetëm kur ndryshon ekrani (jo në çdo frame: pa ngecje)
        if (stil == null || lartesiaStilit != Screen.height)
        {
            lartesiaStilit = Screen.height;
            stil = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(30 * s) };
            stilVogel = new GUIStyle(stil) { fontSize = Mathf.RoundToInt(17 * s), fontStyle = FontStyle.Normal };
        }

        float t = Time.unscaledTime - mesazhNga;
        float y = HudStili.LartI + Screen.height * 0.2f;
        if (t < 3f && mesazh.Length > 0)
        {
            float alfa = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((3f - t) / 0.5f);
            float pop = t < 0.3f ? Mathf.Lerp(1.35f, 1f, t / 0.3f) : 1f;   // "pop" me matricë (fontSize mbetet fikse)
            var r = new Rect(Screen.width * 0.5f - 330f * s, y, 660f * s, 62f * s);
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), r.center);
            HudStili.Panel(new Rect(r.x + 40f * s, r.y, r.width - 80f * s, r.height), 0.85f * alfa);
            stil.normal.textColor = Ngjyra(aktiv ? profili : V.Profili.Normal);
            HudStili.Tekst(r, mesazh, stil, s, alfa);
            GUI.matrix = m;
        }
        else if (aktiv && player != null)
        {
            // gjatë profilit: tregues i vogël me metrat që mbeten
            int mbeten = Mathf.Max(0, Mathf.CeilToInt(deri - player.Distance));
            var r = new Rect(Screen.width * 0.5f - 200f * s, y, 400f * s, 30f * s);
            stilVogel.normal.textColor = Ngjyra(profili);
            HudStili.Tekst(r, V.Profilet.Emri(profili) + (ShumezuesiMonedhave > 1 ? " · ×" + ShumezuesiMonedhave : "") + " · " + mbeten + " m", stilVogel, s, 0.9f);
        }
    }

    void Njofto(string t) { mesazh = t; mesazhNga = Time.unscaledTime; }

    static Color Ngjyra(V.Profili p)
    {
        switch (p)
        {
            case V.Profili.ERrezikshme: return new Color(1f, 0.42f, 0.32f);
            case V.Profili.ESigurt: return new Color(0.5f, 0.95f, 0.55f);
            case V.Profili.Sekrete: return new Color(0.75f, 0.6f, 1f);
            default: return HudStili.Ari;
        }
    }
}
