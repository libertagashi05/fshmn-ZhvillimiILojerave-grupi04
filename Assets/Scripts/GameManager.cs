using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Menuja, pikët, pauza, Game Over dhe zërat.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public PlayerController player;
    public CameraFollow cam;
    public bool Playing => state == State.Playing;
    public bool HudVisible => state == State.Playing || state == State.Paused;
    public bool MenuOrPause => state == State.Menu || state == State.Paused;

    enum State { Menu, Intro, Playing, Paused, Over }
    State state = State.Menu;
    internal static bool autoStart;   // internal: e përdor edhe matësi i FPS-ve në build (-tempulli-mat)
    // video demo (Tempulli > Regjistro video demo): menuja, hyrja kinematike, loja luhet vetë, pastaj Arta kapet
    public static bool DemoMode;
    public static float DemoPlayTime = 55f;
    static float demoStart = -1f;
    int best;
    float overTime, stepTimer;
    SoundFX sound;
    IntroCinematic intro;
    GUIStyle title, big, label, hud, button, panelStyle, small, caption, hudMes, hudMesVogel, hudPiket, hudMonedha, hudDistSt;
    // fundi i panelit të pikëve (kartat e fuqive vendosen poshtë tij)
    public static float HudPoshte;
    public static Rect PiketRect;   // IDENTITETI: paneli i pikëve (Kombo dhe Detyrat vendosen sipas tij)
    Texture2D panelTex, btnTex, btnHover, goldTex, paperTex, shadowTex, tapeTex;
    int hudScore = -1, hudDist = -1, hudCoins = -1;
    string hudScoreText = "", hudDistText = "", hudCoinsText = "";

    void Awake()
    {
        Instance = this;
        useGUILayout = false;   // HUD-i s'përdor GUILayout: kursehet ngjarja Layout në çdo frame
        best = PlayerPrefs.GetInt("Rekordi", 0);
        SoundFX.Muted = PlayerPrefs.GetInt("PaZe", 0) == 1;
        sound = gameObject.AddComponent<SoundFX>();
        intro = gameObject.AddComponent<IntroCinematic>();
        // kontrolli i pamjes (punon vetëm me Autopilot; në lojën e zakonshme nuk bën asgjë)
        if (Application.isEditor || Debug.isDebugBuild) gameObject.AddComponent<PamjaKontrolli>();
        // cilësia e grafikës (laptopë të dobët): zbatohet para se TrackSpawner të ndërtojë shtegun
        Cilesia.ZbatoSkenen();
        gameObject.AddComponent<CilesiaMatesi>();
        // Telefoni: 60 FPS (parazgjedhja atje është 30).
        // PC: pa kufi me "gjumë" - ritmin e jep VSync-u i cilësisë PC (i sinkronizuar me monitorin).
        // targetFrameRate = 60 pa VSync në Windows jepte frame të parregullta 17/33 ms (~52 FPS me dridhje),
        // ndërsa loja vetë ka nevojë vetëm për ~8 ms për frame (u mat: ~117 FPS pa kufi).
        // (monitor 120/144 Hz që loja s'e arrin: VSync fiket dhe kufiri = ritmi i monitorit, shih CilesiaMatesi.KontrolloVSync)
        Application.targetFrameRate = Application.isMobilePlatform ? 60 : Cilesia.VSyncFikur ? Cilesia.Rifreskimi : -1;
        if (PlayerPrefs.GetInt("TempulliDemo", 0) == 1)
        {
            PlayerPrefs.DeleteKey("TempulliDemo"); PlayerPrefs.Save();
            DemoMode = true; demoStart = -1f;
            PlayerController.Demo = true; PlayerController.Autopilot = false;   // autopiloti ndizet pas hyrjes kinematike
            PlayerController.StressTest = false; PlayerController.TestSpeed = 0f;
        }
        // PBT 10 (Tempulli > PBT10): prova automatike e modelit të vështirësisë – modi i distancave, autopilot me
        // shpejtësi konstante, paneli i modelit i dukshëm dhe loja nis menjëherë (pa menu dhe pa hyrje)
        // testi i animacioneve me matje dhe pamje (Tempulli > Animacionet > Testi): si "Testo animacionet", pa menu
        string animTesti = PlayerPrefs.GetString("TempulliAnimTesti", "");
        if (animTesti != "" && Application.isEditor)
        {
            PlayerController.StressTest = true; PlayerController.Autopilot = true; PlayerController.Demo = false;
            autoStart = true;
            ArtaAnimMatesi.Sigurohu(animTesti);
        }
        string pbt = PlayerPrefs.GetString("PBT10_Prova", "");
        if (pbt != "")
        {
            PlayerPrefs.DeleteKey("PBT10_Prova"); PlayerPrefs.Save();
            TrackSpawner.ModiDistances = pbt == "Dinamike" ? Tempulli.Veshtiresia.Modi.Dinamike : Tempulli.Veshtiresia.Modi.Fikse;
            TrackSpawner.ShfaqModelin = true;
            PlayerController.Autopilot = true; PlayerController.Demo = false; PlayerController.StressTest = false;
            PlayerController.TestSpeed = PlayerPrefs.GetFloat("PBT10_V", 18f);
            autoStart = true;
        }
    }

    void Start()
    {
        if (player != null) player.OnEvent += e =>
        {
            sound.Play(e == "stumble" ? "lane" : e == "smash" ? "boom" : e == "portal" ? "whoosh" : e == "gati" ? "fuqi" : e == "detyre" ? "whoosh" : e);
            if (cam == null) return;
            if (e == "die") cam.Shake(0.35f);
            else if (e == "stumble") cam.Shake(0.2f);
            else if (e == "smash") cam.Shake(0.25f);
            else if (e == "land") cam.Land();
        };
        // "Luaj sërish" ose erdhi nga një portal: pa menu dhe pa hyrje, vrapi vazhdon menjëherë
        if (autoStart || Udhetimi.NeUdhetim)
        {
            if (Udhetimi.NeUdhetim) Debug.Log("Tempulli: arriti në " + Udhetimi.Botet[Udhetimi.BotaAktuale].emri + " (" + (int)Udhetimi.DistancaPara + " m deri tani)");
            autoStart = false;
            Udhetimi.NeUdhetim = false;
            StartGame();
        }
        else if (DemoMode) Invoke(nameof(BeginIntro), 3f);   // demo: menuja shihet 3 s, pastaj hyrja
        DeathPhoto.Get();   // fotoja e vdekjes vizatohet që tani (jo në momentin e vdekjes: pa ngecje)
    }

    // "LUAJ" nga menuja: së pari hyrja kinematike (jo te "Luaj sërish" dhe jo me autopilot/teste)
    void BeginIntro()
    {
        if (state != State.Menu) return;
        if (PlayerController.Autopilot || player == null || cam == null) { StartGame(); return; }
        state = State.Intro;
        try { intro.Play(player, cam, sound, StartGame); }
        catch (System.Exception e) { Debug.LogException(e); IntroFailed(); }
    }

    // nëse hyrja s'mund të luhet, loja nis menjëherë (asnjëherë s'ngec në hyrje)
    void IntroFailed()
    {
        if (cam != null) cam.Hold = false;
        ArtaRig.LookOverride = false;
        sound.StopIntro(0.2f);
        StartGame();
    }

    void StartGame()
    {
        state = State.Playing;
        sound.SetMusic(true);
        if (DemoMode) { PlayerController.Autopilot = true; if (demoStart < 0f) demoStart = Time.time; }
        if (PlayerController.Autopilot) Debug.Log("Tempulli: loja filloi me Autopilot (test)");
        if (PlayerController.StressTest && player != null && player.animator != null && player.animator.GetComponent<ArtaAnimProbe>() == null)
            player.animator.gameObject.AddComponent<ArtaAnimProbe>().player = player;
    }

    void Update()
    {
        bool confirm = false, pause = false, mute = false;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            confirm = k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            pause = k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame;
            mute = k.mKey.wasPressedThisFrame;
        }
        var ts = Touchscreen.current;
        if ((state == State.Menu || state == State.Intro) && ts != null && ts.primaryTouch.press.wasPressedThisFrame && !ZgjimiPaneli.PrekjeEPanelit(ts.primaryTouch.position.ReadValue())) confirm = true;   // ZGJIMI: jo prekjet e panelit/butonit të cilësimeve
#else
        confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
        pause = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        mute = Input.GetKeyDown(KeyCode.M);
#endif
        // rruga rezervë (IMGUI), nëse Input System s'po merr tastet në këtë kompjuter
        confirm |= Tastiera.Shtypur(KeyCode.Return) || Tastiera.Shtypur(KeyCode.KeypadEnter) || Tastiera.Shtypur(KeyCode.Space);
        pause |= Tastiera.Shtypur(KeyCode.Escape) || Tastiera.Shtypur(KeyCode.P);
        mute |= Tastiera.Shtypur(KeyCode.M);
        if (mute) ToggleMute();
        switch (state)
        {
            case State.Menu: if (confirm && !ZgjimiPaneli.Hapur) BeginIntro(); break;   // ZGJIMI: paneli i cilësimeve
            case State.Intro:
                if (!intro.Running) { IntroFailed(); break; }
                if (confirm || pause) intro.Skip();
                break;
            case State.Playing:
                // demo: pas DemoPlayTime sekondash autopiloti ndalet, që rojtari ta kapë Artën (fundi i videos)
                if (DemoMode && PlayerController.Autopilot && demoStart >= 0f && Time.time - demoStart > DemoPlayTime) PlayerController.Autopilot = false;
                if (pause || PrekjePauze()) { state = State.Paused; Time.timeScale = 0; sound.SetMusic(false); }
                Steps();
                break;
            case State.Paused: if (pause || confirm) Resume(); break;
            // ZGJIMI: edhe një prekje/klik kudo rifillon; vonesa nga ZgjimiCilesimet (çelësi fikur: 0.8 s, vetëm tastet)
            case State.Over: if ((confirm || KontrolletEReja.PrekjeRifillimi()) && Time.unscaledTime - overTime > KontrolletEReja.Vonesa(0.8f)) Restart(true); break;
        }
    }

    // butoni i pauzës lart djathtas: lexohet drejtpërdrejt nga miu/prekja (punon edhe kur IMGUI s'e merr klikimin)
    public static Rect PauzaRect;   // (koordinata GUI) edhe MatesiFuqise e shmang: prekja e pauzës s'numërohet si "dy prekje"
    bool PrekjePauze()
    {
        if (PauzaRect.width <= 0f) return false;
        Vector2 p;
#if ENABLE_INPUT_SYSTEM
        var tsc = Touchscreen.current; var ms = Mouse.current;
        if (tsc != null && tsc.primaryTouch.press.wasPressedThisFrame) p = tsc.primaryTouch.position.ReadValue();
        else if (ms != null && ms.leftButton.wasPressedThisFrame) p = ms.position.ReadValue();
        else return false;
#else
        if (!Input.GetMouseButtonDown(0)) return false;
        p = Input.mousePosition;
#endif
        var r = PauzaRect; r.xMin -= r.width * 0.2f; r.yMin -= r.height * 0.2f;   // pak më i madh se rrethi: më i lehtë me gisht
        return r.Contains(new Vector2(p.x, Screen.height - p.y));
    }

    void Steps()
    {
        if (player == null || player.IsDead || player.vagon || player.NeAkull) return;   // në vagon s'ka hapa
        if (!player.IsGrounded) return;   // pa GetComponent në çdo frame
        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0) { sound.Play("step"); stepTimer = 3.2f / Mathf.Max(player.Speed, 1f); }
    }

    void Resume() { state = State.Playing; Time.timeScale = 1; sound.SetMusic(true); ndalurNgaFokusi = false; }

    // Kur dritarja e lojës humbet fokusin (p.sh. kliko te VS Code ose te një dritare tjetër e Unity-t),
    // tastet nuk arrijnë më te loja dhe Arta do të vraponte pa kontroll. Prandaj loja ndalet vetë.
    // (Jo me Autopilot / testin e pamjes, që duhet të vazhdojnë edhe kur punon në një dritare tjetër.)
    bool ndalurNgaFokusi;
    void OnApplicationFocus(bool fokus)
    {
        if (!fokus) Tastiera.Liro();
        if (fokus || state != State.Playing || PlayerController.Autopilot || PamjaKontrolli.TestAktiv) return;
        state = State.Paused; Time.timeScale = 0; sound.SetMusic(false);
        ndalurNgaFokusi = true;
        Debug.Log("Tempulli: dritarja e lojës humbi fokusin - loja u ndal (tastet s'arrijnë te loja pa fokus).");
    }

    void ToggleMute()
    {
        SoundFX.Muted = !SoundFX.Muted;
        PlayerPrefs.SetInt("PaZe", SoundFX.Muted ? 1 : 0);
        sound.SetMusic(state == State.Playing);
    }

    public void Restart(bool play)
    {
        Time.timeScale = 1;
        autoStart = play;
        // vrap i ri: gjithmonë nga tempulli mbi re (bota e parë), me distancë dhe monedha nga zero
        Udhetimi.Reset();
        string skena = Udhetimi.Botet[0].skena;
        if (Application.CanStreamedLevelBeLoaded(skena)) SceneManager.LoadScene(skena);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public int Score => player == null ? 0 : Mathf.FloorToInt(player.TotalDistance) + player.Coins * 10 + Kombo.PiketBonus;   // ZGJIMI: bonusi i shumëzuesit (0 me çelësin fikur)

    public void GameOver()
    {
        state = State.Over;
        overTime = Time.unscaledTime;
        sound.SetMusic(false);
        if (Score > best) { best = Score; PlayerPrefs.SetInt("Rekordi", best); PlayerPrefs.Save(); }
    }

    // ---------- UI ----------
    static Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

    void Styles(float s)
    {
        if (title == null)
        {
            panelTex = Tex(new Color(0.08f, 0.06f, 0.03f, 0.78f));
            btnTex = Tex(new Color(0.55f, 0.38f, 0.12f, 0.95f));
            btnHover = Tex(new Color(0.75f, 0.55f, 0.18f, 1f));
            goldTex = Tex(new Color(1f, 0.78f, 0.2f));
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            big = new GUIStyle(title);
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(label);
            hud = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            hudMes = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            hudMesVogel = new GUIStyle(hudMes);
            hudPiket = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            hudMonedha = new GUIStyle(hudPiket);
            hudDistSt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            button.normal.background = btnTex; button.hover.background = btnHover; button.active.background = btnHover;
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = panelTex;
            paperTex = Tex(new Color(0.97f, 0.95f, 0.9f));
            shadowTex = Tex(new Color(0f, 0f, 0f, 0.45f));
            tapeTex = Tex(new Color(0.95f, 0.92f, 0.75f, 0.7f));
            caption = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.BoldAndItalic, wordWrap = false };
            caption.normal.textColor = new Color(0.2f, 0.14f, 0.1f);
        }
        caption.fontSize = Mathf.RoundToInt(19 * s);
        title.fontSize = Mathf.RoundToInt(50 * s);
        title.wordWrap = false;
        big.fontSize = Mathf.RoundToInt(40 * s);
        label.fontSize = Mathf.RoundToInt(22 * s);
        small.fontSize = Mathf.RoundToInt(15 * s);
        small.normal.textColor = new Color(1f, 0.7f, 0.6f);
        hud.fontSize = Mathf.RoundToInt(26 * s);
        hudMes.fontSize = Mathf.RoundToInt(32 * s);
        hudMesVogel.fontSize = Mathf.RoundToInt(19 * s);
        hudMes.normal.textColor = Color.white;
        hudMesVogel.normal.textColor = new Color(1f, 0.88f, 0.6f);
        hudPiket.fontSize = Mathf.RoundToInt(30 * s); hudPiket.normal.textColor = Color.white;
        hudMonedha.fontSize = Mathf.RoundToInt(24 * s); hudMonedha.normal.textColor = new Color(1f, 0.92f, 0.72f);
        hudDistSt.fontSize = Mathf.RoundToInt(15 * s); hudDistSt.normal.textColor = new Color(0.8f, 0.85f, 0.95f);
        button.fontSize = Mathf.RoundToInt(26 * s);
        Color gold = new Color(1f, 0.85f, 0.45f);
        title.normal.textColor = gold; big.normal.textColor = gold;
        label.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
        hud.normal.textColor = Color.white;
        button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
    }

    bool Button(Rect r, string text) => GUI.Button(r, text, button);

    // sfond gjysmë i tejdukshëm me cepa të rrumbullakët dhe vijë e hollë ari
    static void Sfond(Rect r, float s)
    {
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.32f), 0f, 14f * s);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.82f, 0.4f, 0.35f), 1.5f * s, 14f * s);
    }

    // tekst me hije, që lexohet mbi çdo sfond
    static void Hije(Rect r, string t, GUIStyle st, float s)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.65f);
        GUI.Label(new Rect(r.x + 2f * s, r.y + 2f * s, r.width, r.height), t, st);
        st.normal.textColor = c;
        GUI.Label(r, t, st);
    }

    // fotoja polaroid e Artës (sytë X, gjuha jashtë) që bie butë mbi anën e majtë të panelit "TË KAPI!"
    void DrawDeathPhoto(Rect panel, float s)
    {
        float k = Mathf.Clamp01((Time.unscaledTime - overTime - 0.35f) / 0.55f);
        if (k <= 0f) return;
        float e = 1f - (1f - k) * (1f - k) * (1f - k);
        var photo = DeathPhoto.Get();
        float pw = 210 * s, inner = pw - 24 * s;
        float ih = inner * photo.height / Mathf.Max(1f, photo.width);
        float ph = 12 * s + ih + 46 * s;
        float x = Mathf.Max(8 * s, panel.x - pw * 0.72f);
        float y = panel.y + 20 * s - (1f - e) * 80 * s;
        var oldM = GUI.matrix; var oldC = GUI.color;
        GUIUtility.RotateAroundPivot(Mathf.Lerp(-30f, -8f, e), new Vector2(x + pw * 0.5f, y + ph * 0.5f));
        GUI.color = new Color(1f, 1f, 1f, e);
        GUI.DrawTexture(new Rect(x + 6 * s, y + 8 * s, pw, ph), shadowTex);
        GUI.DrawTexture(new Rect(x, y, pw, ph), paperTex);
        GUI.DrawTexture(new Rect(x + 12 * s, y + 12 * s, inner, ih), photo, ScaleMode.ScaleAndCrop);
        GUI.Label(new Rect(x, y + 12 * s + ih + 2 * s, pw, 42 * s), "Arta  †  " + Mathf.FloorToInt(player.TotalDistance) + " m", caption);
        GUI.DrawTexture(new Rect(x + pw * 0.5f - 34 * s, y - 10 * s, 68 * s, 22 * s), tapeTex);   // shiriti ngjitës
        GUI.matrix = oldM; GUI.color = oldC;
    }

    void OnGUI()
    {
        Tastiera.Ngjarje(Event.current);   // tastet nga IMGUI (rruga rezervë e tastierës)
        float s = Mathf.Min(Screen.height / 720f, Screen.width / 1280f) * 1.1f;
        Styles(s);
        float W = Screen.width, H = Screen.height;

        if (state == State.Playing || state == State.Paused)
        {
            // tekstet e HUD-it krijohen vetëm kur ndryshon vlera (OnGUI thirret disa herë në frame: pa mbeturina për GC)
            int sc = Score, dist = Mathf.FloorToInt(player.TotalDistance), coins = player.Coins;
            if (sc != hudScore) { hudScore = sc; hudScoreText = sc.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' '); }
            if (dist != hudDist) { hudDist = dist; hudDistText = dist + " m"; }
            if (coins != hudCoins) { hudCoins = coins; hudCoinsText = coins.ToString(); }
            // si te lojërat e vrapit në telefon: pikët dhe monedhat lart djathtas në një panel guri me buzë ari;
            // lart majtas është matësi i fuqisë (MatesiFuqise), në mes lart detyra (Detyrat), poshtë djathtas pauza
            float pw = 220 * s, ph = 94 * s;
            var pr = new Rect(W - HudStili.DjathtasI - 14 * s - pw, HudStili.LartI + 14 * s, pw, ph);
            if (Identiteti.On) pr.x = HudStili.MajtasI + 14 * s;   // IDENTITETI: pikët lart majtas (fuqia shkon poshtë majtas)
            HudStili.Panel(pr);
            HudStili.Tekst(new Rect(pr.x + 14 * s, pr.y + 9 * s, pw - 28 * s, 40 * s), hudScoreText, hudPiket, s);
            GUI.DrawTexture(new Rect(pr.x + 14 * s, pr.y + 52 * s, pw - 28 * s, 1.5f * s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.85f, 0.5f, 0.35f), 0f, 0f);
            float mi = 26 * s;
            GUI.DrawTexture(new Rect(pr.xMax - 14 * s - mi, pr.y + 59 * s, mi, mi), HudStili.Monedha);
            HudStili.Tekst(new Rect(pr.x + 14 * s, pr.y + 55 * s, pw - 28 * s - mi - 8 * s, 34 * s), hudCoinsText, hudMonedha, s);
            HudStili.Tekst(new Rect(pr.x + 16 * s, pr.y + 55 * s, pw * 0.5f, 34 * s), hudDistText, hudDistSt, s * 0.6f);
            HudPoshte = pr.yMax;
            PiketRect = pr;   // IDENTITETI
            // butoni i pauzës: gur i rrumbullakët me dy vija ari (prekje ose klikim)
            float pR = 34 * s;
            var pc = new Vector2(W - HudStili.DjathtasI - 16 * s - pR, H - HudStili.PoshteI - 16 * s - pR);
            if (Event.current.type == EventType.Repaint)
            {
                HudStili.GuriRreth(pc, pR);
                Color ar = state == State.Paused ? new Color(1f, 1f, 1f, 0.9f) : HudStili.Ari;
                GUI.DrawTexture(new Rect(pc.x - 11 * s, pc.y - 13 * s, 8 * s, 26 * s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, ar, 0f, 2 * s);
                GUI.DrawTexture(new Rect(pc.x + 3 * s, pc.y - 13 * s, 8 * s, 26 * s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, ar, 0f, 2 * s);
            }
            PauzaRect = new Rect(pc.x - pR, pc.y - pR, pR * 2, pR * 2);
        }

        Rect panel = new Rect(W / 2 - 300 * s, H / 2 - 230 * s, 600 * s, 460 * s);
        float bx = W / 2 - 150 * s, bw = 300 * s, bh = 56 * s;

        if (state == State.Menu)
        {
            if (ZgjimiPaneli.Vizato(panel, s, button, panelStyle)) return;   // ZGJIMI: paneli "Cilësimet (test)"
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUI.Label(new Rect(panel.x, panel.y + 20 * s, panel.width, 80 * s), "TEMPULLI I HUMBUR", title);
            GUI.Label(new Rect(panel.x + 30 * s, panel.y + 105 * s, panel.width - 60 * s, 90 * s),
                (Qente.NeKeteBote ? "Jemi në rrugët e Prishtinës: kujdes prej qenve endacakë!" : "Vrapo nga rojtari prej guri dhe mblidh arin e tempullit!")   // QENTË
                + "\n← →  anohu / kthehu     ↑  kërce     ↓  rrëshqit", label);
            GUI.Label(new Rect(panel.x, panel.y + 195 * s, panel.width, 40 * s), "Rekordi: " + best, label);
            if (Button(new Rect(bx, panel.y + 245 * s, bw, bh), "LUAJ")) BeginIntro();
            // fuqia që ndez matësi (dy prekje kur mbushet): kliko për ta ndërruar
            if (Button(new Rect(bx - 40 * s, panel.y + 310 * s, bw + 80 * s, bh), "Fuqia: " + Fuqia.Emrat[(int)MatesiFuqise.Zgjedhur])) MatesiFuqise.ZgjidhTjetren();
            if (Button(new Rect(bx - 40 * s, panel.y + 375 * s, (bw + 80 * s) * 0.5f - 5 * s, bh), SoundFX.Muted ? "Zëri: JO" : "Zëri: PO")) ToggleMute();
#if !UNITY_WEBGL || UNITY_EDITOR
            if (Button(new Rect(bx - 40 * s + (bw + 80 * s) * 0.5f + 5 * s, panel.y + 375 * s, (bw + 80 * s) * 0.5f - 5 * s, bh), "DIL")) Application.Quit();   // në browser "Dil" s'ka kuptim
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD   // HOSTIMI: mjetet e testit vetëm në Editor dhe në build-et e zhvillimit, jo në lojën publike
            if (!DemoMode)
            PlayerController.Autopilot = GUI.Toggle(new Rect(panel.x + 20 * s, panel.y + panel.height - 30 * s, 260 * s, 26 * s), PlayerController.Autopilot, " Autopilot (test)");
            bool st = DemoMode ? PlayerController.StressTest : GUI.Toggle(new Rect(panel.x + 280 * s, panel.y + panel.height - 30 * s, 260 * s, 26 * s), PlayerController.StressTest, " Testo animacionet");
            if (st != PlayerController.StressTest) { PlayerController.StressTest = st; if (st) PlayerController.Autopilot = true; }
            if (!DemoMode) ZgjimiPaneli.Butoni(panel, s, button);   // ZGJIMI: butoni "Cilësimet (test)"
#endif
        }
        else if (state == State.Paused)
        {
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUI.Label(new Rect(panel.x, panel.y + 40 * s, panel.width, 80 * s), "PAUZË", title);
            if (ndalurNgaFokusi)
                GUI.Label(new Rect(panel.x + 20 * s, panel.y + 112 * s, panel.width - 40 * s, 60 * s),
                    "Dritarja e lojës humbi fokusin, ndaj tastet shkonin diku tjetër.\nKliko VAZHDO (ose brenda lojës dhe shtyp Space).", small);
            if (Button(new Rect(bx, panel.y + 180 * s, bw, bh), "VAZHDO")) Resume();
            if (Button(new Rect(bx, panel.y + 250 * s, bw, bh), "FILLO SËRISH")) Restart(true);
            if (Button(new Rect(bx, panel.y + 320 * s, bw, bh), "MENUJA")) Restart(false);
        }
        else if (state == State.Over)
        {
            GUI.Box(panel, GUIContent.none, panelStyle);
            GUI.Label(new Rect(panel.x, panel.y + 20 * s, panel.width, 80 * s), "TË KAPI!", title);
            bool record = Score >= best && Score > 0;
            GUI.Label(new Rect(panel.x, panel.y + 105 * s, panel.width, 50 * s), "Pikët: " + Score + (record ? "   ★ REKORD I RI" : ""), big);
            GUI.Label(new Rect(panel.x, panel.y + 160 * s, panel.width, 70 * s),
                "Distanca: " + Mathf.FloorToInt(player.TotalDistance) + " m     Monedha: " + player.Coins + "\nRekordi: " + best, label);
            GUI.Label(new Rect(panel.x + 10 * s, panel.y + 222 * s, panel.width - 20 * s, 30 * s), player.DeathReason, small);
            if (Button(new Rect(bx, panel.y + 255 * s, bw, bh), "LUAJ SËRISH")) Restart(true);
            if (Button(new Rect(bx, panel.y + 325 * s, bw, bh), "MENUJA")) Restart(false);
            KontrolletEReja.Butonat(new Rect(bx, panel.y + 255 * s, bw, bh), new Rect(bx, panel.y + 325 * s, bw, bh));   // ZGJIMI: prekja mbi butona s'rifillon dy herë
            KontrolletEReja.TekstiRifillimit(panel, s, label, overTime);   // ZGJIMI: "Prek kudo për të rifilluar"
            DrawDeathPhoto(panel, s);
        }
        else if (state == State.Playing && player.TotalDistance < 25f)
        {
            GUI.Label(new Rect(0, H * 0.62f, W, 60 * s), "Esc = pauzë     M = zëri     E = fuqia (kur mbushet matësi)", label);
        }
    }
}
