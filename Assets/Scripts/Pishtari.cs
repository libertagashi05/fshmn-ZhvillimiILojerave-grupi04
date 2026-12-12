using UnityEngine;

// Tempulli i Humbur - pishtar mbi shtyllat e bordurës: flakë (grimca) + dritë që dridhet.
// Krijohet nga TrackSpawner (Pishtari.Krijo). Drita fiket kur është larg kamerës (më pak kosto).
public class Pishtari : MonoBehaviour
{
    public Light drita;
    // ngjyra e flakës dhe e dritës (BotaAplikuesi e vendos sipas temës: portokalli = zjarr, e kaltër = fener drite)
    public static Color Ngjyra = new Color(1f, 0.62f, 0.28f);

    // fuqia: shumëzues i dritës (p.sh. tempulli i natës ka pishtarë më të fortë)
    public static void Krijo(Transform parent, Vector3 localPos, Material flame, Material bowl, float fuqia = 1f)
    {
        var root = new GameObject("Pishtari").transform;
        root.SetParent(parent, false);
        root.localPosition = localPos;

        // tasi prej guri/bronzi
        var tas = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tas.name = "Pishtari_Tasi";
        Destroy(tas.GetComponent<Collider>());
        tas.transform.SetParent(root, false);
        tas.transform.localPosition = new Vector3(0, 0.08f, 0);
        tas.transform.localScale = new Vector3(0.42f, 0.08f, 0.42f);
        if (bowl != null) tas.GetComponent<MeshRenderer>().sharedMaterial = bowl;

        // flaka
        var fg = new GameObject("Flaka");
        fg.transform.SetParent(root, false);
        fg.transform.localPosition = new Vector3(0, 0.18f, 0);
        fg.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
        var ps = fg.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        // ngjyrat e flakës rrjedhin nga Ngjyra (me portokallinë e paracaktuar dalin saktësisht si më parë)
        Color n = Ngjyra;
        Color c0 = Shumezo(n, 1f, 1.26f, 1.25f), c1 = Shumezo(n, 1f, 0.68f, 0.43f);
        Color g0 = Shumezo(n, 1f, 1.45f, 2.14f), g1 = Shumezo(n, 1f, 0.73f, 0.36f), g2 = Shumezo(n, 0.6f, 0.24f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(c0.r, c0.g, c0.b, 1f), new Color(c1.r, c1.g, c1.b, 1f));
        main.gravityModifier = -0.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        var em = ps.emission; em.rateOverTime = 45f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.14f;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.15f));
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(g0, 0f), new GradientColorKey(g1, 0.5f), new GradientColorKey(g2, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.18f; noise.frequency = 1.5f; noise.scrollSpeed = 1.2f;
        var pr = fg.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = flame;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
        ps.Play();

        // drita
        var lg = new GameObject("Drita");
        lg.transform.SetParent(root, false);
        lg.transform.localPosition = new Vector3(0, 0.6f, 0);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.range = 7.5f * Mathf.Lerp(1f, fuqia, 0.5f); l.intensity = 3.2f * fuqia;
        l.color = n;
        l.shadows = LightShadows.None;
        var p = root.gameObject.AddComponent<Pishtari>();
        p.drita = l;
        // drita ndizet/fiket dhe dridhet nga DritatAfer (vetëm 6-8 më të afërtat përpara Artës janë të ndezura)
        DritatAfer.Regjistro(l, false);
    }

    // ngjyra e flakës: kanalet e ngjyrës bazë shumëzohen me faktorë (kanali më i fortë mbetet i ndritshëm) dhe kufizohen në 0-1
    static Color Shumezo(Color n, float a, float b, float c)
    {
        // faktorët janë dhënë për portokallinë (r > g > b); për ngjyra të tjera zbatohen sipas renditjes së kanaleve
        float mx = Mathf.Max(n.r, Mathf.Max(n.g, n.b)), mn = Mathf.Min(n.r, Mathf.Min(n.g, n.b));
        float F(float v) => v >= mx ? a : (v <= mn ? c : b);
        return new Color(Mathf.Clamp01(n.r * F(n.r)), Mathf.Clamp01(n.g * F(n.g)), Mathf.Clamp01(n.b * F(n.b)), 1f);
    }
}
