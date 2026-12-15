using UnityEngine;

// Tempulli i Humbur - Faza 8: identiteti vizual (që loja të mos i ngjajë Temple Run 2 dhe të hostohet).
// Një çelës i vetëm ("Identiteti i ri" te Cilësimet (test)). Kur është JO, çdo pamje mbetet si më parë.
// Ku përdoret (secila lidhje e shënuar me "// IDENTITETI:"):
//  - HudStili: panelet me breza motivesh gjeometrike (e kuqe e errët, e zezë, okër), emblema me "diellin" e gdhendur, monedha argjendi
//  - GameManager / Kombo / MatesiFuqise / Detyrat: HUD-i i rivendosur (pikët majtas, fuqia poshtë majtas, detyra si kartë)
//  - Dimri + Udhetimi + Portali: "Festa e dimrit" bëhet "Pylli i dimrit" (pa dhurata, karamele, fjongo, llamba);
//    "Varri i faraonit" quhet "Kripta e lashtë"
//  - Ndricimi: Nata, Vullkani dhe Kripta më të ndritshme, me fener para Artës
//  - TrackSpawner: monedhat e argjendta
public static class Identiteti
{
    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.Identiteti);

    // ngjyrat e identitetit të ri
    public static readonly Color Kuqe = new Color(0.62f, 0.07f, 0.08f);       // e kuqe e errët (qilim)
    public static readonly Color Zeze = new Color(0.07f, 0.05f, 0.05f);
    public static readonly Color Okra = new Color(0.93f, 0.74f, 0.42f);       // okër e zbehtë (theksi i tekstit)
    public static readonly Color Kocke = new Color(0.94f, 0.9f, 0.82f);       // e bardhë kocke (motivet)
    public static readonly Color Argjend = new Color(0.78f, 0.8f, 0.84f);     // monedha ilire

    public const string EmriDimrit = "Pylli i dimrit";
    public const string EmriVarrit = "Kripta e lashtë";   // në vend të "Varri i faraonit"

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro() { ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.Identiteti); }
}
