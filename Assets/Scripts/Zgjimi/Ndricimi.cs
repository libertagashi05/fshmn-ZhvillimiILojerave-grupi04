using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Tempulli i Humbur - Faza 8b: botët e errëta (Nata, Vullkani, Kripta) më të ndritshme, që pengesat të shihen
// edhe në telefon dhe në projektor. Pjesë e çelësit "Identiteti i ri": me JO, ndriçimi mbetet si në skenë.
//  - drita e ambientit dhe mjegulla më të çelëta, mjegulla nis më larg
//  - dielli/hëna më e fortë
//  - Volume i vetin (përparësi 55) me ekspozim më të lartë dhe vinjetë më të lehtë (profili i skenës nuk preket)
//  - "Feneri i Artës": dritë e butë para Artës, që ndriçon shtegun përpara
public class Ndricimi : MonoBehaviour
{
    struct Vlerat { public float ambienti, mjegulla, mjegullaLarg, dielli, ekspozimi, vinjeta, feneri; }

    static bool Merr(string skena, out Vlerat v)
    {
        v = default;
        switch (skena)
        {
            case "Bota_Nata":     v = new Vlerat { ambienti = 1.9f, mjegulla = 2.0f, mjegullaLarg = 1.6f, dielli = 1.7f, ekspozimi = 0.85f, vinjeta = 0.2f, feneri = 2.2f }; return true;
            case "Bota_Vullkani": v = new Vlerat { ambienti = 1.5f, mjegulla = 1.6f, mjegullaLarg = 1.5f, dielli = 1.3f, ekspozimi = 0.45f, vinjeta = 0.2f, feneri = 1.6f }; return true;
            case "Bota_Varri":    v = new Vlerat { ambienti = 2.2f, mjegulla = 2.6f, mjegullaLarg = 1.9f, dielli = 2.2f, ekspozimi = 0.8f,  vinjeta = 0.22f, feneri = 2.6f }; return true;
        }
        return false;
    }

    public PlayerController player;
    Light feneri;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p =>
        {
            if (!Identiteti.On || !Merr(SceneManager.GetActiveScene().name, out var v)) return;
            var n = p.gameObject.AddComponent<Ndricimi>();
            n.player = p;
            n.Zbato(v);
        };
    }

    void Zbato(Vlerat v)
    {
        // ambienti (Trilight): shumëzohet, me një minimum që toka të mos jetë e zezë
        RenderSettings.ambientSkyColor = Ndrico(RenderSettings.ambientSkyColor, v.ambienti, 0.12f);
        RenderSettings.ambientEquatorColor = Ndrico(RenderSettings.ambientEquatorColor, v.ambienti, 0.1f);
        RenderSettings.ambientGroundColor = Ndrico(RenderSettings.ambientGroundColor, v.ambienti, 0.07f);
        RenderSettings.ambientLight = Ndrico(RenderSettings.ambientLight, v.ambienti, 0.1f);
        // mjegulla me ngjyrë (jo e zezë) dhe më larg
        RenderSettings.fogColor = Ndrico(RenderSettings.fogColor, v.mjegulla, 0.08f);
        RenderSettings.fogStartDistance *= v.mjegullaLarg;
        RenderSettings.fogEndDistance *= Mathf.Lerp(1f, v.mjegullaLarg, 0.6f);
        RenderSettings.fogDensity /= v.mjegullaLarg;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) l.intensity = Mathf.Max(l.intensity * v.dielli, 0.9f);

        var go = new GameObject("Ndricimi_Volume");
        go.transform.SetParent(transform, false);
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 55f;
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        p.Add<ColorAdjustments>(true).postExposure.Override(v.ekspozimi);
        p.Add<Vignette>(true).intensity.Override(v.vinjeta);
        vol.sharedProfile = p;

        var fg = new GameObject("Feneri_Artes");
        fg.transform.SetParent(transform, false);
        feneri = fg.AddComponent<Light>();
        feneri.type = LightType.Point;
        feneri.range = 16f;
        feneri.intensity = v.feneri;
        feneri.color = new Color(1f, 0.88f, 0.7f);
        feneri.shadows = LightShadows.None;
        feneri.renderMode = LightRenderMode.ForcePixel;   // drita kryesore e shtegut: mos u humb mes pishtarëve
        LateUpdate();
    }

    static Color Ndrico(Color c, float f, float min)
    {
        var r = new Color(Mathf.Max(c.r * f, min), Mathf.Max(c.g * f, min), Mathf.Max(c.b * f, min), c.a);
        float m = Mathf.Max(r.r, Mathf.Max(r.g, r.b));
        return m > 1f ? r / m : r;   // ruaj ngjyrën, mos e kalo 1
    }

    // feneri qëndron 5 m përpara dhe 2.5 m mbi Artën (kthehet me të në kthesa)
    void LateUpdate()
    {
        if (feneri == null || player == null) return;
        var t = player.transform;
        var para = Vector3.ProjectOnPlane(t.forward, Vector3.up);
        if (para.sqrMagnitude < 0.01f) para = Vector3.forward;
        feneri.transform.position = t.position + para.normalized * 5f + Vector3.up * 2.5f;
    }
}
