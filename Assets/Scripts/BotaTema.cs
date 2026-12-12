using UnityEngine;

public enum LlojiUjit { Uje, Akull, Lave }
public enum LlojiGrimcave { Asnje, Xixellonja, Bore, Shkendija }

// Tema e një bote: mjegulla, ambienti, qielli, dielli/hëna, efektet e kamerës, ngjyrat e materialeve dhe grimcat.
// E përdorin të dy: Editor-i (TempulliSetup.BuildScene e "pjek" në skenë qiellin, dritën, mjegullën dhe Volume-in)
// dhe loja (BotaAplikuesi ngjyros materialet, ndërron ujin dhe shton grimcat kur nis skena).
// Vlerat e paracaktuara = tempulli i vjetër mbi re; Game.unity tani merr temën Agimi() (shih më poshtë).
[CreateAssetMenu(menuName = "Tempulli/Tema e botës", fileName = "Tema_Bota")]
public class BotaTema : ScriptableObject
{
    public string emri = "Tempulli mbi re";

    [Header("Mjegulla dhe drita e ambientit")]
    public Color mjegulla = new Color(0.82f, 0.80f, 0.79f);
    public float mjegullaFillim = 90f, mjegullaFund = 320f;
    public Color ambientQielli = new Color(0.60f, 0.66f, 0.82f);
    public Color ambientMesi = new Color(0.86f, 0.74f, 0.62f);
    public Color ambientToka = new Color(0.46f, 0.42f, 0.42f);

    [Header("Qielli (Skybox/Procedural)")]
    public Color qielliNgjyra = new Color(0.42f, 0.55f, 0.80f);
    public Color qielliToka = new Color(0.95f, 0.86f, 0.78f);
    public float qielliEkspozimi = 1.0f;
    public float atmosfera = 1.05f;
    public float madhesiaDiellit = 0.06f;

    [Header("Dielli / hëna")]
    public Vector3 dielliKendi = new Vector3(32f, 205f, 0f);
    public Color dielliNgjyra = new Color(1f, 0.90f, 0.78f);
    public float dielliFuqia = 2.3f;
    public float hijet = 0.85f;
    public bool shkelqimLente = true;

    [Header("Efektet e kamerës (Volume)")]
    public float bloom = 0.3f;
    public float bloomPragu = 1.25f;
    public float vinjeta = 0.25f;
    public float temperatura = -8f;
    public float kontrasti = 18f;
    public float ngopja = 10f;
    public float ekspozimi = 0f;
    public Color filtri = Color.white;

    [Header("Materialet (gjatë lojës)")]
    [Tooltip("Ngjyra e gurit: shumëzohet me ngjyrën e materialit; 'zbardhja' e afron drejt kësaj ngjyre.")]
    public Color guri = Color.white;
    [Range(0, 1)] public float guriZbardhje = 0f;
    [Tooltip("Shkëlqim i lehtë i shtuar mbi gurin (p.sh. akulli i zbehtë).")]
    public Color guriShkelqim = Color.black;
    public Color bimet = Color.white;
    public Color ret = Color.white;
    public LlojiUjit uji = LlojiUjit.Uje;
    public Color ujiNgjyra = new Color(0.22f, 0.48f, 0.52f);

    [Header("Grimcat në ajër")]
    public LlojiGrimcave grimcat = LlojiGrimcave.Asnje;
    [ColorUsage(true, true)] public Color grimcatNgjyra = Color.white;
    public float grimcatSasia = 60f;

    [Header("Pishtarët")]
    [Tooltip("Pishtar në çdo shtyllë të N-të të bordurës (3 = si në tempullin e ditës).")]
    public int pishtarCdo = 3;
    public float pishtarDrita = 1f;

    [Header("Pengesat (botët e errëta)")]
    [Tooltip("Shirita që shkëlqejnë te pengesat: buza e traut, maja e bllokut, rrënja, buzët e gropës. E zezë = pa theks.")]
    [ColorUsage(false, true)] public Color pengesaTheks = Color.black;

    [Header("Shtegu")]
    [Tooltip("Teposhte akulli: rampa ku Arta rrëshqet vetë dhe më shpejt (bota e akullit).")]
    public bool teposhteAkulli = false;
    [Tooltip("Bota është brenda (varr): mure dhe tavan, pa re dhe pa male.")]
    public bool brenda = false;
    [Tooltip("Arta udhëton me vagon mbi shina: anohu (A/D) dhe ulu (S), pa kërcime.")]
    public bool vagon = false;
    [Tooltip("Festa e dimrit: borë mbi bordura, fenerë me fjongo, girlanda me llamba, dhurata, karamele dhe pisha me borë.")]
    public bool dimer = false;

    [Header("Identiteti i ri (Ishujt e agimit)")]
    [Tooltip("Ngjyra e flakës/dritës së fenerëve mbi shtyllat (portokalli = pishtarë zjarri si më parë).")]
    public Color pishtarNgjyra = new Color(1f, 0.62f, 0.28f);
    [Tooltip("Qielli, dielli, mjegulla dhe efektet zbatohen gjatë lojës (pa rindërtuar skenën).")]
    public bool atmosferaNeLoje = false;
    [Tooltip("Ngjyrat e rrobave të Artës (e bardhë = pa ndryshim).")]
    public Color veshjaKryesore = Color.white;
    public Color veshjaDyte = Color.white;
    [Tooltip("Ngjyra e detajeve prej ari (kapakë, runa, fuqi). E bardhë = ari si më parë.")]
    public Color ariNgjyra = Color.white;

    // Bota e parë (Game.unity): "Ishujt e agimit" - ishuj guri të zbehtë që notojnë mbi re rozë në agim,
    // bimë në ngjyrë bruz, fenerë drite të kaltër, grimca drite në ajër dhe pengesa me buzë të kaltra që shkëlqejnë.
    // Krijohet me kod (pa skedar .asset) dhe zbatohet vetë kur nis Game.unity (BotaAplikuesi.Nise).
    public static BotaTema Agimi()
    {
        var t = CreateInstance<BotaTema>();
        t.name = "Tema_Agimi";
        t.emri = "Ishujt e agimit";
        t.atmosferaNeLoje = true;
        t.mjegulla = new Color(0.98f, 0.78f, 0.80f); t.mjegullaFillim = 70f; t.mjegullaFund = 290f;
        t.ambientQielli = new Color(0.66f, 0.62f, 0.95f); t.ambientMesi = new Color(0.98f, 0.72f, 0.74f); t.ambientToka = new Color(0.42f, 0.36f, 0.52f);
        t.qielliNgjyra = new Color(0.62f, 0.42f, 0.86f); t.qielliToka = new Color(1f, 0.74f, 0.66f);
        t.qielliEkspozimi = 1.05f; t.atmosfera = 1.6f; t.madhesiaDiellit = 0.09f;
        t.dielliKendi = new Vector3(14f, 215f, 0f); t.dielliNgjyra = new Color(1f, 0.70f, 0.62f); t.dielliFuqia = 2.0f;
        t.hijet = 0.75f; t.shkelqimLente = true;
        t.bloom = 0.55f; t.bloomPragu = 1.05f; t.vinjeta = 0.2f; t.temperatura = 6f; t.kontrasti = 14f; t.ngopja = 14f;
        t.ekspozimi = 0.05f; t.filtri = new Color(1f, 0.95f, 1.02f);
        t.guri = new Color(1f, 0.90f, 0.96f); t.guriZbardhje = 0.45f; t.guriShkelqim = new Color(0.03f, 0.02f, 0.05f);
        t.bimet = new Color(0.35f, 1.0f, 0.95f); t.ret = new Color(1.12f, 0.86f, 0.95f);
        t.uji = LlojiUjit.Uje; t.ujiNgjyra = new Color(0.30f, 0.70f, 0.85f);
        t.grimcat = LlojiGrimcave.Xixellonja; t.grimcatNgjyra = new Color(0.6f, 2.2f, 2.6f, 1f); t.grimcatSasia = 35f;
        t.pishtarCdo = 3; t.pishtarDrita = 1.1f; t.pishtarNgjyra = new Color(0.35f, 0.9f, 1f);
        t.pengesaTheks = new Color(0.4f, 1.9f, 2.4f);
        t.veshjaKryesore = new Color(0.22f, 0.62f, 0.66f);   // bruz i errët
        t.veshjaDyte = new Color(0.95f, 0.45f, 0.38f);       // koral
        t.ariNgjyra = new Color(0.80f, 0.92f, 1f);           // argjend perle në vend të arit
        return t;
    }
}
