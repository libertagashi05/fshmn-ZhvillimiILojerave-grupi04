using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Tempulli i Humbur - "Arta e Ngricës": në botët e borës (Mali i akullit, Pylli i dimrit) Arta shndërrohet
// (pjesë e çelësit "Identiteti i ri"): flokë të bardha si bora, lëkurë e zbehtë e ftohtë, rroba të bardha-blu me pak shkëlqim
// dhe gjurmë kristalesh akulli pas saj. Teksturat e Artës kopjohen në kohë loje (bardhë + ngjyrë e ftohtë, alfa ruhet),
// materialet origjinale nuk preken. Në hyrje të botës: blic i bardhë dhe teksti "ARTA E NGRICËS!".
public class ArtaNgrica : MonoBehaviour
{
    public PlayerController player;
    static readonly Dictionary<(Texture, int), Texture2D> kesh = new Dictionary<(Texture, int), Texture2D>();

    public static bool NeKeteBote
    {
        get
        {
            if (!Identiteti.On) return false;
            string s = SceneManager.GetActiveScene().name;
            return s == "Bota_Akulli" || s == "Bota_Dimri";
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => { if (NeKeteBote) p.gameObject.AddComponent<ArtaNgrica>().player = p; };
    }

    float nisja, gjurmaTjeter;
    ParticleSystem kristalet;
    GUIStyle st;

    void Start()
    {
        nisja = Time.unscaledTime;
        useGUILayout = false;
        if (player == null || player.animator == null) return;
        foreach (var r in player.animator.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.materials;   // kopje vetëm për këtë skenë
            for (int i = 0; i < mats.Length; i++) Ngrij(mats[i]);
            r.materials = mats;
        }
        Vish();
        if (player.sparkle != null)
        {
            kristalet = Instantiate(player.sparkle);
            var main = kristalet.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
        }
        Shperthim(60);
    }

    // ---------------- rrobat e dimrit ----------------
    // Pjesë të thjeshta (cilindra, sfera) të lidhura me kockat (Humanoid): secila ndjek kockën e vet, ndaj lëviz me animacionin.
    // Përmasat sipas gjerësisë së supeve të Artës. Pallto e bardhë me buzë gëzofi, pantallona blu të çelëta, shall,
    // kapelë leshi me xhufkë dhe dorashka.
    Material mPallto, mGezof, mPantallona, mShall;
    float shk = 1f;
    Vector3 djathtas, lart, perpara;

    void Vish()
    {
        var a = player.animator;
        if (a == null || !a.isHuman) return;
        Transform B(HumanBodyBones b) => a.GetBoneTransform(b);
        var supL = B(HumanBodyBones.LeftUpperArm); var supD = B(HumanBodyBones.RightUpperArm);
        var ijet = B(HumanBodyBones.Hips); var shpina = B(HumanBodyBones.Spine); var gjoksi = B(HumanBodyBones.Chest);
        var gjoksi2 = B(HumanBodyBones.UpperChest); var qafa = B(HumanBodyBones.Neck); var koka = B(HumanBodyBones.Head);
        if (supL == null || supD == null || ijet == null || shpina == null || koka == null) return;
        var bazaMat = PlayerMaterial();
        mPallto = Mat(bazaMat, new Color(0.93f, 0.96f, 1f), 0.25f);
        mGezof = Mat(bazaMat, new Color(1f, 1f, 1f), 0.05f);
        mPantallona = Mat(bazaMat, new Color(0.62f, 0.74f, 0.9f), 0.2f);
        mShall = Mat(bazaMat, new Color(0.38f, 0.66f, 0.95f), 0.15f);

        djathtas = (supD.position - supL.position).normalized;
        lart = ((qafa != null ? qafa.position : koka.position) - ijet.position).normalized;
        perpara = Vector3.Cross(djathtas, lart).normalized;
        shk = Vector3.Distance(supL.position, supD.position) / 0.3f;

        // trupi i palltos
        var siper = gjoksi2 != null ? gjoksi2 : gjoksi;
        Segment(ijet, ijet.position - lart * 0.3f * shk, ijet.position, 0.21f, 0.16f, mPallto, 0f);          // fundi i palltos (mbi kofshë)
        Segment(ijet, ijet.position, shpina.position, 0.19f, 0.14f, mPallto);
        if (gjoksi != null) Segment(shpina, shpina.position, gjoksi.position, 0.19f, 0.17f, mPallto);
        if (siper != null && qafa != null) Segment(siper, siper.position, qafa.position, 0.21f, 0.2f, mPallto);   // më e thellë: gjoksi s'del jashtë
        if (gjoksi != null) Segment(gjoksi, gjoksi.position - lart * 0.02f * shk, siper != null ? siper.position : gjoksi.position + lart * 0.12f * shk, 0.2f, 0.2f, mPallto);
        Unaze(ijet, ijet.position - lart * 0.3f * shk, lart, 0.22f, 0.17f, 0.05f, mGezof);                    // gëzof poshtë
        foreach (var s in new[] { supL, supD }) Sfere(s, s.position, 0.1f, mPallto);                          // supet
        // krahët
        Krahu(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand));
        Krahu(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand));
        // këmbët
        Kemba(B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.LeftLowerLeg), B(HumanBodyBones.LeftFoot));
        Kemba(B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.RightLowerLeg), B(HumanBodyBones.RightFoot));
        // shalli
        if (qafa != null)
        {
            Vector3 dq = (koka.position - qafa.position).normalized;
            Unaze(qafa, qafa.position + dq * 0.02f * shk, dq, 0.095f, 0.09f, 0.1f, mShall);
            if (gjoksi != null)
            {
                var bishti = Pjese(PrimitiveType.Cube, gjoksi, mShall);
                bishti.position = qafa.position + perpara * 0.12f * shk + djathtas * 0.05f * shk - lart * 0.14f * shk;
                bishti.rotation = Quaternion.LookRotation(perpara, lart);
                bishti.localScale = Vector3.one; bishti.SetParent(null, true);
                bishti.localScale = new Vector3(0.07f, 0.3f, 0.025f) * shk; bishti.SetParent(gjoksi, true);
            }
        }
        // kapela e leshit me buzë gëzofi dhe xhufkë
        Vector3 k0 = koka.position + lart * 0.17f * shk;   // mbi ballë, sytë mbeten të dukshëm
        var kapela = Sfere(koka, k0, 0.115f, mShall);
        kapela.localScale = Vector3.Scale(kapela.localScale, new Vector3(1.05f, 0.85f, 1.1f));
        Unaze(koka, koka.position + lart * 0.13f * shk, lart, 0.118f, 0.125f, 0.045f, mGezof);
        Sfere(koka, koka.position + lart * 0.28f * shk, 0.045f, mGezof);
    }

    void Krahu(Transform sup, Transform berryl, Transform dora)
    {
        if (sup == null || berryl == null || dora == null) return;
        Segment(sup, sup.position, berryl.position, 0.075f, 0.075f, mPallto);
        Segment(berryl, berryl.position, dora.position, 0.065f, 0.065f, mPallto);
        Vector3 d = (dora.position - berryl.position).normalized;
        Unaze(berryl, dora.position - d * 0.02f * shk, d, 0.07f, 0.07f, 0.05f, mGezof);                       // gëzof te kyçi
        Sfere(dora, dora.position + d * 0.06f * shk, 0.055f, mShall);                                         // dorashka
    }

    void Kemba(Transform kofsha, Transform gjuri, Transform kemba)
    {
        if (kofsha == null || gjuri == null || kemba == null) return;
        Segment(kofsha, kofsha.position, gjuri.position, 0.105f, 0.105f, mPantallona);
        Segment(gjuri, gjuri.position, kemba.position, 0.08f, 0.08f, mPantallona);
        Vector3 d = (kemba.position - gjuri.position).normalized;
        Unaze(gjuri, kemba.position - d * 0.06f * shk, d, 0.095f, 0.095f, 0.07f, mGezof);                    // gëzof mbi këpucë
    }

    // cilindër nga p0 te p1 (prind: kocka), me seksion eliptik rx (majtas-djathtas) × rz (para-pas)
    Transform Segment(Transform kocka, Vector3 p0, Vector3 p1, float rx, float rz, Material m, float zgjatja = 0.04f)
    {
        Vector3 d = p1 - p0; float l = d.magnitude;
        if (l < 1e-4f) return null;
        d /= l;
        var t = Pjese(PrimitiveType.Cylinder, null, m);
        Vector3 f = Vector3.Cross(djathtas, d); if (f.sqrMagnitude < 1e-4f) f = perpara;
        t.position = (p0 + p1) * 0.5f;
        t.rotation = Quaternion.LookRotation(f.normalized, d);
        t.localScale = new Vector3(rx * 2f * shk, l * 0.5f + zgjatja * shk, rz * 2f * shk);
        t.SetParent(kocka, true);
        return t;
    }

    Transform Unaze(Transform kocka, Vector3 qendra, Vector3 boshti, float rx, float rz, float h, Material m)
    {
        var t = Pjese(PrimitiveType.Cylinder, null, m);
        Vector3 f = Vector3.Cross(djathtas, boshti); if (f.sqrMagnitude < 1e-4f) f = perpara;
        t.position = qendra;
        t.rotation = Quaternion.LookRotation(f.normalized, boshti);
        t.localScale = new Vector3(rx * 2f * shk, h * 0.5f * shk, rz * 2f * shk);
        t.SetParent(kocka, true);
        return t;
    }

    Transform Sfere(Transform kocka, Vector3 qendra, float r, Material m)
    {
        var t = Pjese(PrimitiveType.Sphere, null, m);
        t.position = qendra; t.rotation = Quaternion.LookRotation(perpara, lart);
        t.localScale = Vector3.one * r * 2f * shk;
        t.SetParent(kocka, true);
        return t;
    }

    static Transform Pjese(PrimitiveType lloji, Transform prind, Material m)
    {
        var g = GameObject.CreatePrimitive(lloji);
        g.name = "Ngrica_" + lloji;
        Destroy(g.GetComponent<Collider>());
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        if (prind != null) g.transform.SetParent(prind, false);
        return g.transform;
    }

    Material PlayerMaterial()
    {
        foreach (var r in player.animator.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor")) return r.sharedMaterial;
        return null;
    }

    static Material Mat(Material baza, Color c, float lemimi)
    {
        var m = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Ngrica_Rroba";
        foreach (var tex in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_OcclusionMap" })
            if (m.HasProperty(tex)) m.SetTexture(tex, null);
        m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_OCCLUSIONMAP"); m.DisableKeyword("_EMISSION");
        m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 1f);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 0f);
        m.SetOverrideTag("RenderType", "Opaque"); m.renderQueue = 2000;
        if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lemimi);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return m;
    }

    // sa e bardhë bëhet pjesa (0 = si ishte, 1 = krejt e bardhë) dhe ngjyra e ftohtë
    static void Ngrij(Material m)
    {
        if (m == null) return;
        string n = m.name;
        float k; Color ng; Color em = Color.black;
        if (n.Contains("Flok") || n.Contains("Vetull")) { k = 0.92f; ng = new Color(0.95f, 0.97f, 1f); }          // flokë të bardha si bora
        else if (n.Contains("Qerpik")) { k = 0.7f; ng = new Color(0.85f, 0.9f, 1f); }
        else if (n.Contains("Syt")) { k = 0.25f; ng = new Color(0.7f, 0.88f, 1f); }                               // sy të kaltër të ftohtë
        else if (n.Contains("Trup") || n.Contains("Kok") || n.Contains("Krah") || n.Contains("Thonj")) { k = 0.45f; ng = new Color(0.9f, 0.95f, 1.05f); }   // lëkurë e zbehtë
        else { k = 0.7f; ng = new Color(0.86f, 0.93f, 1.05f); em = new Color(0.04f, 0.07f, 0.11f); }             // rrobat: bardhë-blu me pak dritë
        var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
        if (tex != null)
        {
            var e = Perpuno(tex, k);
            if (e != null) m.SetTexture("_BaseMap", e);
        }
        if (m.HasProperty("_BaseColor"))
        {
            Color b = m.GetColor("_BaseColor");
            m.SetColor("_BaseColor", new Color(Mathf.Lerp(b.r, 1f, k) * ng.r, Mathf.Lerp(b.g, 1f, k) * ng.g, Mathf.Lerp(b.b, 1f, k) * ng.b, b.a));
        }
        if (em != Color.black && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", em);
        }
    }

    // kopje e teksturës: ndriçimi ruhet si detaj, ngjyra shkon drejt të bardhës; alfa (flokët) ruhet
    static Texture2D Perpuno(Texture src, float k)
    {
        int kk = Mathf.RoundToInt(k * 100f);
        if (kesh.TryGetValue((src, kk), out var gati) && gati != null) return gati;
        int w = Mathf.Max(4, Mathf.Min(1024, src.width)), h = Mathf.Max(4, Mathf.Min(1024, src.height));
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var para = RenderTexture.active;
        Texture2D t;
        try
        {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = src.name + "_Ngrica", wrapMode = src.wrapMode };
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        }
        finally { RenderTexture.active = para; RenderTexture.ReleaseTemporary(rt); }
        var px = t.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            float l = (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
            float d = Mathf.Lerp(l, 0.78f + 0.22f * l, k);          // detaji mbetet, por gjithçka zbardhet
            byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(d * 255f), 0, 255);
            px[i] = new Color32((byte)Mathf.Lerp(c.r, v, k), (byte)Mathf.Lerp(c.g, v, k), (byte)Mathf.Lerp(c.b, v, k), c.a);
        }
        t.SetPixels32(px);
        t.Apply(true, true);
        kesh[(src, kk)] = t;
        return t;
    }

    void Update()
    {
        if (player == null || kristalet == null || player.IsDead) return;
        if (Time.time < gjurmaTjeter) return;
        gjurmaTjeter = Time.time + 0.06f;
        // gjurmë kristalesh akulli te këmbët
        kristalet.transform.position = player.transform.position + Vector3.up * 0.15f;
        var ep = new ParticleSystem.EmitParams { startColor = new Color(0.85f, 0.95f, 1f), startSize = Random.Range(0.06f, 0.14f), startLifetime = 0.8f };
        ep.velocity = Vector3.up * Random.Range(0.3f, 1f) + Random.insideUnitSphere * 0.4f;
        kristalet.Emit(ep, 1);
    }

    void Shperthim(int n)
    {
        if (kristalet == null || player == null) return;
        kristalet.transform.position = player.transform.position + Vector3.up * 1.1f;
        var ep = new ParticleSystem.EmitParams { startColor = new Color(0.9f, 0.97f, 1f) };
        for (int i = 0; i < n; i++)
        {
            ep.velocity = Random.onUnitSphere * Random.Range(2f, 5f);
            ep.startSize = Random.Range(0.08f, 0.25f);
            ep.startLifetime = Random.Range(0.5f, 1.1f);
            kristalet.Emit(ep, 1);
        }
    }

    // blic i bardhë dhe teksti në hyrje të botës
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        float t = Time.unscaledTime - nisja;
        if (t > 3.2f) return;
        float W = Screen.width, H = Screen.height, s = HudStili.Shkalla;
        if (t < 0.6f)
        {
            var c = GUI.color; GUI.color = new Color(0.9f, 0.96f, 1f, (0.6f - t) / 0.6f * 0.7f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = c;
        }
        if (st == null) st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
        st.fontSize = Mathf.RoundToInt(44 * s);
        st.normal.textColor = new Color(0.82f, 0.94f, 1f);
        float a = Mathf.Clamp01(t * 3f) * Mathf.Clamp01((3.2f - t) * 2f);
        HudStili.Tekst(new Rect(0, H * 0.22f, W, 60 * s), "ARTA E NGRICËS!", st, s, a);
    }
}
