// PBT 10 – krahasimi: distanca fikse (gjeneratori i vjetër) kundrejt distancës dinamike (modeli d_min(v)),
// për të njëjtat shpejtësi dhe me të njëjtën sekuencë të rastit. Kod i pastër C#, përdoret nga Unity
// (menuja Tempulli > PBT10) dhe nga testet.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Tempulli.Veshtiresia
{
    public enum Modi { Fikse, Dinamike }

    public class RezultatiKrahasimit
    {
        public Modi modi; public float v, tReagim;
        public int cifte, realizueshme, pengesa, ndryshimKorsie, zhvendosje, hequr;
        public float distanca, minD = float.MaxValue, minRezerve = float.MaxValue;
        public float Perqindja => cifte == 0 ? 100f : 100f * realizueshme / cifte;
        public float PerQindMetra => distanca <= 0 ? 0 : 100f * pengesa / distanca;
        public float SekondaMesPengesave => pengesa <= 1 ? 0 : distanca / v / (pengesa - 1);
    }

    /// Një çift i regjistruar (A → B) me distancën, d_min dhe vendimin.
    public struct CiftiRegjistruar
    {
        public Modi modi; public float v; public Pengesa a, b; public float D, dMin; public bool ok; public Vendimi vendimi;
    }

    public static class Krahasimi
    {
        /// Emulon gjeneratorin e TrackSpawner (segmente 24 m, rreshti i dytë pas 700 m, lumi 40 m me gurë çdo 9–12 m).
        /// Shpejtësia mbahet konstante v (si "TestSpeed"), kurse rregullat e gjeneratorit ndjekin distancën s(v) ku arrihet ajo shpejtësi.
        /// profili (Rruga me zgjedhje): ndryshon vetëm rezervën dhe dendësinë; Normal = gjeneratori i zakonshëm.
        public static RezultatiKrahasimit Ekzekuto(Parametrat p, Modi modi, float v, int segmente, int seed,
                                                   List<CiftiRegjistruar> regjistri = null, Profili profili = Profili.Normal)
        {
            p = Profilet.Zbato(p, profili);
            var rnd = new Random(seed);
            var r = new RezultatiKrahasimit { modi = modi, v = v, tReagim = p.tReagim };
            float prog = (v * v - p.v0 * p.v0) / (2f * p.nxitimi);   // ku arrihet kjo shpejtësi
            float s = 0f;
            int untilTurn = rnd.Next(5, 9), sinceSpecial = 0; bool afterTurn = false;
            const float L = 24f;

            var g = new Gjendja { p = p, modi = modi, r = r, regjistri = regjistri };

            for (int k = 0; k < segmente; k++)
            {
                untilTurn--; sinceSpecial++;
                if (untilTurn <= 0) { s += 8f; g.fundit = null; afterTurn = true; untilTurn = rnd.Next(5, 9); continue; }   // kthesa
                if (sinceSpecial > 3 && !afterTurn && untilTurn > 2 && rnd.NextDouble() < 0.35)
                {
                    sinceSpecial = 0;
                    if (rnd.NextDouble() < 0.5)
                    {
                        // lumi: 40 m, gurë çdo 9–12 m, shpejtësia në ujë ×0.9
                        float vU = v * 0.9f;
                        for (float z = 10f; z < 40f - 6f; z += 9f + 3f * (float)rnd.NextDouble())
                        {
                            int free = rnd.Next(-1, 2), lire = Pengesa.Maska(free);
                            for (int lane = -1; lane <= 1; lane++) if (lane != free && rnd.NextDouble() < 0.35) lire |= Pengesa.Maska(lane);
                            if (lire == 7) continue;
                            g.Shto(Pengesa.Krijo(Lloji.GuraLumi, s + z, lire), vU, s + 40f - 2f);
                        }
                        s += 40f;
                    }
                    else s += 30f;   // gjysmë-shtegu: pa pengesa në mes
                    continue;
                }
                bool beforeTurn = untilTurn == 1;
                if (!afterTurn && k >= 4)
                {
                    float empty = Profilet.Bosh(profili, prog < 300f ? 0.35f : (prog < 900f ? 0.22f : 0.12f));
                    if (rnd.NextDouble() > empty)
                    {
                        float z = L * (0.3f + 0.25f * (float)rnd.NextDouble());
                        g.Shto(Rresht(rnd, rnd.Next(0, 5), s + z), v, s + L - 1.5f);
                        float pr2 = Profilet.RreshtiDyte(profili, prog);   // Normal: 0.3 pas 700 m, si më parë
                        if (!beforeTurn && pr2 > 0f && rnd.NextDouble() < pr2)
                        {
                            float z2 = z + 10f + 2f * (float)rnd.NextDouble();
                            g.Shto(Rresht(rnd, rnd.Next(0, 3), s + z2), v, s + L - 1.5f);
                        }
                    }
                }
                afterTurn = false;
                s += L;
            }
            r.distanca = s;
            return r;
        }

        // gjendja e simulimit: pengesa e fundit dhe numëruesit
        class Gjendja
        {
            public Parametrat p; public Modi modi; public RezultatiKrahasimit r; public List<CiftiRegjistruar> regjistri; public Pengesa? fundit;
            public void Shto(Pengesa b, float vB, float sMax)
            {
                if (modi == Modi.Dinamike)
                {
                    var vend = Gjeneratori.Rregullo(p, fundit, ref b, vB, sMax);
                    if (vend == Vendimi.Hiqet) { r.hequr++; return; }
                    if (vend == Vendimi.NdryshohetKorsia) r.ndryshimKorsie++;
                    if (vend == Vendimi.Zhvendoset) r.zhvendosje++;
                }
                if (fundit != null)
                {
                    var a = fundit.Value; float d = b.s - a.s, dm = Modeli.DistancaMin(p, a, b, vB);
                    bool ok = d >= dm - 1e-4f;
                    r.cifte++; if (ok) r.realizueshme++;
                    r.minD = Math.Min(r.minD, d); r.minRezerve = Math.Min(r.minRezerve, d - dm);
                    if (regjistri != null) regjistri.Add(new CiftiRegjistruar { modi = modi, v = vB, a = a, b = b, D = d, dMin = dm, ok = ok });
                }
                r.pengesa++; fundit = b;
            }
        }

        // lloji i rreshtit si te TrackSpawner: 0 rrënjë, 1 portë, 2 blloqe, 3 gropë, 4 trung
        static Pengesa Rresht(Random rnd, int lloji, float s)
        {
            switch (lloji)
            {
                case 0: return Pengesa.Krijo(Lloji.Rrenja, s);
                case 1: return Pengesa.Krijo(Lloji.Porta, s);
                case 2: return Pengesa.Krijo(Lloji.Blloqe, s, Pengesa.Maska(rnd.Next(-1, 2)));
                case 3: return Pengesa.Krijo(Lloji.Grope, s);
                default: return Pengesa.Krijo(Lloji.Trungu, s);
            }
        }

        public static List<RezultatiKrahasimit> Tabela(Parametrat baza, float[] shpejtesite, float[] reagimet, int segmente, int seed,
                                                     List<CiftiRegjistruar> regjistri = null)
        {
            var lista = new List<RezultatiKrahasimit>();
            foreach (float tr in reagimet)
                foreach (float v in shpejtesite)
                    foreach (Modi m in new[] { Modi.Fikse, Modi.Dinamike })
                    {
                        var p = baza.Kopje(); p.tReagim = tr;
                        lista.Add(Ekzekuto(p, m, v, segmente, seed, Math.Abs(tr - baza.tReagim) < 1e-4f ? regjistri : null));
                    }
            return lista;
        }

        public static string Csv(List<RezultatiKrahasimit> lista)
        {
            var c = CultureInfo.InvariantCulture; var sb = new StringBuilder();
            sb.AppendLine("modi,v_ms,t_reagim_s,cifte,realizueshme,perqindja,pengesa,pengesa_per_100m,sekonda_mes_pengesave,min_D_m,min_rezerva_m,ndryshim_korsie,zhvendosje,hequr");
            foreach (var r in lista)
                sb.AppendLine(string.Join(",", r.modi, r.v.ToString("0.#", c), r.tReagim.ToString("0.00", c), r.cifte, r.realizueshme,
                    r.Perqindja.ToString("0.00", c), r.pengesa, r.PerQindMetra.ToString("0.000", c), r.SekondaMesPengesave.ToString("0.000", c),
                    r.minD.ToString("0.00", c), r.minRezerve.ToString("0.00", c), r.ndryshimKorsie, r.zhvendosje, r.hequr));
            return sb.ToString();
        }

        public static string CsvCiftet(List<CiftiRegjistruar> lista)
        {
            var c = CultureInfo.InvariantCulture; var sb = new StringBuilder();
            sb.AppendLine("modi,v_ms,A,B,D_m,d_min_m,realizueshem");
            foreach (var x in lista)
                sb.AppendLine(string.Join(",", x.modi, x.v.ToString("0.##", c), x.a.lloji + (x.a.Anash ? ":" + Pengesa.KorsiteTekst(x.a.lire) : ""),
                    x.b.lloji + (x.b.Anash ? ":" + Pengesa.KorsiteTekst(x.b.lire) : ""), x.D.ToString("0.00", c), x.dMin.ToString("0.00", c), x.ok ? 1 : 0));
            return sb.ToString();
        }
    }
}
