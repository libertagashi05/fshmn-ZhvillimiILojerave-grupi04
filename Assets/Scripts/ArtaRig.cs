using UnityEngine;
using UnityEngine.Animations.Rigging;

// Rregullime procedurale mbi animacionet (Animation Rigging), vendoset te "Arta":
//  - koka/qafa shikojnë përpara dhe, afër kthesës, nga drejtimi i ri (si vrapues i vërtetë)
//  - në litar duart kapin litarin me IK (sido që të lëvizë trupi)
// Peshat ndryshojnë butë; në vdekje çdo gjë fiket që animacioni të luhet i pastër.
[DefaultExecutionOrder(100)]   // pas PlayerController, para Animator-it
public class ArtaRig : MonoBehaviour
{
    public PlayerController player;
    public MultiAimConstraint headAim, neckAim;
    public TwoBoneIKConstraint handL, handR;
    public Transform lookTarget, handTargetL, handTargetR;
    [Range(0, 1)] public float lookWeight = 0.65f;
    public float lookDistance = 12f;
    // hyrja (IntroCinematic): Arta shikon këtu në vend të rrugës
    public static bool LookOverride;
    public static Vector3 LookOverridePos;
    float wLook, wHands;
    Vector3 lookPos;
    // HARKU I DIELLIT (HarkuDiellit.cs): pesha e pozës së gjuajtjes, drejtimi nga Dragoi dhe caku për kokën
    public static float HarkW;
    public static Vector3 HarkDrejtimi = Vector3.forward, HarkCaku;
    Vector3 tlLok, trLok;
    bool levizur;

    void Start()
    {
        if (player) lookPos = player.transform.position + player.Forward * lookDistance + Vector3.up * 1.6f;
        if (handTargetL) tlLok = handTargetL.localPosition;
        if (handTargetR) trLok = handTargetR.localPosition;
    }

    void Update()
    {
        if (player == null) return;
        float dt = Time.deltaTime;
        var p = player.transform.position;
        Vector3 fwd = player.Forward;
        Vector3 want = p + fwd * lookDistance + Vector3.up * 1.6f;
        // afër kthesës koka kthehet nga rruga e re
        var sp = TrackSpawner.Instance;
        var j = sp != null ? sp.NextJunction() : null;
        if (j != null)
        {
            float along = Vector3.Dot(p - j.center, fwd);
            if (along > -16f && along < 2f)
            {
                float k = Mathf.InverseLerp(-16f, -4f, along);
                want = Vector3.Lerp(want, j.center + j.newDir * lookDistance + Vector3.up * 1.6f, k * 0.8f);
            }
        }
        bool hark = HarkW > 0.001f && !player.IsDead && !player.OnZipline;
        if (hark) want = HarkCaku;   // HARKU: koka shikon Dragoin
        if (LookOverride) want = LookOverridePos;
        lookPos = Vector3.Lerp(lookPos, want, 1f - Mathf.Exp(-(LookOverride ? 3.5f : 6f) * dt));
        if (lookTarget) lookTarget.position = lookPos;

        bool alive = !player.IsDead;
        float lw = alive && !player.OnZipline && !player.NeSalto ? (player.IsSliding ? lookWeight * 0.4f : lookWeight) : 0f;
        lw *= 1f - player.ShikimPrapa;   // kur shikon pas shpine (shtresa "Shikimi"), koka s'tërhiqet përpara
        if (LookOverride && alive) lw = 0.95f;
        float hw = alive && player.OnZipline ? 1f : 0f;
        // HARKU: dora e majtë shtrihet me harkun drejt Dragoit, e djathta tërheq kordën te gjoksi
        if (hark && handTargetL && handTargetR)
        {
            var gj = player.animator != null ? player.animator.GetBoneTransform(HumanBodyBones.Chest) : null;
            Vector3 o = gj != null ? gj.position : p + Vector3.up * 1.35f;
            Vector3 d = HarkDrejtimi.sqrMagnitude > 0.01f ? HarkDrejtimi.normalized : fwd;
            Vector3 djathtas = Vector3.Cross(Vector3.up, d).normalized;
            handTargetL.position = o + d * 0.6f + Vector3.up * 0.05f - djathtas * 0.06f;
            handTargetR.position = o + d * 0.12f + Vector3.up * 0.08f + djathtas * 0.08f;
            levizur = true;
            hw = HarkW;
            lw = Mathf.Max(lw, 0.9f * HarkW);
        }
        else if (levizur)
        {
            if (handTargetL) handTargetL.localPosition = tlLok;
            if (handTargetR) handTargetR.localPosition = trLok;
            levizur = false;
        }
        wLook = Mathf.MoveTowards(wLook, lw, dt * (hark ? 10f : player.NeSalto ? 12f : 3f));   // gjatë saltos koka s'kthehet
        wHands = Mathf.MoveTowards(wHands, hw, dt * (hark || levizur ? 12f : 4f));
        if (headAim) headAim.weight = wLook;
        if (neckAim) neckAim.weight = wLook * 0.5f;
        if (handL) handL.weight = wHands;
        if (handR) handR.weight = wHands;
    }
}
