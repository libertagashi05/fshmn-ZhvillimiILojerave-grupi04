using UnityEngine;

// Faza 6: vlerat e boss-it (çelësi Boss; kërkon edhe TempulliZgjohet dhe Kulshedra).
public partial class ZgjimiCilesimet
{
    [Header("F6 Boss-i")]
    [Tooltip("Sa sekonda fluturon Kulshedra përpara Artës (20–30).")]
    [Range(15f, 40f)] public float bossKohezgjatja = 26f;
    [Tooltip("Sekonda ndërmjet sulmeve (ndahen me vështirësinë e ciklit).")]
    public float bossSulmiCdo = 3.4f;
    [Tooltip("Sa metra përpara Artës fluturon koka e saj.")]
    public float bossLargesia = 17f;
    [Tooltip("Lartësia e fluturimit gjatë boss-it.")]
    public float bossLartesia = 4.5f;
    [Tooltip("Sa statuja rrëzimi duhen prekur për ta mposhtur.")]
    [Range(1, 5)] public int bossStatujat = 3;
    [Tooltip("Pikët shpërblim kur mposhtet (shumëzohen me ciklin).")]
    public int bossShperblimi = 1000;
}
