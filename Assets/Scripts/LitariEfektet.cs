using UnityEngine;

// Tempulli i Humbur - grimcat e shpejtësisë në litar: vija të holla drita që kalojnë pranë Artës.
// Krijohet nga PlayerController (Awake). Sistemi i grimcave krijohet që në nisje dhe "ngrohet" (pa ngecje te litari i parë);
// emetimi ndizet vetëm kur Arta varet në litar.
public class LitariEfektet : MonoBehaviour
{
    public PlayerController player;
    ParticleSystem ps;

    void Start()
    {
        if (player == null) return;
        Material mat = null;
        if (player.sparkle != null)
        {
            var r0 = player.sparkle.GetComponent<ParticleSystemRenderer>();
            if (r0 != null) mat = r0.sharedMaterial;
        }
        if (mat == null) { enabled = false; return; }   // pa material grimcash: pa efekt (asgjë tjetër s'ndryshon)

        var g = new GameObject("Litari_Grimcat");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0f, 1.4f, 7f);
        ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.35f), new Color(1f, 0.9f, 0.7f, 0.55f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(7f, 4f, 2f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Stretch;   // vija të zgjatura sipas shpejtësisë
        r.velocityScale = 0.06f; r.lengthScale = 1f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
        ps.Emit(1);   // ngrohja
    }

    void Update()
    {
        if (ps == null) return;
        bool neLitar = player != null && player.OnZipline && !player.IsDead;
        var em = ps.emission;   // merret çdo herë nga sistemi (moduli i ruajtur humbet pas rikompilimit në Play)
        em.rateOverTime = neLitar ? 90f : 0f;
        if (!neLitar) return;
        // grimcat lëvizin prapa (drejt kamerës) në hapësirën e botës: me lëvizjen e Artës duken si vija shpejtësie
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        Vector3 v = -player.Forward * 12f;
        vel.x = v.x; vel.y = 0f; vel.z = v.z;
    }
}
