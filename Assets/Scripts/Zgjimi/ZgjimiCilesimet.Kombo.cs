using UnityEngine;

// Vlerat e Fazës 2 ("AFËR!" dhe kombo). Janë pjesë e të njëjtit asset ZgjimiCilesimet.
public partial class ZgjimiCilesimet
{
    [Header("Faza 2: AFËR! dhe kombo")]
    [Tooltip("\"AFËR!\": Arta vepron (kërcim, rrëshqitje, korsi) kur pengesa është më afër se kaq sekonda.")]
    public float aferPragu = 0.3f;
    [Tooltip("Pikët bonus për një \"AFËR!\" (shumëzohen me shumëzuesin).")]
    public int aferPiket = 50;
    [Tooltip("Shkalla e kohës gjatë slow-motion-it (0.35 = 35% e shpejtësisë).")]
    [Range(0.05f, 1f)] public float slowmoShkalla = 0.35f;
    [Tooltip("Sa zgjat slow-motion-i (sekonda reale). 0 = pa slow-motion.")]
    public float slowmoKohezgjatja = 0.15f;
    [Tooltip("Sa monedha radhazi e rrisin shumëzuesin me një nivel.")]
    public int monedhaPerNivel = 10;
    [Tooltip("Pushimi (s) pa monedhë që e prish vargun e monedhave (jo shumëzuesin).")]
    public float vargMonedhashPauza = 1.5f;
    [Range(1, 9)] public int maxShumezuesi = 5;
    [Tooltip("Sa ngjitet tingulli i monedhës për çdo monedhë të vargut.")]
    public float pitchHapi = 0.04f;
    public float pitchMax = 1.6f;
    [Tooltip("Forca e dridhjes së kamerës (Cinemachine Impulse) për \"AFËR!\" dhe për nivelin e ri të shumëzuesit.")]
    public float dridhjaAfer = 0.12f, dridhjaKombo = 0.07f;
}
