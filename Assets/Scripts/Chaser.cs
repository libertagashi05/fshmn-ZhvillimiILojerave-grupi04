using System.Collections.Generic;
using UnityEngine;

// Rojtari prej guri që e ndjek lojtarin nga pas. Në fillim është afër, pastaj mbetet pas.
// Kur lojtari përplaset, rojtari e kap.
public class Chaser : MonoBehaviour
{
    public PlayerController player;
    public Material stone, moss, eyes;
    float gap = 5f;
    float t;
    readonly List<(Vector3 p, float d)> trail = new List<(Vector3, float)>();
    Transform legL, legR, armL, armR, body;
    Qente qente;   // QENTË: tre qen endacakë në vend të rojtarit prej guri (Qente.cs)

    void Start()
    {
        if (Qente.NeKeteBote)
        {
            transform.localScale = Vector3.one * 0.7f;
            qente = Qente.Nderto(transform, stone);
            if (player != null) player.OnEvent += e => { if (e == "stumble" && qente != null) qente.Leh(1f); };
            // SULMI: qentë jo vetëm ndjekin - herë pas here njëri vrapon anash dhe hidhet mbi Artën
            var s = gameObject.AddComponent<QenteSulmi>();
            s.player = player; s.baza = stone;
        }
        else Build();
        if (player != null) transform.position = player.transform.position - Vector3.forward * gap;
    }

    // QENTË: qentë vrapojnë mbi tokën që gjendet poshtë tyre (jo në lartësinë e Artës): mbi një gropë të shkurtër
    // hidhen në hark, mbi humnerën e litarit ose mbi ujë të thellë fshihen derisa të ketë sërish tokë.
    static readonly RaycastHit[] rhToka = new RaycastHit[12];
    float tokaFundit = float.NaN, paToke;
    bool qenteDuken = true;
    Renderer[] qenteR;

    Vector3 QenteNeToke(Vector3 pos, bool kapi)
    {
        int n = Physics.RaycastNonAlloc(pos + Vector3.up * 2.5f, Vector3.down, rhToka, 9f, ~0, QueryTriggerInteraction.Ignore);
        float maj = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            var c = rhToka[i].collider;
            if (c == null || c.GetComponentInParent<Obstacle>() != null || c.GetComponentInParent<PlayerController>() != null) continue;
            if (rhToka[i].point.y > maj) maj = rhToka[i].point.y;
        }
        if (maj > float.NegativeInfinity)
        {
            tokaFundit = maj; paToke = 0f;
            pos.y = maj;
            QenteShfaq(true);
        }
        else if (kapi || float.IsNaN(tokaFundit)) QenteShfaq(true);
        else
        {
            paToke += Time.deltaTime;
            if (paToke < 0.6f) pos.y = tokaFundit + Mathf.Sin(paToke / 0.6f * Mathf.PI) * 0.9f;   // kërcim mbi gropë
            else { pos.y = tokaFundit; QenteShfaq(false); }
        }
        return pos;
    }

    void QenteShfaq(bool po)
    {
        if (qenteDuken == po) return;
        qenteDuken = po;
        if (qenteR == null) qenteR = GetComponentsInChildren<Renderer>(true);
        foreach (var r in qenteR) if (r != null) r.enabled = po;
    }

    void Build()
    {
        body = new GameObject("Trupi").transform;
        body.SetParent(transform, false);
        transform.localScale = Vector3.one * 0.7f;
        Part(body, PrimitiveType.Cube, new Vector3(0, 2.3f, 0), new Vector3(1.5f, 1.4f, 0.9f), stone);
        Part(body, PrimitiveType.Cube, new Vector3(0, 3.35f, 0.05f), new Vector3(0.8f, 0.7f, 0.75f), stone);
        Part(body, PrimitiveType.Cube, new Vector3(0, 3.75f, 0), new Vector3(0.85f, 0.12f, 0.8f), moss);
        Part(body, PrimitiveType.Cube, new Vector3(0, 2.9f, -0.1f), new Vector3(1.55f, 0.2f, 0.95f), moss);
        for (int s = -1; s <= 1; s += 2)
            Part(body, PrimitiveType.Sphere, new Vector3(s * 0.18f, 3.4f, 0.42f), new Vector3(0.14f, 0.1f, 0.06f), eyes);
        legL = Limb(new Vector3(-0.4f, 1.6f, 0), new Vector3(0.55f, 1.6f, 0.6f));
        legR = Limb(new Vector3(0.4f, 1.6f, 0), new Vector3(0.55f, 1.6f, 0.6f));
        armL = Limb(new Vector3(-1.0f, 2.9f, 0), new Vector3(0.45f, 1.5f, 0.5f));
        armR = Limb(new Vector3(1.0f, 2.9f, 0), new Vector3(0.45f, 1.5f, 0.5f));
    }

    Transform Limb(Vector3 pivot, Vector3 size)
    {
        var p = new GameObject("Pivot").transform;
        p.SetParent(body, false);
        p.localPosition = pivot;
        Part(p, PrimitiveType.Cube, new Vector3(0, -size.y / 2, 0), size, stone);
        return p;
    }

    void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        Destroy(g.GetComponent<Collider>());
    }

    void Update()
    {
        if (player == null) return;
        bool playing = GameManager.Instance == null || GameManager.Instance.Playing;
        if (!playing && !player.IsDead) return;

        if (!player.IsDead)
        {
            // QENTË: gjurma në lartësinë e tokës (qentë s'kërcejnë bashkë me Artën)
            var pp = player.transform.position;
            if (qente != null) pp.y = player.GroundY;
            trail.Add((pp, player.Distance));
            // hiq pikat e vjetra me grupe (RemoveAt(0) zhvendoste 600 elemente në çdo frame)
            if (trail.Count > 700) trail.RemoveRange(0, 100);
            // pas një pengimi rojtari afrohet (si në Temple Run), pastaj mbetet sërish pas
            bool stumbled = Time.time - player.LastStumbleTime < 5f;
            gap = Mathf.MoveTowards(gap, stumbled ? 4.5f : 16f, Time.deltaTime * (stumbled ? 7f : 2.2f));
        }
        else gap = Mathf.MoveTowards(gap, 1.6f, Time.deltaTime * 14f);

        float want = player.Distance - gap;
        Vector3 pos = trail.Count > 0 ? trail[0].p : player.transform.position;
        for (int i = trail.Count - 1; i > 0; i--)
        {
            if (trail[i - 1].d <= want)
            {
                float k = Mathf.InverseLerp(trail[i - 1].d, trail[i].d, want);
                pos = Vector3.Lerp(trail[i - 1].p, trail[i].p, k);
                break;
            }
        }
        if (player.IsDead && gap < 3f) pos = Vector3.Lerp(transform.position, player.transform.position - player.Forward * gap, 0.2f);
        Vector3 move = pos - transform.position;
        move.y = 0;
        if (move.sqrMagnitude > 0.0004f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 10f * Time.deltaTime);
        if (qente != null) pos = QenteNeToke(pos, player.IsDead && gap < 3f);
        transform.position = new Vector3(pos.x, pos.y - 0.05f, pos.z);

        t += Time.deltaTime * (player.IsDead ? 4f : player.Speed * 0.55f);
        if (qente != null)   // QENTË: galopi dhe lehja
        {
            qente.Animo(t, player.IsDead && gap < 3f, transform, Time.deltaTime);
            qente.LehNdonjehere(gap, playing && !player.IsDead);
            return;
        }
        float sw = Mathf.Sin(t) * 35f;
        legL.localRotation = Quaternion.Euler(sw, 0, 0);
        legR.localRotation = Quaternion.Euler(-sw, 0, 0);
        armL.localRotation = Quaternion.Euler(-sw * 0.8f - (player.IsDead ? 70 : 0), 0, 0);
        armR.localRotation = Quaternion.Euler(sw * 0.8f - (player.IsDead ? 70 : 0), 0, 0);
        body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(t)) * 0.15f, 0);
    }
}
