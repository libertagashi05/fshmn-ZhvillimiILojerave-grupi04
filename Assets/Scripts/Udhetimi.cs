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
        new Bota { emri = "Tempulli mbi re",  skena = "Game",          ngjyra = new Color(1f, 0.78f, 0.25f) },
        new Bota { emri = "Tempulli i natës", skena = "Bota_Nata",     ngjyra = new Color(0.62f, 0.3f, 1f) },
        new Bota { emri = "Mali i akullit",   skena = "Bota_Akulli",   ngjyra = new Color(0.35f, 0.85f, 1f) },
        new Bota { emri = "Vullkani",         skena = "Bota_Vullkani", ngjyra = new Color(1f, 0.45f, 0.1f) },
        new Bota { emri = "Varri i faraonit", skena = "Bota_Varri",    ngjyra = new Color(0.3f, 1f, 0.45f) },
        new Bota { emri = "Prishtina",        skena = "Bota_Prishtina", ngjyra = new Color(1f, 0.45f, 0.65f) },
        new Bota { emri = "Festa e dimrit",   skena = "Bota_Dimri",    ngjyra = new Color(0.75f, 0.92f, 1f) },   // e fundit: Udhetimi.Emri dhe ZgjidhTjetren
    };

    // IDENTITETI: emri që shfaqet (me identitetin e ri: "Pylli i dimrit" dhe "Kripta e lashtë")
    public static string Emri(int i) => !Identiteti.On ? Botet[i].emri : i == Botet.Length - 1 ? Identiteti.EmriDimrit : Botet[i].skena == "Bota_Varri" ? Identiteti.EmriVarrit : Botet[i].emri;

    public static bool NeUdhetim;       // skena u ngarkua nga një portal: loja vazhdon menjëherë (pa menu)
    public static float DistancaPara;   // metrat e vrapuar në botët e mëparshme
    public static int Monedhat;
    public static float Shpejtesia;
    public static int Portale;          // sa portale janë kaluar në këtë vrap
    public static float MbushjaFuqise;  // matësi i fuqisë (MatesiFuqise) kalon bashkë me Artën nëpër portale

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

    // bota e radhës: rastësisht, por kurrë e njëjta me atë ku je; -1 nëse s'ka asnjë tjetër
    public static int ZgjidhTjetren()
    {
        int cur = BotaAktuale, n = 0;
        // sezoni i festave: portali i parë i vrapit të çon gjithmonë te festa e dimrit
        int dimri = Botet.Length - 1;
        int prishtina = Botet.Length - 2;   // PRISHTINA: portali i parë të çon në Prishtinë (nëse skena ekziston), ndryshe te dimri
        if (Portale == 0 && cur != prishtina && Ekziston(prishtina)) return prishtina;
        if (Portale == 0 && cur != dimri && Ekziston(dimri)) return dimri;
        var mundesite = new int[Botet.Length];
        for (int i = 0; i < Botet.Length; i++) if (i != cur && Ekziston(i)) mundesite[n++] = i;
        return n == 0 ? -1 : mundesite[Random.Range(0, n)];
    }
}
