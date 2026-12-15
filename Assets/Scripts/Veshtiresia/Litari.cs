// Tempulli i Humbur - PBT 10: siguria pas litarit (zipline).
// Kur Arta lëshon litarin bie h metra deri te platforma, ndërkohë që vazhdon përpara me shpejtësinë v.
// Pengesa e parë pas uljes duhet të jetë të paktën  v·(t_rënies + t_r) + rezerva  larg pikës së uljes:
// koha e rënies (s'mund të veprojë në ajër), koha e reagimit pas uljes dhe rezerva e profilit.
using System;

namespace Tempulli.Veshtiresia
{
    public static class Litari
    {
        // rënia e lirë nga lartësia h me gravitetin e rënies (g · rritjaRenies), pa shpejtësi fillestare vertikale
        public static float KohaRenies(Parametrat p, float h)
        {
            if (h <= 0f) return 0f;
            return (float)Math.Sqrt(2.0 * h / (p.gravitet * p.rritjaRenies));
        }

        // pika e uljes përgjatë shtegut (s), kur litari lëshohet te sLeshimi
        public static float PikaEUljes(Parametrat p, float sLeshimi, float h, float v) => sLeshimi + v * KohaRenies(p, h);

        // distanca minimale nga pika e uljes te pengesa e parë
        public static float DistancaPasUljes(Parametrat p, float h, float v) => v * (KohaRenies(p, h) + p.tReagim) + p.rezerva;

        // qendra e pengesës së parë të lejuar (s) pas litarit
        public static float PengesaJoPara(Parametrat p, float sLeshimi, float h, float v)
            => PikaEUljes(p, sLeshimi, h, v) + DistancaPasUljes(p, h, v);
    }
}
