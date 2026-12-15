// PBT 10 – Vështirësia e kontrolluar matematikisht (Tempulli i Humbur)
// Modeli i distancës minimale mes dy pengesave të njëpasnjëshme, në varësi të shpejtësisë.
// Kod i pastër C# (pa UnityEngine), që të testohet njësoj në Unity dhe jashtë saj.
//
//   d_min(v; A→B) = f_A(v) + v·t_r + e_B(v)
//     f_A : sa metra pas qendrës së A lojtari është i lirë për veprimin e radhës (mbaroi veprimi për A)
//     t_r : koha e reagimit
//     e_B : sa metra para qendrës së B duhet nisur, më së voni, veprimi për B
//   Pengesa B është e realizueshme pas A  ⇔  D = s_B − s_A ≥ d_min(v)   (v = shpejtësia kur arrin te B)
using System;

namespace Tempulli.Veshtiresia
{
    public enum Lloji { Rrenja, Porta, Trungu, Grope, Blloqe, GuraLumi }
    public enum Veprim { Kercim, Rreshqitje, Korsi }

    [Serializable]
    public class Parametrat
    {
        // lojtari dhe fizika (vlerat nga PlayerController)
        public float tReagim = 0.35f;            // koha e reagimit (s)
        public float gravitet = 30f;             // m/s² gjatë ngjitjes
        public float rritjaRenies = 1.55f;       // rënia me 1.55·g
        public float lartesiaKercimit = 1.6f;    // m
        public float kohaRreshqitjes = 0.9f;     // s
        public float lartesiaNeRreshqitje = 0.8775f; // 45% e 1.95 m
        public float rrezja = 0.42f;             // rrezja e CharacterController (m)
        public float shpejtesiaAnash = 7.5f;     // tiltSpeed (m/s)
        public float vonesaAnash = 0.08f;        // lateralSmoothTime (s)
        public float gjeresiaKorsise = 2f;       // korsitë në x = −2, 0, +2 m
        public float tolerancaKorsie = 0.73f;    // sa larg qendrës së korsisë së lirë mund të jetë qendra e Artës (m)
        public float vonesaRreshqitjeNgaAjri = 0.05f; // rrëshqitja në ajër e ul Artën me 22 m/s (≈0.05 s)
        // shpejtësia gjatë lojës
        public float v0 = 10f, vMax = 18f, nxitimi = 0.06f;
        // gjeneratori: rezervë sigurie mbi d_min (m)
        public float rezerva = 0.5f;

        public Parametrat Kopje() => (Parametrat)MemberwiseClone();
    }

    [Serializable]
    public struct Pengesa
    {
        public Lloji lloji;
        public float s;          // qendra e pengesës përgjatë shtegut (m)
        public float gjatesia;   // thellësia përgjatë shtegut (m)
        public float lartesia;   // rrënja: maja; porta/trungu: fundi i traut; gropa: 0
        public int lire;         // korsitë e lira si bit: 1 = majtas (−1), 2 = mes (0), 4 = djathtas (+1); 7 = të gjitha

        public bool Anash => lloji == Lloji.Blloqe || lloji == Lloji.GuraLumi;

        public static Pengesa Krijo(Lloji l, float s, int lire = 7)
        {
            var p = new Pengesa { lloji = l, s = s, lire = lire };
            switch (l)
            {
                case Lloji.Rrenja: p.gjatesia = 0.7f; p.lartesia = 0.7f; break;
                case Lloji.Porta: p.gjatesia = 0.7f; p.lartesia = 1.1f; break;
                case Lloji.Trungu: p.gjatesia = 1.8f; p.lartesia = 1.1f; break;
                case Lloji.Grope: p.gjatesia = 3.2f; p.lartesia = 0f; break;
                case Lloji.Blloqe: p.gjatesia = 1.2f; p.lartesia = 2.4f; break;
                case Lloji.GuraLumi: p.gjatesia = 1.4f; p.lartesia = 1.5f; break;
            }
            if (!p.Anash) p.lire = 7;
            return p;
        }

        public static int Maska(int korsia) => 1 << (korsia + 1);   // −1 → 1, 0 → 2, +1 → 4
        public override string ToString() => lloji + (Anash ? "[" + KorsiteTekst(lire) + "]" : "") + "@" + s.ToString("0.0");
        public static string KorsiteTekst(int m) => ((m & 1) != 0 ? "M" : "-") + ((m & 2) != 0 ? "Q" : "-") + ((m & 4) != 0 ? "D" : "-");
    }

    public static class Modeli
    {
        // ---------- kinematika ----------
        /// v² = v0² + 2·a·Δs, e kufizuar te vMax (shpejtësia kur lojtari ka bërë edhe Δs metra)
        public static float ShpejtesiaNe(float v, float a, float ds, float vMax)
            => Math.Min(vMax, (float)Math.Sqrt(Math.Max(0.0, (double)v * v + 2.0 * a * Math.Max(0f, ds))));

        public static float ShpejtesiaVertikale(Parametrat p) => (float)Math.Sqrt(2.0 * p.gravitet * p.lartesiaKercimit);
        public static float KohaNgjitjes(Parametrat p) => ShpejtesiaVertikale(p) / p.gravitet;
        public static float KohaNeAjer(Parametrat p)
            => KohaNgjitjes(p) + (float)Math.Sqrt(2.0 * p.lartesiaKercimit / (p.gravitet * p.rritjaRenies));

        /// Intervali [t1, t2] (s pas shtytjes) kur këmbët janë mbi lartësinë h. Nëse h ≥ maja: false.
        public static bool DritarjaMbi(Parametrat p, float h, out float t1, out float t2)
        {
            float vy = ShpejtesiaVertikale(p), g = p.gravitet, H = p.lartesiaKercimit;
            if (h >= H) { t1 = t2 = KohaNgjitjes(p); return false; }
            t1 = h <= 0f ? 0f : (vy - (float)Math.Sqrt(vy * vy - 2.0 * g * h)) / g;
            t2 = KohaNgjitjes(p) + (float)Math.Sqrt(2.0 * (H - Math.Max(0f, h)) / (g * p.rritjaRenies));
            return true;
        }

        public static Veprim VeprimiPer(Lloji l)
        {
            switch (l)
            {
                case Lloji.Rrenja: case Lloji.Grope: return Veprim.Kercim;
                case Lloji.Porta: case Lloji.Trungu: return Veprim.Rreshqitje;
                default: return Veprim.Korsi;
            }
        }

        /// gjatësia që veprimi duhet të mbulojë: pengesa + trupi i Artës (gropa: vetëm gjerësia e saj)
        public static float GjatesiaEfektive(Parametrat p, Pengesa b)
            => b.lloji == Lloji.Grope ? b.gjatesia : b.gjatesia + 2f * p.rrezja;

        /// A kalohet pengesa e vetme te shpejtësia v (pa pengesë tjetër afër)?
        public static bool KalohetVetem(Parametrat p, Pengesa b, float v)
        {
            float L = GjatesiaEfektive(p, b);
            switch (VeprimiPer(b.lloji))
            {
                case Veprim.Kercim:
                    return DritarjaMbi(p, b.lartesia, out float t1, out float t2) && L <= v * (t2 - t1) + 1e-4f;
                case Veprim.Rreshqitje:
                    return p.lartesiaNeRreshqitje < b.lartesia && L <= v * p.kohaRreshqitjes + 1e-4f;
                default:
                    return b.lire != 0;
            }
        }

        // ---------- lëvizja anash ----------
        public static float KohaAnash(Parametrat p, float dx) => dx <= 1e-4f ? 0f : dx / p.shpejtesiaAnash + p.vonesaAnash;

        /// Sa metra anash duhet të lëvizë Arta nga korsia e lirë e A te korsia e lirë më e afërt e B.
        /// Pas një pengese që zë gjithë gjerësinë (rrënjë, portë...), Arta merret në korsinë e mesit.
        public static float ZhvendosjaAnash(Parametrat p, Pengesa a, Pengesa b)
        {
            if (!b.Anash) return 0f;
            int nga = a.Anash ? a.lire : Pengesa.Maska(0);
            float best = float.MaxValue;
            for (int i = -1; i <= 1; i++)
            {
                if ((nga & Pengesa.Maska(i)) == 0) continue;
                for (int j = -1; j <= 1; j++)
                {
                    if ((b.lire & Pengesa.Maska(j)) == 0) continue;
                    float dx = i == j ? 0f : Math.Max(0f, Math.Abs(j - i) * p.gjeresiaKorsise - p.tolerancaKorsie);
                    if (dx < best) best = dx;
                }
            }
            return best;
        }

        // ---------- fazat e veprimeve ----------
        /// e_B: sa metra para qendrës së B duhet nisur, më së voni, veprimi për B.
        public static float NisjaMeVonese(Parametrat p, Pengesa b, float v, float dx)
        {
            float gjysma = GjatesiaEfektive(p, b) * 0.5f;
            switch (VeprimiPer(b.lloji))
            {
                case Veprim.Kercim:
                    DritarjaMbi(p, b.lartesia, out float t1, out _);
                    return v * t1 + gjysma;
                case Veprim.Rreshqitje:
                    return gjysma;                       // trupi ulet në të njëjtin frame
                default:
                    return v * KohaAnash(p, dx) + gjysma;
            }
        }

        /// f_A: sa metra pas qendrës së A Arta është e lirë për veprimin e B (me kohën më të mirë të mundshme për A).
        public static float LirohetPas(Parametrat p, Pengesa a, float v, Veprim veprimiB)
        {
            float gjysma = GjatesiaEfektive(p, a) * 0.5f;
            if (VeprimiPer(a.lloji) != Veprim.Kercim) return gjysma;   // rrëshqitja ndërpritet nga kërcimi; anash lëviz kurdo
            switch (veprimiB)
            {
                case Veprim.Kercim:
                    // kërcimi tjetër vetëm pas uljes; shtytja sa më herët (pa rënë mbi A) e jep uljen më të hershme
                    DritarjaMbi(p, a.lartesia, out _, out float t2);
                    return v * (KohaNeAjer(p) - t2) + gjysma;
                case Veprim.Rreshqitje:
                    return gjysma + v * p.vonesaRreshqitjeNgaAjri; // rrëshqitja në ajër e ul Artën menjëherë
                default:
                    return gjysma;                        // anash lëviz edhe në ajër
            }
        }

        /// d_min(v; A→B) pa rezervë. Nëse B nuk kalohet as vetëm: +∞.
        public static float DistancaMin(Parametrat p, Pengesa a, Pengesa b, float v)
        {
            if (!KalohetVetem(p, b, v)) return float.PositiveInfinity;
            float dx = ZhvendosjaAnash(p, a, b);
            if (float.IsInfinity(dx) || dx == float.MaxValue) return float.PositiveInfinity;
            return LirohetPas(p, a, v, VeprimiPer(b.lloji)) + v * p.tReagim + NisjaMeVonese(p, b, v, dx);
        }

        public static bool IRealizueshem(Parametrat p, Pengesa a, Pengesa b, float v)
            => b.s - a.s >= DistancaMin(p, a, b, v) - 1e-4f;

        /// Shpejtësia më e madhe ku distanca D mes A dhe B mbetet e realizueshme (kërkim binar, 0 nëse asnjë).
        public static float ShpejtesiaKufitare(Parametrat p, Pengesa a, Pengesa b, float vMin, float vMax)
        {
            if (!IRealizueshem(p, a, b, vMin)) return 0f;
            if (IRealizueshem(p, a, b, vMax)) return vMax;
            float lo = vMin, hi = vMax;
            for (int i = 0; i < 40; i++) { float m = 0.5f * (lo + hi); if (IRealizueshem(p, a, b, m)) lo = m; else hi = m; }
            return lo;
        }
    }

    /// Rregulli i gjeneratorit: pengesa e re B pas pengesës së fundit A.
    public enum Vendimi { Pranohet, NdryshohetKorsia, Zhvendoset, Hiqet }

    public static class Gjeneratori
    {
        /// Distanca dinamike: B pranohet, merr korsi tjetër të lirë, zhvendoset përpara deri te sMax, ose hiqet.
        /// Kthen vendimin; b ndryshon në vend. Kompleksiteti O(1) për pengesë (≤ 3 korsi × 3 korsi).
        public static Vendimi Rregullo(Parametrat p, Pengesa? fundit, ref Pengesa b, float v, float sMax)
        {
            if (!Modeli.KalohetVetem(p, b, v)) return Vendimi.Hiqet;
            if (fundit == null) return Vendimi.Pranohet;
            var a = fundit.Value;
            float nevojitet = Modeli.DistancaMin(p, a, b, v) + p.rezerva;
            if (b.s - a.s >= nevojitet) return Vendimi.Pranohet;

            // 1) blloqe pas blloqesh: lëre të lirë korsinë ku është Arta (po aq korsi të mbyllura)
            if (b.Anash && a.Anash)
            {
                int iLire = 0; for (int i = 0; i < 3; i++) if ((b.lire & (1 << i)) != 0) iLire++;
                var prova = b;
                int best = -1; float bestNeed = float.MaxValue;
                for (int mask = 1; mask < 8; mask++)
                {
                    int n = 0; for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) n++;
                    if (n != iLire) continue;
                    prova.lire = mask;
                    float need = Modeli.DistancaMin(p, a, prova, v) + p.rezerva;
                    if (need < bestNeed) { bestNeed = need; best = mask; }
                }
                if (best > 0 && b.s - a.s >= bestNeed) { b.lire = best; return Vendimi.NdryshohetKorsia; }
                if (best > 0) { b.lire = best; nevojitet = bestNeed; }
            }
            // 2) zhvendose përpara, nëse ka vend
            float sRi = a.s + nevojitet;
            if (sRi <= sMax)
            {
                // shpejtësia në pozicionin e ri është pak më e madhe: kontrollo sërish
                b.s = sRi;
                float v2 = Modeli.ShpejtesiaNe(v, p.nxitimi, sRi - a.s, p.vMax);
                float need2 = Modeli.DistancaMin(p, a, b, v2) + p.rezerva;
                if (b.s - a.s < need2) b.s = a.s + need2;
                if (b.s <= sMax) return Vendimi.Zhvendoset;
            }
            // 3) s'ka vend në këtë pjesë: pengesa hiqet (pjesa mbetet bosh ose me monedha)
            return Vendimi.Hiqet;
        }
    }
}
