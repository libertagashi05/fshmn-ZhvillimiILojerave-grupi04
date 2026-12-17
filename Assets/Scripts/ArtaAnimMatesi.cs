using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// TESTI I ANIMACIONEVE ME MATJE (vetëm kur e nis Tempulli > Animacionet > Testi, ose "anim_bej.txt"):
//  - rrëshqitja e këmbëve: shpejtësia horizontale në botë e këmbës që shkel (ideali 0 m/s), sipas shpejtësisë së vrapit
//  - T-poza: të dy krahët horizontalë anash (Animator pa klip / gjendje bosh)
//  - koha në çdo gjendje
//  - pamje e çdo gjendjeje: kamera e lojës (majtas) + kamera anash Artës (djathtas) → <dosja>/<gjendja>.png
// Mbijeton rinisjet e testit (DontDestroyOnLoad); GameManager e krijon në Awake.
[DefaultExecutionOrder(2000)]   // pas Animator-it dhe Animation Rigging
public class ArtaAnimMatesi : MonoBehaviour
{
    static ArtaAnimMatesi inst;
    string dir;
    PlayerController player;
    Animator anim;
    Transform kL, kR, krahL, berrylL, krahR, berrylR;
    Transform kofshaL, gjuriL, kofshaR, gjuriR, doraL, doraR;
    Vector3 pL, pR;
    bool kaPara;
    Camera anash;
    RenderTexture rtAnash, rtLoja;
    readonly HashSet<string> pamjet = new HashSet<string>();
    readonly SortedDictionary<string, string> theksetSipasSkenes = new SortedDictionary<string, string>();   // ZGJIMI
    bool duke;
    float nisja, shkruar;
    // modi "demo": ngjarje të rralla me orar (pengim → shikim pas, rrokullisje, tri vdekjet) dhe litarë të shpeshtë
    bool demo;
    int vrapi;          // sa vrapime (rinisje) ka pasur testi
    float vrapiNisi;
    int hapiDemo;
    PlayerController playerVrapi;

    // [shpejtësia 10/14/18] → shuma e rrëshqitjes, numri i frame-ve me kontakt, frame-t në vrap
    readonly float[] rrSh = new float[3]; readonly int[] rrN = new int[3], vrapN = new int[3];
    readonly float[] mbrapa = new float[3], rsSh = new float[3];   // shpejtësia e këmbës mbrapa (ndaj trupit) dhe RunSpeed gjatë kontaktit
    Vector3 pRoot;
    readonly Dictionary<string, float> kohaGjendje = new Dictionary<string, float>();
    int tPoza, tPozaRadhazi, vdekje, frame;
    int rrokF, uljaF;
    string tPozaKu = "";

    static readonly string[] Gjendjet = { "Vrapi", "Kercimi_Ngritje", "Kercimi_Ajer", "Kercimi_Renie", "Ulja", "Ulja_Fort", "Rrokullisja",
        "Rreshqitja_Hyrje", "Rreshqitja", "Rreshqitja_Dalje", "Kthesa_Majtas", "Kthesa_Djathtas", "Litari", "Litari_Kapja", "Pengimi",
        "Vdekja", "Vdekja_Humnere", "Vdekja_Kapur", "Kercimi_Salto", "Renia_E_Gjate", "Vagoni", "Vagoni_Ulur", "Akulli" };

    public static void Sigurohu(string dosja)
    {
        if (inst != null) return;
        bool demo = PlayerPrefs.GetInt("TempulliAnimDemo", 0) == 1;
        var g = new GameObject("ArtaAnimMatesi");
        DontDestroyOnLoad(g);
        inst = g.AddComponent<ArtaAnimMatesi>();
        inst.dir = dosja;
        inst.nisja = Time.unscaledTime;
        inst.demo = demo;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Riniso() { inst = null; }

    static string Emri(Animator a)
    {
        var s = a.GetCurrentAnimatorStateInfo(0);
        foreach (var n in Gjendjet) if (s.IsName(n)) return n;
        return "?";
    }

    bool Gjej()
    {
        if (player != null && anim != null) return true;
        var gm = GameManager.Instance;
        if (gm == null || gm.player == null || gm.player.animator == null) return false;
        player = gm.player; anim = player.animator; kaPara = false;
        if (!anim.isHuman) return false;
        kL = anim.GetBoneTransform(HumanBodyBones.LeftFoot); kR = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        krahL = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); berrylL = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        krahR = anim.GetBoneTransform(HumanBodyBones.RightUpperArm); berrylR = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        kofshaL = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg); gjuriL = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        kofshaR = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg); gjuriR = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        doraL = anim.GetBoneTransform(HumanBodyBones.LeftHand); doraR = anim.GetBoneTransform(HumanBodyBones.RightHand);
        return true;
    }

    void LateUpdate()
    {
        if (!Gjej()) return;
        float dt = Time.deltaTime;
        if (dt > 0f && player.IsDead)
        {
            if (kaPara) vdekje++;
            kaPara = false;
            if (!anim.IsInTransition(0)) { string sv = Emri(anim); if (sv.StartsWith("Vdekja")) Pamja(sv, anim.GetCurrentAnimatorStateInfo(0).normalizedTime); }
            return;
        }
        if (dt <= 0f || GameManager.Instance == null || !GameManager.Instance.Playing) { kaPara = false; return; }
        Demo();
        frame++;
        string st = Emri(anim);
        bool kalim = anim.IsInTransition(0);
        kohaGjendje[st] = (kohaGjendje.TryGetValue(st, out var k) ? k : 0f) + dt;
        Transform root = player.transform;

        // rrëshqitja e këmbëve në vrap
        Vector3 a = kL.position, b = kR.position;
        if (kaPara && st == "Vrapi" && !kalim && player.IsGrounded)
        {
            int bi = player.Speed < 12f ? 0 : player.Speed < 16f ? 1 : 2;
            vrapN[bi]++;
            bool majtasPoshte = a.y < b.y;
            Vector3 p = majtasPoshte ? a : b, pp = majtasPoshte ? pL : pR;
            float h = p.y - root.position.y;
            if (h < 0.16f)
            {
                Vector3 v = (p - pp) / dt; v.y = 0f;
                rrSh[bi] += v.magnitude; rrN[bi]++;
                Vector3 vRel = v - (root.position - pRoot) / dt;
                mbrapa[bi] += -Vector3.Dot(vRel, root.forward); rsSh[bi] += anim.GetFloat("RunSpeed");
            }
        }
        pL = a; pR = b; kaPara = true; pRoot = root.position;

        // T-poza: të dy krahët horizontalë dhe anash
        Vector3 dL = (berrylL.position - krahL.position).normalized, dR = (berrylR.position - krahR.position).normalized;
        bool tp = Mathf.Abs(dL.y) < 0.25f && Mathf.Abs(dR.y) < 0.25f && Mathf.Abs(Vector3.Dot(dL, root.right)) > 0.9f && Mathf.Abs(Vector3.Dot(dR, root.right)) > 0.9f;
        // T-poza e vërtetë: edhe bërrylat dhe gjunjët krejt të drejtë (ulja me krahë të hapur s'është T-pozë)
        tp = tp && Drejt(krahL, berrylL, doraL) && Drejt(krahR, berrylR, doraR) && Drejt(kofshaL, gjuriL, kL) && Drejt(kofshaR, gjuriR, kR);
        tPozaRadhazi = tp ? tPozaRadhazi + 1 : 0;
        if (tPozaRadhazi >= 3) { tPoza++; if (tPozaKu.Length < 300) tPozaKu += st + (kalim ? "(kalim)" : "") + " "; Pamja("TPOZA", -1f); }

        // pamjet e gjendjeve (një për gjendje; vrapi në çdo shpejtësi)
        if (!kalim)
        {
            float nt = anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
            string emri = st == "Vrapi" ? "Vrapi_" + Mathf.RoundToInt(player.Speed) : st;
            if (player.OnZipline) emri = "Litari";
            Pamja(emri, nt);
        }
        // efektet e shtresave aditive (pamje e veçantë, kur janë në kulm)
        if (Mathf.Abs(player.Anash) > 0.8f) Pamja("Korsia_" + (player.Anash > 0 ? "djathtas" : "majtas"), -1f);
        if (player.ShikimPrapa > 0.9f) Pamja("Shikimi_Prapa", -1f);
        if (player.Rrokulliset) { rrokF++; if (rrokF >= 9) Pamja("Rrokullisja", -1f); } else rrokF = 0;
        if (anim.layerCount > 1 && anim.GetCurrentAnimatorStateInfo(1).IsName("Ulja_Fort") && anim.GetFloat("UljaForca") > 0.4f) { uljaF++; if (uljaF >= 5) Pamja("Ulja_Fort", -1f); } else uljaF = 0;
        // ZGJIMI: shiritat e theksit të pengesave, një herë për çdo botë (sa janë, me çfarë shader-i dhe ngjyre)
        string skena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (frame % 120 == 0 && !theksetSipasSkenes.ContainsKey(skena))
        {
            int nTh = 0; string thInfo = "";
            foreach (var mr in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (mr.name == "Theksi" && mr.sharedMaterial != null)
                {
                    nTh++;
                    if (thInfo == "") thInfo = mr.sharedMaterial.shader.name + " " + (mr.sharedMaterial.HasProperty("_EmissionColor") ? mr.sharedMaterial.GetColor("_EmissionColor").ToString() : "");
                }
            theksetSipasSkenes[skena] = nTh + " shirita, " + thInfo;
        }
        // ZGJIMI: pamje kur një pengesë është 12-25 m dhe 25-45 m përpara (theksi i pengesave në secilën botë)
        if (frame % 10 == 0 && Physics.BoxCast(root.position + Vector3.up, new Vector3(2.5f, 0.9f, 0.1f), player.Forward, out var ph,
                Quaternion.LookRotation(player.Forward), 45f, ~0, QueryTriggerInteraction.Ignore)
            && ph.distance > 12f && ph.collider.GetComponentInParent<Obstacle>() != null && !ph.collider.name.StartsWith("Muri"))
            Pamja((ph.distance > 25f ? "Pengesa_" : "Pengesa_afer_") + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, -1f);
        if (Time.unscaledTime - shkruar > 5f) Shkruaj();
    }

    static bool Drejt(Transform a, Transform b, Transform c) => Vector3.Angle(b.position - a.position, c.position - b.position) < 12f;

    void Demo()
    {
        if (!demo) return;
        TrackSpawner.TestLitari = true;
        if (playerVrapi != player) { playerVrapi = player; vrapi++; vrapiNisi = Time.time; hapiDemo = 0; }
        float t = Time.time - vrapiNisi;
        // vrapi 1: pengim (shikimi pas) te 12 s, rrokullisje te 20 s, vdekje në humnerë te 70 s (pas litarëve);
        // vrapi 2: rojtari e kap te 10 s; vrapi 3: përplasje me pengesë te 10 s
        string[] orari = vrapi == 1 ? new[] { "12:pengim", "20:rrokullisje", "70:humnere" } : vrapi == 2 ? new[] { "10:rojtari" } : vrapi == 3 ? new[] { "10:pengese" } : new string[0];
        if (hapiDemo >= orari.Length) return;
        var p = orari[hapiDemo].Split(':');
        if (t < float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture)) return;
        hapiDemo++;
        player.TestoNgjarjen(p[1]);
    }

    // nt: koha e normalizuar e gjendjes; pamja merret në mes të saj (0.3-0.6), ose menjëherë (nt < 0)
    void Pamja(string emri, float nt)
    {
        if (duke || pamjet.Contains(emri) || string.IsNullOrEmpty(dir)) return;
        float f = nt < 0f ? 0.45f : nt % 1f;
        if (nt >= 0f && (f < 0.3f || f > 0.6f) && !emri.StartsWith("Vdekja")) return;
        pamjet.Add(emri);
        StartCoroutine(Kap(emri));
    }

    IEnumerator Kap(string emri)
    {
        duke = true;
        const int W = 640, H = 400;
        if (anash == null)
        {
            var g = new GameObject("Kamera_Anash");
            g.transform.SetParent(transform, false);
            anash = g.AddComponent<Camera>();
            anash.enabled = false; anash.fieldOfView = 40f; anash.nearClipPlane = 0.1f;
            rtAnash = new RenderTexture(W, H, 24); rtLoja = new RenderTexture(W, H, 0);
            anash.targetTexture = rtAnash;
        }
        // kamera anash (djathtas i Artës), në lartësinë e belit
        Transform r = player.transform;
        Vector3 qendra = r.position + Vector3.up * 1.0f;
        anash.transform.position = qendra + r.forward * 3.4f + r.right * 1.7f + Vector3.up * 0.35f;   // 3/4 përpara, brenda shtegut
        anash.transform.rotation = Quaternion.LookRotation(qendra - anash.transform.position);
        anash.enabled = true;
        yield return new WaitForEndOfFrame();
        var loja = ScreenCapture.CaptureScreenshotAsTexture();
        anash.enabled = false;
        Graphics.Blit(loja, rtLoja);
        Destroy(loja);
        var dal = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
        var prev = RenderTexture.active;
        RenderTexture.active = rtLoja; dal.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        RenderTexture.active = rtAnash; dal.ReadPixels(new Rect(0, 0, W, H), W, 0);
        RenderTexture.active = prev;
        dal.Apply();
        try { System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, emri + ".png"), dal.EncodeToPNG()); } catch { }
        Destroy(dal);
        duke = false;
    }

    void Shkruaj()
    {
        shkruar = Time.unscaledTime;
        var sb = new StringBuilder();
        sb.AppendLine("koha " + (Time.unscaledTime - nisja).ToString("0") + " s, frame " + frame + ", vdekje " + vdekje);
        string[] v = { "10", "14", "18" };
        for (int i = 0; i < 3; i++)
            sb.AppendLine("rrëshqitja e këmbës në vrap @" + v[i] + " m/s: " + (rrN[i] > 0 ? (rrSh[i] / rrN[i]).ToString("0.00") + " m/s" : "-")
                + " (kontakt " + rrN[i] + " nga " + vrapN[i] + " frame)"
                + (rrN[i] > 0 ? ", këmba mbrapa " + (mbrapa[i] / rrN[i]).ToString("0.00") + " m/s me RunSpeed " + (rsSh[i] / rrN[i]).ToString("0.00")
                   + " → RunSpeed pa rrëshqitje ≈ " + (rsSh[i] / rrN[i] * float.Parse(v[i]) / Mathf.Max(0.1f, mbrapa[i] / rrN[i])).ToString("0.00") : ""));
        sb.AppendLine("T-poza: " + tPoza + " frame" + (tPoza > 0 ? " te " + tPozaKu : ""));
        sb.AppendLine("kombo: AFËR " + Kombo.NrAfer + ", shumëzuesi max x" + Kombo.MaxShumezuesi + ", bonusi i fundit " + Kombo.PiketBonus);   // ZGJIMI
        sb.AppendLine("zgjimi: shkalla max " + TempulliZgjohet.MaxShkalla + ", statuja " + ZgjimiNgjarjet.NrStatuja + ", shembje urash " + ZgjimiNgjarjet.NrShembje
            + ", Kulshedra shfaqje " + Kulshedra.NrShfaqje + " zjarre " + Kulshedra.NrZjarre
            + ", sekrete " + Degezimet.NrSekrete + ", mbushje rreziku " + Degezimet.NrMbushje
            + ", boss " + Boss.NrBoss + " (fitore " + Boss.NrFitore + ", statuja " + Boss.NrStatujaRrezuar + ", sulme " + Boss.NrSulme + ")"
            + ", harku: copa " + HarkuDiellit.NrCopa + " gjuajtje " + HarkuDiellit.NrGjuajtje + " goditje " + HarkuDiellit.NrGoditje
            + ", tutoriali hapa " + Tutoriali.NrHapa
            + " | refuzime (lojtari/kthesa/litari/dyshemeja/pengesa): " + string.Join("/", ZgjimiNgjarjet.Refuzime));   // ZGJIMI
        foreach (var kv in theksetSipasSkenes) sb.AppendLine("theksi i pengesave (" + kv.Key + "): " + kv.Value);   // ZGJIMI
        sb.Append("koha në gjendje:");
        foreach (var kv in kohaGjendje) sb.Append(" " + kv.Key + " " + kv.Value.ToString("0.0") + "s");
        sb.AppendLine();
        sb.AppendLine("pamjet: " + string.Join(", ", pamjet));
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "matjet.txt"), sb.ToString()); } catch { }
    }

    void OnApplicationQuit() { if (player != null) Shkruaj(); }
    void OnDestroy() { if (rtAnash) rtAnash.Release(); if (rtLoja) rtLoja.Release(); }
}
