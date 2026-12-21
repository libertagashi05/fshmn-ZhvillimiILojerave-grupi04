using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Përmirëson animacionet e Artës (Tempulli > Animacionet > Përmirëso controller-in, ose komanda "permireso" te anim_bej.txt).
// Mund ta ekzekutosh sa herë të duash: çdo element që shtohet gjendet sipas emrit dhe ndërtohet nga e para, pa u dyfishuar.
//
// Klipet procedurale (kurba të muskujve Humanoid, te Assets/Animations/Procedurale) japin pozat që mungojnë te Mixamo.
// Shtresat e reja janë ADITIVE: shtohen mbi animacionin bazë (vrapi vazhdon nën to) dhe nuk e prekin fizikën.
//   Trupi   (pa maskë): anon trupin ose bën një hap anash kur ndërrohet korsia, lëkund këmbët kur varet në litar,
//                       përkul gjunjët kur bie fort dhe e mbledh trupin gjatë rrokullisjes
//   Shikimi (maskë: trupi + koka, pa krahët e këmbët): kthen kokën pas kur rojtari është afër
// Shtresa bazë: kapja e litarit me kërcim, tri lloje vdekjeje sipas shkakut, ulja me shpejtësi sipas forcës së rënies,
// dhe kalimet që i nis lojtari pa exit time, me kohëzgjatje 0.05–0.12 s.
public static class TempulliAnimPermiresimi
{
    const string Controller = "Assets/Animations/ArtaAnimator.controller";
    const string Dosja = "Assets/Animations/Procedurale";

    [MenuItem("Tempulli/Animacionet/Përmirëso controller-in")]
    public static void Permireso()
    {
        if (!AssetDatabase.IsValidFolder(Dosja)) AssetDatabase.CreateFolder("Assets/Animations", "Procedurale");
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);

        // ---------------- klipet procedurale ----------------
        var pozat = new[] { Anash(1f), Anash(-1f), LitariKembet(1.6f), UljaFort(), Rrokullisja(), ShikimPrapa() };
        // poza zero: çdo muskul që përdorin klipet, me vlerë 0 (reference aditive duhet t'i ketë të gjitha kurbat)
        var zero = new Dictionary<string, AnimationCurve>();
        foreach (var p in pozat) foreach (var k in p.Keys) zero[k] = K(0f);
        var neutral = Klipi("Neutral", 1f, true, zero);
        AssetDatabase.SaveAssets();
        var anashD = Klipi("Anash_D", 1f, true, pozat[0]);
        var anashM = Klipi("Anash_M", 1f, true, pozat[1]);
        var litari = Klipi("Litari_Kembet", 1.6f, true, pozat[2]);
        var uljaFort = Klipi("Ulja_Fort", 0.45f, false, pozat[3]);
        var rrokullisja = Klipi("Rrokullisja_Poza", 0.6f, false, pozat[4]);
        var shikimi = Klipi("Shikim_Prapa", 1f, true, pozat[5]);
        foreach (var c in new[] { anashD, anashM, litari, uljaFort, rrokullisja, shikimi })
            AnimationUtility.SetAdditiveReferencePose(c, neutral, 0f);   // aditive kundrejt pozës zero të muskujve

        // maska e shikimit: vetëm trupi (shtylla) dhe koka; krahët dhe këmbët vazhdojnë vrapin
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(Dosja + "/Maska_Trupi_Koka.mask");
        if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, Dosja + "/Maska_Trupi_Koka.mask"); }
        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, i == (int)AvatarMaskBodyPart.Body || i == (int)AvatarMaskBodyPart.Head);
        EditorUtility.SetDirty(mask);

        // ---------------- parametrat ----------------
        Param(ac, "Anash", AnimatorControllerParameterType.Float);
        Param(ac, "UljaForca", AnimatorControllerParameterType.Float);
        Param(ac, "UljaSpeed", AnimatorControllerParameterType.Float, 1f);
        Param(ac, "UljaFort", AnimatorControllerParameterType.Trigger);
        Param(ac, "Rrokullis", AnimatorControllerParameterType.Trigger);
        Param(ac, "ZipKap", AnimatorControllerParameterType.Trigger);
        Param(ac, "VdekjaLloji", AnimatorControllerParameterType.Int);

        // ---------------- shtresa bazë ----------------
        var sm = ac.layers[0].stateMachine;
        AnimatorState S(string n) => sm.states.Select(x => x.state).FirstOrDefault(x => x.name == n);
        Motion M(string fbx, string klip) => AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/Mixamo/" + fbx).OfType<AnimationClip>().First(x => x.name == klip);

        // 8: kalimet e lojtarit - kërcimi nga rrëshqitja 0.2 s → 0.12 s
        foreach (var t in sm.anyStateTransitions)
            if (t.destinationState != null && t.duration > 0.12f && t.conditions.Any(c => c.parameter == "Jump" || c.parameter == "Slide" || c.parameter == "Stumble" || c.parameter == "Die" || c.parameter == "Salto"))
                t.duration = 0.12f;

        // 4: litari - kapja me kërcim (klipi i shtytjes), pastaj varja
        var kapja = Gjendja(sm, "Litari_Kapja", M("Mx_Jump.fbx", "JumpUp"), new Vector3(560, 420));
        kapja.speed = 1.3f;
        var litariG = S("Litari");
        foreach (var t in sm.anyStateTransitions.Where(t => t.destinationState == litariG).ToArray()) sm.RemoveAnyStateTransition(t);
        Kalim(sm.AddAnyStateTransition(kapja), 0.06f, -1f).AddCondition(AnimatorConditionMode.If, 0, "ZipKap");
        Pastro(kapja);
        Kalim(kapja.AddTransition(litariG), 0.10f, 0.8f);
        Kalim(kapja.AddTransition(S("Renia_E_Gjate")), 0.10f, -1f).AddCondition(AnimatorConditionMode.IfNot, 0, "Hanging");

        // 5: ulja - shpejtësia sipas forcës (e butë = e shpejtë, e fortë = më e ngadaltë dhe më e thellë)
        var ulja = S("Ulja");
        ulja.speedParameterActive = true; ulja.speedParameter = "UljaSpeed";

        // 7: vdekja sipas shkakut: 0 pengesë (klipi i vdekjes), 1 humnerë (bie duke u përpëlitur), 2 rojtari (pengohet e rrëzohet)
        var vdekja = S("Vdekja");
        var humnere = Gjendja(sm, "Vdekja_Humnere", M("Mx_FallIdle.fbx", "FallLong"), new Vector3(760, 520));
        var kapur = Gjendja(sm, "Vdekja_Kapur", M("Mx_Stumble.fbx", "Stumble"), new Vector3(760, 600));
        kapur.speed = 1.15f;
        foreach (var t in sm.anyStateTransitions.Where(t => t.destinationState == vdekja || t.destinationState == humnere || t.destinationState == kapur).ToArray())
            sm.RemoveAnyStateTransition(t);
        var tv = Kalim(sm.AddAnyStateTransition(vdekja), 0.10f, -1f); tv.AddCondition(AnimatorConditionMode.If, 0, "Die"); tv.AddCondition(AnimatorConditionMode.Equals, 0, "VdekjaLloji");
        var th = Kalim(sm.AddAnyStateTransition(humnere), 0.12f, -1f); th.AddCondition(AnimatorConditionMode.If, 0, "Die"); th.AddCondition(AnimatorConditionMode.Equals, 1, "VdekjaLloji");
        var tk = Kalim(sm.AddAnyStateTransition(kapur), 0.08f, -1f); tk.AddCondition(AnimatorConditionMode.If, 0, "Die"); tk.AddCondition(AnimatorConditionMode.Equals, 2, "VdekjaLloji");
        Pastro(kapur);
        Kalim(kapur.AddTransition(vdekja), 0.15f, 0.5f);   // pengohet, pastaj rrëzohet (rojtari e kap)

        // ---------------- shtresa "Trupi" (aditive) ----------------
        int iTrupi = Shtresa(ac, "Trupi", 1f, null);
        var smT = ac.layers[iTrupi].stateMachine;
        var anash = Gjendja(smT, "Anash", Peme(ac, "Anash_Pema", "Anash", (anashM, -1f), (neutral, 0f), (anashD, 1f)), new Vector3(300, 100));
        smT.defaultState = anash;
        var kembet = Gjendja(smT, "Litari_Kembet", litari, new Vector3(300, 200));
        var fort = Gjendja(smT, "Ulja_Fort", Peme(ac, "Ulja_Fort_Pema", "UljaForca", (neutral, 0f), (uljaFort, 1f)), new Vector3(560, 100));
        var rrok = Gjendja(smT, "Rrokullisja", rrokullisja, new Vector3(560, 200));
        foreach (var s in new[] { anash, kembet, fort, rrok }) Pastro(s);
        foreach (var t in smT.anyStateTransitions.ToArray()) smT.RemoveAnyStateTransition(t);
        Kalim(anash.AddTransition(kembet), 0.15f, -1f).AddCondition(AnimatorConditionMode.If, 0, "Hanging");
        Kalim(kembet.AddTransition(anash), 0.20f, -1f).AddCondition(AnimatorConditionMode.IfNot, 0, "Hanging");
        Kalim(smT.AddAnyStateTransition(fort), 0.04f, -1f).AddCondition(AnimatorConditionMode.If, 0, "UljaFort");
        Kalim(fort.AddTransition(anash), 0.08f, 0.95f);
        Kalim(smT.AddAnyStateTransition(rrok), 0.05f, -1f).AddCondition(AnimatorConditionMode.If, 0, "Rrokullis");
        Kalim(rrok.AddTransition(anash), 0.10f, 0.95f);

        // ---------------- shtresa "Shikimi" (aditive, me maskë; pesha nga kodi) ----------------
        int iSh = Shtresa(ac, "Shikimi", 0f, mask);
        var smS = ac.layers[iSh].stateMachine;
        var sh = Gjendja(smS, "Shikim_Prapa", shikimi, new Vector3(300, 100));
        smS.defaultState = sh;

        EditorUtility.SetDirty(ac);
        AssetDatabase.SaveAssets();
        Debug.Log("TempulliAnimPermiresimi: controller-i u përmirësua (shtresat: " + string.Join(", ", ac.layers.Select(l => l.name)) + ")");
    }

    // ---------------- ndihmës: controller-i ----------------
    static void Param(AnimatorController ac, string n, AnimatorControllerParameterType t, float vlera = 0f)
    {
        var ps = ac.parameters;
        int i = System.Array.FindIndex(ps, p => p.name == n);
        if (i < 0) { ac.AddParameter(n, t); ps = ac.parameters; i = ps.Length - 1; }
        ps[i].defaultFloat = vlera;
        ac.parameters = ps;
    }

    static AnimatorState Gjendja(AnimatorStateMachine sm, string n, Motion m, Vector3 pos)
    {
        var s = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == n) ?? sm.AddState(n, pos);
        s.motion = m; s.writeDefaultValues = true;
        return s;
    }

    static void Pastro(AnimatorState s) { foreach (var t in s.transitions.ToArray()) s.RemoveTransition(t); }

    // exitTime < 0: pa exit time (kalim që e nis lojtari / loja)
    static AnimatorStateTransition Kalim(AnimatorStateTransition t, float kohezgjatja, float exitTime)
    {
        t.hasFixedDuration = true; t.duration = kohezgjatja; t.offset = 0f;
        t.hasExitTime = exitTime >= 0f; if (exitTime >= 0f) t.exitTime = exitTime;
        t.canTransitionToSelf = false;
        return t;
    }

    static int Shtresa(AnimatorController ac, string n, float pesha, AvatarMask mask)
    {
        int i = System.Array.FindIndex(ac.layers, l => l.name == n);
        if (i < 0) { ac.AddLayer(n); i = ac.layers.Length - 1; }
        var ls = ac.layers;
        ls[i].blendingMode = AnimatorLayerBlendingMode.Additive;
        ls[i].defaultWeight = pesha;
        ls[i].avatarMask = mask;
        ls[i].iKPass = false;
        ac.layers = ls;
        return i;
    }

    static BlendTree Peme(AnimatorController ac, string emri, string param, params (Motion m, float prag)[] femijet)
    {
        var bt = AssetDatabase.LoadAllAssetsAtPath(Controller).OfType<BlendTree>().FirstOrDefault(b => b.name == emri);
        if (bt == null) { bt = new BlendTree { name = emri, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(bt, ac); }
        bt.blendType = BlendTreeType.Simple1D; bt.blendParameter = param; bt.useAutomaticThresholds = false;
        bt.children = femijet.Select(f => new ChildMotion { motion = f.m, threshold = f.prag, timeScale = 1f }).ToArray();
        EditorUtility.SetDirty(bt);
        return bt;
    }

    // ---------------- ndihmës: klipet ----------------
    static AnimationCurve K(float v) => AnimationCurve.Constant(0f, 1f, v);

    static AnimationClip Klipi(string emri, float gjatesia, bool loop, Dictionary<string, AnimationCurve> kurbat)
    {
        string path = Dosja + "/" + emri + ".anim";
        var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (c == null) { c = new AnimationClip { name = emri }; AssetDatabase.CreateAsset(c, path); }
        c.ClearCurves();
        var emrat = new HashSet<string>(HumanTrait.MuscleName);
        foreach (var kv in kurbat)
        {
            if (!emrat.Contains(kv.Key)) { Debug.LogError("TempulliAnimPermiresimi: muskul i panjohur " + kv.Key); continue; }
            var k = kv.Value;
            if (k.length == 2 && k.keys[1].time == 1f && gjatesia != 1f)   // kurbë konstante: shtrije në gjatësinë e klipit
                k = AnimationCurve.Constant(0f, gjatesia, k.keys[0].value);
            AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Animator), kv.Key), k);
        }
        var st = AnimationUtility.GetAnimationClipSettings(c);
        st.loopTime = loop; st.stopTime = gjatesia;
        AnimationUtility.SetAnimationClipSettings(c, st);
        EditorUtility.SetDirty(c);
        return c;
    }

    // kurbë 0 → maksimumi → 0 (për pozat që hyjnë dhe dalin)
    static AnimationCurve Zarf(float gjatesia, float majaKoha, float vlera)
        => new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(majaKoha, vlera), new Keyframe(gjatesia, 0f));

    static AnimationCurve Vale(float gjatesia, float mesi, float amplituda, float faza, int pika = 17)
    {
        var k = new Keyframe[pika];
        for (int i = 0; i < pika; i++)
        {
            float t = gjatesia * i / (pika - 1);
            k[i] = new Keyframe(t, mesi + amplituda * Mathf.Sin(2f * Mathf.PI * t / gjatesia + faza));
        }
        var c = new AnimationCurve(k);
        for (int i = 0; i < pika; i++) c.SmoothTangents(i, 0f);
        return c;
    }

    // ana = 1: lëviz djathtas. Trupi anohet nga ana e lëvizjes, koka mbetet më drejt, këmba e jashtme hap hapin anash,
    // krahët hapen pak për ekuilibër.
    static Dictionary<string, AnimationCurve> Anash(float ana)
    {
        string jashte = ana > 0 ? "Right" : "Left", brenda = ana > 0 ? "Left" : "Right";
        return new Dictionary<string, AnimationCurve>
        {
            ["Spine Left-Right"] = K(0.30f * ana), ["Chest Left-Right"] = K(0.25f * ana), ["UpperChest Left-Right"] = K(0.15f * ana),
            ["Neck Tilt Left-Right"] = K(-0.25f * ana), ["Head Tilt Left-Right"] = K(-0.30f * ana),
            ["Spine Twist Left-Right"] = K(0.12f * ana),
            [jashte + " Upper Leg In-Out"] = K(0.35f), [brenda + " Upper Leg In-Out"] = K(-0.15f),
            [jashte + " Arm Down-Up"] = K(0.30f), [brenda + " Arm Down-Up"] = K(0.12f),
        };
    }

    // këmbët në litar: lëkunden bashkë para-pas (lavjerrës), gjunjët përkulen pak dhe "ndjekin" lëkundjen
    static Dictionary<string, AnimationCurve> LitariKembet(float T) => new Dictionary<string, AnimationCurve>
    {
        ["Left Upper Leg Front-Back"] = Vale(T, 0.10f, 0.22f, 0f), ["Right Upper Leg Front-Back"] = Vale(T, 0.14f, 0.22f, 0.5f),
        ["Left Lower Leg Stretch"] = Vale(T, -0.30f, 0.22f, 1.3f), ["Right Lower Leg Stretch"] = Vale(T, -0.36f, 0.22f, 1.8f),
        ["Left Foot Up-Down"] = Vale(T, 0.0f, 0.18f, 1.6f), ["Right Foot Up-Down"] = Vale(T, 0.0f, 0.18f, 2.1f),
        ["Spine Front-Back"] = Vale(T, 0.0f, 0.06f, 0.3f),
    };

    // ulja e fortë: gjunjët dhe ijet përkulen, shtylla përpara, krahët poshtë-përpara (0.45 s, maja te 0.1 s)
    static Dictionary<string, AnimationCurve> UljaFort() => new Dictionary<string, AnimationCurve>
    {
        ["Left Upper Leg Front-Back"] = Zarf(0.45f, 0.1f, 0.45f), ["Right Upper Leg Front-Back"] = Zarf(0.45f, 0.1f, 0.45f),
        ["Left Lower Leg Stretch"] = Zarf(0.45f, 0.1f, -0.65f), ["Right Lower Leg Stretch"] = Zarf(0.45f, 0.1f, -0.65f),
        ["Left Foot Up-Down"] = Zarf(0.45f, 0.1f, 0.35f), ["Right Foot Up-Down"] = Zarf(0.45f, 0.1f, 0.35f),
        ["Spine Front-Back"] = Zarf(0.45f, 0.12f, 0.45f), ["Chest Front-Back"] = Zarf(0.45f, 0.12f, 0.3f),
        ["Head Nod Down-Up"] = Zarf(0.45f, 0.12f, 0.25f),
        ["Left Arm Front-Back"] = Zarf(0.45f, 0.1f, 0.3f), ["Right Arm Front-Back"] = Zarf(0.45f, 0.1f, 0.3f),
    };

    // rrokullisja: trupi mblidhet (gjunjët te gjoksi, koka poshtë, krahët rreth gjunjëve); rrotullimin e bën kodi
    static Dictionary<string, AnimationCurve> Rrokullisja()
    {
        AnimationCurve Z(float v) => new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, v), new Keyframe(0.45f, v), new Keyframe(0.6f, 0f));
        return new Dictionary<string, AnimationCurve>
        {
            ["Left Upper Leg Front-Back"] = Z(0.9f), ["Right Upper Leg Front-Back"] = Z(0.9f),
            ["Left Lower Leg Stretch"] = Z(-1.0f), ["Right Lower Leg Stretch"] = Z(-1.0f),
            ["Spine Front-Back"] = Z(0.8f), ["Chest Front-Back"] = Z(0.6f), ["UpperChest Front-Back"] = Z(0.5f),
            ["Neck Nod Down-Up"] = Z(-0.6f), ["Head Nod Down-Up"] = Z(-0.5f),
            ["Left Arm Front-Back"] = Z(0.7f), ["Right Arm Front-Back"] = Z(0.7f),
            ["Left Arm Down-Up"] = Z(-0.3f), ["Right Arm Down-Up"] = Z(-0.3f),
            ["Left Forearm Stretch"] = Z(-0.6f), ["Right Forearm Stretch"] = Z(-0.6f),
        };
    }

    // shikimi pas shpine mbi supin e majtë: shtylla, gjoksi, qafa dhe koka rrotullohen bashkë
    static Dictionary<string, AnimationCurve> ShikimPrapa() => new Dictionary<string, AnimationCurve>
    {
        ["Spine Twist Left-Right"] = K(-0.30f), ["Chest Twist Left-Right"] = K(-0.40f), ["UpperChest Twist Left-Right"] = K(-0.40f),
        ["Neck Turn Left-Right"] = K(-0.60f), ["Head Turn Left-Right"] = K(-0.80f), ["Head Nod Down-Up"] = K(-0.10f),
    };
}
