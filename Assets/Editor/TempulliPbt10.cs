using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using V = Tempulli.Veshtiresia;

// PBT 10 – vegla në Editor (menuja Tempulli > PBT10):
//  Krahasimi fikse vs dinamike   → Logs/pbt10_krahasimi.csv, Logs/pbt10_ciftet.csv (simulim 20 000 segmente, 5 shpejtësi, 3 kohë reagimi)
//  Ekzekuto testet               → Logs/pbt10_testet.txt (+ pbt10_testet.xml), testet EditMode të modelit
//  Prova në lojë                 → autopilot: Fikse/Dinamike në 10 m/s dhe në 18 m/s, nga 60 s; çdo çift → Logs/pbt10_loja.csv,
//                                  përmbledhja → Logs/pbt10_loja_permbledhje.csv
//  Regjistro demon e mekanikës   → Recordings/PBT10_Demo.mp4: 18 m/s, 35 s distancë fikse, pastaj dinamike, me panelin e modelit
// Pa menu: skedari "pbt10_bej.txt" në rrënjë të projektit, një komandë për rresht: krahasimi / testet / prova / demo
[InitializeOnLoad]
public static class TempulliPbt10
{
    const string Kerkesa = "pbt10_bej.txt", Radha = "PBT10_Radha", Hapat = "PBT10_Hapat", DemoAktiv = "PBT10_DemoAktiv";
    const float DemoNdrrimi = 35f, DemoGjatesia = 75f;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string Logs => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");

    static TempulliPbt10()
    {
        EditorApplication.playModeStateChanged -= NePlay; EditorApplication.playModeStateChanged += NePlay;
        if (File.Exists(Kerkesa) || SessionState.GetString(Radha, "") != "") EditorApplication.delayCall += Vazhdo;
    }

    static void Log(string m)
    {
        Debug.Log("PBT10: " + m);
        try { Directory.CreateDirectory(Logs); File.AppendAllText(Path.Combine(Logs, "pbt10_veprimet.txt"), System.DateTime.Now.ToString("HH:mm:ss") + "  " + m + "\n"); } catch { }
    }

    static bool ProvaAktive => SessionState.GetString(Hapat, "") != "" || SessionState.GetBool("PBT10_ProvaNeLoje", false);

    // ---------- radha e komandave ----------
    static void Vazhdo()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Vazhdo; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode || testetDuke) return;
        if (File.Exists(Kerkesa))
        {
            string r = File.ReadAllText(Kerkesa).Replace("\r", "").Trim().Replace("\n", ";");
            try { File.Delete(Kerkesa); } catch { }
            string ekz = SessionState.GetString(Radha, "");
            SessionState.SetString(Radha, ekz == "" ? r : ekz + ";" + r);
        }
        if (SessionState.GetString(Hapat, "") != "") { ProvaHapiTjeter(); return; }
        string q = SessionState.GetString(Radha, "");
        if (q == "") return;
        int i = q.IndexOf(';');
        string kom = (i < 0 ? q : q.Substring(0, i)).Trim().ToLowerInvariant();
        SessionState.SetString(Radha, i < 0 ? "" : q.Substring(i + 1));
        if (kom == "") { EditorApplication.delayCall += Vazhdo; return; }
        Log("komanda: " + kom);
        try
        {
            if (kom == "krahasimi") { Krahasimi(); EditorApplication.delayCall += Vazhdo; }
            else if (kom == "testet") Testet();
            else if (kom == "prova") Prova();
            else if (kom == "provagjate") ProvaEGjate();
            else if (kom == "demo") Demo();
            else { Log("komandë e panjohur: " + kom); EditorApplication.delayCall += Vazhdo; }
        }
        catch (System.Exception e) { Log("GABIM te " + kom + ": " + e.Message); testetDuke = false; EditorApplication.delayCall += Vazhdo; }
    }

    // ---------- krahasimi (simulim i gjeneratorit, pa grafikë) ----------
    [MenuItem("Tempulli/PBT10/Krahasimi fikse vs dinamike")]
    public static void Krahasimi()
    {
        var p = new V.Parametrat();
        var regj = new List<V.CiftiRegjistruar>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var tab = V.Krahasimi.Tabela(p, new float[] { 10, 12, 14, 16, 18 }, new float[] { 0.25f, 0.35f, 0.5f }, 20000, 2026, regj);
        Directory.CreateDirectory(Logs);
        File.WriteAllText(Path.Combine(Logs, "pbt10_krahasimi.csv"), V.Krahasimi.Csv(tab));
        File.WriteAllText(Path.Combine(Logs, "pbt10_ciftet.csv"), V.Krahasimi.CsvCiftet(regj));
        foreach (var r in tab)
            if (Mathf.Abs(r.tReagim - p.tReagim) < 1e-3f)
                Log("krahasimi " + r.modi + " v=" + r.v + " m/s: " + r.realizueshme + "/" + r.cifte + " të realizueshme (" + r.Perqindja.ToString("0.00", C) + "%), pengesa/100 m " + r.PerQindMetra.ToString("0.00", C));
        Log("krahasimi mbaroi për " + sw.ElapsedMilliseconds + " ms (" + regj.Count + " çifte)");
    }

    // ---------- testet EditMode ----------
    static bool testetDuke;
    class Pergjigjet : ICallbacks
    {
        public void RunStarted(ITestAdaptor t) { }
        public void TestStarted(ITestAdaptor t) { }
        public void TestFinished(ITestResultAdaptor r) { }
        public void RunFinished(ITestResultAdaptor r)
        {
            var sb = new System.Text.StringBuilder();
            void Shkruaj(ITestResultAdaptor x)
            {
                if (!x.HasChildren) sb.AppendLine((x.TestStatus == TestStatus.Passed ? "KALOI    " : x.TestStatus == TestStatus.Failed ? "DËSHTOI  " : "KAPËRCYER ") + x.Test.Name
                    + "  (" + (x.Duration * 1000).ToString("0", C) + " ms)" + (string.IsNullOrEmpty(x.Message) ? "" : "  — " + x.Message.Trim().Replace("\n", " ")));
                else foreach (var c in x.Children) Shkruaj(c);
            }
            Shkruaj(r);
            sb.AppendLine("Gjithsej: " + (r.PassCount + r.FailCount + r.SkipCount) + ", kaluan " + r.PassCount + ", dështuan " + r.FailCount + ", koha " + r.Duration.ToString("0.00", C) + " s");
            Directory.CreateDirectory(Logs);
            File.WriteAllText(Path.Combine(Logs, "pbt10_testet.txt"), System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  Unity " + Application.unityVersion + "  Test Runner (EditMode), asembleja Tempulli.Veshtiresia.Tests\n" + sb);
            try { TestRunnerApi.SaveResultToFile(r, Path.Combine(Logs, "pbt10_testet.xml")); } catch { }
            Log("testet: kaluan " + r.PassCount + ", dështuan " + r.FailCount);
            testetDuke = false;
            EditorApplication.delayCall += Vazhdo;
        }
    }

    [MenuItem("Tempulli/PBT10/Ekzekuto testet")]
    public static void Testet()
    {
        testetDuke = true;
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(new Pergjigjet());
        api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode, assemblyNames = new[] { "Tempulli.Veshtiresia.Tests" } }));
    }

    // ---------- prova në lojë ----------
    [MenuItem("Tempulli/PBT10/Prova në lojë (fikse dhe dinamike, 10 dhe 18 m/s)")]
    public static void Prova()
    {
        try
        {   // regjistri i vjetër i çifteve ruhet mënjanë, prova nis me skedar të ri
            string f = Path.Combine(Logs, "pbt10_loja.csv");
            if (File.Exists(f)) File.Move(f, Path.Combine(Logs, "pbt10_loja_" + System.DateTime.Now.ToString("HHmmss") + ".csv"));
            string pf = Path.Combine(Logs, "pbt10_loja_permbledhje.csv");
            if (File.Exists(pf)) File.Move(pf, Path.Combine(Logs, "pbt10_loja_permbledhje_" + System.DateTime.Now.ToString("HHmmss") + ".csv"));
        }
        catch { }
        SessionState.SetString(Hapat, "Fikse:10:60;Dinamike:10:60;Fikse:18:60;Dinamike:18:60");
        ProvaHapiTjeter();
    }

    // vetëm shpejtësia maksimale, nga 3 minuta për modin (më shumë çifte); shtohet te të njëjtat skedarë
    [MenuItem("Tempulli/PBT10/Prova e gjatë në 18 m⁄s")]
    public static void ProvaEGjate()
    {
        SessionState.SetString(Hapat, "Fikse:18:180;Dinamike:18:180");
        ProvaHapiTjeter();
    }

    static void ProvaHapiTjeter()
    {
        string q = SessionState.GetString(Hapat, "");
        if (q == "") { EditorApplication.delayCall += Vazhdo; return; }
        int i = q.IndexOf(';');
        string hapi = i < 0 ? q : q.Substring(0, i);
        SessionState.SetString(Hapat, i < 0 ? "" : q.Substring(i + 1));
        var pjeset = hapi.Split(':');
        float v = float.Parse(pjeset[1], C);
        SessionState.SetFloat("PBT10_Koha", pjeset.Length > 2 ? float.Parse(pjeset[2], C) : 60f);
        SessionState.SetBool("PBT10_ProvaNeLoje", true);
        NisLojen(pjeset[0], v);
        Log("prova " + pjeset[0] + " " + v + " m/s nis");
    }

    static void NisLojen(string modi, float v)
    {
        PlayerPrefs.SetString("PBT10_Prova", modi); PlayerPrefs.SetFloat("PBT10_V", v); PlayerPrefs.Save();
        var aktive = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        const string kryesore = "Assets/Scenes/Game.unity";
        if (aktive.path != kryesore && !aktive.isDirty && File.Exists(kryesore)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(kryesore);
        EditorApplication.isPlaying = true;
    }

    static float vdiq = -1f;
    static bool ndrruar;
    static void NePlay(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            vdiq = -1f; ndrruar = false;
            EditorApplication.update -= Tik;
            if (SessionState.GetBool("PBT10_ProvaNeLoje", false) || SessionState.GetBool(DemoAktiv, false)) EditorApplication.update += Tik;
        }
        else if (s == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tik;
            if (SessionState.GetBool("PBT10_ProvaNeLoje", false) || SessionState.GetBool(DemoAktiv, false))
            { PlayerController.TestSpeed = 0f; PlayerController.Autopilot = false; TrackSpawner.ShfaqModelin = false; }
            SessionState.SetBool("PBT10_ProvaNeLoje", false);
            if (SessionState.GetBool(DemoAktiv, false)) { SessionState.SetBool(DemoAktiv, false); Log("demo mbaroi → " + TempulliDemo.VideoPath); }
        }
        else if (s == PlayModeStateChange.EnteredEditMode && (SessionState.GetString(Hapat, "") != "" || SessionState.GetString(Radha, "") != ""))
            EditorApplication.delayCall += Vazhdo;
    }

    static void Tik()
    {
        if (!EditorApplication.isPlaying) return;
        var pl = Object.FindAnyObjectByType<PlayerController>();
        if (pl != null && pl.IsDead && vdiq < 0f) { vdiq = Time.time; Log("Arta u kap në " + Mathf.FloorToInt(pl.TotalDistance) + " m: " + pl.DeathReason); }

        if (SessionState.GetBool(DemoAktiv, false))
        {   // demo: pas 35 s gjeneratori kalon nga distanca fikse në atë dinamike (Recorder-i e ndal videon vetë)
            if (!ndrruar && Time.time > DemoNdrrimi) { ndrruar = true; TrackSpawner.ModiDistances = V.Modi.Dinamike; Log("demo: modi → Dinamike në " + Time.time.ToString("0.0", C) + " s"); }
            return;
        }
        if (Time.time < SessionState.GetFloat("PBT10_Koha", 60f) && (vdiq < 0f || Time.time - vdiq < 2f)) return;
        EditorApplication.update -= Tik;
        int m = (int)TrackSpawner.ModiDistances;
        float v = PlayerController.TestSpeed;
        int cifte = TrackSpawner.PbtCifte[m], tp = TrackSpawner.PbtTePamundura[m];
        Log("prova " + TrackSpawner.ModiDistances + " " + v + " m/s: " + (pl != null ? Mathf.FloorToInt(pl.TotalDistance) : 0) + " m, " + (vdiq >= 0f ? "u kap" : "pa u kapur")
            + "; çifte " + cifte + ", të pamundura " + tp + ", korsi " + TrackSpawner.PbtNdryshimKorsie[m] + ", zhvendosje " + TrackSpawner.PbtZhvendosje[m] + ", hequr " + TrackSpawner.PbtHequr[m]);
        try
        {
            string f = Path.Combine(Logs, "pbt10_loja_permbledhje.csv");
            File.AppendAllText(f, (File.Exists(f) ? "" : "modi,v_ms,koha_s,distanca_m,u_kap,shkaku,cifte,te_pamundura,perqindja_realizueshme,ndryshim_korsie,zhvendosje,hequr\n")
                + string.Join(",", TrackSpawner.ModiDistances, v.ToString("0", C), Time.time.ToString("0.0", C), pl != null ? Mathf.FloorToInt(pl.TotalDistance) : 0, vdiq >= 0f ? 1 : 0,
                    vdiq >= 0f && pl != null ? "\"" + pl.DeathReason.Replace("\"", "'") + "\"" : "",
                    cifte, tp, cifte == 0 ? "" : (100f * (cifte - tp) / cifte).ToString("0.0", C),
                    TrackSpawner.PbtNdryshimKorsie[m], TrackSpawner.PbtZhvendosje[m], TrackSpawner.PbtHequr[m]) + "\n");
        }
        catch (System.Exception e) { Log("s'u shkrua përmbledhja: " + e.Message); }
        if (SessionState.GetString(Hapat, "") == "") Log("prova mbaroi");
        EditorApplication.isPlaying = false;
    }

    // ---------- demo e mekanikës (video) ----------
    [MenuItem("Tempulli/PBT10/Regjistro demon e mekanikës")]
    public static void Demo()
    {
        SessionState.SetBool(DemoAktiv, true);
        PlayerPrefs.SetString("PBT10_Prova", "Fikse"); PlayerPrefs.SetFloat("PBT10_V", 18f); PlayerPrefs.Save();
        TempulliDemo.Regjistro("PBT10_Demo", false, DemoGjatesia);
    }
}
