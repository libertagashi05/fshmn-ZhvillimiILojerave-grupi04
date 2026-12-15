// Rruga me zgjedhje – profilet e rrezikut dhe shpërblimit pas një degëzimi (piruni).
// Kod i pastër C# (pa UnityEngine): përdoret nga TrackSpawner, Krahasimi dhe testet.
//
// Profili ndryshon VETËM rezervën mbi d_min (Parametrat.rezerva) dhe dendësinë e rreshtave.
// Modeli d_min(v) nuk ndryshon, prandaj invarianti D ≥ d_min(v) + rezerva ≥ d_min(v) vlen në çdo profil.
namespace Tempulli.Veshtiresia
{
    public enum Profili { Normal, ESigurt, ERrezikshme, Sekrete }

    public static class Profilet
    {
        /// Rezerva mbi d_min (m). Normal: ajo e Parametrave (0.5 m).
        public static float Rezerva(Profili p, float rezervaNormale = 0.5f)
        {
            switch (p)
            {
                case Profili.ESigurt: return 3f;       // shumë hapësirë mes pengesave
                case Profili.ERrezikshme: return 0.35f; // ishte 0.1: lojtari s'kishte kohë të shihte; më e ngushtë se normalja, jo në prag
                case Profili.Sekrete: return 3f;       // zona e thesarit: pak pengesa, të largëta
                default: return rezervaNormale;
            }
        }

        /// Kopje e parametrave me rezervën e profilit (modeli tjetër mbetet i njëjtë).
        public static Parametrat Zbato(Parametrat baza, Profili p)
        {
            var k = baza.Kopje();
            k.rezerva = Rezerva(p, baza.rezerva);
            return k;
        }

        /// Mundësia që një segment i drejtë të mbetet pa pengesa. baza = ajo e gjeneratorit normal (0.35 / 0.22 / 0.12).
        public static float Bosh(Profili p, float baza)
        {
            switch (p)
            {
                case Profili.ESigurt: return 1f - (1f - baza) * 0.55f;   // ~45% më pak rreshta
                case Profili.ERrezikshme: return baza * 0.6f;            // më shumë pengesa se normalja (ishte 0.35: pothuajse çdo segment)
                case Profili.Sekrete: return baza > 0.8f ? baza : 0.8f;  // zona e thesarit: rrallë pengesa
                default: return baza;
            }
        }

        /// Mundësia e rreshtit të dytë në të njëjtin segment. Normal: 30% pas 700 m (si gjeneratori i vjetër).
        public static float RreshtiDyte(Profili p, float prog)
        {
            switch (p)
            {
                case Profili.ESigurt: return 0f;
                case Profili.ERrezikshme: return 0.3f;   // ishte 0.5
                case Profili.Sekrete: return 0f;
                default: return prog > 700f ? 0.3f : 0f;
            }
        }

        /// Sa vlen një monedhë e marrë në këtë profil.
        public static int ShumezuesiMonedhave(Profili p) => p == Profili.ERrezikshme ? 2 : 1;

        public static string Emri(Profili p)
        {
            switch (p)
            {
                case Profili.ESigurt: return "Rruga e sigurt";
                case Profili.ERrezikshme: return "Rruga e rrezikshme";
                case Profili.Sekrete: return "Rruga sekrete";
                default: return "Rruga";
            }
        }
    }
}
