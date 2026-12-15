using UnityEngine;

// Faza 4: vlerat e Kulshedrës (çelësi Kulshedra). Shfaqet nga shkalla 2 e zgjimit.
public partial class ZgjimiCilesimet
{
    [Header("F4 Kulshedra")]
    [Tooltip("Sa metra pas Artës fluturon kur Arta nuk pengohet.")]
    public float kulshedraLarg = 22f;
    [Tooltip("Sa metra pas Artës vjen menjëherë pas një pengimi.")]
    public float kulshedraAfer = 6f;
    [Tooltip("Dy pengime brenda kësaj kohe (sekonda) = Kulshedra e kap Artën (pa Kulshedrën vlen 6 s).")]
    [Range(3f, 12f)] public float kulshedraKohaKapjes = 7f;
    [Tooltip("Metra që Kulshedra afrohet përgjithmonë me çdo pengim (largohet ngadalë pa pengime).")]
    public float kulshedraAfrimiPerPengim = 3f;
    [Tooltip("Sa metra në sekondë largohet sërish kur s'ka pengime.")]
    public float kulshedraLargimi = 0.25f;
    [Tooltip("Lartësia e fluturimit mbi shteg (metra).")]
    public float kulshedraLartesia = 3.2f;
    [Tooltip("Zjarri në korsi: sekonda ndërmjet sulmeve (ndahen me vështirësinë e ciklit).")]
    public float zjarriCdoMin = 11f, zjarriCdoMax = 18f;
    [Tooltip("Gjatësia e shiritit të zjarrit në korsi (metra).")]
    public float zjarriGjatesia = 7f;
    [Tooltip("Forca maksimale e skajeve të kuqe të ekranit kur Kulshedra është afër (0 = pa).")]
    [Range(0f, 1f)] public float vinjetaForca = 0.6f;
    [Tooltip("Zëri maksimal i gërhitjes kur Kulshedra është afër.")]
    [Range(0f, 1f)] public float kulshedraZeri = 0.55f;
}
