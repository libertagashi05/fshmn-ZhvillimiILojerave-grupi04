using UnityEngine;
using UnityEngine.Rendering;

// Tempulli i Humbur - pasqyrimet në kohë reale (më realiste): një "reflection probe" që ndjek Artën dhe rifreskohet
// vazhdimisht (një faqe e kubit për frame), që akulli, uji, ari, patinat dhe guri i lëmuar të pasqyrojnë qiellin,
// pishtarët, portalet dhe shtegun përreth (jo vetëm qiellin e paracaktuar).
// Vetëm në cilësinë e lartë (Cilesia "E lartë"); në laptopë të dobët nuk shtohet fare.
// Shtohet nga GameManager.Awake.
public class Pasqyrimet : MonoBehaviour
{
    public float rifreskimi = 0.25f;   // sekonda mes rifreskimeve të plota
    public int rezolucioni = 128;

    ReflectionProbe probe;
    int renderId = -1;
    float koha;
    Transform ndiq;

    void Start()
    {
        if (Cilesia.Aktiv != Cilesia.Larte) { enabled = false; return; }
        var gm = GameManager.Instance;
        ndiq = gm != null && gm.player != null ? gm.player.transform : null;
        var go = new GameObject("Pasqyrimet_Probe");
        go.transform.SetParent(transform, false);
        probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;   // një faqe për frame: pa ngecje
        probe.resolution = rezolucioni;
        probe.hdr = true;
        probe.size = new Vector3(90f, 50f, 90f);
        probe.boxProjection = false;
        probe.importance = 1;
        probe.intensity = 1f;
        probe.nearClipPlane = 0.5f;
        probe.farClipPlane = 260f;
        probe.shadowDistance = 0f;                    // pa hije brenda pasqyrimit (më lirë)
        probe.clearFlags = ReflectionProbeClearFlags.Skybox;
        probe.blendDistance = 6f;
        Ndiq();
    }

    void Ndiq()
    {
        if (probe == null) return;
        Vector3 p = ndiq != null ? ndiq.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        probe.transform.position = p + Vector3.up * 1.6f;
    }

    void LateUpdate()
    {
        if (probe == null) return;
        Ndiq();
        koha -= Time.unscaledDeltaTime;
        if (koha <= 0f && (renderId < 0 || probe.IsFinishedRendering(renderId)))
        {
            renderId = probe.RenderProbe();
            koha = rifreskimi;
        }
    }
}
