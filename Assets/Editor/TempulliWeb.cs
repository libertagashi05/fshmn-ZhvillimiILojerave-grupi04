using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Tempulli i Humbur - build-i WebGL për hostim (GitHub Pages ose itch.io).
// Menuja: Tempulli > Ndërto WebGL (për hostim). Pa menu: skedari "build_web.txt" në rrënjë të projektit.
// Rezultati: Builds/WebGL (index.html + Build/ + TemplateData/), raporti: Logs/web_build.txt.
// Cilësimet: pa "Development Build" (pa mjete testi, pa mesazhe debug), ngjeshje Gzip me "Decompression Fallback"
// (punon edhe në hostime që s'dërgojnë header-at Content-Encoding, si GitHub Pages).
[InitializeOnLoad]
public static class TempulliWeb
{
    const string Kerkesa = "build_web.txt";
    const string Dalja = "Builds/WebGL";
    static double tjetra;

    static TempulliWeb()
    {
        EditorApplication.update -= Tik; EditorApplication.update += Tik;
    }

    static void Tik()
    {
        if (EditorApplication.timeSinceStartup < tjetra) return;
        tjetra = EditorApplication.timeSinceStartup + 1.0;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!File.Exists(Kerkesa)) return;
        try { File.Delete(Kerkesa); } catch { }
        Nderto();
    }

    [MenuItem("Tempulli/Ndërto WebGL (për hostim)")]
    public static void Nderto()
    {
        Directory.CreateDirectory("Logs");
        string log = "Logs/web_build.txt";
        File.WriteAllText(log, "Fillimi: " + System.DateTime.Now + "\n");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            File.AppendAllText(log, "GABIM: moduli WebGL nuk është i instaluar. Unity Hub > Installs > 6000.6.7f1 > Add modules > WebGL Build Support.\n");
            Debug.LogError("Tempulli: moduli WebGL mungon (Unity Hub > Add modules > WebGL Build Support).");
            return;
        }
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.showDiagnostics = false;
        var skenat = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        File.AppendAllText(log, "Skenat: " + string.Join(", ", skenat) + "\n");
        var opt = new BuildPlayerOptions
        {
            scenes = skenat,
            locationPathName = Dalja,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        };
        var t0 = System.DateTime.Now;
        BuildReport r = BuildPipeline.BuildPlayer(opt);
        var s = r.summary;
        long madhesia = 0;
        if (Directory.Exists(Dalja)) foreach (var f in Directory.GetFiles(Dalja, "*", SearchOption.AllDirectories)) madhesia += new FileInfo(f).Length;
        File.AppendAllText(log, "Rezultati: " + s.result + ", gabime " + s.totalErrors + ", paralajmërime " + s.totalWarnings
            + ", koha " + (System.DateTime.Now - t0).TotalMinutes.ToString("0.0") + " min, madhësia " + (madhesia / 1048576.0).ToString("0.0") + " MB\n");
        foreach (var st in r.steps)
            foreach (var m in st.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception) File.AppendAllText(log, "  " + m.content.Split('\n')[0] + "\n");
        File.AppendAllText(log, "Fundi: " + System.DateTime.Now + "\n");
        Debug.Log("Tempulli: build-i WebGL " + s.result + " -> " + Dalja);
    }
}
