using UnityEngine;
using V = Tempulli.Veshtiresia;

// Tempulli i Humbur - litari (zipline): monedhat në modele dhe siguria pas uljes (PBT 10).
public partial class TrackSpawner
{
    // Arta anohet në litar deri në ±AnimiLitarit (PlayerController.ZipUpdate): monedhat vendosen brenda këtij kufiri
    public const float AnimiLitarit = 1.3f;
    // testi i animacioneve (modi "demo"): litar sa herë lejohet një pjesë e veçantë pas 350 m
    public static bool TestLitari;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void LitariRiniso() { TestLitari = false; }

    // pengesa e parë pas litarit nuk lejohet para kësaj pike (s përgjatë shtegut)
    float pengesaJoPara = float.MinValue;

    // 12 monedha përgjatë litarit, në lartësinë e trupit, sipas një modeli:
    // 0 hark (del në njërën anë dhe kthehet), 1 zigzag (majtas-djathtas dy herë), 2 nga njëra anë te tjetra
    void MonedhatELitarit(Transform t, Vector3 aLocal, Vector3 bLocal, float sag)
    {
        int modeli = Random.Range(0, 3);
        float ana = Random.value < 0.5f ? -1f : 1f;
        float varje = player != null ? player.hangOffset : 2.35f;
        const int n = 12;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)(n - 1), u = 0.1f + k * 0.78f;
            float x;
            switch (modeli)
            {
                case 0: x = ana * AnimiLitarit * Mathf.Sin(k * Mathf.PI); break;
                case 1: x = ana * AnimiLitarit * (1f - 4f * Mathf.Abs(Mathf.Repeat(k * 2f + 0.25f, 1f) - 0.5f)); break;   // valë trekëndore
                default: x = ana * Mathf.Lerp(-AnimiLitarit, AnimiLitarit, k); break;
            }
            // pika e litarit dhe trupi si lavjerrës: sa më anash, aq më lart (këmbët te √(L² − x²) nën litar)
            Vector3 q = Vector3.Lerp(aLocal, bLocal, u) - Vector3.up * (Mathf.Sin(u * Mathf.PI) * sag);
            float y = q.y - Mathf.Sqrt(Mathf.Max(0.01f, varje * varje - x * x)) + 0.95f;
            Coins(t, x, q.z, 1, y, 1f, false);
        }
    }

    // thirret te SpawnZipline: sLeshimi = ku lëshohet litari, lartesiaLitarit = litari mbi platformën e uljes
    void SigurohuPasLitarit(float sLeshimi, float lartesiaLitarit)
    {
        pengesaFundit = null;   // si te kthesat: litari është veprim më vete
        float varje = player != null ? player.hangOffset : 2.35f;
        // këmbët mbi platformë (+0.4 m: trupi ngrihet pak kur anohet si lavjerrës)
        float h = Mathf.Max(0f, lartesiaLitarit - varje) + 0.4f;
        float v = ShpejtesiaTe(sLeshimi);
        pengesaJoPara = V.Litari.PengesaJoPara(veshtiresia, sLeshimi, h, v);
    }

    // false = rreshti hiqet (s'ka vend në segment pas kufirit të litarit); përndryshe z shtyhet pas kufirit
    bool PasLitarit(ref float z, float zMax)
    {
        if (trackDist + z >= pengesaJoPara) return true;
        float zRi = pengesaJoPara - trackDist;
        if (zRi > zMax) return false;
        z = zRi;
        return true;
    }
}
