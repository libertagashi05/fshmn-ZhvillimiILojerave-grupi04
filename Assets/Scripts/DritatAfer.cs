using System.Collections.Generic;
using UnityEngine;

// Tempulli i Humbur - menaxheri i dritave të vogla (pishtarët dhe fenerët e dimrit).
// Më parë çdo pishtar/fener mbante dritën e vet të ndezur deri në 70-75 m: me dhjetëra Point Light njëherësh.
// Tani vetëm N dritat më të afërta PËRPARA kamerës (brenda Cilesia.LargesiaPishtareve) janë të ndezura;
// të tjerat shuhen/ndizen butë (pa "kërcim"). Flaka/xhami që shkëlqen mbeten gjithmonë (janë materiale, jo drita).
// Një skript i vetëm për të gjitha dritat: pa Update te çdo pishtar.
public class DritatAfer : MonoBehaviour
{
    class Drite
    {
        public Light l; public Transform t;
        public float baza, fara, pesha, rrezja, larg2;
        public bool qiri;          // fener: merr frymë lehtë; pishtar: dridhet si flakë
        public bool zgjedhur;
    }

    static readonly List<Drite> dritat = new List<Drite>(256);
    static DritatAfer instanca;
    static Transform kamera;
    float rizgjedhja;
    readonly List<Drite> kandidatet = new List<Drite>(64);
    static readonly System.Comparison<Drite> SipasLargesise = (a, b) => a.larg2.CompareTo(b.larg2);

    // sa drita njëherësh sipas grafikës
    static int Maks => Cilesia.Aktiv == Cilesia.Larte ? 8 : Cilesia.Aktiv == Cilesia.Mesme ? 6 : 4;

    public static void Regjistro(Light l, bool qiri)
    {
        if (l == null) return;
        if (instanca == null)
        {
            var g = new GameObject("DritatAfer");
            instanca = g.AddComponent<DritatAfer>();
        }
        // rreze më e shkurtër (6-7 m): më pak piksela për çdo dritë
        l.range = Mathf.Min(l.range, qiri ? 7f : 6.5f);
        l.shadows = LightShadows.None;
        var d = new Drite { l = l, t = l.transform, baza = l.intensity, fara = Random.value * 100f, rrezja = l.range, qiri = qiri };
        l.intensity = 0f; l.enabled = false;
        dritat.Add(d);
    }

    void OnDestroy()
    {
        if (instanca == this) { instanca = null; dritat.Clear(); }
    }

    void Update()
    {
        if (kamera == null) { if (Camera.main != null) kamera = Camera.main.transform; else return; }
        float dt = Time.deltaTime;

        // zgjedhja 5 herë në sekondë (jo në çdo frame): më të afërtat përpara kamerës
        rizgjedhja -= dt;
        if (rizgjedhja <= 0f)
        {
            rizgjedhja = 0.2f;
            Zgjidh();
        }

        float t = Time.time;
        for (int i = dritat.Count - 1; i >= 0; i--)
        {
            var d = dritat[i];
            if (d.l == null) { dritat.RemoveAt(i); continue; }   // pjesa e shtegut u fshi
            d.pesha = Mathf.MoveTowards(d.pesha, d.zgjedhur ? 1f : 0f, dt * 2.5f);   // zbehje e butë ~0.4 s
            bool ndez = d.pesha > 0.001f;
            if (d.l.enabled != ndez) d.l.enabled = ndez;
            if (!ndez) continue;
            float lek = d.qiri
                ? 0.92f + 0.08f * Mathf.PerlinNoise(t * 2.2f + d.fara, d.fara)
                : 0.78f + 0.3f * Mathf.PerlinNoise(t * 7f + d.fara, d.fara) + 0.08f * Mathf.Sin((t * 7f + d.fara) * 3.1f);
            d.l.intensity = d.baza * lek * d.pesha;
        }
    }

    void Zgjidh()
    {
        Vector3 kp = kamera.position, kf = kamera.forward;
        float larg = Cilesia.LargesiaPishtareve, larg2 = larg * larg;
        kandidatet.Clear();
        foreach (var d in dritat)
        {
            d.zgjedhur = false;
            if (d.l == null || !d.t.gameObject.activeInHierarchy) continue;
            Vector3 v = d.t.position - kp;
            float m2 = v.sqrMagnitude;
            if (m2 > larg2) continue;
            // pas kamerës: vetëm nëse drita prek ende pamjen (shumë afër)
            if (Vector3.Dot(v, kf) < -d.rrezja) continue;
            d.larg2 = m2;
            kandidatet.Add(d);
        }
        kandidatet.Sort(SipasLargesise);   // krahasues statik: pa alokim
        int n = Mathf.Min(Maks, kandidatet.Count);
        for (int i = 0; i < n; i++) kandidatet[i].zgjedhur = true;
    }
}
