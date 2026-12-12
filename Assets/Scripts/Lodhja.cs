using UnityEngine;

// Tempulli i Humbur - lodhja (fryma) e Artës.
// Shiriti "FRYMA" (poshtë majtas) zbrazet ngadalë ndërsa Arta vrapon: më shpejt kur shpejtësia rritet ose vrapon nëpër ujë,
// pak me çdo kërcim/rrëshqitje. Mbushet kur Arta fshihet në një strehë (Streha), pak në litar dhe në teposhtet e akullit.
// Kur fryma bie nën pragun: Arta ngadalësohet, merr frymë rëndë (avull nga goja, zemra rreh), rojtari afrohet
// dhe ekrani skuqet në skaje. Kur fryma mbaron krejt dhe Arta nuk pushon disa sekonda, rojtari e kap.
// Nuk vepron në vagon, me autopilot, në testet e animacioneve dhe në demo (testet mbeten si më parë).
// Vendoset vetë nga PlayerController.Awake (si MatesiFuqise dhe Detyrat).
public class Lodhja : MonoBehaviour
{
    public static Lodhja Instance { get; private set; }
    public PlayerController player;

    [Tooltip("Sa sekonda vrap me shpejtësinë fillestare derisa fryma të mbarojë krejt.")]
    public float kohaPlot = 40f;
    [Tooltip("Nën këtë fryme Arta lodhet: ngadalësohet dhe rojtari afrohet.")]
    [Range(0.05f, 0.9f)] public float pragu = 0.35f;
    [Tooltip("Sa sekonda mund të vrapojë pa frymë fare para se rojtari ta kapë.")]
    public float kohaRraskapitje = 4.5f;
    public float mbushjaNeStrehe = 0.42f;   // për sekondë

    float fryma = 1f, shfaqur = 1f, rraskapitje, frymeKoha, zemraKoha, udhezimKoha = -100f, fshehurShfaq;
    bool udhezuar;
    ParticleSystem avulli;
    Transform koka;
    GUIStyle emriSt, udhezimSt, vogelSt;
    static Texture2D vinjeta;

    public float Fryma => fryma;
    public bool Aktive => player != null && !player.vagon && !PlayerController.Autopilot && !PlayerController.StressTest
                          && !PlayerController.Demo && !PamjaKontrolli.TestAktiv;
    // 0 = mirë, 1 = krejt e lodhur
    public float Lodhur => Aktive ? Mathf.Clamp01(1f - fryma / pragu) : 0f;
    // shpejtësia bie deri në ~78% kur fryma mbaron
    public float ShpejtesiaMul => 1f - 0.22f * Lodhur * Lodhur;
    public float Rraskapitje01 => Mathf.Clamp01(rraskapitje / kohaRraskapitje);
    bool Luhet => player != null && !player.IsDead && GameManager.Instance != null && GameManager.Instance.Playing;

    void Awake() { Instance = this; useGUILayout = false; }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (player != null) player.OnEvent -= Ngjarje;
    }

    void Start()
    {
        fryma = shfaqur = Mathf.Clamp01(Udhetimi.Fryma);   // erdhi nga një portal: fryma vazhdon
        if (player == null) return;
        player.OnEvent += Ngjarje;
        if (player.animator != null && player.animator.isHuman) koka = player.animator.GetBoneTransform(HumanBodyBones.Head);
        Avulli();
    }

    void Ngjarje(string e)
    {
        if (!Aktive || player.Fshehur) return;
        if (e == "jump") Harxho(0.022f);
        else if (e == "slide") Harxho(0.01f);
    }

    public void Harxho(float sa) { fryma = Mathf.Clamp01(fryma - sa); Udhetimi.Fryma = fryma; }
    public void Shto(float sa) { fryma = Mathf.Clamp01(fryma + sa); Udhetimi.Fryma = fryma; }

    void Update()
    {
        if (player == null) return;
        float dt = Time.deltaTime;
        shfaqur = Mathf.MoveTowards(shfaqur, fryma, Time.unscaledDeltaTime * (fryma > shfaqur ? 0.9f : 0.5f));
        fshehurShfaq = Mathf.MoveTowards(fshehurShfaq, player.Fshehur && Luhet ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        if (!Luhet) return;
        if (!Aktive) { fryma = 1f; rraskapitje = 0f; return; }

        // ---- harxhimi / mbushja ----
        if (player.Fshehur) fryma += mbushjaNeStrehe * dt;
        else if (player.OnZipline) fryma += 0.05f * dt;                 // në litar Arta pushon këmbët
        else if (player.NeAkull) fryma += 0.03f * dt;                   // teposhtja e akullit: rrëshqet vetë
        else if (player.Fuqite != null && player.Fuqite.Vrapon) { }     // vrapi i shpejtë: fuqia e mban
        else
        {
            float sh = player.Speed / Mathf.Max(1f, player.startSpeed);
            fryma -= sh / kohaPlot * (player.InWater ? 1.35f : 1f) * dt;
        }
        fryma = Mathf.Clamp01(fryma);
        Udhetimi.Fryma = fryma;

        // ---- rraskapitja: pa frymë fare, rojtari e kap pas disa sekondash ----
        if (fryma <= 0.0001f && !player.Fshehur) rraskapitje += dt;
        else rraskapitje = Mathf.MoveTowards(rraskapitje, 0f, dt * 2f);
        if (rraskapitje >= kohaRraskapitje)
        {
            player.Rraskapitet();
            return;
        }

        // udhëzimi herën e parë që lodhet
        if (!udhezuar && fryma < pragu + 0.1f) { udhezuar = true; udhezimKoha = Time.time; }

        // ---- frymëmarrja e rëndë: avull nga goja dhe zemra që rreh ----
        float l = Lodhur;
        if (l > 0f && !player.Fshehur)
        {
            frymeKoha -= dt;
            if (frymeKoha <= 0f)
            {
                frymeKoha = Mathf.Lerp(0.85f, 0.45f, l);
                Fryj(Mathf.RoundToInt(Mathf.Lerp(2f, 6f, l)));
                if (l > 0.35f) player.OnEvent?.Invoke("fryma");
            }
            zemraKoha -= dt;
            if (l > 0.45f && zemraKoha <= 0f)
            {
                zemraKoha = Mathf.Lerp(0.95f, 0.5f, l);
                player.OnEvent?.Invoke("zemra");
            }
        }
    }

    // ---------------- avulli i frymës ----------------
    void Avulli()
    {
        Material mat = null;
        if (player.dust != null) mat = player.dust.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        if (mat == null && player.sparkle != null) mat = player.sparkle.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        if (mat == null) return;
        var go = new GameObject("Avulli_Fryma");
        go.transform.SetParent(transform, false);
        avulli = go.AddComponent<ParticleSystem>();
        avulli.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = avulli.main;
        main.loop = false; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.gravityModifier = -0.04f;
        main.maxParticles = 80;
        // në botët e ftohta avulli duket më shumë
        var tema = FindAnyObjectByType<BotaAplikuesi>();
        bool ftohte = tema != null && tema.tema != null && (tema.tema.uji == LlojiUjit.Akull || tema.tema.dimer || tema.tema.grimcat == LlojiGrimcave.Bore);
        main.startColor = new Color(1f, 1f, 1f, ftohte ? 0.55f : 0.28f);
        var sh = avulli.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 0.02f;
        var sz = avulli.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 3.2f));
        var col = avulli.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    void Fryj(int sa)
    {
        if (avulli == null) return;
        Vector3 p = koka != null ? koka.position + player.Forward * 0.14f - Vector3.up * 0.06f : player.transform.position + Vector3.up * 1.6f + player.Forward * 0.25f;
        avulli.transform.SetPositionAndRotation(p, Quaternion.LookRotation(player.Forward + Vector3.down * 0.25f));
        // avulli mbetet pas ndërsa Arta vrapon përpara (shpejtësia e trupit nuk i jepet)
        avulli.Emit(sa);
    }

    // ---------------- HUD: shiriti i frymës poshtë majtas ----------------
    static Texture2D Vinjeta()
    {
        if (vinjeta != null) return vinjeta;
        const int N = 64;
        vinjeta = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                float a = Mathf.Clamp01((r - 0.55f) / 0.6f);
                px[y * N + x] = new Color(1f, 1f, 1f, a * a);
            }
        vinjeta.SetPixels(px); vinjeta.Apply(false, true);
        return vinjeta;
    }

    static Color NgjyraFrymes(float f)
    {
        // jeshile-e kaltër (plot) -> e verdhë -> portokalli -> e kuqe (bosh)
        if (f > 0.6f) return Color.Lerp(new Color(1f, 0.85f, 0.25f), new Color(0.35f, 1f, 0.75f), (f - 0.6f) / 0.4f);
        if (f > 0.3f) return Color.Lerp(new Color(1f, 0.5f, 0.15f), new Color(1f, 0.85f, 0.25f), (f - 0.3f) / 0.3f);
        return Color.Lerp(new Color(1f, 0.15f, 0.12f), new Color(1f, 0.5f, 0.15f), f / 0.3f);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (player == null || gm == null || !gm.HudVisible || !Aktive) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height, t = Time.unscaledTime;
        var oldC = GUI.color;
        float l = Lodhur;

        // skajet e ekranit: të kuqe kur lodhet (pulsojnë si zemra), të errëta e të qeta kur fshihet
        if (l > 0.01f && !player.IsDead)
        {
            float puls = 0.75f + 0.25f * Mathf.Sin(t * Mathf.Lerp(5f, 11f, l));
            GUI.color = new Color(0.75f, 0.03f, 0.02f, (0.18f + 0.42f * Rraskapitje01) * l * puls + 0.12f * l);
            GUI.DrawTexture(new Rect(0f, 0f, W, H), Vinjeta());
        }
        if (fshehurShfaq > 0.01f)
        {
            GUI.color = new Color(0.02f, 0.06f, 0.05f, 0.75f * fshehurShfaq);
            GUI.DrawTexture(new Rect(0f, 0f, W, H), Vinjeta());
        }
        GUI.color = oldC;

        // paneli: guri me buzë ari, ikona e mushkërive (dy pika që marrin frymë) dhe shiriti
        float pw = 250f * s, ph = 56f * s;
        var pr = new Rect(HudStili.MajtasI + 16f * s, H - HudStili.PoshteI - 16f * s - ph, pw, ph);
        float dridhje = l > 0.6f ? Mathf.Sin(t * 40f) * 1.5f * s * (l - 0.6f) * 2.5f : 0f;
        pr.x += dridhje;
        HudStili.Panel(pr, 0.95f);
        float frymaMarrje = player.Fshehur ? 0.5f + 0.5f * Mathf.Sin(t * 2.2f) : 0.5f + 0.5f * Mathf.Sin(t * Mathf.Lerp(3f, 9f, l));
        Color ng = NgjyraFrymes(shfaqur);
        var ic = new Vector2(pr.x + 28f * s, pr.y + ph * 0.5f);
        HudStili.Shkelqim(ic, 24f * s, new Color(ng.r, ng.g, ng.b, 0.25f + 0.2f * frymaMarrje));
        float lr = (8.5f + 2.2f * frymaMarrje) * s;
        HudStili.RrethPlot(ic + new Vector2(-6f * s, 1f * s), lr, new Color(ng.r * 0.95f, ng.g * 0.95f, ng.b * 0.95f, 0.95f));
        HudStili.RrethPlot(ic + new Vector2(6f * s, 1f * s), lr, new Color(ng.r * 0.95f, ng.g * 0.95f, ng.b * 0.95f, 0.95f));
        GUI.DrawTexture(new Rect(ic.x - 1.5f * s, ic.y - 13f * s, 3f * s, 10f * s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.9f), 0f, 1.5f * s);

        if (emriSt == null) emriSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
        emriSt.fontSize = Mathf.RoundToInt(13 * s);
        emriSt.normal.textColor = HudStili.Ari;
        string emri = player.Fshehur ? "FSHEHUR · PUSHON" : (fryma <= 0.0001f ? "PA FRYMË!" : (l > 0f ? "E LODHUR" : "FRYMA"));
        HudStili.Tekst(new Rect(pr.x + 52f * s, pr.y + 7f * s, pw - 60f * s, 20f * s), emri, emriSt, s * 0.6f);
        var br = new Rect(pr.x + 52f * s, pr.y + 29f * s, pw - 66f * s, 14f * s);
        Color bc = l > 0f && !player.Fshehur ? Color.Lerp(ng, Color.white, 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 10f))) : ng;
        HudStili.Shirit(br, shfaqur, bc);
        // shenja e pragut mbi shirit
        float px = br.x + 2f + (br.width - 4f) * pragu;
        GUI.DrawTexture(new Rect(px - 1f * s, br.y - 3f * s, 2f * s, br.height + 6f * s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.55f), 0f, 0f);

        // ---- mesazhet në mes ----
        if (udhezimSt == null) udhezimSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        if (vogelSt == null) vogelSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        bool portret = H > W;
        udhezimSt.fontSize = Mathf.RoundToInt((portret ? 30f : 34f) * s);
        vogelSt.fontSize = Mathf.RoundToInt((portret ? 19f : 21f) * s);
        if (player.Fshehur)
        {
            udhezimSt.normal.textColor = new Color(0.6f, 1f, 0.82f);
            vogelSt.normal.textColor = new Color(0.92f, 0.95f, 0.92f);
            HudStili.Tekst(new Rect(W * 0.1f, H * 0.19f, W * 0.8f, 50f * s), "U FSHEHE!", udhezimSt, s * 1.4f, fshehurShfaq);
            HudStili.Tekst(new Rect(W * 0.1f, H * 0.19f + 48f * s, W * 0.8f, 36f * s), "Rojtari të humbi gjurmët... merr frymë  (↑ për të dalë)", vogelSt, s, fshehurShfaq);
        }
        else if (l > 0f && !player.IsDead)
        {
            var st = StrehaPara(out float larg, out int ana);
            float u = Time.time - udhezimKoha;
            float a = st != null ? 1f : (u < 4f ? Mathf.Clamp01((4f - u) * 2f) : 0f);
            if (a > 0.01f)
            {
                string shigjeta = ana < 0 ? "←  " : ana > 0 ? "  →" : "";
                string tx = st != null
                    ? (ana < 0 ? shigjeta + "STREHË MAJTAS (" + Mathf.RoundToInt(larg) + " m)" : "STREHË DJATHTAS (" + Mathf.RoundToInt(larg) + " m)" + shigjeta)
                    : "Arta po lodhet! Fshihu te streha me dritë jeshile";
                float pl = 1f + 0.04f * Mathf.Sin(t * 8f);
                var ur = new Rect(W * 0.08f, H * 0.19f, W * 0.84f, 46f * s);
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pl, pl), ur.center);
                udhezimSt.normal.textColor = st != null ? new Color(0.55f, 1f, 0.78f) : new Color(1f, 0.7f, 0.35f);
                HudStili.Tekst(ur, tx, udhezimSt, s * 1.3f, a);
                GUI.matrix = m;
                if (fryma <= 0.0001f)
                {
                    vogelSt.normal.textColor = new Color(1f, 0.45f, 0.35f);
                    HudStili.Tekst(new Rect(W * 0.1f, H * 0.19f + 46f * s, W * 0.8f, 34f * s), "Rojtari po të arrin!", vogelSt, s, 0.6f + 0.4f * Mathf.Sin(t * 12f));
                }
            }
        }
        GUI.color = oldC;
    }

    // streha e parë e papërdorur përpara Artës (në të njëjtën vijë, deri në 90 m)
    Streha StrehaPara(out float larg, out int ana)
    {
        larg = 0f; ana = 0;
        Streha best = null; float bd = 90f;
        Vector3 p = player.transform.position, f = player.Forward, side = Vector3.Cross(Vector3.up, f);
        foreach (var s in Streha.Te)
        {
            if (s == null || s.perdorur) continue;
            Vector3 d = s.Qendra - p;
            float along = Vector3.Dot(d, f);
            if (along < 1f || along > bd || Mathf.Abs(Vector3.Dot(d, side)) > 6f || Mathf.Abs(d.y) > 4f) continue;
            bd = along; best = s;
        }
        if (best != null) { larg = bd; ana = Vector3.Dot(best.Qendra - p, side) < 0f ? -1 : 1; }
        return best;
    }
}
