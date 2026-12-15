using UnityEngine;

// Vlerat e Fazës 3 (shkallët e zgjimit dhe ngjarjet e botës). Janë pjesë e të njëjtit asset ZgjimiCilesimet.
public partial class ZgjimiCilesimet
{
    [Header("Faza 3: Tempulli zgjohet")]
    [Tooltip("Metrat (nga fillimi i ciklit) ku nis shkalla 1 (Tempulli lëviz).")]
    public float shkalla1Distanca = 500f;
    [Tooltip("Shkalla 2 (Kulshedra zgjohet).")]
    public float shkalla2Distanca = 1000f;
    [Tooltip("Shkalla 3 (Zemërimi, boss-i).")]
    public float shkalla3Distanca = 2000f;
    [Tooltip("Dridhja e kamerës kur ndryshon shkalla.")]
    public float dridhjaShkalles = 0.45f;
    [Tooltip("Sa skuqet drita e diellit për çdo shkallë (0 = aspak).")]
    [Range(0f, 0.3f)] public float ngjyraESkalles = 0.12f;
    [Tooltip("Intervali mes ngjarjeve të botës (s); ndahet me vështirësinë e ciklit.")]
    public float ngjarjaCdoMin = 14f, ngjarjaCdoMax = 22f;
    [Tooltip("Paralajmërimi para çdo sulmi (s): sytë e statujës + rrethi i kuq, pluhuri i urës. Të paktën 0.8–1 s.")]
    [Range(0.8f, 2f)] public float paralajmerimi = 1f;
    [Tooltip("Sa kohë kthen kokën statuja para paralajmërimit (s).")]
    public float statujaAfrimi = 0.8f;
    [Tooltip("Sa zgjat shembja e urës dhe shpejtimi (s).")]
    public float shembjaKohezgjatja = 3.5f;
    [Tooltip("Shpejtësia gjatë shembjes (1.12 = +12%, bie butë në 1).")]
    [Range(1f, 1.4f)] public float shembjaShpejtesia = 1.12f;
}
