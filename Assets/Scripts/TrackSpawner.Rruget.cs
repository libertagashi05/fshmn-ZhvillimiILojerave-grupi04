using System.Collections.Generic;
using UnityEngine;
using V = Tempulli.Veshtiresia;

// Tempulli i Humbur - rruga me zgjedhje (piruni).
// Rreth 1 në 3 kthesa bëhet pirun: sheshi ka të dyja anët të hapura dhe secila anë ka 2 segmente pa pengesa.
// Anët kanë profil të ndryshëm për 150-250 m pas zgjedhjes (V.Profilet):
//   E SIGURT     rezerva 3 m, më pak rreshta, monedha normale        (flamuj të gjelbër)
//   E RREZIKSHME rezerva 0,35 m, më shumë rreshta, monedha ×2        (pishtarë të kuq + kafka)
//   SEKRETE      ~15%: muri me të çarë poshtë (rrëshqit), thesar me shumë monedha dhe pak pengesa
// Profili ndryshon vetëm Parametrat.rezerva dhe dendësinë; modeli d_min(v) mbetet i njëjtë (PBT 10).
// Kur lojtari kthehet (Passed), dega tjetër bie në re dhe gjenerimi vazhdon vetëm te e zgjedhura.
public partial class TrackSpawner
{
    class Dega
    {
        public int ana;                       // -1 majtas, 1 djathtas
        public V.Profili profili;
        public Vector3 cursor, dir;           // ku vazhdon udha pas 2 segmenteve të degës
        public int run;
        public float trackFund;
        public readonly List<Piece> pjeset = new List<Piece>();
    }

    Dega[] deget;                              // piruni që pret zgjedhjen (null = asnjë)
    bool PirunNePritje => deget != null;
    int kthesatPaPirun;
    V.Profili profiliGjenerimit = V.Profili.Normal;
    float profiliDeri = float.MinValue;
    float rezervaBaze = -1f;
    bool degaPaPengesa;                        // segmentet e degëve para zgjedhjes: pa pengesa
    static Material mJeshile, mKuqe;

    // vetëm për testim (Editor / build zhvillimi): F7 = pirun në çdo kthesë; F8 = sekreti në çdo pirun
    public static bool PirunCdoKthese, SekretCdoHere;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RrugetRiniso() { PirunCdoKthese = false; SekretCdoHere = false; }

    public V.Profili ProfiliAktiv => profiliGjenerimit;

    // a bëhet piruni në këtë kthesë? jo në vagon, jo te testi i pamjes, jo menjëherë pas lumit/gjysmë-shtegut/portalit,
    // jo gjatë një profili tjetër
    bool DuhetPirun()
    {
        if (vagon || PamjaKontrolli.TestAktiv) return false;
        if (profiliGjenerimit != V.Profili.Normal) return false;
        if (count <= 10 || sinceSpecial <= 2 || trackDist < 150f) return false;
        kthesatPaPirun++;
        if (PirunCdoKthese) return true;
        // profili zgjat ~1 kthesë, kështu që me 0,5 këtu del afërsisht 1 pirun në 3 kthesa
        return kthesatPaPirun >= 2 && Random.value < 0.5f;
    }

    static readonly Unity.Profiling.ProfilerMarker mSpawnPirun = new Unity.Profiling.ProfilerMarker("Tempulli.SpawnPirun");
    void SpawnPirun()
    {
        PunaEmri = "SpawnPirun";
        using var _prof = mSpawnPirun.Auto();
        kthesatPaPirun = 0;
        var t = NewRoot("Piruni_" + count);
        pengesaFundit = null;   // PBT 10: kthesa është veprim më vete
        Vector3 side = Vector3.Cross(Vector3.up, dir);
        float J = Wd + 0.6f, c = J / 2f - 0.4f, wallZ = c + J / 2f + 0.35f;
        Vector3 center = cursor + dir * c;

        // sheshi si te kthesa, por pa bordura anash: të dyja anët të hapura
        Block(t, "Dyshemeja", new Vector3(0, -0.7f, c), new Vector3(J, 1.4f, J), deckCur, true);
        Block(t, "Brezi", new Vector3(0, -1.9f, c), new Vector3(J + 0.6f, 1.0f, J + 0.6f), carved, false);
        Block(t, "Kembet", new Vector3(0, -27f, c), new Vector3(J - 2.3f, 50f, J - 2.3f), wall, false);
        var front = Block(t, "Muri_Perballe", new Vector3(0, 2.2f, wallZ), new Vector3(Wd + 1.4f, 4.4f, 0.9f), wall, true);
        KontrolletEReja.Pengese(front);   // ZGJIMI: hitbox më i vogël se pamja (çelësi fikur = AddComponent<Obstacle>)
        Block(t, "Muri_Brezi", new Vector3(0, 3.6f, wallZ - 0.5f), new Vector3(Wd + 1.5f, 0.9f, 0.15f), carved, false);
        Gable(t, new Vector3(0, 4.4f, wallZ), Wd + 2.2f, 2.2f, 1.6f);
        for (int s = -1; s <= 1; s += 2)
            Tower(Group(t, "Deko_Kulla"), new Vector3(s * (H + 0.8f), 0, wallZ - 0.05f), 1.5f, 7.5f, true);
        Coins(t, 0, 0.5f, 3, 0.8f, 1.4f, false);
        if (brenda)
        {
            float big = J + 2.4f;
            Block(t, "Varri_Muri", new Vector3(0, VarrLart * 0.5f + 2.5f, wallZ + 0.2f), new Vector3(big, VarrLart - 5f, 1f), wall, false);
            Block(t, "Varri_Tavani", new Vector3(0, VarrLart + 0.5f, c), new Vector3(big, 1f, big), stoneDark, false);
        }

        // profilet e anëve: e sigurt + e rrezikshme (rastësisht majtas/djathtas); ~15% njëra anë është sekrete
        var pA = Random.value < 0.5f ? V.Profili.ESigurt : V.Profili.ERrezikshme;
        var pB = pA == V.Profili.ESigurt ? V.Profili.ERrezikshme : V.Profili.ESigurt;
        if (Degezimet.KaSekret(SekretCdoHere || Random.value < 0.15f)) pB = V.Profili.Sekrete;   // ZGJIMI: hapet pas 3 AFËR radhazi (fikur = 15% si më parë)
        int anaA = Random.value < 0.5f ? -1 : 1;

        // shigjetat në dysheme tregojnë të dyja anët
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 2; i++)
                Block(t, "Shigjeta", new Vector3(s * (i * 0.9f + 0.6f), 0.02f, 4f), new Vector3(0.5f, 0.04f, 1.6f - i * 0.45f), glow, false);

        float T0 = trackDist + J - 0.8f;
        run++;
        float kw = J * 0.5f + KorridorAnash;
        AddPiece(t, T0 + 40f, Kutia(t, -kw, kw, KorridorPoshte, KorridorLart, c - kw, c + kw));

        // dy segmente për secilën degë (pa pengesa, që zgjedhja të mos jetë kurth)
        deget = new Dega[2];
        for (int k = 0; k < 2; k++)
        {
            int ana = k == 0 ? anaA : -anaA;
            var d = new Dega { ana = ana, profili = k == 0 ? pA : pB };
            run++;
            dir = side * ana;
            cursor = center + dir * (J / 2f);
            trackDist = T0;
            degaPaPengesa = true;
            profiliGjenerimit = d.profili;   // vetëm për monedhat e thesarit në degën sekrete
            int c0 = pieces.Count;
            for (int i = 0; i < 2; i++) { afterTurn = i == 0; SpawnStraight(false); count++; }
            for (int i = c0; i < pieces.Count; i++) d.pjeset.Add(pieces[i]);
            d.cursor = cursor; d.dir = dir; d.run = run; d.trackFund = trackDist;
            if (d.pjeset.Count > 0) Shenjat(d.pjeset[0].go.transform, d.profili);
            deget[k] = d;
        }
        degaPaPengesa = false;
        profiliGjenerimit = V.Profili.Normal;
        afterTurn = false;

        // autopiloti (dhe vrapi i shpejtë) zgjedh sipas Rruget.AutoZgjedhja; lojtari e ndryshon me shigjetat
        int anaAuto = Random.value < 0.5f ? -1 : 1;
        var deshira = Rruget.AutoProfili();
        foreach (var d in deget) if (deshira.HasValue && d.profili == deshira.Value) anaAuto = d.ana;
        var j = new Junction { center = center, anash = side, piruni = true };
        j.Zgjidh(anaAuto);
        junctions.Add(j);
        Debug.Log("Tempulli: pirun te " + (int)Prog + " m: majtas " + DegaNe(-1).profili + ", djathtas " + DegaNe(1).profili);
    }

    // ZGJIMI: profili i degës në atë anë të pirunit që pret (Normal kur s'ka pirun) - shenjat në ekran
    public V.Profili ProfiliIDeges(int ana) => deget == null ? V.Profili.Normal : DegaNe(ana).profili;

    Dega DegaNe(int ana) { foreach (var d in deget) if (d.ana == ana) return d; return deget[0]; }

    // lojtari u kthye: dega tjetër bie, profili i zgjedhur fillon
    void ZgjidhDegen(Junction j)
    {
        if (deget == null) return;
        Dega zgj = null;
        foreach (var d in deget)
        {
            if (d.ana == j.turn) zgj = d;
            else HidheDegen(d);
        }
        deget = null;
        if (zgj == null) return;
        cursor = zgj.cursor; dir = zgj.dir; run = zgj.run; trackDist = zgj.trackFund;
        afterTurn = false; sinceSpecial = 0; pengesaFundit = null;

        profiliGjenerimit = zgj.profili;
        float gjatesia = Random.Range(150f, 250f);
        profiliDeri = zgj.trackFund - 2f * segmentLength + gjatesia;
        if (rezervaBaze < 0f) rezervaBaze = veshtiresia.rezerva;
        veshtiresia.rezerva = V.Profilet.Rezerva(zgj.profili, rezervaBaze);
        Rruget.Fillo(player, zgj.profili, zgj.ana, profiliDeri);
    }

    // dega e pazgjedhur: hiqet nga lista e pjesëve dhe bie poshtë në re (pastaj fshihet)
    void HidheDegen(Dega d)
    {
        foreach (var p in d.pjeset)
        {
            pieces.Remove(p);
            if (p.go == null) continue;
            p.go.GetComponentsInChildren(true, coinBuffer);
            foreach (var c in coinBuffer) ReturnCoin(c);
            foreach (var col in p.go.GetComponentsInChildren<Collider>()) col.enabled = false;
            var r = p.go.AddComponent<Rrezimi>();
            r.mesh = p.merged;
        }
    }

    // profili mbaron pas 150-250 m: rezerva dhe dendësia kthehen në normale
    void PerditesoProfilin()
    {
        if (profiliGjenerimit == V.Profili.Normal || trackDist < profiliDeri) return;
        profiliGjenerimit = V.Profili.Normal;
        if (rezervaBaze >= 0f) veshtiresia.rezerva = rezervaBaze;
    }

    // zona e thesarit (dega sekrete): tri rreshta monedhash përgjatë segmentit
    void MonedhaThesari(Transform t, float L)
    {
        for (int lane = -1; lane <= 1; lane++)
            Coins(t, lane * laneWidth, 2f + Mathf.Abs(lane) * 0.7f, Mathf.FloorToInt((L - 4f) / 1.6f), lane == 0 ? 0.8f : 1.2f, 1.6f, false);
    }

    // ---------------- shenjat para pirunit (te hyrja e secilës degë) ----------------
    void Shenjat(Transform t, V.Profili profili)
    {
        if (profili == V.Profili.Sekrete) { HyrjaSekrete(t); return; }
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * (H + 0.25f);
            if (profili == V.Profili.ERrezikshme)
            {
                // shtyllë me pishtar të kuq dhe kafkë (sfera) në krye
                Block(t, "Shenja_Shtylla", new Vector3(x, 1.55f, 1.6f), new Vector3(0.55f, 1.8f, 0.55f), stoneDark, false);
                Kafka(t, new Vector3(x, 2.75f, 1.6f));
                if (flame != null)
                {
                    Pishtari.Krijo(t, new Vector3(x, 3.15f, 1.6f), flame, MaterialiKuq(), pishtarDrita);
                    NgjyrosPishtarin(t);
                }
                Kafka(t, new Vector3(x, 1.05f, 5.5f));   // kafkë e dytë mbi bordurë
            }
            else
            {
                // shtizë druri me flamur të gjelbër
                var dru = wood != null ? wood : carved;
                Block(t, "Shenja_Shtiza", new Vector3(x, 2.2f, 1.6f), new Vector3(0.14f, 3.6f, 0.14f), dru, false);
                Block(t, "Shenja_Flamuri", new Vector3(x - s * 0.55f, 3.45f, 1.6f), new Vector3(1.0f, 0.65f, 0.05f), MaterialiJeshil(), false);
                Block(t, "Shenja_Maja", new Vector3(x, 4.08f, 1.6f), new Vector3(0.22f, 0.22f, 0.22f), gold, false);
            }
        }
    }

    void Kafka(Transform t, Vector3 p)
    {
        var kocka = stone != null ? stone : carved;
        Prim(PrimitiveType.Sphere, t, "Shenja_Kafka", p, new Vector3(0.5f, 0.46f, 0.5f), kocka, false);
        Block(t, "Shenja_Nofulla", p + new Vector3(0, -0.24f, -0.05f), new Vector3(0.3f, 0.14f, 0.3f), kocka, false);
        for (int s = -1; s <= 1; s += 2)
            Prim(PrimitiveType.Sphere, t, "Shenja_Syri", p + new Vector3(s * 0.1f, 0.02f, -0.21f), new Vector3(0.12f, 0.12f, 0.06f), MaterialiKuq(), false);
    }

    // flaka e pishtarit të fundit të krijuar në t: ngjyrë e kuqe
    static void NgjyrosPishtarin(Transform t)
    {
        var p = t.GetChild(t.childCount - 1);
        var ps = p.GetComponentInChildren<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.25f, 0.18f), new Color(0.8f, 0.05f, 0.05f));
            var col = ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.5f, 0.4f), 0f), new GradientColorKey(new Color(0.95f, 0.1f, 0.08f), 0.5f), new GradientColorKey(new Color(0.35f, 0.02f, 0.02f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }
        var l = p.GetComponentInChildren<Light>();
        if (l != null) l.color = new Color(1f, 0.22f, 0.15f);
    }

    // hyrja sekrete: mur me të çarë poshtë (lartësia 1,1 m) - kalohet vetëm duke rrëshqitur
    void HyrjaSekrete(Transform t)
    {
        const float z = 9f, poshte = 1.1f, lart = 4.4f;
        var m = Block(t, "Porta_Sekrete", new Vector3(0, (poshte + lart) * 0.5f, z), new Vector3(Wd + 1.6f, lart - poshte, 0.9f), wall, true);
        KontrolletEReja.Pengese(m);   // ZGJIMI: hitbox më i vogël se pamja (çelësi fikur = AddComponent<Obstacle>)
        Block(t, "Porta_Sekrete_Brezi", new Vector3(0, 3.4f, z - 0.5f), new Vector3(Wd + 1.7f, 0.8f, 0.15f), carved, false);
        Gable(t, new Vector3(0, lart, z), Wd + 2.2f, 1.6f, 1.4f);
        // gurë të thyer përgjatë të çarës (pa collider, mbi 1,1 m)
        for (float x = -H; x <= H; x += Random.Range(0.6f, 1.1f))
        {
            var g = Block(t, "Porta_Sekrete_Guri", new Vector3(x, poshte + 0.12f, z - 0.3f), new Vector3(Random.Range(0.3f, 0.6f), 0.25f, 0.4f), stoneDark, false);
            g.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-25f, 25f));
        }
        Theks(t, new Vector3(0, poshte - 0.02f, z - 0.47f), new Vector3(Wd, 0.06f, 0.05f));
    }

    Material MaterialiJeshil()
    {
        if (mJeshile == null) mJeshile = Ngjyrosur(glow != null ? glow : gold, new Color(0.18f, 0.85f, 0.3f), "Shenja_Jeshile");
        return mJeshile;
    }

    Material MaterialiKuq()
    {
        if (mKuqe == null) mKuqe = Ngjyrosur(glow != null ? glow : gold, new Color(0.9f, 0.08f, 0.06f), "Shenja_Kuqe");
        return mKuqe;
    }

    static Material Ngjyrosur(Material baza, Color c, string emri)
    {
        var m = new Material(baza) { name = emri };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 1.6f);
        return m;
    }
}
