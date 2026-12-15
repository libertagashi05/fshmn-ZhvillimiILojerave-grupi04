// Litari (zipline) - siguria pas uljes: pengesa e parë të paktën v·(t_rënies + t_r) + rezerva pas pikës së uljes.
using NUnit.Framework;
using Tempulli.Veshtiresia;

namespace Tempulli.Veshtiresia.Tests
{
    public class LitariTests
    {
        [Test]
        public void KohaRenies_PerputhetMeFormulen()
        {
            var p = new Parametrat();
            // h = ½·(g·1.55)·t²  →  2.35 m bien për ≈0.318 s
            float t = Litari.KohaRenies(p, 2.35f);
            Assert.AreEqual(0.5f * p.gravitet * p.rritjaRenies * t * t, 2.35f, 1e-3f);
            Assert.AreEqual(0f, Litari.KohaRenies(p, 0f));
        }

        [Test]
        public void DistancaPasUljes_RritetMeShpejtesineDheLartesine()
        {
            var p = new Parametrat();
            Assert.Greater(Litari.DistancaPasUljes(p, 2.35f, 18f), Litari.DistancaPasUljes(p, 2.35f, 10f));
            Assert.Greater(Litari.DistancaPasUljes(p, 3f, 14f), Litari.DistancaPasUljes(p, 1f, 14f));
            // v = 18 m/s, h = 2.35 m: 18·(0.318 + 0.35) + 0.5 ≈ 12.5 m
            Assert.AreEqual(18f * (Litari.KohaRenies(p, 2.35f) + p.tReagim) + p.rezerva, Litari.DistancaPasUljes(p, 2.35f, 18f), 1e-4f);
        }

        [Test]
        public void PengesaJoPara_PerfshinRenienReagiminDheRezerven()
        {
            var p = new Parametrat();
            foreach (float v in new[] { 10f, 14f, 18f })
            {
                float sLesh = 100f, h = 2.4f;
                float uljes = Litari.PikaEUljes(p, sLesh, h, v);
                float joPara = Litari.PengesaJoPara(p, sLesh, h, v);
                Assert.Greater(uljes, sLesh);
                Assert.GreaterOrEqual(joPara - uljes, v * (Litari.KohaRenies(p, h) + p.tReagim) + p.rezerva - 1e-4f);
            }
        }
    }
}
