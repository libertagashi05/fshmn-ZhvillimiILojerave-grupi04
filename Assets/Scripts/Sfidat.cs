using UnityEngine;

// Tempulli i Humbur - sfidat e portalit:
//  A) Runat: para portalit dalin runa (Runa.cs). HUD-i lart tregon sa janë mbledhur; portali hapet vetëm kur mblidhen të gjitha.
//  D) Tuneli i shpejtësisë: pasi Arta kalon nga një portal, bota e re nis me një tunel drite (harqe që shkëlqejnë me ngjyrën
//     e botës) ku Arta vrapon ~1.6x më shpejt me pengesa në çdo segment. Nëse e kalon gjallë: +30 monedha dhe matësi i fuqisë mbushet.
// Shtohet nga TrackSpawner.Start (një për skenë). TrackSpawner ndërton runat dhe segmentet e tunelit; këtu janë gjendja,
// shpejtësia e tunelit (PlayerController e lexon) dhe HUD-i.
public class Sfidat : MonoBehaviour
{
    public static Sfidat Instance { get; private set; }
    public PlayerController player;

    [Tooltip("Sa herë më shpejt vrapon Arta në tunel.")]
    public float tuneliShpejtesia = 1.6f;
    public int tuneliShperblim = 30;

    // tuneli (distancat në këtë botë, si PlayerController.Distance)
    [System.NonSerialized] public float tunelFillim = -1f, tunelFund = -1f;
    bool tunelPerfundoi;
    public static float TuneliMul { get; private set; } = 1f;

    float runaKoha = -100f, plotKoha = -100f, mbyllurKoha = -100f, tunelKryerKoha = -100f, tunelHyrjeKoha = -100f;
    GUIStyle titSt, vogSt;

    void Awake() { Instance = this; useGUILayout = false; TuneliMul = 1f; }
    void OnDestroy() { if (Instance == this) { Instance = null; TuneliMul = 1f; } }

    public bool KaTunel => tunelFillim >= 0f && tunelFund > tunelFillim;
    public bool NeTunel => KaTunel && !tunelPerfundoi && player != null && player.Distance >= tunelFillim && player.Distance < tunelFund;

    public void RunaUMor()
    {
        runaKoha = Time.time;
        if (Runa.Mbledhur == Runa.Gjithsej) plotKoha = Time.time;
    }

    // Arta arriti te portali pa i mbledhur të gjitha runat
    public void PortaliMbyllur() => mbyllurKoha = Time.time;

    // portali u kalua: numëruesi i runave pastrohet për portalin e ardhshëm
    public void PortaliKaloi() { Runa.Rinis(); }

    void Update()
    {
        if (player == null) { TuneliMul = 1f; return; }
        // ---- tuneli: shpejtësia hyn dhe del butë (10 m) ----
        if (KaTunel && !tunelPerfundoi && !player.IsDead)
        {
            float d = player.Distance;
            float k = Mathf.Clamp01((d - tunelFillim) / 10f) * Mathf.Clamp01((tunelFund - d) / 10f);
            TuneliMul = 1f + (tuneliShpejtesia - 1f) * Mathf.SmoothStep(0f, 1f, k);
            if (d >= tunelFillim && tunelHyrjeKoha < 0f) { tunelHyrjeKoha = Time.time; player.OnEvent?.Invoke("tunel"); }
            if (d >= tunelFund)
            {
                tunelPerfundoi = true; TuneliMul = 1f;
                tunelKryerKoha = Time.time;
                player.ShtoMonedha(tuneliShperblim);
                if (MatesiFuqise.Instance != null) MatesiFuqise.Instance.Shto(0.35f);
                if (player.sparkle) { player.sparkle.transform.position = player.transform.position + Vector3.up * 1.4f; player.sparkle.Emit(45); }
                player.OnEvent?.Invoke("tunel_fund");
            }
        }
        else TuneliMul = 1f;
    }

    // ---------------- HUD ----------------
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (player == null || gm == null || !gm.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height, t = Time.unscaledTime;
        if (titSt == null) titSt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        if (vogSt == null) vogSt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        titSt.fontSize = Mathf.RoundToInt(32 * s);
        vogSt.fontSize = Mathf.RoundToInt(17 * s);
        var old = GUI.color;

        // ---- tuneli: vija shpejtësie, titulli dhe shiriti i progresit ----
        if (NeTunel && !player.IsDead)
        {
            float k = TuneliMul - 1f;
            Vija(W, H, s, t, Mathf.Clamp01(k / Mathf.Max(0.01f, tuneliShpejtesia - 1f)));
            Color c = Udhetimi.Botet[Udhetimi.BotaAktuale].ngjyra;
            float a = Mathf.Clamp01((Time.time - tunelHyrjeKoha) * 3f);
            titSt.normal.textColor = Color.Lerp(c, Color.white, 0.45f);
            HudStili.Tekst(new Rect(W * 0.1f, H * 0.2f, W * 0.8f, 44 * s), "TUNELI I SHPEJTËSISË", titSt, s * 1.3f, a);
            float p = Mathf.InverseLerp(tunelFillim, tunelFund, player.Distance);
            var br = new Rect(W * 0.5f - 160 * s, H * 0.2f + 46 * s, 320 * s, 12 * s);
            HudStili.Shirit(br, p, Color.Lerp(c, Color.white, 0.25f), false, a);
            vogSt.normal.textColor = new Color(1f, 0.92f, 0.7f);
            HudStili.Tekst(new Rect(W * 0.1f, br.yMax + 4 * s, W * 0.8f, 26 * s), "Mbijeto deri në fund: +" + tuneliShperblim + " kristale", vogSt, s * 0.8f, a);
        }
        float u = Time.time - tunelKryerKoha;
        if (u < 3f)
        {
            float a = Mathf.Clamp01((3f - u) * 2f);
            titSt.normal.textColor = new Color(1f, 0.85f, 0.35f);
            float sh = 1f + 0.15f * Mathf.Max(0f, 0.4f - u);
            var r = new Rect(W * 0.1f, H * 0.22f, W * 0.8f, 90 * s);
            var m = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(sh, sh), r.center);
            HudStili.Tekst(r, "TUNELI U KALUA!\n+" + tuneliShperblim + " kristale", titSt, s * 1.3f, a);
            GUI.matrix = m;
        }

        // ---- runat: ikonat lart në mes (poshtë detyrës) ----
        if (Runa.Gjithsej > 0 && !player.IsDead && !NeTunel)
        {
            int n = Runa.Gjithsej, m = Mathf.Min(Runa.Mbledhur, n), tep = Runa.Teprica;
            bool plot = m >= n;
            // kur portali është hapur, HUD-i zhduket; rishfaqet shkurt kur merret runë shtesë (teprica)
            float alfa = plot ? Mathf.Clamp01(1f - (Time.time - Mathf.Max(plotKoha, runaKoha) - 2.5f)) : 1f;
            if (alfa > 0.01f)
            {
                float sz = 26 * s, gap = 8 * s, tot = n * sz + (n - 1) * gap;
                float y = HudStili.LartI + 96 * s;
                var pr = new Rect(W * 0.5f - tot * 0.5f - 16 * s, y - 8 * s, tot + 32 * s, sz + 40 * s);
                HudStili.Panel(pr, 0.85f * alfa);
                for (int i = 0; i < n; i++)
                {
                    var c = new Vector2(W * 0.5f - tot * 0.5f + i * (sz + gap) + sz * 0.5f, y + sz * 0.5f);
                    bool ka = i < m;
                    float pop = ka && i == m - 1 ? 1f + Mathf.Max(0f, 0.3f - (Time.time - runaKoha)) * 1.5f : 1f;
                    var mt = GUI.matrix;
                    GUIUtility.RotateAroundPivot(45f, c);
                    float q = sz * 0.62f * pop;
                    if (ka) HudStili.Shkelqim(c, q * 1.4f, new Color(Runa.Ngjyra.r, Runa.Ngjyra.g, Runa.Ngjyra.b, 0.45f * alfa));
                    GUI.DrawTexture(new Rect(c.x - q * 0.5f, c.y - q * 0.5f, q, q), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                        ka ? new Color(Runa.Ngjyra.r, Runa.Ngjyra.g, Runa.Ngjyra.b, alfa) : new Color(0f, 0f, 0f, 0.5f * alfa), 0f, 3f * s);
                    GUI.DrawTexture(new Rect(c.x - q * 0.5f, c.y - q * 0.5f, q, q), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                        new Color(HudStili.Ari.r, HudStili.Ari.g, HudStili.Ari.b, 0.8f * alfa), 1.5f * s, 3f * s);
                    GUI.matrix = mt;
                }
                vogSt.normal.textColor = plot ? new Color(0.6f, 1f, 0.85f) : new Color(0.85f, 0.93f, 1f);
                string tx = plot ? (tep > 0 ? "PORTALI U HAP!  +" + tep + " për portalin tjetër" : "PORTALI U HAP!")
                                 : "Mblidh runat për të hapur portalin  " + m + "/" + n;
                HudStili.Tekst(new Rect(pr.x - 60 * s, y + sz + 4 * s, pr.width + 120 * s, 24 * s), tx, vogSt, s * 0.7f, alfa * (plot ? 0.75f + 0.25f * Mathf.Sin(t * 8f) : 1f));
            }
        }
        float mb = Time.time - mbyllurKoha;
        if (mb < 3f)
        {
            float a = Mathf.Clamp01((3f - mb) * 2f);
            titSt.normal.textColor = new Color(1f, 0.55f, 0.4f);
            string msg = Runa.Mbledhur > 0
                ? "PORTALI U MBYLL!\nRunat e mbledhura ruhen (" + Runa.Mbledhur + "/" + Runa.Nevojiten + "), mblidh " + Runa.Mungojne + " të tjera"
                : "PORTALI U MBYLL!\nMblidh runat herën tjetër";
            HudStili.Tekst(new Rect(W * 0.1f, H * 0.2f, W * 0.8f, 90 * s), msg, titSt, s * 1.2f, a);
        }
        GUI.color = old;
    }

    // vija të bardha që ikin nga qendra e ekranit (ndjesi shpejtësie)
    static void Vija(float W, float H, float s, float t, float k)
    {
        if (k <= 0.01f) return;
        var c = new Vector2(W * 0.5f, H * 0.45f);
        var m = GUI.matrix;
        float R = Mathf.Sqrt(W * W + H * H) * 0.5f;
        for (int i = 0; i < 28; i++)
        {
            float fara = i * 12.9898f;
            float kendi = Mathf.Repeat(fara * 57.3f, 360f);
            float faza = Mathf.Repeat(t * 1.8f + (fara * 0.618f), 1f);
            float r0 = Mathf.Lerp(R * 0.35f, R * 1.05f, faza);
            float gjat = Mathf.Lerp(40f, 160f, faza) * s;
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(kendi, c);
            float a = k * 0.35f * Mathf.Sin(faza * Mathf.PI);
            GUI.DrawTexture(new Rect(c.x + r0, c.y - 1f * s, gjat, 2.2f * s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, a), 0f, 0f);
        }
        GUI.matrix = m;
    }
}
