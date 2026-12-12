using UnityEngine;
using UnityEngine.SceneManagement;

// Udhëtimi mes botëve (portalet): ruan distancën, monedhat dhe shpejtësinë kur ngarkohet skena e re,
// që loja të vazhdojë pa u ndalur. Bota aktuale njihet nga emri i skenës (Game.unity nuk ka nevojë për ndryshime).
public static class Udhetimi
{
    public struct Bota
    {
        public string emri, skena;
        public Color ngjyra;   // ngjyra e vorbullës së portalit që të çon atje
    }

    public static readonly Bota[] Botet =
    {
        new Bota { emri = "Ishujt e agimit",  skena = "Game",          ngjyra = new Color(1f, 0.55f, 0.6f) },
        new Bota { emri = "Kopshti i natës",  skena = "Bota_Nata",     ngjyra = new Color(0.62f, 0.3f, 1f) },
        new Bota { emri = "Mali i akullit",   skena = "Bota_Akulli",   ngjyra = new Color(0.35f, 0.85f, 1f) },
        new Bota { emri = "Vullkani",         skena = "Bota_Vullkani", ngjyra = new Color(1f, 0.45f, 0.1f) },
        new Bota { emri = "Varri i faraonit", skena = "Bota_Varri",    ngjyra = new Color(0.3f, 1f, 0.45f) },
        new Bota { emri = "Festa e dimrit",   skena = "Bota_Dimri",    ngjyra = new Color(0.75f, 0.92f, 1f) },
    };

    public static bool NeUdhetim;       // skena u ngarkua nga një portal: loja vazhdon menjëherë (pa menu)
    public static float DistancaPara;   // metrat e vrapuar në botët e mëparshme
    public static int Monedhat;
    public static float Shpejtesia;
    public static int Portale;          // sa portale janë kaluar në këtë vrap
    public static float MbushjaFuqise;  // matësi i fuqisë (MatesiFuqise) kalon bashkë me Artën nëpër portale
    public static float Fryma = 1f;     // lodhja (Lodhja) kalon gjithashtu nëpër portale
    public static bool TuneliPas;       // Arta sapo kaloi një portal: bota e re nis me tunelin e shpejtësisë (Sfidat)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fillimi() => Reset();

    public static void Reset()
    {
        NeUdhetim = false;
        DistancaPara = 0f;
        Monedhat = 0;
        Shpejtesia = 0f;
        Portale = 0;
        MbushjaFuqise = 0f;
        Fryma = 1f;
        TuneliPas = false;
    }

    public static int BotaAktuale
    {
        get
        {
            string n = SceneManager.GetActiveScene().name;
            for (int i = 0; i < Botet.Length; i++) if (Botet[i].skena == n) return i;
            return 0;
        }
    }

    // vetëm skenat që janë në Build Settings (menuja "Tempulli > Ndërto botët" i shton)
    public static bool Ekziston(int i) => i >= 0 && i < Botet.Length && Application.CanStreamedLevelBeLoaded(Botet[i].skena);

    // disa botë të ndryshme për portalet me zgjedhje (TrackSpawner.SpawnPortal): pa botën aktuale, të përziera.
    // Portali i parë i vrapit e ka gjithmonë festën e dimrit si një nga zgjedhjet (në mes).
    public static int[] ZgjidhDisa(int sa)
    {
        int cur = BotaAktuale, dimri = Botet.Length - 1;
        var lista = new System.Collections.Generic.List<int>();
        for (int i = 0; i < Botet.Length; i++) if (i != cur && Ekziston(i)) lista.Add(i);
        for (int i = lista.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (lista[i], lista[j]) = (lista[j], lista[i]); }
        if (Portale == 0 && lista.Remove(dimri)) lista.Insert(0, dimri);
        if (lista.Count > sa) lista.RemoveRange(sa, lista.Count - sa);
        // e para shkon në mes (korsia ku vrapon Arta zakonisht), të tjerat anash
        if (lista.Count == 3) (lista[0], lista[1]) = (lista[1], lista[0]);
        return lista.ToArray();
    }

    // bota e radhës: rastësisht, por kurrë e njëjta me atë ku je; -1 nëse s'ka asnjë tjetër
    public static int ZgjidhTjetren()
    {
        int cur = BotaAktuale, n = 0;
        // sezoni i festave: portali i parë i vrapit të çon gjithmonë te festa e dimrit
        int dimri = Botet.Length - 1;
        if (Portale == 0 && cur != dimri && Ekziston(dimri)) return dimri;
        var mundesite = new int[Botet.Length];
        for (int i = 0; i < Botet.Length; i++) if (i != cur && Ekziston(i)) mundesite[n++] = i;
        return n == 0 ? -1 : mundesite[Random.Range(0, n)];
    }
}
