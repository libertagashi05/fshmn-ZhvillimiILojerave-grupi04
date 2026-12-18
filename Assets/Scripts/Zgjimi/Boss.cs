using UnityEngine;

// Tempulli i Humbur - Faza 6 e zgjimit: boss-i (çelësi Boss). Nis kur TempulliZgjohet arrin shkallën 3 ("Zemërimi").
//  - Kulshedra fluturon PËRPARA Artës për bossKohezgjatja sekonda (20–30) dhe sulmon me radhë:
//      zjarr në korsi (si te F4), gurë nga lart (hija + rreth i kuq ≥ 1 s), valë që duhet kapërcyer ose rrëshqitur
//      (vala ngrihet ngadalë në pamje ≥ 1 s para se të arrihet; e ulët = KËRCE, e lartë = RRËSHQIT).
//  - 3 "statuja rrëzimi" (të arta, në një korsi): Arta kalon pranë/nëpër to → statuja bie mbi Kulshedrën.
//  - Të 3 të rrëzuara: "TEMPULLI QETËSOHET… PËR PAK" + shpërblim (pikë + matësi i fuqisë plot).
//    Koha mbaron pa i rrëzuar: Kulshedra ikën pa shpërblim. Në të dyja rastet cikli rifillon nga shkalla 1, më i vështirë.
// Sulmet rezervohen te ZgjimiNgjarjet (asnjëherë dy njëherësh) dhe s'bien mbi pengesat e shtegut.
public class Boss : MonoBehaviour
{
    public static Boss I { get; private set; }
    public PlayerController player;

    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Boss);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;
    public static bool Aktiv => I != null && I.aktiv;
    public static int NrBoss, NrFitore, NrStatujaRrezuar, NrSulme;   // për testet

    bool aktiv, gati;
    float nisja = -1f, mbaroi = -100f, sulmiTjeter, statujaTjeter, pritNisjen = -1f;
    int rrezuar, vendosur, sulmiRradha;
    bool fitoi;
    int shperblimi;
    GUIStyle stT, stV;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { I = null; NrBoss = 0; NrFitore = 0; NrStatujaRrezuar = 0; NrSulme = 0; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<Boss>().player = p;
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.Boss);
    }

    void Awake() { I = this; useGUILayout = false; }
    void OnDestroy() { if (I == this) I = null; }

    void Update()
    {
        if (player == null) return;
        if (!On || !Kulshedra.On || Kulshedra.I == null || !Kulshedra.NeKeteBote)   // BOTËT: boss-i vetëm në Vullkan
        {
            if (aktiv) Perfundo(false);
            return;
        }
        bool luan = GameManager.Instance == null || GameManager.Instance.Playing;
        if (player.IsDead) { if (aktiv) Pastro(); return; }
        if (!luan) return;
        Pergatit();
        if (!aktiv)
        {
            if (TempulliZgjohet.Shkalla < 3) { pritNisjen = -1f; return; }
            if (pritNisjen < 0f) pritNisjen = Time.time + 2.5f;   // titulli "ZEMËRIMI" shfaqet i pari
            if (Time.time >= pritNisjen) Fillo();
            return;
        }
        float t = Time.time - nisja;
        Statujat_Perditeso();
        Gurët_Perditeso();
        Vala_Perditeso();
        if (rrezuar >= C.bossStatujat) { Perfundo(true); return; }
        if (t >= C.bossKohezgjatja) { Perfundo(false); return; }
        // statujat: të shpërndara në kohë (e para pas 3 s)
        if (vendosur < C.bossStatujat && Time.time >= statujaTjeter)
            statujaTjeter = Time.time + (Statuja_Vendos() ? (C.bossKohezgjatja - 6f) / C.bossStatujat : 0.7f);
        if (Time.time >= sulmiTjeter && t < C.bossKohezgjatja - 2f)
            sulmiTjeter = Time.time + (Sulmo() ? C.bossSulmiCdo / TempulliZgjohet.Veshtiresia : 0.6f);
    }

    void Fillo()
    {
        aktiv = true; fitoi = false; nisja = Time.time;
        rrezuar = 0; vendosur = 0; sulmiRradha = Random.Range(0, 3);
        sulmiTjeter = Time.time + 2.5f; statujaTjeter = Time.time + 3f;
        Kulshedra.I.NeBoss = true;
        NrBoss++;
    }

    void Perfundo(bool fitore)
    {
        fitoi = fitore; mbaroi = Time.unscaledTime;
        if (fitore)
        {
            NrFitore++;
            shperblimi = C.bossShperblimi * (TempulliZgjohet.Cikli + 1);
            Kombo.ShtoBonus(shperblimi);
            Luaj(klipFitore, 1f);
            var m = MatesiFuqise.Instance;
            if (m != null) m.Shto(1f);
            var gm = GameManager.Instance;
            if (gm != null && gm.cam != null) gm.cam.Shake(0.5f);
        }
        Pastro();
        TempulliZgjohet.MbaroCiklin();
    }

    void Pastro()
    {
        aktiv = false; pritNisjen = -1f;
        if (Kulshedra.I != null) Kulshedra.I.NeBoss = false;
        if (!gati) return;
        for (int i = 0; i < statujat.Length; i++) if (statujat[i] != null && !statujaBie[i]) statujat[i].gameObject.SetActive(false);
        for (int i = 0; i < gurët.Length; i++) { gurët[i].gameObject.SetActive(false); hijet[i].gameObject.SetActive(false); gGj[i] = 0; }
        vala.gameObject.SetActive(false); valaGj = 0;
    }

    // ---------------- sulmet ----------------
    bool Sulmo()
    {
        bool ok = false;
        for (int k = 0; k < 3 && !ok; k++)
        {
            switch ((sulmiRradha + k) % 3)
            {
                case 0: ok = Kulshedra.I.SulmoMeZjarr(); break;
                case 1: ok = Gurët_Nis(); break;
                case 2: ok = Vala_Nis(); break;
            }
            if (ok) sulmiRradha = (sulmiRradha + k + 1) % 3;
        }
        if (ok) NrSulme++;
        return ok;
    }

    // ---------------- objektet (krijohen një herë) ----------------
    Material matGuri, matAri, matShenja, matVala;
    AudioSource zeri;
    static AudioClip klipRrezimi, klipFitore, klipVala;
    readonly Transform[] statujat = new Transform[5];
    readonly bool[] statujaBie = new bool[5];
    readonly float[] statujaKoha = new float[5];
    readonly Vector3[] statujaAna = new Vector3[5];
    readonly Transform[] gurët = new Transform[2], hijet = new Transform[2];
    readonly int[] gGj = new int[2];          // 0 asgjë, 1 paralajmërim, 2 bie, 3 në tokë
    readonly float[] gKoha = new float[2];
    readonly Vector3[] gVendi = new Vector3[2];
    Transform vala; BoxCollider valaKutia;
    int valaGj; float valaKoha; bool valaEUlet; Vector3 valaVendi, valaDrejtimi;

    void Pergatit()
    {
        if (gati) return;
        gati = true;
        var sp = TrackSpawner.Instance;
        matGuri = sp != null && sp.stoneDark != null ? sp.stoneDark : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        matAri = sp != null && sp.gold != null ? sp.gold : matGuri;
        matShenja = TheksMaterial(new Color(3f, 0.25f, 0.1f));
        matVala = TheksMaterial(new Color(2.6f, 0.9f, 0.15f));
        for (int i = 0; i < statujat.Length; i++)
        {
            var s = new GameObject("Zgjimi_StatujaRrezimi" + i).transform;
            Pjese(s, PrimitiveType.Cube, new Vector3(0, 0.3f, 0), new Vector3(1.3f, 0.6f, 1.3f), matGuri);
            Pjese(s, PrimitiveType.Cylinder, new Vector3(0, 2.1f, 0), new Vector3(0.75f, 1.5f, 0.75f), matAri);
            Pjese(s, PrimitiveType.Sphere, new Vector3(0, 4.0f, 0), new Vector3(0.9f, 0.9f, 0.9f), matAri);
            Pjese(s, PrimitiveType.Cube, new Vector3(0, 0.62f, 0), new Vector3(1.4f, 0.05f, 1.4f), TheksMaterial(new Color(2.6f, 1.9f, 0.5f)));
            s.gameObject.SetActive(false);
            statujat[i] = s;
        }
        for (int i = 0; i < 2; i++)
        {
            gurët[i] = Pjese(null, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.2f, matGuri, true).transform;
            gurët[i].name = "Blloku_GuriNgaLarte";   // "Blloku": autopiloti ndërron korsi
            gurët[i].gameObject.AddComponent<Obstacle>();
            gurët[i].gameObject.SetActive(false);
            hijet[i] = Pjese(null, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.5f, 0.015f, 1.5f), matShenja).transform;
            hijet[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            hijet[i].gameObject.SetActive(false);
        }
        vala = Pjese(null, PrimitiveType.Cube, Vector3.zero, Vector3.one, matVala).transform;
        vala.name = "Zgjimi_Vala";
        vala.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        vala.gameObject.SetActive(false);
        var gv = new GameObject("Vala e Kulshedrës");
        valaKutia = gv.AddComponent<BoxCollider>();
        gv.AddComponent<Obstacle>();
        gv.SetActive(false);
        zeri = gameObject.AddComponent<AudioSource>(); zeri.playOnAwake = false;
        if (klipRrezimi == null)
        {
            float lp = 0f; var r = new System.Random(31);
            klipRrezimi = ZgjimiZerat.Krijo("rrezimi", 1.2f, t =>
            {
                lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.08f;
                return ZgjimiZerat.Env(t, 0.005f, 0.9f) * (lp * 3f + ZgjimiZerat.Sin(55f, t) * 0.5f);
            });
            klipFitore = ZgjimiZerat.Krijo("fitore", 1.6f, t =>
            {
                float f = t < 0.18f ? 523.25f : t < 0.36f ? 659.25f : t < 0.54f ? 783.99f : 1046.5f;
                float t2 = t < 0.18f ? t : t < 0.36f ? t - 0.18f : t < 0.54f ? t - 0.36f : t - 0.54f;
                return (ZgjimiZerat.Sin(f, t) + 0.35f * ZgjimiZerat.Sin(f * 2f, t)) * ZgjimiZerat.Env(t2, 0.005f, t < 0.54f ? 0.3f : 1.0f) * 0.35f;
            });
            float lp2 = 0f; var r2 = new System.Random(32);
            klipVala = ZgjimiZerat.Krijo("vala", 1.2f, t =>
            {
                lp2 += (((float)r2.NextDouble() * 2f - 1f) - lp2) * (0.05f + 0.2f * t);
                return Mathf.Clamp01(t / 1.0f) * (t > 1.05f ? (1.2f - t) * 6.6f : 1f) * lp2 * 3f;
            });
        }
    }

    static Material TheksMaterial(Color c)
    {
        var sh = C.theksShader != null && C.theksShader.isSupported ? C.theksShader : Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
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

    // a ka dysheme në lartësinë e shtegut në atë pikë
    bool MbiShteg(Vector3 p)
    {
        p.y = player.GroundY + 2.5f;
        return Physics.Raycast(p, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - player.GroundY) < 0.4f;
    }

    void Luaj(AudioClip k, float vol) { if (!SoundFX.Muted && zeri != null && k != null) zeri.PlayOneShot(k, vol); }
    float V => player.Speed * player.SpeedMultiplier;
    Vector3 Anash => Vector3.Cross(Vector3.up, player.Forward);

    // ---------------- statujat e rrëzimit ----------------
    bool Statuja_Vendos()
    {
        float d = Mathf.Max(30f, V * 2.6f);
        if (!ZgjimiNgjarjet.VendiILire(player, d - 4f, 8f, d - 2f, d + 2f)) return false;
        int i = -1;
        for (int k = 0; k < statujat.Length; k++) if (!statujat[k].gameObject.activeSelf) { i = k; break; }
        if (i < 0) return false;
        var sp = TrackSpawner.Instance;
        float lw = sp != null ? sp.laneWidth : 2f;
        int korsia = PlayerController.Autopilot ? 0 : Random.Range(-1, 2);   // testet: në korsinë e autopilotit
        Vector3 p = player.transform.position + player.Forward * d + Anash * (korsia * lw);
        if (!MbiShteg(p)) p = player.transform.position + player.Forward * d;   // korsia anësore s'ka dysheme: në korsinë e Artës
        p.y = player.GroundY;
        statujat[i].position = p;
        statujat[i].rotation = Quaternion.LookRotation(-player.Forward);
        statujat[i].gameObject.SetActive(true);
        statujaBie[i] = false; statujaAna[i] = player.Forward;
        vendosur++;
        return true;
    }

    void Statujat_Perditeso()
    {
        Vector3 poz = player.transform.position, fw = player.Forward;
        for (int i = 0; i < statujat.Length; i++)
        {
            var s = statujat[i];
            if (s == null || !s.gameObject.activeSelf) continue;
            if (statujaBie[i])
            {
                // bie përpara (drejt Kulshedrës), pastaj zhduket
                float k = Mathf.Clamp01((Time.time - statujaKoha[i]) / 0.7f);
                s.rotation = Quaternion.LookRotation(-statujaAna[i]) * Quaternion.Euler(-85f * k * k, 0, 0);
                if (Time.time - statujaKoha[i] > 3f) s.gameObject.SetActive(false);
                continue;
            }
            Vector3 d = s.position - poz;
            float para = Vector3.Dot(d, fw), anash = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, fw)));
            if (para < 0.6f && para > -1.5f && anash < 1.15f)
            {
                statujaBie[i] = true; statujaKoha[i] = Time.time;
                rrezuar++; NrStatujaRrezuar++;
                Luaj(klipRrezimi, 1f);
                if (Kulshedra.I != null) Kulshedra.I.Goditu();
                var gm = GameManager.Instance;
                if (gm != null && gm.cam != null) gm.cam.Shake(0.3f);
            }
            else if (para < -15f) s.gameObject.SetActive(false);   // e humbi: mbetet pas
        }
    }

    // HARKU I DIELLIT: goditja me shigjetë vlen sa një statujë e rrëzuar
    public void GoditjeHarku()
    {
        if (!aktiv) return;
        rrezuar++; NrStatujaRrezuar++;
        Luaj(klipRrezimi, 1f);
        if (Kulshedra.I != null) Kulshedra.I.Goditu();
    }

    // ---------------- gurët nga lart ----------------
    bool Gurët_Nis()
    {
        float par = C.paralajmerimi, v = V;
        float d = v * (par + 0.15f);
        if (!ZgjimiNgjarjet.VendiILire(player, d - 4f, 10f, d - 2f, d + 5f)) return false;
        if (!ZgjimiNgjarjet.Rezervo(par + 1f)) return false;
        var sp = TrackSpawner.Instance;
        float lw = sp != null ? sp.laneWidth : 2f;
        // guri i parë në korsinë e Artës, i dyti në një korsi fqinje mbi shteg (gjithmonë mbetet një korsi e lirë)
        int k2 = Random.value < 0.5f ? -1 : 1;
        if (!MbiShteg(player.transform.position + player.Forward * (d + 3f) + Anash * (k2 * lw))) k2 = -k2;
        for (int i = 0; i < 2; i++)
        {
            Vector3 p = player.transform.position + player.Forward * (d + i * 3f) + (i == 0 ? Vector3.zero : Anash * (k2 * lw));
            p.y = player.GroundY;
            gVendi[i] = p; gGj[i] = 1; gKoha[i] = Time.time;
            hijet[i].position = p + Vector3.up * 0.03f;
            hijet[i].gameObject.SetActive(true);
        }
        Luaj(klipVala, 0.6f);
        return true;
    }

    void Gurët_Perditeso()
    {
        float par = C.paralajmerimi;
        for (int i = 0; i < 2; i++)
        {
            if (gGj[i] == 0) continue;
            float t = Time.time - gKoha[i];
            switch (gGj[i])
            {
                case 1:
                    float pulsi = 0.7f + 0.3f * Mathf.Clamp01(t / par) + 0.1f * Mathf.Sin(t * 25f);
                    hijet[i].localScale = new Vector3(1.6f * pulsi, 0.015f, 1.6f * pulsi);
                    if (t >= par - 0.35f)
                    {
                        gGj[i] = 2; gKoha[i] = Time.time;
                        gurët[i].position = gVendi[i] + Vector3.up * 14f;
                        gurët[i].gameObject.SetActive(true);
                        gurët[i].GetComponent<Collider>().enabled = false;
                    }
                    break;
                case 2:
                    float k = Mathf.Clamp01(t / 0.35f);
                    gurët[i].position = gVendi[i] + Vector3.up * (0.6f + 13.4f * (1f - k * k));
                    if (k >= 1f)
                    {
                        gGj[i] = 3; gKoha[i] = Time.time;
                        gurët[i].GetComponent<Collider>().enabled = true;
                        hijet[i].gameObject.SetActive(false);
                        Luaj(klipRrezimi, 0.7f);
                        var gm = GameManager.Instance;
                        if (gm != null && gm.cam != null) gm.cam.Shake(0.15f);
                    }
                    break;
                case 3:
                    if (Vector3.Dot(gVendi[i] - player.transform.position, player.Forward) < -12f || t > 8f)
                    { gurët[i].gameObject.SetActive(false); gGj[i] = 0; }
                    break;
            }
        }
    }

    // ---------------- vala ----------------
    bool Vala_Nis()
    {
        float par = C.paralajmerimi, v = V;
        float d = v * (par + 0.3f);
        if (!ZgjimiNgjarjet.VendiILire(player, d - 4f, 8f, d - 3f, d + 3f)) return false;
        if (!ZgjimiNgjarjet.Rezervo(par + 1f)) return false;
        valaEUlet = Random.value < 0.5f;
        valaDrejtimi = player.Forward;
        valaVendi = player.transform.position + valaDrejtimi * d;
        valaVendi.y = player.GroundY;
        valaGj = 1; valaKoha = Time.time;
        var sp = TrackSpawner.Instance;
        float w = (sp != null ? sp.pathWidth : 6.6f) + 0.6f;
        vala.rotation = Quaternion.LookRotation(valaDrejtimi);
        vala.localScale = new Vector3(w, 0.05f, 0.6f);
        vala.position = valaVendi;
        vala.gameObject.SetActive(true);
        // pengesa vendoset menjëherë (lartësia përfundimtare), që Arta ta shohë dhe të reagojë me kohë
        var kt = valaKutia.transform;
        kt.rotation = vala.rotation;
        if (valaEUlet) { kt.position = valaVendi + Vector3.up * 0.42f; valaKutia.size = new Vector3(w - 0.6f, 0.8f, 0.5f); }
        else { kt.position = valaVendi + Vector3.up * 2.4f; valaKutia.size = new Vector3(w - 0.6f, 2.4f, 0.5f); }
        kt.gameObject.name = valaEUlet ? "Rrenja_ValaKulshedres" : "Porta_ValaKulshedres";   // autopiloti: kërce / rrëshqit
        kt.gameObject.SetActive(true);
        Luaj(klipVala, 1f);
        return true;
    }

    void Vala_Perditeso()
    {
        if (valaGj == 0) return;
        float t = Time.time - valaKoha, k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f));
        float vez = 1f + 0.06f * Mathf.Sin(Time.time * 30f);
        var sp = TrackSpawner.Instance;
        float w = (sp != null ? sp.pathWidth : 6.6f) + 0.6f;
        if (valaEUlet) { vala.localScale = new Vector3(w, Mathf.Max(0.05f, 0.85f * k) * vez, 0.6f); vala.position = valaVendi + Vector3.up * (vala.localScale.y * 0.5f); }
        else { vala.localScale = new Vector3(w, Mathf.Max(0.05f, 2.4f * k) * vez, 0.6f); vala.position = valaVendi + Vector3.up * (1.2f + 2.4f - vala.localScale.y * 0.5f); }
        if (Vector3.Dot(valaVendi - player.transform.position, valaDrejtimi) < -10f || t > 8f)
        {
            vala.gameObject.SetActive(false); valaKutia.gameObject.SetActive(false); valaGj = 0;
        }
    }

    // ---------------- HUD ----------------
    void OnGUI()
    {
        if (!On || Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (gm == null || !gm.HudVisible) return;
        float s = HudStili.Shkalla, W = Screen.width, H = Screen.height;
        if (stT == null)
        {
            stT = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            stV = new GUIStyle(stT) { fontStyle = FontStyle.BoldAndItalic };
        }
        if (aktiv && !player.IsDead)
        {
            float t = Time.time - nisja, mbetur = Mathf.Max(0f, C.bossKohezgjatja - t);
            var r = new Rect(W * 0.5f - 170 * s, 74 * s, 340 * s, 54 * s);
            HudStili.Panel(r);
            stT.fontSize = Mathf.RoundToInt(19 * s); stT.normal.textColor = new Color(1f, 0.45f, 0.3f);
            HudStili.Tekst(new Rect(r.x, r.y + 2 * s, r.width, 24 * s), "DRAGOI · " + Mathf.CeilToInt(mbetur) + " s", stT, s);
            // statujat: rrathë të mbushur për çdo statujë të rrëzuar
            int n = C.bossStatujat;
            for (int i = 0; i < n; i++)
            {
                var c = new Vector2(r.center.x + (i - (n - 1) * 0.5f) * 30 * s, r.y + 38 * s);
                HudStili.GuriRreth(c, 10 * s, i < rrezuar ? 1f : 0.45f);
                if (i < rrezuar) HudStili.Unaze(c, 10 * s, 3f * s, 1f, HudStili.Ari);
            }
            if (t < 4f)
            {
                stV.fontSize = Mathf.RoundToInt(22 * s); stV.normal.textColor = HudStili.Ari;
                HudStili.Tekst(new Rect(0, H * 0.5f, W, 34 * s), "Prek statujat e arta për ta rrëzuar!", stV, s, Mathf.Clamp01((4f - t) / 0.5f));
            }
            // paralajmërimi i valës: çfarë duhet bërë
            if (valaGj == 1 && Time.time - valaKoha < C.paralajmerimi + 0.3f)
            {
                stT.fontSize = Mathf.RoundToInt(30 * s); stT.normal.textColor = new Color(1f, 0.8f, 0.3f);
                HudStili.Tekst(new Rect(0, H * 0.3f, W, 40 * s), valaEUlet ? "KËRCE!" : "RRËSHQIT!", stT, s, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 10f)));
            }
        }
        float k = (Time.unscaledTime - mbaroi) / 3.5f;
        if (k >= 0f && k < 1f)
        {
            float a = Mathf.Clamp01(k / 0.08f) * (1f - Mathf.Clamp01((k - 0.75f) / 0.25f));
            stT.fontSize = Mathf.RoundToInt(44 * s); stT.normal.textColor = fitoi ? HudStili.Ari : new Color(1f, 0.6f, 0.45f);
            HudStili.Tekst(new Rect(0, H * 0.34f, W, 60 * s), fitoi ? "TEMPULLI QETËSOHET… PËR PAK" : "DRAGOI IKU…", stT, s, a);
            stV.fontSize = Mathf.RoundToInt(22 * s); stV.normal.textColor = Color.white;
            HudStili.Tekst(new Rect(0, H * 0.34f + 52 * s, W, 32 * s), fitoi ? "+" + shperblimi + " pikë · fuqia plot" : "do të kthehet më e fortë", stV, s, a);
        }
    }
}
