using UnityEngine;

// Faza 5: vlerat e degëzimeve (çelësi Degezimet).
public partial class ZgjimiCilesimet
{
    [Header("F5 Degëzimet")]
    [Tooltip("Sa AFËR radhazi (pa pengim) duhen që piruni i ardhshëm të ketë rrugën sekrete.")]
    [Range(1, 6)] public int aferPerSekret = 3;
    [Tooltip("Rruga e rrezikshme: sa monedha shtesë i shton matësit të fuqisë çdo monedhë (mbi ×2 që ka tashmë).")]
    public float rrezikMbushja = 1f;
    [Tooltip("Shenja në ekran shfaqet kur piruni është më afër se kaq metra.")]
    public float shenjaLargesia = 55f;
}
