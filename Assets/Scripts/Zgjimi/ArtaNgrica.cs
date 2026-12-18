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
        if (player.sparkle != null)
        {
            kristalet = Instantiate(player.sparkle);
            var main = kristalet.main; main.simulationSpace = ParticleSystemSimulationSpace.World;
        }
        Shperthim(60);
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
