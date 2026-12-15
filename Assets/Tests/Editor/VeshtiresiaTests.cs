// PBT 10 – testet e modelit të vështirësisë (Unity Test Runner › EditMode, ose menuja Tempulli > PBT10).
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tempulli.Veshtiresia;

namespace Tempulli.Veshtiresia.Tests
{
    public class VeshtiresiaTests
    {
        static Parametrat P() => new Parametrat();
        static Pengesa Rr(float s) => Pengesa.Krijo(Lloji.Rrenja, s);
        static Pengesa Bl(float s, int korsiaLire) => Pengesa.Krijo(Lloji.Blloqe, s, Pengesa.Maska(korsiaLire));

        // ---------- kinematika ----------
        [Test]
        public void Kercimi_KohaNeAjerDheDritarjaMbiRrenjen()
        {
            var p = P();
            Assert.AreEqual(0.589f, Modeli.KohaNeAjer(p), 0.001f);
            Assert.IsTrue(Modeli.DritarjaMbi(p, 0.7f, out float t1, out float t2));
            Assert.AreEqual(0.0816f, t1, 0.001f);
            Assert.AreEqual(0.5233f, t2, 0.001f);
        }

        [Test]
        public void Kercimi_FormulaPerputhetMeSimuliminSiNeLoje()
        {
            // integrimi si te PlayerController: vy += g·(vy<0 ? 1.55 : 1)·dt; y += vy·dt
            var p = P(); float dt = 1f / 2000f, vy = Modeli.ShpejtesiaVertikale(p), y = 0f, t = 0f, hyrja = -1f, dalja = -1f;
            while (t < 2f)
            {
                vy += -p.gravitet * (vy < 0f ? p.rritjaRenies : 1f) * dt; y += vy * dt; t += dt;
                if (hyrja < 0 && y >= 0.7f) hyrja = t;
                if (hyrja > 0 && dalja < 0 && y < 0.7f) dalja = t;
                if (y < 0f) break;
            }
            Modeli.DritarjaMbi(p, 0.7f, out float t1, out float t2);
            Assert.AreEqual(t1, hyrja, 0.003f);
            Assert.AreEqual(t2, dalja, 0.003f);
            Assert.AreEqual(Modeli.KohaNeAjer(p), t, 0.003f);
        }

        [Test]
        public void Shpejtesia_RritetSipasDistancesDheNdalTeMaksimumi()
        {
            var p = P();
            Assert.AreEqual(10f, Modeli.ShpejtesiaNe(10f, p.nxitimi, 0f, p.vMax), 1e-4f);
            Assert.AreEqual(18f, Modeli.ShpejtesiaNe(10f, p.nxitimi, 1866.67f, p.vMax), 0.01f);
            Assert.AreEqual(18f, Modeli.ShpejtesiaNe(10f, p.nxitimi, 5000f, p.vMax), 1e-4f);
        }

        // ---------- shpejtësia fillestare dhe maksimale ----------
        [Test]
        public void PengesaEVetme_KalohetNeShpejtesineFillestareDheMaksimale()
        {
            var p = P();
            foreach (Lloji l in Enum.GetValues(typeof(Lloji)))
                foreach (float v in new[] { p.v0, p.vMax })
                    Assert.IsTrue(Modeli.KalohetVetem(p, Pengesa.Krijo(l, 0f, Pengesa.Maska(0)), v), l + " te " + v + " m/s");
        }

        [Test]
        public void DistancaMin_RritetMeShpejtesine()
        {
            var p = P();
            var tipet = new[] { Lloji.Rrenja, Lloji.Porta, Lloji.Trungu, Lloji.Grope, Lloji.Blloqe };
            foreach (var la in tipet)
                foreach (var lb in tipet)
                {
                    var a = Pengesa.Krijo(la, 0f, Pengesa.Maska(-1)); var b = Pengesa.Krijo(lb, 0f, Pengesa.Maska(1));
                    float d10 = Modeli.DistancaMin(p, a, b, p.v0), d18 = Modeli.DistancaMin(p, a, b, p.vMax);
                    Assert.Greater(d18, d10, la + "→" + lb);
                }
        }

        [Test]
        public void ShpejtesiaFillestare_DhjeteMetraMjaftojnePerRrenjePasRrenje()
        {
            var p = P();
            Assert.AreEqual(6.51f, Modeli.DistancaMin(p, Rr(0f), Rr(0f), p.v0), 0.02f);    // 0,497·v + 1,54
            Assert.AreEqual(10.49f, Modeli.DistancaMin(p, Rr(0f), Rr(0f), p.vMax), 0.02f);
            Assert.IsTrue(Modeli.IRealizueshem(p, Rr(0f), Rr(10f), p.v0));
            Assert.IsFalse(Modeli.IRealizueshem(p, Rr(0f), Rr(10f), p.vMax));
        }

        // ---------- distanca pikërisht në prag ----------
        [Test]
        public void DistancaNePrag_PranohetDheNjeCentimeterMePakNuk()
        {
            var p = P();
            foreach (float v in new[] { p.v0, 14f, p.vMax })
            {
                float d = Modeli.DistancaMin(p, Rr(0f), Pengesa.Krijo(Lloji.Porta, 0f), v);
                Assert.IsTrue(Modeli.IRealizueshem(p, Rr(0f), Pengesa.Krijo(Lloji.Porta, d), v), "në prag te " + v);
                Assert.IsFalse(Modeli.IRealizueshem(p, Rr(0f), Pengesa.Krijo(Lloji.Porta, d - 0.01f), v), "1 cm para pragut te " + v);
            }
        }

        [Test]
        public void ShpejtesiaKufitare_GjenPraguNeDistancenFikse()
        {
            var p = P();
            // rrënjë pas rrënje në 10 m (rreshti i dytë i gjeneratorit të vjetër): realizueshme deri rreth 17 m/s
            float vk = Modeli.ShpejtesiaKufitare(p, Rr(0f), Rr(10f), p.v0, p.vMax);
            Assert.AreEqual(17.02f, vk, 0.05f);
            Assert.IsTrue(Modeli.IRealizueshem(p, Rr(0f), Rr(10f), vk - 0.01f));
            Assert.IsFalse(Modeli.IRealizueshem(p, Rr(0f), Rr(10f), vk + 0.05f));
        }

        // ---------- dy pengesa që kufizojnë të njëjtën rrugë ----------
        [Test]
        public void DyRreshtaBlloqesh_KorsiaELireNdryshon_KerkonLevizjeAnash()
        {
            var p = P();
            Assert.AreEqual(0f, Modeli.ZhvendosjaAnash(p, Bl(0f, -1), Bl(0f, -1)), 1e-4f);
            Assert.AreEqual(2f - p.tolerancaKorsie, Modeli.ZhvendosjaAnash(p, Bl(0f, -1), Bl(0f, 0)), 1e-4f);
            Assert.AreEqual(4f - p.tolerancaKorsie, Modeli.ZhvendosjaAnash(p, Bl(0f, -1), Bl(0f, 1)), 1e-4f);
            // majtas → djathtas në 12 m (maksimumi i rreshtit të dytë të vjetër): e pamundur te 18 m/s
            Assert.IsFalse(Modeli.IRealizueshem(p, Bl(0f, -1), Bl(12f, 1), p.vMax));
            Assert.IsTrue(Modeli.IRealizueshem(p, Bl(0f, -1), Bl(12f, -1), p.vMax));
        }

        [Test]
        public void Gjeneratori_RreshtiIPamundurRregullohet()
        {
            var p = P();
            Pengesa? a = Bl(100f, -1);
            var b = Bl(110f, 1);
            var vend = Gjeneratori.Rregullo(p, a, ref b, p.vMax, 124f);
            Assert.AreNotEqual(Vendimi.Pranohet, vend);
            if (vend != Vendimi.Hiqet)
                Assert.IsTrue(b.s - a.Value.s >= Modeli.DistancaMin(p, a.Value, b, p.vMax) + p.rezerva - 1e-3f);
        }

        [Test]
        public void Gjeneratori_PaVendNeSegment_PengesaHiqet()
        {
            var p = P();
            Pengesa? a = Rr(100f);
            var b = Rr(105f);
            Assert.AreEqual(Vendimi.Hiqet, Gjeneratori.Rregullo(p, a, ref b, p.vMax, 108f));
        }

        // ---------- invarianti në gjenerim ----------
        [Test]
        public void Dinamike_CdoCiftEshteIRealizueshem_FikseJo()
        {
            var p = P();
            foreach (float v in new[] { 10f, 12f, 14f, 16f, 18f })
            {
                var regj = new List<CiftiRegjistruar>();
                var din = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 3000, 7, regj);
                Assert.AreEqual(din.cifte, din.realizueshme, "dinamike te " + v);
                // 0,02 m = saktësia e float në distanca prej dhjetëra km
                foreach (var c in regj) Assert.IsTrue(c.D >= c.dMin + p.rezerva - 0.02f, "rezerva te " + v + ": " + c.a + " → " + c.b + " D " + c.D + " d_min " + c.dMin);
            }
            var fikse18 = Krahasimi.Ekzekuto(p, Modi.Fikse, 18f, 3000, 7);
            Assert.Less(fikse18.realizueshme, fikse18.cifte);
        }

        [Test]
        public void Dinamike_VeshtiresiaNdryshonMeShpejtesine()
        {
            var p = P();
            // i njëjti rresht i dytë (rrënjë 10 m pas rrënjës): pranohet te 10 m/s, zhvendoset te 18 m/s
            Pengesa? a = Rr(100f);
            var b10 = Rr(110f); Assert.AreEqual(Vendimi.Pranohet, Gjeneratori.Rregullo(p, a, ref b10, p.v0, 124f));
            var b18 = Rr(110f); Assert.AreEqual(Vendimi.Zhvendoset, Gjeneratori.Rregullo(p, a, ref b18, p.vMax, 124f));
            Assert.AreEqual(100f + 10.49f + p.rezerva, b18.s, 0.05f);
            // dhe loja nuk zbrazet: pengesa mbeten edhe te 18 m/s
            var d18 = Krahasimi.Ekzekuto(p, Modi.Dinamike, 18f, 3000, 11);
            Assert.Greater(d18.PerQindMetra, 1f);
        }
    }
}
