using UnityEngine;

// Faza 7: vlerat e tutorialit (çelësi Tutoriali) dhe të zërit të ri (çelësi AudioIRi).
public partial class ZgjimiCilesimet
{
    [Header("F7 Tutoriali")]
    [Tooltip("Sa sekonda pret secili hap nëse lojtari s'e bën veprimin (gjithsej ~15–20 s).")]
    public float tutorialiHapi = 4.5f;

    [Header("F7 Zëri i ri")]
    [Tooltip("Sa shpejtohet muzika në shpejtësinë maksimale (0.15 = 15%).")]
    [Range(0f, 0.4f)] public float muzikaShpejtimi = 0.15f;
    [Tooltip("Zëri i shtresës së tensionit (daulle të thella) në shkallën 3 dhe gjatë boss-it.")]
    [Range(0f, 1f)] public float tensioniZeri = 0.45f;
}
