using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Vegla për animacionet e Artës (menuja Tempulli > Animacionet):
//  Përshkruaj controller-in   → Logs/anim_controller.txt: gjendjet, klipet, kalimet (exit time, kohëzgjatja), importi i klipeve
//  Testi i animacioneve       → "Testo animacionet" për N sekonda: matjet (ArtaAnimMatesi), gabimet e Console-s
//                               dhe pamjet e gjendjeve (Logs/anim_pamje/<emri>/) → Logs/anim_testi_<emri>.txt
// Pa menu: skedari "anim_bej.txt" në rrënjë të projektit, p.sh. "pershkruaj" ose "testi 180 pas".
// ZGJIMI: opsione pas emrit: "demo", "skena=Bota_Akulli" (hap botën para testit, pastaj kthehet),
//         "zgjimi=0" / "zgjimi=1" (të gjithë çelësat e ZgjimiCilesimet fikur/ndezur vetëm për këtë test),
//         "distanca=0.2" (pragjet e shkallëve të zgjimit shumëzohen me këtë, vetëm për këtë test)
[InitializeOnLoad]
public static class TempulliAnimTesti
{
    const string Kerkesa = "anim_bej.txt";
    static string Logs => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
    static double tjetra;
    // testi aktiv (mbijeton domain reload-in e Play-it nëse ka)
    static string Emri { get => SessionState.GetString("AnimTesti_Emri", ""); set => SessionState.SetString("AnimTesti_Emri", value); }
    static float Sekonda { get => SessionState.GetFloat("AnimTesti_Sek", 0f); set => SessionState.SetFloat("AnimTesti_Sek", value); }
    static readonly List<string> gabimet = new List<string>(), paralajmerimet = new List<string>();
    static int paralajmerime;
    static double nisja;

    static TempulliAnimTesti()
    {
        EditorApplication.update -= Tik; EditorApplication.update += Tik;
        Application.logMessageReceived -= Mesazh; Application.logMessageReceived += Mesazh;
        EditorApplication.playModeStateChanged -= Play; EditorApplication.playModeStateChanged += Play;
    }

    static void Mesazh(string m, string stack, LogType t)
    {
        if (Emri == "" || !EditorApplication.isPlaying) return;
        if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
        {
            if (gabimet.Count < 60) gabimet.Add(t + ": " + m.Split('\n')[0] + " | " + (stack ?? "").Split('\n').FirstOrDefault());
        }
        else if (t == LogType.Warning) { paralajmerime++; if (paralajmerimet.Count < 10) paralajmerimet.Add(m.Split('\n')[0]); }
    }

    static void Tik()
    {
        if (EditorApplication.timeSinceStartup < tjetra) return;
        tjetra = EditorApplication.timeSinceStartup + 0.5;
        if (Emri != "" && EditorApplication.isPlaying)
        {
            if (EditorApplication.timeSinceStartup - nisja > Sekonda + 6f) EditorApplication.isPlaying = false;   // +6 s: nisja e skenës
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!File.Exists(Kerkesa)) return;
        string kom = File.ReadAllText(Kerkesa).Trim();
        try { File.Delete(Kerkesa); } catch { }
        var p = kom.Split(new[] { ' ', '\t', '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        if (p.Length == 0) return;
        if (p[0] == "pershkruaj") Pershkruaj();
        else if (p[0] == "permireso") { TempulliAnimPermiresimi.Permireso(); Pershkruaj(); }
        else if (p[0] == "testi")
        {
            bool demo = false; string skena = "", zgjimi = "";
            for (int i = 3; i < p.Length; i++)   // ZGJIMI: opsionet
            {
                if (p[i] == "demo") demo = true;
                else if (p[i].StartsWith("skena=")) skena = p[i].Substring(6);
                else if (p[i].StartsWith("zgjimi=")) zgjimi = p[i].Substring(7);
                else if (p[i].StartsWith("distanca=")) PlayerPrefs.SetFloat("Zgjimi_TestDistanca", float.Parse(p[i].Substring(9), System.Globalization.CultureInfo.InvariantCulture));
            }
            if (skena != "" && !HapSkenen(skena)) return;
            if (zgjimi != "") VendosZgjimin(zgjimi == "1");
            Testi(p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 180f, p.Length > 2 ? p[2] : "testi", demo);
        }
        else Debug.LogWarning("TempulliAnimTesti: komandë e panjohur " + kom);
    }

    // ---------------- testi në lojë ----------------
    [MenuItem("Tempulli/Animacionet/Testi i animacioneve (3 min)")]
    static void TestiMenu() => Testi(180f, System.DateTime.Now.ToString("HHmm"));

    static void Testi(float sek, string emri, bool demo = false)
    {
        Emri = emri; Sekonda = sek;
        gabimet.Clear(); paralajmerimet.Clear(); paralajmerime = 0;
        string dir = Path.Combine(Logs, "anim_pamje", emri);
        if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        Directory.CreateDirectory(dir);
        // GameManager e lexon në Awake: Testo animacionet + autopilot, pa menu; ArtaAnimMatesi mat dhe bën pamjet
        PlayerPrefs.SetString("TempulliAnimTesti", dir.Replace('\\', '/'));
        PlayerPrefs.SetInt("TempulliAnimDemo", demo ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log("TempulliAnimTesti: nis testin '" + emri + "' për " + sek + " s");
        EditorApplication.isPlaying = true;
    }

    static void Play(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode && Emri != "")
        {
            nisja = EditorApplication.timeSinceStartup; gabimet.Clear(); paralajmerimet.Clear(); paralajmerime = 0;
            // ZGJIMI: testi vazhdon me ritëm të plotë edhe kur Unity s'ka fokus (përndryshe Editor-i e ngadalëson në ~4 FPS)
            Application.runInBackground = true;
        }
        if (s != PlayModeStateChange.EnteredEditMode || Emri == "") return;
        Application.runInBackground = PlayerSettings.runInBackground;   // ZGJIMI: kthehet si në cilësimet e projektit
        string emri = Emri; Emri = "";
        PlayerPrefs.DeleteKey("TempulliAnimTesti"); PlayerPrefs.DeleteKey("TempulliAnimDemo"); PlayerPrefs.DeleteKey("Zgjimi_TestDistanca"); PlayerPrefs.Save();
        var sb = new StringBuilder();
        sb.AppendLine("Testi i animacioneve '" + emri + "' " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ", " + Sekonda + " s");
        string mat = Path.Combine(Logs, "anim_pamje", emri, "matjet.txt");
        sb.AppendLine(File.Exists(mat) ? File.ReadAllText(mat) : "(s'ka matje: ArtaAnimMatesi nuk u nis)");
        sb.AppendLine("Gabime në Console: " + gabimet.Count + ", paralajmërime: " + paralajmerime);
        foreach (var g in gabimet) sb.AppendLine("  " + g);
        foreach (var g in paralajmerimet) sb.AppendLine("  paralajmërim: " + g);
        string zg = SessionState.GetString("AnimTesti_Zgjimi", "");
        if (zg != "") sb.AppendLine("Çelësat e zgjimit gjatë testit: " + zg);
        KtheZgjimin();
        File.WriteAllText(Path.Combine(Logs, "anim_testi_" + emri + ".txt"), sb.ToString());
        Debug.Log("TempulliAnimTesti: '" + emri + "' mbaroi, gabime " + gabimet.Count);
        string kthe = SessionState.GetString("AnimTesti_SkenaPara", "");
        if (kthe != "") { SessionState.EraseString("AnimTesti_SkenaPara"); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(kthe); }
    }

    // ZGJIMI: hap botën e kërkuar (vetëm kur skena e tanishme s'ka ndryshime të paruajtura)
    static bool HapSkenen(string emri)
    {
        var aktive = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        string rruga = "Assets/Scenes/" + emri + ".unity";
        if (aktive.path == rruga) return true;
        if (!File.Exists(rruga)) { Debug.LogWarning("TempulliAnimTesti: s'ka skenë " + rruga); return false; }
        if (aktive.isDirty) { Debug.LogWarning("TempulliAnimTesti: skena " + aktive.name + " ka ndryshime të paruajtura - testi s'e ndërron"); return false; }
        SessionState.SetString("AnimTesti_SkenaPara", aktive.path);
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(rruga);
        return true;
    }

    // ZGJIMI: çelësat e zgjimit për këtë test (vlerat e mëparshme të PlayerPrefs ruhen dhe kthehen pas testit)
    static void VendosZgjimin(bool ndezur)
    {
        var ruaj = new StringBuilder();
        for (int k = 0; k < ZgjimiCilesimet.NrCelesave; k++)
        {
            string kyc = "Zgjimi_" + (ZgjimiCilesimet.Celesi)k;
            ruaj.Append(PlayerPrefs.GetInt(kyc, -1)).Append(',');
            PlayerPrefs.SetInt(kyc, ndezur ? 1 : 0);
        }
        PlayerPrefs.Save();
        SessionState.SetString("AnimTesti_ZgjimiPara", ruaj.ToString());
        SessionState.SetString("AnimTesti_Zgjimi", ndezur ? "të gjithë PO" : "të gjithë JO");
    }

    static void KtheZgjimin()
    {
        string para = SessionState.GetString("AnimTesti_ZgjimiPara", "");
        SessionState.EraseString("AnimTesti_ZgjimiPara"); SessionState.EraseString("AnimTesti_Zgjimi");
        if (para == "") return;
        var v = para.Split(',');
        for (int k = 0; k < ZgjimiCilesimet.NrCelesave && k < v.Length; k++)
        {
            string kyc = "Zgjimi_" + (ZgjimiCilesimet.Celesi)k;
            if (int.TryParse(v[k], out int x) && x >= 0) PlayerPrefs.SetInt(kyc, x); else PlayerPrefs.DeleteKey(kyc);
        }
        PlayerPrefs.Save();
    }

    // ---------------- përshkrimi i controller-it ----------------
    [MenuItem("Tempulli/Animacionet/Përshkruaj controller-in")]
    static void Pershkruaj()
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/ArtaAnimator.controller");
        var sb = new StringBuilder();
        sb.AppendLine("PARAMETRAT: " + string.Join(", ", ac.parameters.Select(x => x.name + ":" + x.type)));
        foreach (var l in ac.layers)
        {
            sb.AppendLine("\nSHTRESA " + l.name + " pesha " + l.defaultWeight + " blending " + l.blendingMode + " mask " + (l.avatarMask ? l.avatarMask.name : "-") + " IK " + l.iKPass);
            Makina(l.stateMachine, sb, "");
        }
        sb.AppendLine("\nKLIPET (importi):");
        foreach (var path in Directory.GetFiles("Assets/Animations/Mixamo", "*.fbx"))
        {
            var mi = AssetImporter.GetAtPath(path.Replace('\\', '/')) as ModelImporter;
            if (mi == null) continue;
            sb.AppendLine(Path.GetFileName(path) + " lloji " + mi.animationType + " avatari " + (mi.sourceAvatar ? mi.sourceAvatar.name : "(i vet)") + " root motion " + mi.motionNodeName);
            foreach (var c in mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations)
                sb.AppendLine("   klipi " + c.name + " kornizat " + c.firstFrame + "-" + c.lastFrame + " loop " + c.loopTime + " pose " + c.loopPose
                    + " bake rot " + c.lockRootRotation + " bake Y " + c.lockRootHeightY + " bake XZ " + c.lockRootPositionXZ + " ngjarje " + c.events.Length
                    + " mirror " + c.mirror + " offsetY " + c.heightOffset);
        }
        foreach (var clip in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Animations" }).Select(g => AssetDatabase.GUIDToAssetPath(g)).Distinct())
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath(clip).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__preview")))
                sb.AppendLine("   " + clip + " :: " + c.name + " gjatësia " + c.length.ToString("0.000") + " s, humanoid " + c.humanMotion + ", loop " + c.isLooping
                    + ", shpejtësia mesatare " + c.averageSpeed.ToString("0.00") + " m/s, ngjarje [" + string.Join(", ", c.events.Select(e => e.functionName + "@" + e.time.ToString("0.00"))) + "]");
        Directory.CreateDirectory(Logs);
        File.WriteAllText(Path.Combine(Logs, "anim_controller.txt"), sb.ToString());
        Debug.Log("TempulliAnimTesti: Logs/anim_controller.txt");
    }

    static void Makina(AnimatorStateMachine sm, StringBuilder sb, string ind)
    {
        sb.AppendLine(ind + "makina " + sm.name + " fillimi " + (sm.defaultState ? sm.defaultState.name : "-"));
        foreach (var cs in sm.states)
        {
            var s = cs.state;
            sb.AppendLine(ind + " GJENDJA " + s.name + " motion " + Motion(s.motion) + " speed " + s.speed + (s.speedParameterActive ? "×" + s.speedParameter : "")
                + (s.timeParameterActive ? " koha←" + s.timeParameter : "") + " mirror " + s.mirror + " IK " + s.iKOnFeet + " writeDefaults " + s.writeDefaultValues);
            foreach (var t in s.transitions) sb.AppendLine(ind + "    → " + Kalimi(t));
        }
        foreach (var t in sm.anyStateTransitions) sb.AppendLine(ind + " ANY → " + Kalimi(t));
        foreach (var t in sm.entryTransitions) sb.AppendLine(ind + " ENTRY → " + (t.destinationState ? t.destinationState.name : "?"));
        foreach (var c in sm.stateMachines) Makina(c.stateMachine, sb, ind + "  ");
    }

    static string Motion(Motion m)
    {
        if (m == null) return "(asnjë)";
        if (m is BlendTree bt)
            return "BlendTree[" + bt.blendType + " " + bt.blendParameter + ": " + string.Join(", ", bt.children.Select(c => Motion(c.motion) + "@" + c.threshold + "×" + c.timeScale)) + "]";
        return m.name + "(" + AssetDatabase.GetAssetPath(m).Replace("Assets/Animations/", "") + ")";
    }

    static string Kalimi(AnimatorStateTransition t)
    {
        string dest = t.destinationState ? t.destinationState.name : t.isExit ? "EXIT" : "?";
        return dest + (t.hasExitTime ? " exit " + t.exitTime.ToString("0.00") : " pa-exit") + " kohëzgjatja " + t.duration.ToString("0.000") + (t.hasFixedDuration ? "s" : "×")
            + " offset " + t.offset.ToString("0.00") + " ndërprerje " + t.interruptionSource + (t.canTransitionToSelf ? " vetes" : "")
            + " kushtet [" + string.Join(", ", t.conditions.Select(c => c.parameter + " " + c.mode + " " + c.threshold)) + "]";
    }
}
