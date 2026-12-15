// Rruga me zgjedhje – testet e profileve (E sigurt / E rrezikshme / Sekrete) mbi modelin e PBT 10.
// Profili ndryshon vetëm rezervën dhe dendësinë: asnjë profil s'guxon të prodhojë çift të pamundur.
using System.Collections.Generic;
using NUnit.Framework;
using Tempulli.Veshtiresia;

namespace Tempulli.Veshtiresia.Tests
{
    public class RrugetTests
    {
        static readonly float[] Shpejtesite = { 10f, 12f, 14f, 16f, 18f };

        [Test]
        public void ERrezikshme_RezervEMeEVogel_PorAsnjeCiftIPamundur()
        {
            var p = new Parametrat();
            float rRrez = Profilet.Rezerva(Profili.ERrezikshme, p.rezerva);
            Assert.Less(rRrez, Profilet.Rezerva(Profili.Normal, p.rezerva));
            Assert.Less(rRrez, Profilet.Rezerva(Profili.ESigurt, p.rezerva));
            Assert.GreaterOrEqual(rRrez, 0f, "rezerva negative do lejonte D < d_min");

            foreach (float v in Shpejtesite)
            {
                var regj = new List<CiftiRegjistruar>();
                var r = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 3000, 7, regj, Profili.ERrezikshme);
                Assert.Greater(r.cifte, 0, "simulimi s'prodhoi çifte te " + v);
                Assert.AreEqual(r.cifte, r.realizueshme, "çift i pamundur te " + v + " m/s");
                // invarianti me rezervën e profilit: D ≥ d_min(v) + 0.1 (0,02 m = saktësia e float në dhjetëra km)
                foreach (var c in regj)
                    Assert.IsTrue(c.D >= c.dMin + rRrez - 0.02f, "te " + v + ": " + c.a + " → " + c.b + " D " + c.D + " d_min " + c.dMin);
            }
        }

        [Test]
        public void CdoProfil_RespektonRezervenESaj()
        {
            var p = new Parametrat();
            foreach (Profili pr in new[] { Profili.Normal, Profili.ESigurt, Profili.ERrezikshme, Profili.Sekrete })
                foreach (float v in Shpejtesite)
                {
                    var regj = new List<CiftiRegjistruar>();
                    var r = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 2000, 13, regj, pr);
                    Assert.AreEqual(r.cifte, r.realizueshme, pr + " te " + v);
                    float rez = Profilet.Rezerva(pr, p.rezerva);
                    foreach (var c in regj) Assert.IsTrue(c.D >= c.dMin + rez - 0.02f, pr + " te " + v + ": D " + c.D + " d_min " + c.dMin);
                }
            // profili zbatohet në kopje: parametrat e lojës nuk ndryshojnë
            Assert.AreEqual(0.5f, p.rezerva, 1e-6f);
        }

        [Test]
        public void ERrezikshme_KaMeShumePengesaPer100mSeESigurta()
        {
            var p = new Parametrat();
            foreach (float v in Shpejtesite)
            {
                var sig = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 3000, 21, null, Profili.ESigurt);
                var rrez = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 3000, 21, null, Profili.ERrezikshme);
                Assert.Greater(rrez.PerQindMetra, sig.PerQindMetra * 1.3f,
                    "te " + v + " m/s: e rrezikshme " + rrez.PerQindMetra + " / 100 m, e sigurt " + sig.PerQindMetra + " / 100 m");
                // dhe e sigurta ka hapësirë më të madhe mes pengesave
                Assert.Greater(sig.minRezerve, rrez.minRezerve);
            }
        }

        [Test]
        public void ProfiliNormal_NukEZvendosonGjeneratorinEVjeter()
        {
            // pa profil dhe me Profili.Normal: saktësisht i njëjti rezultat (testet e PBT 10 mbeten të vlefshme)
            var p = new Parametrat();
            foreach (float v in Shpejtesite)
            {
                var a = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 1500, 5);
                var b = Krahasimi.Ekzekuto(p, Modi.Dinamike, v, 1500, 5, null, Profili.Normal);
                Assert.AreEqual(a.pengesa, b.pengesa); Assert.AreEqual(a.cifte, b.cifte); Assert.AreEqual(a.distanca, b.distanca, 1e-3f);
            }
        }

        [Test]
        public void Monedhat_VetemERrezikshmjaDyfishon()
        {
            Assert.AreEqual(2, Profilet.ShumezuesiMonedhave(Profili.ERrezikshme));
            Assert.AreEqual(1, Profilet.ShumezuesiMonedhave(Profili.ESigurt));
            Assert.AreEqual(1, Profilet.ShumezuesiMonedhave(Profili.Sekrete));
            Assert.AreEqual(1, Profilet.ShumezuesiMonedhave(Profili.Normal));
        }
    }
}
