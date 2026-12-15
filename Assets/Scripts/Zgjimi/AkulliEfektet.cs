using UnityEngine;

// Tempulli i Humbur - Faza 8c: rrëshqitja në akull më reale (pjesë e çelësit "Identiteti i ri").
// Pluhur bore që spërkat pas këmbëve të Artës sa është në teposhtë (sa më shpejt, aq më shumë) dhe një shpërthim
// bore kur del prej saj (frenimi). Fizika (shpejtimi gradual, më pak kapje anash) është te PlayerController ("// IDENTITETI").
public class AkulliEfektet : MonoBehaviour
{
    public PlayerController player;
    ParticleSystem ps;
    bool ishte;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p =>
        {
            if (!Identiteti.On) return;   // pa teposhte akulli në botë, thjesht s'lëshon asgjë
            p.gameObject.AddComponent<AkulliEfektet>().player = p;
        };
    }

    void Start()
    {
        Material mat = player != null && player.sparkle != null ? player.sparkle.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;
        if (mat == null) { enabled = false; return; }
        var go = new GameObject("Akulli_Bora");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.1f, -0.3f);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
        main.startColor = new Color(0.92f, 0.96f, 1f, 0.85f);
        main.gravityModifier = 0.6f;
        main.maxParticles = Mathf.RoundToInt(220 * Cilesia.Grimcat);
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 28f; sh.radius = 0.25f;
        sh.rotation = new Vector3(-150f, 0f, 0f);   // prapa dhe lart
        var em = ps.emission; em.rateOverTime = 0f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        ps.Play();
    }

    void Update()
    {
        if (ps == null || player == null) return;
        bool ne = player.NeAkull && !player.IsDead;
        var em = ps.emission;
        em.rateOverTime = ne ? Mathf.Lerp(25f, 90f, Mathf.Clamp01((player.Speed - 8f) / 14f)) * Cilesia.Grimcat : 0f;
        if (ishte && !ne && !player.IsDead) ps.Emit(Mathf.RoundToInt(40 * Cilesia.Grimcat));   // frenimi: shpërthim bore
        ishte = ne;
    }
}
