using UnityEngine;

// Tempulli i Humbur - "Tempulli zgjohet": çelësat dhe vlerat e rregullueshme të veçorive të reja.
// Asset-i: Assets/Resources/ZgjimiCilesimet.asset (e krijon vetë ZgjimiEditor kur mungon).
// Çelësat e asset-it janë parazgjedhja; menuja "Cilësimet (test)" i ndryshon gjatë lojës dhe i ruan në PlayerPrefs
// ("Zgjimi_<çelësi>"), që zgjedhja të mbetet edhe në WebGL. Me të gjithë çelësat FIKUR loja sillet si para zgjimit.
[CreateAssetMenu(menuName = "Tempulli/Zgjimi Cilësimet", fileName = "ZgjimiCilesimet")]
public partial class ZgjimiCilesimet : ScriptableObject   // partial: vlerat e çdo faze janë në skedarin e saj (ZgjimiCilesimet.<Faza>.cs)
{
    public enum Celesi { KontrolletEReja, Kombo, TempulliZgjohet, Kulshedra, Degezimet, Boss, Tutoriali, AudioIRi, Identiteti, Qente }
    public const int NrCelesave = 10;
    public static readonly string[] Emrat =
    {
        "Kontrolle të drejta", "AFËR! dhe kombo", "Tempulli zgjohet", "Dragoi",
        "Degëzimet", "Boss-i", "Tutoriali", "Audio e re", "Identiteti i ri", "Qentë endacakë"
    };

    [Header("Çelësat (parazgjedhja; menuja 'Cilësimet (test)' i ndryshon)")]
    public bool kontrolletEReja = true;
    public bool kombo = true;
    public bool tempulliZgjohet = true;
    public bool kulshedra = true;
    public bool degezimet = true;
    public bool boss = true;
    public bool tutoriali = true;
    public bool audioIRi = true;
    [Tooltip("Faza 8: HUD-i me motive shqiptare, Dimri në Bjeshkë, monedhat ilire (Identiteti.cs).")]
    public bool identiteti = true;
    [Tooltip("Qentë endacakë në vend të rojtarit prej guri (Qente.cs, Chaser.cs).")]
    public bool qente = true;

    [Header("Faza 1: Kontrolle të drejta")]
    [Tooltip("Kërcimi i shtypur deri në kaq sekonda para se Arta të jetë gati ekzekutohet sapo të mundet (kohë reale).")]
    public float bufferKercimi = 0.15f;
    [Tooltip("Rrëshqitja e shtypur kur Arta s'mund të rrëshqasë (p.sh. në litar) ruhet kaq sekonda (kohë reale).")]
    public float bufferRreshqitjeje = 0.15f;
    [Tooltip("Kërcimi lejohet edhe kaq sekonda pasi Arta ka dalë nga toka.")]
    public float coyote = 0.1f;
    [Tooltip("Sa më i vogël është collider-i i pengesës se pamja (0.15 = 15%). Muret e kthesave nuk preken.")]
    [Range(0f, 0.4f)] public float hitboxZvogelimi = 0.15f;
    [Tooltip("Mbivendosje anash (m) nën të cilën goditja e cepit të pengesës është pengim, jo vdekje.")]
    public float prekjaLeheAnash = 0.4f;
    [Tooltip("Pas vdekjes: prekja / Space rifillon vetëm pas kaq sekondash (kundër prekjeve të rastit).")]
    public float voneseRifillimi = 0.8f;
    [Tooltip("Shiritat e theksit të pengesave nuk zbehen nga mjegulla.")]
    public bool theksPaMjegull = true;
    public Shader theksShader;
    [Tooltip("Theksi për botët pa theks që kanë mjegull të dendur (p.sh. Mali i akullit).")]
    [ColorUsage(false, true)] public Color theksBotetMeMjegull = new Color(2.6f, 0.75f, 0.3f);
    [Tooltip("Mjegulla quhet e dendur kur nis më afër se kaq metra.")]
    public float mjegullaEDendurNen = 40f;

    // ---------------- qasja ----------------
    static ZgjimiCilesimet i;
    [System.NonSerialized] readonly bool[] ndezur = new bool[NrCelesave];

    public static ZgjimiCilesimet I
    {
        get
        {
            if ((object)i == null)
            {
                i = Resources.Load<ZgjimiCilesimet>("ZgjimiCilesimet");
                if (i == null) i = CreateInstance<ZgjimiCilesimet>();   // pa asset: vlerat fillestare të kodit
                i.LexoCelesat();
            }
            return i;
        }
    }

    // (Domain reload është i fikur në Editor: rilexohet në çdo Play)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { i = null; }

    public static bool Ndezur(Celesi c) => I.ndezur[(int)c];

    public static void Vendos(Celesi c, bool v)
    {
        I.ndezur[(int)c] = v;
        PlayerPrefs.SetInt("Zgjimi_" + c, v ? 1 : 0);
        PlayerPrefs.Save();
    }

    // kthen çelësat te parazgjedhja e asset-it
    public static void Parazgjedhja()
    {
        for (int k = 0; k < NrCelesave; k++) PlayerPrefs.DeleteKey("Zgjimi_" + (Celesi)k);
        PlayerPrefs.Save();
        I.LexoCelesat();
    }

    void LexoCelesat()
    {
        for (int k = 0; k < NrCelesave; k++)
        {
            int v = PlayerPrefs.GetInt("Zgjimi_" + (Celesi)k, -1);
            ndezur[k] = v < 0 ? NeAsset((Celesi)k) : v == 1;
        }
    }

    bool NeAsset(Celesi c)
    {
        switch (c)
        {
            case Celesi.KontrolletEReja: return kontrolletEReja;
            case Celesi.Kombo: return kombo;
            case Celesi.TempulliZgjohet: return tempulliZgjohet;
            case Celesi.Kulshedra: return kulshedra;
            case Celesi.Degezimet: return degezimet;
            case Celesi.Boss: return boss;
            case Celesi.Tutoriali: return tutoriali;
            case Celesi.AudioIRi: return audioIRi;
            case Celesi.Identiteti: return identiteti;
            default: return qente;
        }
    }
}
