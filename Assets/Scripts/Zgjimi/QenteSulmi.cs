using UnityEngine;

// Tempulli i Humbur - SULMI i qenve endacakë në Prishtinë (çelësi "Qentë endacakë", vetëm Bota_Prishtina).
// Qentë jo vetëm ndjekin nga pas: herë pas here njëri prej tyre vrapon anash rrugës, e kalon Artën,
// ulet duke hungëritur dhe hidhet në korsinë e saj. Paralajmërim: lehje, hungërimë, shenjë e kuqe në korsi dhe tekst.
// Shmanget duke kërcyer ose duke ndërruar korsi. Kafshimi = pengim (PlayerController.Kafshohet); i dyti = të kapën qentë.
// Ngjarja kalon nga ZgjimiNgjarjet.Rezervo (asnjëherë njëherësh me ngjarje tjera) dhe vetëm në rrugë të drejtë.
public class QenteSulmi : MonoBehaviour
{
    public PlayerController player;
    public Material baza;

    enum Gj { Asgje, Afrohet, Gati, Kercim, Largohet }
    Gj gj = Gj.Asgje;
    float nisi, tjetri;
    int ana = 1, ngjyra;
    float latQeni, latCak, para;
    bool kafshoi;

    Transform qeni, shenja;
    Qente modeli;
    AudioSource zeri;
    static AudioClip klipHung;
    GUIStyle st;

    const float KohaAfrim = 1.3f, KohaGati = 0.8f, KohaKercim = 0.5f, KohaLargim = 1.1f;
    public static int NrSulme, NrKafshime;   // testi

    void Start()
    {
        tjetri = Time.time + Random.Range(6f, 9f);
        zeri = gameObject.AddComponent<AudioSource>();
        zeri.playOnAwake = false; zeri.spatialBlend = 0f;
        if (klipHung == null) klipHung = Hungerime();
    }

    void Nderto()
    {
        if (qeni != null) return;
        qeni = new GameObject("QeniSulmues").transform;
        modeli = Qente.NjeQen(qeni, baza, ngjyra);
        var sh = ZgjimiCilesimet.I != null && ZgjimiCilesimet.I.theksShader != null && ZgjimiCilesimet.I.theksShader.isSupported
            ? ZgjimiCilesimet.I.theksShader : Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh) { name = "Qeni_Shenja" };
        var kuq = new Color(1f, 0.15f, 0.1f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", kuq);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(2.2f, 0.3f, 0.2f));
        if (m.HasProperty("_Color")) m.SetColor("_Color", kuq);
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.name = "Qeni_ShenjaKorsise";
        g.GetComponent<Renderer>().sharedMaterial = m;
        shenja = g.transform;
        qeni.gameObject.SetActive(false);
        shenja.gameObject.SetActive(false);
    }

    bool Luan => player != null && !player.IsDead && (GameManager.Instance == null || GameManager.Instance.Playing);

    void Update()
    {
        if (player == null) return;
        if (gj == Gj.Asgje)
        {
            if (!Luan || Time.time < tjetri || player.Distance < 80f) return;
            if (!Qente.NeKeteBote) { enabled = false; return; }
            float v = player.Speed * player.SpeedMultiplier;
            if (!ZgjimiNgjarjet.VendiILire(player, 0f, v * (KohaAfrim + KohaGati + KohaKercim) + 6f)) { tjetri = Time.time + 1f; return; }
            if (!ZgjimiNgjarjet.Rezervo(KohaAfrim + KohaGati + KohaKercim + 0.6f)) { tjetri = Time.time + 1f; return; }
            ngjyra = Random.Range(0, 3);
            Nderto();
            // vjen nga ana ku Arta s'është (që ta shohë), përndryshe rastësisht
            float L = player.PozicioniAnash;
            ana = Mathf.Abs(L) > 0.8f ? -(int)Mathf.Sign(L) : (Random.value < 0.5f ? -1 : 1);
            var sp = TrackSpawner.Instance;
            latQeni = ana * ((sp != null ? sp.pathWidth : 6.6f) * 0.5f - 0.35f);
            para = -7f; kafshoi = false;
            qeni.gameObject.SetActive(true);
            gj = Gj.Afrohet; nisi = Time.time;
            NrSulme++;
            modeli.Leh(1f);
        }
        if (!Luan && gj != Gj.Largohet) { Mbaro(); return; }

        float t = Time.time - nisi, dt = Time.deltaTime;
        Vector3 fw = player.Forward, side = Vector3.Cross(Vector3.up, fw);
        Vector3 P = player.transform.position; P.y = player.GroundY;
        float Lnow = player.PozicioniAnash;
        float gati = 0f, kercim = 0f, lartesia = 0f;
        Vector3 drejt = fw;

        switch (gj)
        {
            case Gj.Afrohet:
            {
                float k = Mathf.Clamp01(t / KohaAfrim);
                para = Mathf.Lerp(-7f, 2.8f, 1f - (1f - k) * (1f - k));
                latCak = Lnow;
                if (k >= 1f) { gj = Gj.Gati; nisi = Time.time; Luaj(klipHung, 0.9f); }
                break;
            }
            case Gj.Gati:
            {
                float k = Mathf.Clamp01(t / KohaGati);
                para = 2.8f;
                gati = Mathf.SmoothStep(0f, 1f, k * 2f);
                // caku ndjek Artën derisa qeni hidhet (në 85% të kohës mbyllet)
                if (k < 0.85f) latCak = Lnow;
                drejt = (side * (latCak - latQeni) * 0.6f + fw).normalized;
                if (k >= 1f)
                {
                    gj = Gj.Kercim; nisi = Time.time; modeli.Leh(1f);
                    // demo/autopilot: sulmi i parë kafshon (që të shihet), të tjerët i shmang me kërcim
                    if ((PlayerController.Autopilot || PlayerController.Demo) && NrSulme % 3 != 1) PlayerController.KerceTani = true;
                }
                break;
            }
            case Gj.Kercim:
            {
                float k = Mathf.Clamp01(t / KohaKercim);
                kercim = k;
                float nga = ana * ((TrackSpawner.Instance != null ? TrackSpawner.Instance.pathWidth : 6.6f) * 0.5f - 0.35f);
                float tej = latCak - ana * 0.9f;   // kalon pak përtej korsisë
                float lat = Mathf.Lerp(nga, tej, k);
                drejt = (side * Mathf.Sign(tej - nga) + fw * 0.6f).normalized;
                latQeni = lat;
                para = Mathf.Lerp(2.8f, 0.2f, k);
                lartesia = Mathf.Sin(k * Mathf.PI) * 0.75f;
                // goditja: kur qeni kalon korsinë e Artës dhe ajo s'ka kërcyer
                if (!kafshoi && k > 0.4f && k < 0.9f && Mathf.Abs(Lnow - latQeni) < 0.8f && player.transform.position.y - player.GroundY < 0.5f)
                {
                    kafshoi = true;
                    if (player.Kafshohet())
                    {
                        NrKafshime++;
                        modeli.Leh(1f);
                        var gm = GameManager.Instance;
                        if (gm != null && gm.cam != null) gm.cam.Shake(0.2f);
                    }
                }
                if (k >= 1f) { gj = Gj.Largohet; nisi = Time.time; }
                break;
            }
            case Gj.Largohet:
            {
                float k = Mathf.Clamp01(t / KohaLargim);
                para = Mathf.Lerp(0.2f, -12f, k * k);
                float tej = -ana * ((TrackSpawner.Instance != null ? TrackSpawner.Instance.pathWidth : 6.6f) * 0.5f - 0.35f);
                latQeni = Mathf.MoveTowards(latQeni, tej, dt * 6f);
                drejt = (fw * 0.4f - side * ana).normalized;
                if (k >= 1f || player.IsDead && k > 0.3f) { Mbaro(); return; }
                break;
            }
        }

        Vector3 poz = P + fw * para + side * (latQeni - Lnow) + Vector3.up * lartesia;
        qeni.position = poz;
        if (drejt.sqrMagnitude > 0.001f) qeni.rotation = Quaternion.Slerp(qeni.rotation, Quaternion.LookRotation(drejt), dt * 14f);
        float vrap = gj == Gj.Gati ? 0.15f : 1f;
        modeli.Animo(Time.time * player.Speed * 0.7f * vrap + 0f, false, qeni, dt);
        modeli.Poza(gati, kercim);

        // shenja e kuqe në korsinë ku do të hidhet (pulson); në kërcim fiket
        bool shfaq = gj == Gj.Afrohet && t > KohaAfrim * 0.5f || gj == Gj.Gati;
        shenja.gameObject.SetActive(shfaq);
        if (shfaq)
        {
            float pulsi = 1f + 0.2f * Mathf.Sin(Time.time * 20f);
            shenja.position = P + fw * 1.6f + side * (latCak - Lnow) + Vector3.up * 0.03f;
            shenja.rotation = Quaternion.LookRotation(fw);
            shenja.localScale = new Vector3(1.6f * pulsi, 0.02f, 2.6f);
        }
    }

    void Mbaro()
    {
        gj = Gj.Asgje;
        tjetri = Time.time + Random.Range(7f, 12f);
        if (qeni != null) qeni.gameObject.SetActive(false);
        if (shenja != null) shenja.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (qeni != null) Destroy(qeni.gameObject);
        if (shenja != null) Destroy(shenja.gameObject);
    }

    void OnGUI()
    {
        if ((gj != Gj.Afrohet && gj != Gj.Gati) || Event.current.type != EventType.Repaint || player == null || player.IsDead) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (st == null) st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
        st.fontSize = Mathf.RoundToInt(34 * s);
        st.normal.textColor = new Color(1f, 0.35f, 0.2f);
        float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 18f);
        string tx = ana < 0 ? "◄ QENI SULMON! KËRCE OSE NDËRRO KORSI" : "QENI SULMON! KËRCE OSE NDËRRO KORSI ►";
        HudStili.Tekst(new Rect(0, H * 0.2f, W, 60 * s), tx, st, s, a);
    }

    void Luaj(AudioClip k, float vol) { if (!SoundFX.Muted && zeri != null && k != null) zeri.PlayOneShot(k, vol); }

    // hungërimë e ulët (zhurmë e filtruar me dridhje), e krijuar me kod
    static AudioClip Hungerime()
    {
        var r = new System.Random(7);
        float lp = 0f, lp2 = 0f;
        return ZgjimiZerat.Krijo("hungerima", 0.75f, t =>
        {
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((0.75f - t) / 0.2f);
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.08f;
            lp2 += (lp - lp2) * 0.2f;
            float dridhje = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 28f * t);
            return (lp2 * 3f * dridhje + ZgjimiZerat.Sin(95f, t) * 0.25f * dridhje) * env;
        });
    }
}
