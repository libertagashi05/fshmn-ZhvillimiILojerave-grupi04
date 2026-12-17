using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Matësi i fuqisë (si te lojërat e vrapit në telefon): monedhat e mbledhura e mbushin. Kur mbushet, emblema lart majtas
// shkëlqen dhe fuqia e zgjedhur në menu (Vrap / Mburojë / Magnet) ndizet me DY PREKJE kudo në ekran, me E / Shift,
// ose duke prekur vetë emblemën. Ndezja: unaza drite që ngjiten rreth Artës, shkëndija, blic i bardhë dhe dridhje e lehtë.
// Mbushja kalon me Artën nëpër portale (Udhetimi.MbushjaFuqise); detyrat e kryera e mbushin përgjysmë (Detyrat).
public class MatesiFuqise : MonoBehaviour
{
    public static MatesiFuqise Instance { get; private set; }
    public const int MonedhaPerMates = 40;
    public PlayerController player;

    float mbushja, shfaqur, gatiKoha = -100f, ndezurKoha = -100f, blic;
    int monedhatPara = -1, tapFrame = -1;
    float tapFundit = -10f; Vector2 tapVendi;
    Rect emblema;
    GUIStyle udhezimSt, emriSt;

    // aura e ndezjes
    Transform aura; LineRenderer[] unazat; float auraKoha = -1f; Color auraNgjyra = Color.white;

    // ruhet në kujtesë (lexohet në çdo frame nga OnGUI; PlayerPrefs vetëm herën e parë)
    static int zgjedhur = -1;
    public static LlojiFuqise Zgjedhur
    {
        get
        {
            if (zgjedhur < 0) zgjedhur = Mathf.Clamp(PlayerPrefs.GetInt("FuqiaMatesit", (int)LlojiFuqise.Vrap), 0, 2);
            return (LlojiFuqise)zgjedhur;
        }
        set { zgjedhur = (int)value; PlayerPrefs.SetInt("FuqiaMatesit", zgjedhur); PlayerPrefs.Save(); }
    }
    public static void ZgjidhTjetren() => Zgjedhur = (LlojiFuqise)(((int)Zgjedhur + 1) % 3);

    public float Mbushja => mbushja;
    public bool Gati => mbushja >= 0.999f;
    bool Luhet => player != null && !player.IsDead && GameManager.Instance != null && GameManager.Instance.Playing;

    void Awake() { Instance = this; useGUILayout = false; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        mbushja = Mathf.Clamp01(Udhetimi.MbushjaFuqise);   // erdhi nga një portal: matësi vazhdon
        shfaqur = mbushja;
        if (Gati) gatiKoha = Time.time - 10f;
    }

    // shpërblim (detyrat) ose monedha
    public void Shto(float sa)
    {
        bool ishte = Gati;
        mbushja = Mathf.Clamp01(mbushja + sa);
        Udhetimi.MbushjaFuqise = mbushja;
        if (!ishte && Gati) { gatiKoha = Time.time; player.OnEvent?.Invoke("gati"); }
    }

    void Update()
    {
        if (player == null) return;
        if (monedhatPara < 0) monedhatPara = player.Coins;
        if (player.Coins != monedhatPara)
        {
            if (player.Coins > monedhatPara && !Gati) Shto((player.Coins - monedhatPara) / (float)MonedhaPerMates);
            monedhatPara = player.Coins;
        }
        shfaqur = Mathf.MoveTowards(shfaqur, mbushja, Time.unscaledDeltaTime * (mbushja < shfaqur ? 3f : 1.2f));
        blic = Mathf.Max(0f, blic - Time.unscaledDeltaTime * 2.8f);
        Aura(Time.deltaTime);
        if (!Luhet || !Gati) return;
        if (Ndize()) Aktivizo();
    }

    bool Ndize()
    {
        bool ndiz = Tastiera.Shtypur(KeyCode.E) || Tastiera.Shtypur(KeyCode.LeftShift) || Tastiera.Shtypur(KeyCode.RightShift);
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null && (k.eKey.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame)) ndiz = true;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) ndiz |= Prekje(ts.primaryTouch.position.ReadValue());
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) ndiz |= Prekje(m.position.ReadValue());
#else
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) ndiz = true;
        if (Input.GetMouseButtonDown(0)) ndiz |= Prekje(Input.mousePosition);
#endif
        return ndiz;
    }

    // dy prekje brenda 0.35 s pranë njëra-tjetrës, ose një prekje mbi emblemë (p: piksela, y nga poshtë)
    bool Prekje(Vector2 p)
    {
        if (tapFrame == Time.frameCount) return false;   // prekja dhe miu i simuluar në të njëjtin frame: numërohet një herë
        tapFrame = Time.frameCount;
        var g = new Vector2(p.x, Screen.height - p.y);
        if (GameManager.PauzaRect.Contains(g) || HarkuDiellit.ButoniRect.Contains(g)) return false;   // HARKU: butoni i harkut   // prekja e butonit të pauzës
        if (emblema.Contains(g)) { tapFundit = -10f; return true; }
        float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
        bool dyfish = Time.unscaledTime - tapFundit < 0.35f && (p - tapVendi).magnitude < dpi * 0.6f;
        tapFundit = dyfish ? -10f : Time.unscaledTime;
        tapVendi = p;
        return dyfish;
    }

    void Aktivizo()
    {
        if (player.Fuqite == null) return;
        mbushja = 0f; Udhetimi.MbushjaFuqise = 0f;
        ndezurKoha = Time.time; blic = 1f;
        player.Fuqite.Aktivizo(Zgjedhur);
        if (Detyrat.Instance != null) Detyrat.Instance.FuqiaUNdez();
        if (player.sparkle) { player.sparkle.transform.position = player.transform.position + Vector3.up; player.sparkle.Emit(45); }
        if (GameManager.Instance != null && GameManager.Instance.cam != null) GameManager.Instance.cam.Shake(0.18f);
        NisAuren(Fuqia.Ngjyrat[(int)Zgjedhur]);
    }

    // ---------------- aura: tri unaza drite që ngjiten rrotull Artës ----------------
    void NisAuren(Color c)
    {
        if (aura == null)
        {
            var mat = TrackSpawner.Instance != null ? TrackSpawner.Instance.flame : null;   // aditive, shkëlqen me bloom
            if (mat == null) return;
            aura = new GameObject("Aura_Fuqise").transform;
            aura.SetParent(player.transform, false);
            unazat = new LineRenderer[3];
            for (int i = 0; i < unazat.Length; i++)
            {
                var g = new GameObject("Unaza");
                g.transform.SetParent(aura, false);
                var lr = g.AddComponent<LineRenderer>();
                lr.sharedMaterial = mat;
                lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 40;
                for (int k = 0; k < 40; k++) { float a = k * Mathf.PI * 2f / 40f; lr.SetPosition(k, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); }
                lr.numCapVertices = 0; lr.numCornerVertices = 2;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
                unazat[i] = lr;
            }
        }
        auraNgjyra = c; auraKoha = 0f;
        aura.gameObject.SetActive(true);
    }

    void Aura(float dt)
    {
        if (aura == null || auraKoha < 0f) return;
        auraKoha += dt;
        const float Kohezgjatja = 1.5f;
        float k = auraKoha / Kohezgjatja;
        if (k >= 1f) { aura.gameObject.SetActive(false); auraKoha = -1f; return; }
        for (int i = 0; i < unazat.Length; i++)
        {
            var lr = unazat[i];
            var tr = lr.transform;
            float faza = Mathf.Repeat(k * 1.7f + i / 3f, 1f);
            tr.localPosition = new Vector3(0f, Mathf.Lerp(0.05f, 2.2f, faza), 0f);
            tr.localRotation = Quaternion.Euler(14f * Mathf.Sin(k * 9f + i * 2f), k * 540f * (i % 2 == 0 ? 1f : -1f), 14f * Mathf.Cos(k * 7f + i));
            float r = Mathf.Lerp(0.55f, 1.05f, Mathf.Sin(faza * Mathf.PI)) * (1f + 0.25f * (1f - k));
            tr.localScale = new Vector3(r, 1f, r);
            float a = Mathf.Clamp01((1f - k) * 2.5f) * Mathf.Clamp01(k * 10f) * Mathf.Sin(faza * Mathf.PI);
            Color c = Color.Lerp(auraNgjyra, Color.white, 0.4f); c.a = a;
            lr.startColor = lr.endColor = c;
            lr.widthMultiplier = 0.11f + 0.06f * (1f - k);
        }
    }

    // ---------------- emblema lart majtas ----------------
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (player == null || gm == null || !gm.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height, t = Time.unscaledTime;
        bool portret = H > W;
        float R = (portret ? 50f : 44f) * s;
        var c = new Vector2(HudStili.MajtasI + 18f * s + R, HudStili.LartI + 16f * s + R);
        bool iri = Identiteti.On;   // IDENTITETI: emblema poshtë majtas (afër gishtit), shiriti horizontal djathtas saj
        if (iri) c = new Vector2(HudStili.MajtasI + 20f * s + R, H - HudStili.PoshteI - 20f * s - R);
        emblema = new Rect(c.x - R * 1.25f, c.y - R * 1.25f, R * 2.5f, R * 2.5f);
        bool gati = Gati;
        int lloji = (int)Zgjedhur;
        Color ng = Fuqia.Ngjyrat[lloji];
        var oldC = GUI.color;

        // shkëlqimi rreth emblemës kur matësi është plot (pulson)
        if (gati)
        {
            float p = 0.65f + 0.35f * Mathf.Sin(t * 5.5f);
            HudStili.Shkelqim(c, R * 2.2f, new Color(Mathf.Lerp(ng.r, 1f, 0.3f), Mathf.Lerp(ng.g, 1f, 0.3f), Mathf.Lerp(ng.b, 1f, 0.3f), 0.75f * p));
        }
        float pop = 1f + Mathf.Max(0f, 0.35f - (Time.time - gatiKoha)) * 0.8f;   // "pop" kur mbushet
        HudStili.GuriRreth(c, R * pop);
        // gjurma e unazës + mbushja
        HudStili.Unaze(c, R * 0.8f, R * 0.17f, 1f, new Color(0f, 0f, 0f, 0.45f));
        Color uc = gati ? Color.Lerp(ng, Color.white, 0.35f + 0.25f * Mathf.Sin(t * 9f)) : ng;
        HudStili.Unaze(c, R * 0.8f, R * 0.17f, shfaqur, uc);
        // ikona e fuqisë (e zbehtë derisa të mbushet)
        var ik = FuqiteLojtarit.IkonaFuqise(lloji);
        float isz = R * (gati ? 1.02f + 0.07f * Mathf.Sin(t * 6f) : 0.92f);
        var ir = new Rect(c.x - isz * 0.5f, c.y - isz * 0.5f, isz, isz);
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(ir.x + 2f * s, ir.y + 2f * s, ir.width, ir.height), ik);
        GUI.color = gati ? Color.Lerp(ng, Color.white, 0.55f) : Color.Lerp(new Color(0.45f, 0.47f, 0.52f), ng, 0.35f + 0.4f * shfaqur);
        GUI.DrawTexture(ir, ik);

        // shiriti vertikal poshtë emblemës (mbushet nga poshtë lart, si te video)
        float bw = 12f * s, bh = (portret ? 130f : 105f) * s;
        var br = new Rect(c.x - R + 2f * s, c.y + R + 10f * s, bw, bh);
        if (iri) br = new Rect(c.x + R + 12f * s, c.y + 2f * s, bh, bw);   // IDENTITETI: horizontal
        HudStili.Shirit(br, shfaqur, gati ? Color.Lerp(ng, Color.white, 0.3f + 0.2f * Mathf.Sin(t * 9f)) : ng, !iri);
        if (emriSt == null) emriSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
        emriSt.fontSize = Mathf.RoundToInt(13 * s);
        emriSt.normal.textColor = HudStili.Ari;
        var er = iri ? new Rect(br.x, br.y - 22f * s, 200f * s, 20f * s) : new Rect(br.xMax + 6f * s, br.yMax - 18f * s, 160f * s, 20f * s);
        HudStili.Tekst(er, Fuqia.Emrat[lloji], emriSt, s * 0.6f, 0.85f);

        // udhëzimi në mes të ekranit kur mbushet
        float u = Time.time - gatiKoha;
        if (gati && u < 3.6f && Luhet)
        {
            if (udhezimSt == null) udhezimSt = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            float a = Mathf.Clamp01((3.6f - u) * 2f) * Mathf.Clamp01(u * 5f);
            float sh = 1f + 0.05f * Mathf.Sin(t * 7f);
            udhezimSt.fontSize = Mathf.RoundToInt((portret ? 36f : 40f) * s);   // fikse: pulsimi me shkallëzim (pa rindërtim fonti)
            udhezimSt.normal.textColor = new Color(1f, 0.86f, 0.4f);
#if ENABLE_INPUT_SYSTEM
            bool prekje = Application.isMobilePlatform || Touchscreen.current != null;
#else
            bool prekje = Application.isMobilePlatform || Input.touchSupported;
#endif
            string tx = prekje ? "PREK DY HERË KUDO\npër ta ndezur fuqinë!" : "FUQIA ËSHTË GATI!\nShtyp E (ose kliko dy herë)";
            var ur = new Rect(W * 0.08f, H * 0.3f, W * 0.84f, 140f * s);
            var uM = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(sh, sh), ur.center);
            HudStili.Tekst(ur, tx, udhezimSt, s * 1.5f, a);
            GUI.matrix = uM;
        }

        // blic i bardhë kur ndizet
        if (blic > 0f)
        {
            GUI.color = new Color(1f, 1f, 1f, blic * blic * 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
        }
        GUI.color = oldC;
    }
}
