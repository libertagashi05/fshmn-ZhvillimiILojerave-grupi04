using System.Collections.Generic;
using UnityEngine;

// Tempulli i Humbur - Faza 3 e zgjimit: ngjarjet e botës (çelësi TempulliZgjohet), nga shkalla 1 e lart.
//  - Ura që shembet: paralajmërim (dridhje, pluhur, gjëmim) 1 s, pastaj shtegu pas Artës bie dhe shpejtësia rritet
//    pak për disa sekonda. Ndodh vetëm kur përpara ka rrugë të lirë (pa pengesa, kthesa, litar, lumë).
//  - Statuja rojtare: del anash shtegut, kthen kokën nga Arta; sytë ndizen dhe një rreth i kuq shfaqet në korsinë e saj
//    (paralajmërim ≥ 1 s), pastaj hedh një gur që mbetet aty si pengesë (Obstacle: pengim/vdekje/mburojë si zakonisht).
// Ngjarjet kalojnë nga "Rezervo": asnjëherë dy njëherësh (edhe zjarri i Kulshedrës dhe boss-i e përdorin).
// Gjithçka krijohet një herë dhe ripërdoret (pa Instantiate/Destroy gjatë lojës).
public class ZgjimiNgjarjet : MonoBehaviour
{
    public static ZgjimiNgjarjet I { get; private set; }
    public PlayerController player;

    static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.TempulliZgjohet);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    // ---------------- rezervimi (një ngjarje njëherësh) ----------------
    static float zeneDeri;
    public static bool Zene => Time.time < zeneDeri;
    public static bool Rezervo(float sekonda)
    {
        if (Zene) return false;
        zeneDeri = Time.time + sekonda;
        return true;
    }

    // shpejtësia shtesë gjatë shembjes së urës (PlayerController e shumëzon; 1 kur s'ka shembje)
    public static float ShpejtesiaShtese
    {
        get
        {
            if (I == null || I.shembjaNisi < 0f) return 1f;
            float t = (Time.time - I.shembjaNisi) / Mathf.Max(0.1f, C.shembjaKohezgjatja);
            if (t < 0f || t >= 1f) return 1f;
            return 1f + (C.shembjaShpejtesia - 1f) * (1f - t) * (1f - t);
        }
    }

    float tjetra = -1f;
    public static int NrStatuja, NrShembje;   // për testet

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { I = null; zeneDeri = 0f; NrStatuja = 0; NrShembje = 0; System.Array.Clear(Refuzime, 0, Refuzime.Length); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p =>
        {
            p.gameObject.AddComponent<TempulliZgjohet>().player = p;
            p.gameObject.AddComponent<ZgjimiNgjarjet>().player = p;
        };
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.TempulliZgjohet);
    }

    void Awake() { I = this; zeneDeri = 0f; useGUILayout = false; }
    void OnDestroy() { if (I == this) I = null; }

    void Update()
    {
        if (!On || player == null) return;
        bool luan = GameManager.Instance == null || GameManager.Instance.Playing;
        if (player.IsDead || !luan) { if (player.IsDead) { Statuja_Fshih(); } return; }
        Pergatit();
        Statuja_Perditeso();
        Shembja_Perditeso();

        if (TempulliZgjohet.Shkalla < 1) { tjetra = -1f; return; }
        if (Boss.Aktiv) { tjetra = Time.time + 4f; return; }   // gjatë boss-it sulmon vetëm Kulshedra
        if (tjetra < 0f) tjetra = Time.time + Random.Range(4f, 8f);   // ngjarja e parë pak pas zgjimit
        if (Time.time < tjetra || Zene) return;
        // radha: statuja dy herë më shpesh se ura
        bool uLeshua = Random.value < 0.65f ? Statuja_Nis() || Shembja_Nis() : Shembja_Nis() || Statuja_Nis();
        float min = C.ngjarjaCdoMin / TempulliZgjohet.Veshtiresia, max = C.ngjarjaCdoMax / TempulliZgjohet.Veshtiresia;
        tjetra = Time.time + (uLeshua ? Random.Range(min, max) : 1.5f);   // s'kishte vend: provo sërish pas pak
    }

    // ---------------- kontrolli i vendit ----------------
    static readonly Collider[] buf = new Collider[48];

    // për testet: sa herë u refuzua një ngjarje dhe pse (0 lojtari, 1 kthesa, 2 litari, 3 dyshemeja, 4 pengesa)
    public static readonly int[] Refuzime = new int[5];

    // a mund të ndodhë një ngjarje në pjesën [para, para + gjatesia] metra përpara Artës?
    // pengesat: kontrollohet vetëm pjesa [pengesaNga, pengesaDeri] (aty ku bie guri/zjarri), me 3 m hapësirë para e pas;
    // pengesaDeri <= pengesaNga = mos kontrollo pengesat (p.sh. ura që shembet pas Artës)
    public static bool VendiILire(PlayerController p, float para, float gjatesia, float pengesaNga = 0f, float pengesaDeri = -1f)
    {
        if (p.vagon || p.OnZipline || p.NeAkull || p.InWater || p.IsDead) { Refuzime[0]++; return false; }
        if (p.Fuqite != null && p.Fuqite.Vrapon) { Refuzime[0]++; return false; }
        var sp = TrackSpawner.Instance;
        if (sp == null) return false;
        Vector3 fw = p.Forward, poz = p.transform.position;
        float fund = para + gjatesia;
        var j = sp.NextJunction();
        if (j != null && Vector3.Dot(j.center - poz, fw) < fund + 14f) { Refuzime[1]++; return false; }
        var z = sp.NextZipline();
        if (z != null && Vector3.Dot(z.a - poz, fw) < fund + 10f && Vector3.Dot(z.a - poz, fw) > -5f) { Refuzime[2]++; return false; }
        // dyshemeja ekziston në të gjithë pjesën (pa gropa, pa fund shtegu); fillon ≥ 2 m para që rrezja të mos godasë Artën
        float nga = Mathf.Max(para, 2f);
        for (int i = 0; i <= 4; i++)
        {
            Vector3 q = poz + fw * Mathf.Lerp(nga, Mathf.Max(nga, fund), i / 4f);
            q.y = p.GroundY + 2.5f;
            if (!Physics.Raycast(q, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - p.GroundY) > 0.4f)
            { Refuzime[3]++; return false; }
        }
        if (pengesaDeri <= pengesaNga) return true;
        // asnjë pengesë në asnjë korsi aty ku bie sulmi
        Vector3 qendra = poz + fw * ((pengesaNga + pengesaDeri) * 0.5f) + Vector3.up * 1.2f;
        qendra.y = p.GroundY + 1.2f;
        var gjys = new Vector3(sp.pathWidth * 0.5f + 0.5f, 1.4f, (pengesaDeri - pengesaNga) * 0.5f + 3f);
        int n = Physics.OverlapBoxNonAlloc(qendra, gjys, buf, Quaternion.LookRotation(fw), ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (buf[i].GetComponentInParent<Obstacle>() != null) { Refuzime[4]++; return false; }
        return true;
    }

    // ---------------- materialet dhe grimcat (krijohen një herë) ----------------
    bool gati;
    Material matGuri, matSyte, matShenja;
    ParticleSystem pluhuri;
    AudioSource zeri;
    static AudioClip klipGjemim, klipGerrvime, klipGoditje;

    void Pergatit()
    {
        if (gati) return;
        gati = true;
        var sp = TrackSpawner.Instance;
        matGuri = sp != null && sp.stoneDark != null ? sp.stoneDark : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matSyte = TheksMaterial(new Color(0.35f, 0.05f, 0.02f));
        matShenja = TheksMaterial(new Color(3f, 0.25f, 0.1f));
        zeri = gameObject.AddComponent<AudioSource>(); zeri.playOnAwake = false;
        if (klipGjemim == null)
        {
            klipGjemim = Gjemim();
            float lp = 0f; var r = new System.Random(5);
            klipGerrvime = ZgjimiZerat.Krijo("gerrvime", 0.9f, t =>
            {
                lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.25f;
                return lp * (0.6f + 0.4f * Mathf.Sin(t * 70f)) * Mathf.Sin(Mathf.PI * t / 0.9f) * 1.3f;
            });
            klipGoditje = ZgjimiZerat.Krijo("goditje", 0.5f, t => ZgjimiZerat.Env(t, 0.002f, 0.4f) * (ZgjimiZerat.Sin(62f - 30f * t, t) * 0.9f));
        }
        // pluhuri dhe copat e urës: një Particle System i vetëm (Emit me parametra)
        var g = new GameObject("Zgjimi_Pluhuri");
        pluhuri = g.AddComponent<ParticleSystem>();
        pluhuri.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = pluhuri.main;
        m.playOnAwake = false; m.loop = false; m.maxParticles = 400;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.gravityModifier = 1.2f;
        var em = pluhuri.emission; em.enabled = false;
        var col = pluhuri.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        if (player.dust != null) g.GetComponent<ParticleSystemRenderer>().sharedMaterial = player.dust.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        pluhuri.Play();
    }

    static Material TheksMaterial(Color c)
    {
        var sh = C.theksShader != null && C.theksShader.isSupported ? C.theksShader : Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
    }

    void Emeto(Vector3 ku, int sa, Color ngjyra, float madhesia, float shpejt, Vector3 shtytja)
    {
        var p = new ParticleSystem.EmitParams { position = ku, startColor = ngjyra };
        for (int i = 0; i < sa; i++)
        {
            p.position = ku + Random.insideUnitSphere * 1.2f;
            p.velocity = Random.insideUnitSphere * shpejt + shtytja;
            p.startSize = madhesia * Random.Range(0.6f, 1.4f);
            pluhuri.Emit(p, 1);
        }
    }

    void Luaj(AudioClip k, float vol) { if (!SoundFX.Muted && zeri != null && k != null) zeri.PlayOneShot(k, vol); }

    // gjëmim i thellë (edhe për kalimin e shkallës)
    public static AudioClip Gjemim()
    {
        if (klipGjemim != null) return klipGjemim;
        float lp = 0f; var r = new System.Random(3);
        return klipGjemim = ZgjimiZerat.Krijo("gjemim", 1.8f, t =>
        {
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.03f;
            return ZgjimiZerat.Env(t, 0.25f, 1.4f) * (lp * 5f + ZgjimiZerat.Sin(38f + 5f * Mathf.Sin(8f * t), t) * 0.45f) * 0.8f;
        });
    }

    // =====================================================================
    // Statuja rojtare
    // =====================================================================
    enum GjStatujes { Asgje, Afrim, Paralajmerim, Fluturim, Ra }
    GjStatujes gjS = GjStatujes.Asgje;
    Transform statuja, koka, guri;
    Renderer[] syte;
    Transform shenja;
    float sKoha;                 // koha e fillimit të gjendjes
    Vector3 gNga, gTe;           // fluturimi i gurit
    int sAna;
    Vector3 sBaza;

    void Statuja_Krijo()
    {
        if (statuja != null) return;
        statuja = new GameObject("Zgjimi_Statuja").transform;
        Pjese(statuja, PrimitiveType.Cube, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 0.8f, 1.6f), matGuri);        // bazamenti
        Pjese(statuja, PrimitiveType.Cube, new Vector3(0, 1.9f, 0), new Vector3(1.1f, 2.2f, 0.8f), matGuri);        // trupi
        Pjese(statuja, PrimitiveType.Cube, new Vector3(-0.75f, 2.5f, 0.2f), new Vector3(0.35f, 1.2f, 0.35f), matGuri);
        Pjese(statuja, PrimitiveType.Cube, new Vector3(0.75f, 2.5f, 0.2f), new Vector3(0.35f, 1.2f, 0.35f), matGuri);
        koka = new GameObject("Koka").transform;
        koka.SetParent(statuja, false); koka.localPosition = new Vector3(0, 3.35f, 0);
        Pjese(koka, PrimitiveType.Cube, Vector3.zero, new Vector3(0.75f, 0.75f, 0.7f), matGuri);
        Pjese(koka, PrimitiveType.Cube, new Vector3(0, 0.48f, 0), new Vector3(0.9f, 0.18f, 0.85f), matGuri);        // kurora
        syte = new Renderer[2];
        for (int s = 0; s < 2; s++)
            syte[s] = Pjese(koka, PrimitiveType.Cube, new Vector3(s == 0 ? -0.17f : 0.17f, 0.06f, 0.36f), new Vector3(0.16f, 0.08f, 0.04f), matSyte);
        guri = Pjese(null, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.3f, matGuri, true).transform;   // pak më i madh: shihet në ajër
        guri.name = "Blloku_GuriStatujes";   // "Blloku": autopiloti i testeve ndërron korsi
        guri.gameObject.AddComponent<Obstacle>();
        guri.gameObject.SetActive(false);
        shenja = Pjese(null, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.5f, 0.015f, 1.5f), matShenja).transform;
        shenja.name = "Shenja_Gurit";
        shenja.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        shenja.gameObject.SetActive(false);
        // QARTËSIA: rreze e kuqe nga sytë e statujës te vendi ku bie guri, shirit i kuq në korsi dhe dritë e kuqe mbi statujë
        rrezja = Pjese(null, PrimitiveType.Cube, Vector3.zero, Vector3.one, matShenja).transform;
        rrezja.name = "Rrezja_Statujes";
        rrezja.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rrezja.gameObject.SetActive(false);
        shiriti = Pjese(null, PrimitiveType.Cube, Vector3.zero, new Vector3(1.5f, 0.02f, 6f), matShenja).transform;
        shiriti.name = "Shiriti_Korsise";
        shiriti.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        shiriti.gameObject.SetActive(false);
        var lg = new GameObject("Statuja_Drita");
        lg.transform.SetParent(koka, false);
        lg.transform.localPosition = new Vector3(0f, 0.3f, 0.8f);
        dritaS = lg.AddComponent<Light>();
        dritaS.type = LightType.Point; dritaS.range = 9f; dritaS.intensity = 0f;
        dritaS.color = new Color(1f, 0.2f, 0.1f); dritaS.shadows = LightShadows.None;
        statuja.gameObject.SetActive(false);
    }

    Transform rrezja, shiriti;
    Light dritaS;
    const float Fluturimi = 0.6f;   // ishte 0.4 s: guri shihet tek fluturon
    static float Par => Mathf.Max(ZgjimiCilesimet.I.paralajmerimi, 1.4f);
    GUIStyle stKujdes;

    // tekst paralajmërues në ekran gjatë paralajmërimit: "GURI!" me shigjetë nga ana e statujës
    void OnGUI()
    {
        if (gjS != GjStatujes.Paralajmerim || Event.current.type != EventType.Repaint || player == null || player.IsDead) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (stKujdes == null) stKujdes = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
        stKujdes.fontSize = Mathf.RoundToInt(36 * s);
        stKujdes.normal.textColor = new Color(1f, 0.35f, 0.2f);
        float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 18f);
        string t = sAna < 0 ? "◄ STATUJA! GURI BIE NË KORSINË TËNDE" : "GURI BIE NË KORSINË TËNDE! STATUJA ►";
        HudStili.Tekst(new Rect(0, H * 0.2f, W, 60 * s), t, stKujdes, s, a);
    }

    static Renderer Pjese(Transform prind, PrimitiveType lloji, Vector3 poz, Vector3 shk, Material m, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(lloji);
        if (prind != null) g.transform.SetParent(prind, false);
        g.transform.localPosition = poz; g.transform.localScale = shk;
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
        if (!collider) Destroy(g.GetComponent<Collider>());
        return r;
    }

    bool Statuja_Nis()
    {
        if (gjS != GjStatujes.Asgje) return false;
        float v = player.Speed * player.SpeedMultiplier;
        float afrim = C.statujaAfrimi, par = Par;
        // guri bie aty ku do të jetë Arta pas (afrim + paralajmërim) sekondash
        float dGuri = v * (afrim + par + 0.15f);
        if (!VendiILire(player, v * afrim, dGuri - v * afrim + 6f, dGuri - 2f, dGuri + 4f)) return false;
        if (!Rezervo(afrim + par + 1.5f)) return false;
        Statuja_Krijo();
        sAna = Random.value < 0.5f ? -1 : 1;
        var sp = TrackSpawner.Instance;
        Vector3 fw = player.Forward, side = Vector3.Cross(Vector3.up, fw);
        Vector3 baza = player.transform.position + fw * (dGuri + 2f);
        baza.y = player.GroundY;
        sBaza = baza + side * sAna * (sp.pathWidth * 0.5f + 1.4f);
        statuja.position = sBaza - Vector3.up * 4.5f;   // ngrihet nga toka gjatë afrimit
        statuja.rotation = Quaternion.LookRotation(-fw);
        statuja.gameObject.SetActive(true);
        foreach (var s in syte) s.sharedMaterial = matSyte;
        gjS = GjStatujes.Afrim; sKoha = Time.time;
        NrStatuja++;
        return true;
    }

    void Statuja_Perditeso()
    {
        if (gjS == GjStatujes.Asgje) return;
        float t = Time.time - sKoha, par = Par;
        Vector3 fw = player.Forward;
        // koka ndjek Artën
        Vector3 nga = player.transform.position + Vector3.up * 1.2f - koka.position;
        if (nga.sqrMagnitude > 0.01f) koka.rotation = Quaternion.Slerp(koka.rotation, Quaternion.LookRotation(nga), 1f - Mathf.Exp(-6f * Time.deltaTime));
        switch (gjS)
        {
            case GjStatujes.Afrim:
                statuja.position = sBaza - Vector3.up * (4.5f * (1f - Mathf.SmoothStep(0f, 1f, t / 0.5f)));
                if (t < C.statujaAfrimi) break;
                // paralajmërimi: sytë ndizen, rrethi i kuq aty ku do të bjerë guri (korsia ku është Arta tani)
                float v = player.Speed * player.SpeedMultiplier;
                gTe = player.transform.position + fw * (v * (par + 0.15f));
                gTe.y = player.GroundY + 0.55f;
                shenja.position = new Vector3(gTe.x, player.GroundY + 0.03f, gTe.z);
                shenja.gameObject.SetActive(true);
                shiriti.position = new Vector3(gTe.x, player.GroundY + 0.025f, gTe.z) - fw * 1.5f;
                shiriti.rotation = Quaternion.LookRotation(fw);
                shiriti.gameObject.SetActive(true);
                rrezja.gameObject.SetActive(true);
                Emeto(statuja.position + Vector3.up * 0.5f, 16, new Color(0.55f, 0.5f, 0.45f), 0.3f, 2f, Vector3.up * 1.5f);   // pluhur: statuja u zgjua
                foreach (var s in syte) s.sharedMaterial = matShenja;
                Luaj(klipGerrvime, 0.8f);
                gjS = GjStatujes.Paralajmerim; sKoha = Time.time;
                break;
            case GjStatujes.Paralajmerim:
            {
                float pulsi = 1f + 0.18f * Mathf.Sin(t * 22f);
                shenja.localScale = new Vector3(2.2f * pulsi, 0.015f, 2.2f * pulsi);
                // rrezja nga sytë te vendi (pulson), drita e kuqe mbi statujë
                Vector3 ngaS = koka.position + koka.forward * 0.4f, teS = new Vector3(gTe.x, player.GroundY + 0.05f, gTe.z);
                rrezja.position = (ngaS + teS) * 0.5f;
                rrezja.rotation = Quaternion.LookRotation(teS - ngaS);
                float tr = 0.07f * pulsi;
                rrezja.localScale = new Vector3(tr, tr, (teS - ngaS).magnitude);
                dritaS.intensity = 4f * pulsi;
                if (t < par - Fluturimi) break;
                rrezja.gameObject.SetActive(false);
                gNga = koka.position + Vector3.up * 0.8f;
                guri.position = gNga;
                guri.gameObject.SetActive(true);
                guri.GetComponent<Collider>().enabled = false;   // në ajër s'godet (vetëm kur bie)
                gjS = GjStatujes.Fluturim; sKoha = Time.time;
                break;
            }
            case GjStatujes.Fluturim:
            {
                float k = Mathf.Clamp01(t / Fluturimi);
                guri.position = Vector3.Lerp(gNga, gTe, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 3f);
                guri.Rotate(fw, 400f * Time.deltaTime, Space.World);
                if (k < 1f) break;
                guri.position = gTe;
                guri.GetComponent<Collider>().enabled = true;
                shenja.gameObject.SetActive(false);
                shiriti.gameObject.SetActive(false);
                dritaS.intensity = 0f;
                Luaj(klipGoditje, 1f);
                Emeto(gTe, 24, new Color(0.55f, 0.5f, 0.45f), 0.25f, 3f, Vector3.up * 2f);
                var gm = GameManager.Instance;
                if (gm != null && gm.cam != null) gm.cam.Shake(0.15f);
                gjS = GjStatujes.Ra; sKoha = Time.time;
                break;
            }
            case GjStatujes.Ra:
                // guri mbetet si pengesë derisa të mbetet prapa
                if (Vector3.Dot(guri.position - player.transform.position, fw) < -12f || t > 8f) Statuja_Fshih();
                break;
        }
    }

    void Statuja_Fshih()
    {
        if (statuja == null) return;
        statuja.gameObject.SetActive(false);
        guri.gameObject.SetActive(false);
        shenja.gameObject.SetActive(false);
        if (rrezja != null) rrezja.gameObject.SetActive(false);
        if (shiriti != null) shiriti.gameObject.SetActive(false);
        if (dritaS != null) dritaS.intensity = 0f;
        gjS = GjStatujes.Asgje;
    }

    // =====================================================================
    // Ura që shembet
    // =====================================================================
    float shembjaNisi = -1f, paralajmerimNisi = -1f;
    readonly List<Transform> pjesetPrapa = new List<Transform>();
    readonly Dictionary<Transform, Vector2> bien = new Dictionary<Transform, Vector2>();   // x = shpejtësia, y = rrotullimi
    readonly List<Transform> perHeqje = new List<Transform>();

    bool Shembja_Nis()
    {
        if (paralajmerimNisi >= 0f || shembjaNisi >= 0f || player.vagon) return false;
        float v = player.Speed * player.SpeedMultiplier;
        // përpara duhet rrugë e lirë sa zgjat shpejtimi (që modeli i distancave të PBT 10 të mbetet i drejtë)
        // pa kthesë/litar/gropë sa zgjat shpejtimi; pengesat përpara mbeten (shpejtimi është i vogël, reagimi i mjafton)
        if (!VendiILire(player, 0f, v * C.shembjaShpejtesia * (C.paralajmerimi + C.shembjaKohezgjatja * 0.6f) + 4f)) return false;
        if (!Rezervo(C.paralajmerimi + C.shembjaKohezgjatja)) return false;
        paralajmerimNisi = Time.time;
        NrShembje++;
        Luaj(Gjemim(), 1f);
        var gm = GameManager.Instance;
        if (gm != null && gm.cam != null) gm.cam.Shake(0.18f);
        return true;
    }

    void Shembja_Perditeso()
    {
        Vector3 fw = player.Forward, side = Vector3.Cross(Vector3.up, fw), poz = player.transform.position;
        if (paralajmerimNisi >= 0f)
        {
            // paralajmërimi: pluhur që bie nga anët e urës dhe dridhje të vogla
            if (Random.value < 0.5f) Emeto(poz - fw * 2f + side * Random.Range(-3f, 3f) + Vector3.up * 0.2f, 3, new Color(0.7f, 0.65f, 0.55f), 0.35f, 1f, Vector3.up * 1.5f);
            if (Time.time - paralajmerimNisi >= C.paralajmerimi)
            {
                paralajmerimNisi = -1f; shembjaNisi = Time.time;
                var gm = GameManager.Instance;
                if (gm != null && gm.cam != null) gm.cam.Shake(0.3f);
                Luaj(klipGoditje, 1f);
            }
        }
        if (shembjaNisi >= 0f)
        {
            float t = Time.time - shembjaNisi;
            if (t < C.shembjaKohezgjatja)
            {
                // çdo pjesë që mbaron pas Artës fillon të bjerë
                var sp = TrackSpawner.Instance;
                if (sp != null)
                {
                    sp.PjesetPrapa(pjesetPrapa, player.Distance - 3f);
                    foreach (var p in pjesetPrapa)
                        if (!bien.ContainsKey(p)) { bien.Add(p, new Vector2(0f, Random.Range(-14f, 14f))); Emeto(p.position, 18, new Color(0.5f, 0.45f, 0.4f), 0.5f, 2.5f, -Vector3.up * 2f); }
                }
                // copa që bien anash, në pamje
                if (Random.value < 0.35f)
                    Emeto(poz - fw * 1.5f + side * (Random.value < 0.5f ? -1f : 1f) * Random.Range(2.5f, 4.5f), 2, new Color(0.45f, 0.4f, 0.35f), 0.7f, 1f, -Vector3.up * 3f);
            }
            else if (bien.Count == 0) shembjaNisi = -1f;
        }
        if (bien.Count == 0) return;
        float dt = Time.deltaTime;
        perHeqje.Clear(); perHeqje.AddRange(bien.Keys);
        foreach (var tr in perHeqje)
        {
            if (tr == null) { bien.Remove(tr); continue; }   // TrackSpawner e fshiu (30 m prapa)
            var v = bien[tr]; v.x += 14f * dt; bien[tr] = v;
            tr.position += Vector3.down * v.x * dt;
            tr.Rotate(side, v.y * dt, Space.World);
            if (tr.position.y < player.GroundY - 60f) { tr.gameObject.SetActive(false); bien.Remove(tr); }
        }
    }
}
