using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

// Video demo e lojës me Unity Recorder (edhe nga një botë e caktuar: skena=... te regjistro_demo.txt).
// Menuja: Tempulli > Regjistro video demo   (ose: krijo "regjistro_demo.txt" në rrënjë të projektit)
//  - hyn në Play: menuja 3 s, hyrja kinematike, pastaj loja luhet vetë (autopilot "demo": korsi, kërcime,
//    rrëshqitje, kthesa, fuqi e portale kur dalin); pas ~55 s autopiloti ndalet dhe rojtari e kap Artën
//  - video: <projekti>/Recordings/Tempulli_Demo.mp4  (1920x1080, 30 FPS, me zë)
// Recorder-i e mban kohën e lojës fikse 1/30 s për kuadër, prandaj videoja del e butë edhe në kompjuter të ngadaltë.
[InitializeOnLoad]
public static class TempulliDemo
{
    const string Active = "TempulliDemoAktiv";
    const string RequestFile = "regjistro_demo.txt";
    const string EmriKey = "TempulliDemoEmri", MaksKey = "TempulliDemoMaks";
    static float MaxSeconds => SessionState.GetFloat(MaksKey, 130f);
    static RecorderController rc;
    static float deadAt = -1f;

    public static string VideoPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings", SessionState.GetString(EmriKey, "Tempulli_Demo") + ".mp4");

    static TempulliDemo()
    {
        EditorApplication.playModeStateChanged -= OnPlay;
        EditorApplication.playModeStateChanged += OnPlay;
        if (File.Exists(RequestFile)) EditorApplication.delayCall += StartWhenReady;
    }

    static void StartWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        { EditorApplication.delayCall += StartWhenReady; return; }
        if (!File.Exists(RequestFile)) return;
        string kerkesa = "";
        try { kerkesa = File.ReadAllText(RequestFile); } catch { }
        try { File.Delete(RequestFile); } catch { }
        // opsionale: "emri=Tempulli_Demo_Prishtina skena=Assets/Scenes/Bota_Prishtina.unity maks=110"
        string emri = "Tempulli_Demo", skena = null; float maks = 130f;
        foreach (var pj in kerkesa.Split(new[] { ' ', '\n', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            if (pj.StartsWith("emri=")) emri = pj.Substring(5);
            else if (pj.StartsWith("skena=")) skena = pj.Substring(6);
            else if (pj.StartsWith("maks=")) float.TryParse(pj.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out maks);
        }
        Regjistro(emri, true, maks, skena);
    }

    [MenuItem("Tempulli/Regjistro video demo (Prishtina)")]
    public static void RegjistroPrishtinen() => Regjistro("Tempulli_Demo_Prishtina", true, 120f, "Assets/Scenes/Bota_Prishtina.unity");

    [MenuItem("Tempulli/Regjistro video demo")]
    public static void Regjistro() => Regjistro("Tempulli_Demo", true, 130f);

    // emri i videos, demoLoje = autopiloti "demo" i GameManager-it (false: thirrësi e përgatit vetë lojën), maks = sekonda
    public static void Regjistro(string emri, bool demoLoje, float maks) => Regjistro(emri, demoLoje, maks, null);

    public static void Regjistro(string emri, bool demoLoje, float maks, string skena)
    {
        if (EditorApplication.isPlaying) { Log("ndal Play-in fillimisht, pastaj regjistro demon."); return; }
        // demo nis nga skena kryesore ose nga skena e kërkuar (vetëm nëse skena e hapur s'ka ndryshime të paruajtura)
        var active = EditorSceneManager.GetActiveScene();
        string main = string.IsNullOrEmpty(skena) ? "Assets/Scenes/Game.unity" : skena;
        if (active.path != main && !active.isDirty && File.Exists(main)) EditorSceneManager.OpenScene(main);
        SessionState.SetString(EmriKey, emri);
        SessionState.SetFloat(MaksKey, maks);
        if (demoLoje) PlayerPrefs.SetInt("TempulliDemo", 1);
        PlayerPrefs.Save();
        SessionState.SetBool(Active, true);
        Log("po hyn në Play (" + EditorSceneManager.GetActiveScene().path + ")...");
        EditorApplication.isPlaying = true;
    }

    static void OnPlay(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Active, false)) Begin();
        else if (s == PlayModeStateChange.ExitingPlayMode)
        {
            Finish();
            GameManager.DemoMode = false;
            PlayerController.Demo = false;
            PlayerController.Autopilot = false;
        }
    }

    static void Begin()
    {
        var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var m = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        m.name = "Tempulli Demo";
        m.Enabled = true;
        m.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
        };
        m.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        m.AudioInputSettings.PreserveAudio = true;
        Directory.CreateDirectory(Path.GetDirectoryName(VideoPath));
        if (File.Exists(VideoPath)) File.Delete(VideoPath);
        m.OutputFile = Path.ChangeExtension(VideoPath, null);   // Recorder shton vetë ".mp4"

        settings.AddRecorderSettings(m);
        settings.SetRecordModeToManual();
        settings.FrameRate = 30f;
        settings.FrameRatePlayback = FrameRatePlayback.Constant;
        settings.CapFrameRate = true;

        rc = new RecorderController(settings);
        rc.PrepareRecording();
        bool ok = rc.StartRecording();
        deadAt = -1f;
        Log("regjistrimi filloi = " + ok + " -> " + VideoPath);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || rc == null) return;
        var p = Object.FindFirstObjectByType<PlayerController>();
        if (p != null && p.IsDead && deadAt < 0f)
        {
            deadAt = Time.time;
            Log("Arta u kap në " + Mathf.FloorToInt(p.TotalDistance) + " m, monedha " + p.Coins + " (" + p.DeathReason + "), koha " + Time.time.ToString("0.0") + " s");
        }
        if ((deadAt >= 0f && Time.time - deadAt > 5f) || Time.time > MaxSeconds)
        {
            Finish();
            EditorApplication.isPlaying = false;
        }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        if (rc == null) return;
        if (rc.IsRecording()) rc.StopRecording();
        rc = null;
        SessionState.SetBool(Active, false);
        Log("regjistrimi mbaroi -> " + VideoPath);
        SessionState.EraseString(EmriKey); SessionState.EraseFloat(MaksKey);
    }

    static void Log(string msg)
    {
        Debug.Log("Tempulli Demo: " + msg);
        try
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "tempulli_demo.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.AppendAllText(path, System.DateTime.Now.ToString("HH:mm:ss") + "  " + msg + "\n");
        }
        catch { }
    }
}
