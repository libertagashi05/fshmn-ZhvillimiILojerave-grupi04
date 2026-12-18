using UnityEngine;

// Tempulli i Humbur - Qentë endacakë të Prishtinës në vend të rojtarit prej guri (çelësi "Qentë endacakë").
// Chaser.cs ndërton këtu tre qen low-poly (forma të thjeshta, pa skedarë) dhe i animon me galop; ndjekja mbetet e njëjta
// (afrohen pas pengimit, kapin pas dy pengimesh). Qentë lehin kur Arta pengohet dhe herë pas here kur janë afër.
// Qentë nuk lëndohen kurrë në lojë.
public class Qente
{
    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Qente);
    // BOTËT: qentë ndjekin vetëm në Prishtinë; tempulli ka rojtarin prej guri
    public static bool NeKeteBote => On && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Bota_Prishtina";

    class Qen
    {
        public Transform rrenja, trupi, koka, bishti;
        public Transform[] kembet = new Transform[4];   // para majtas, para djathtas, prapa majtas, prapa djathtas
        public Vector3 vendi;
        public float faza;
    }

    readonly Qen[] qente = new Qen[3];
    AudioSource zeri;
    static AudioClip klipLeh;
    float lehjaTjeter;

    static readonly Color[] Ngjyrat = { new Color(0.47f, 0.31f, 0.18f), new Color(0.8f, 0.68f, 0.5f), new Color(0.14f, 0.13f, 0.12f) };
    static readonly Vector3[] Vendet = { new Vector3(0f, 0f, 0f), new Vector3(-0.95f, 0f, -1.2f), new Vector3(0.95f, 0f, -1.8f) };

    public static Qente Nderto(Transform prind, Material baza)
    {
        var q = new Qente();
        // Chaser e zvogëlon rrënjën me 0.7: këtu punojmë në metra të vërtetë
        var mbajtesi = new GameObject("Qente").transform;
        mbajtesi.SetParent(prind, false);
        mbajtesi.localScale = Vector3.one / Mathf.Max(0.01f, prind.localScale.x);
        var zeze = Mat(baza, new Color(0.05f, 0.05f, 0.05f), "Qen_ZiHunda");
        for (int i = 0; i < 3; i++)
        {
            var m = Mat(baza, Ngjyrat[i], "Qen_" + i);
            var mErret = Mat(baza, Ngjyrat[i] * 0.7f, "Qen_Errët_" + i);
            q.qente[i] = NdertoQen(mbajtesi, Vendet[i], m, mErret, zeze, i == 1 ? 0.9f : 1f);
            q.qente[i].faza = i * 1.7f;
        }
        q.zeri = prind.gameObject.AddComponent<AudioSource>();
        q.zeri.playOnAwake = false; q.zeri.spatialBlend = 0f;
        if (klipLeh == null) klipLeh = Lehja();
        q.lehjaTjeter = Time.time + Random.Range(3f, 6f);
        return q;
    }

    static Qen NdertoQen(Transform prind, Vector3 vendi, Material m, Material mErret, Material zeze, float madhesia)
    {
        var q = new Qen { vendi = vendi };
        q.rrenja = new GameObject("Qeni").transform;
        q.rrenja.SetParent(prind, false);
        q.rrenja.localPosition = vendi;
        q.rrenja.localScale = Vector3.one * madhesia;
        q.trupi = new GameObject("Trupi").transform;
        q.trupi.SetParent(q.rrenja, false);
        Pjese(q.trupi, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(0.32f, 0.28f, 0.8f), m);
        Pjese(q.trupi, PrimitiveType.Cube, new Vector3(0f, 0.6f, 0.28f), new Vector3(0.35f, 0.33f, 0.3f), m);           // gjoksi
        q.koka = new GameObject("Koka").transform;
        q.koka.SetParent(q.trupi, false);
        q.koka.localPosition = new Vector3(0f, 0.8f, 0.48f);
        Pjese(q.koka, PrimitiveType.Cube, Vector3.zero, new Vector3(0.26f, 0.24f, 0.28f), m);
        Pjese(q.koka, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.2f), new Vector3(0.15f, 0.13f, 0.2f), mErret);      // hunda
        Pjese(q.koka, PrimitiveType.Cube, new Vector3(0f, -0.01f, 0.31f), new Vector3(0.07f, 0.05f, 0.03f), zeze);       // maja e hundës
        for (int s = -1; s <= 1; s += 2)
        {
            Pjese(q.koka, PrimitiveType.Cube, new Vector3(s * 0.08f, 0.16f, -0.04f), new Vector3(0.07f, 0.13f, 0.05f), mErret).localRotation = Quaternion.Euler(-10f, 0f, s * 15f);   // veshët
            Pjese(q.koka, PrimitiveType.Cube, new Vector3(s * 0.07f, 0.04f, 0.14f), new Vector3(0.04f, 0.04f, 0.02f), zeze);   // sytë
        }
        Pjese(q.trupi, PrimitiveType.Cube, new Vector3(0f, 0.68f, 0.36f), new Vector3(0.18f, 0.2f, 0.18f), m).localRotation = Quaternion.Euler(-30f, 0f, 0f);   // qafa
        q.bishti = new GameObject("Bishti").transform;
        q.bishti.SetParent(q.trupi, false);
        q.bishti.localPosition = new Vector3(0f, 0.66f, -0.4f);
        Pjese(q.bishti, PrimitiveType.Cube, new Vector3(0f, 0.08f, -0.14f), new Vector3(0.06f, 0.06f, 0.32f), m).localRotation = Quaternion.Euler(-35f, 0f, 0f);
        for (int k = 0; k < 4; k++)
        {
            float x = (k % 2 == 0 ? -1f : 1f) * 0.11f, z = k < 2 ? 0.28f : -0.3f;
            var p = new GameObject("Kemba").transform;
            p.SetParent(q.trupi, false);
            p.localPosition = new Vector3(x, 0.48f, z);
            Pjese(p, PrimitiveType.Cube, new Vector3(0f, -0.23f, 0f), new Vector3(0.08f, 0.46f, 0.09f), k < 2 ? m : mErret);
            q.kembet[k] = p;
        }
        return q;
    }

    // galopi: këmbët e përparme dhe të pasme me fazë të kundërt, trupi lëkundet, bishti tundet
    public void Animo(float t, bool kapi, Transform rrenja, float dt)
    {
        for (int i = 0; i < qente.Length; i++)
        {
            var q = qente[i];
            if (q == null) continue;
            float f = t * 1.15f + q.faza;
            float galop = kapi ? 0.25f : 1f;
            float para = Mathf.Sin(f) * 45f * galop, prapa = Mathf.Sin(f + Mathf.PI) * 45f * galop;
            q.kembet[0].localRotation = Quaternion.Euler(para, 0, 0);
            q.kembet[1].localRotation = Quaternion.Euler(Mathf.Sin(f + 0.35f) * 45f * galop, 0, 0);
            q.kembet[2].localRotation = Quaternion.Euler(prapa, 0, 0);
            q.kembet[3].localRotation = Quaternion.Euler(Mathf.Sin(f + Mathf.PI + 0.35f) * 45f * galop, 0, 0);
            q.trupi.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(f)) * 0.09f * galop, 0f);
            q.trupi.localRotation = Quaternion.Euler(Mathf.Sin(f * 2f) * 4f * galop, 0f, 0f);
            q.koka.localRotation = Quaternion.Euler(Mathf.Sin(f * 2f + 0.6f) * 6f - (kapi ? 15f : 0f), 0f, 0f);
            q.bishti.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * (kapi ? 22f : 12f) + q.faza) * 35f, 0f);
            // lëkundje e lehtë anash, secili qen më vete
            q.rrenja.localPosition = q.vendi + new Vector3(Mathf.Sin(Time.time * 0.9f + q.faza) * 0.25f, 0f, Mathf.Sin(Time.time * 0.6f + q.faza) * 0.3f);
        }
    }

    // lehja: kur Arta pengohet dhe herë pas here kur qentë janë afër
    public void Leh(float vol = 1f)
    {
        if (zeri == null || klipLeh == null || SoundFX.Muted) return;
        zeri.pitch = Random.Range(0.85f, 1.2f);
        zeri.PlayOneShot(klipLeh, vol);
        lehjaTjeter = Time.time + Random.Range(2.5f, 5f);
    }

    public void LehNdonjehere(float gap, bool luan)
    {
        if (luan && gap < 10f && Time.time >= lehjaTjeter) Leh(0.55f);
    }

    // dy lehje të shkurtra "ham-ham" (zhurmë + ton që bie), të krijuara me kod
    static AudioClip Lehja()
    {
        var r = new System.Random(11);
        float lp = 0f;
        return ZgjimiZerat.Krijo("lehja", 0.5f, t =>
        {
            float tt = t < 0.22f ? t : t - 0.26f;
            if (tt < 0f) return 0f;
            float env = ZgjimiZerat.Env(tt, 0.008f, 0.14f);
            float f0 = Mathf.Lerp(520f, 300f, Mathf.Clamp01(tt / 0.15f));
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.35f;
            float ton = ZgjimiZerat.Sin(f0, tt) * 0.6f + ZgjimiZerat.Sin(f0 * 2f, tt) * 0.25f;
            return (ton + lp * 0.5f) * env * 0.9f;
        });
    }

    static Material Mat(Material baza, Color c, string emri)
    {
        var m = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = emri;
        foreach (var tex in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_OcclusionMap" })
            if (m.HasProperty(tex)) m.SetTexture(tex, null);
        m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        return m;
    }

    static Transform Pjese(Transform prind, PrimitiveType lloji, Vector3 poz, Vector3 shk, Material m)
    {
        var g = GameObject.CreatePrimitive(lloji);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(prind, false);
        g.transform.localPosition = poz; g.transform.localScale = shk;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }
}
