using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Tempulli i Humbur - Faza 1 e zgjimit: kontrolle të drejta (çelësi KontrolletEReja).
// Të gjitha funksionet kthejnë sjelljen e vjetër kur çelësi është i fikur. I thërrasin lidhjet "// ZGJIMI:" te
// PlayerController (buffer, coyote, prekja e lehtë), TrackSpawner (hitbox-et), BotaAplikuesi (theksi) dhe GameManager (rifillimi).
public static class KontrolletEReja
{
    static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.KontrolletEReja);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    // ---------------- buffer dhe coyote ----------------
    // shtypjet që ndodhin kur Arta s'mund t'i kryejë (p.sh. në litar, ku PlayerController i injoron)
    static float kohaKercimit = -1f, kohaRreshqitjes = -1f;
    static Rect rLuaj, rMenuja;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { kohaKercimit = kohaRreshqitjes = -1f; rLuaj = rMenuja = default; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro() { ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.KontrolletEReja); }

    public static float Coyote(float vjeter) => On ? C.coyote : vjeter;
    public static float BufferKercimi(float vjeter) => On ? C.bufferKercimi : vjeter;
    // buffer-i matet në kohë reale: slow-motion-i (Time.timeScale) nuk e zgjat
    public static float Dt(float dt) => On ? Time.unscaledDeltaTime : dt;

    public static void Regjistro(bool kercim, bool rreshqitje)
    {
        if (!On) return;
        if (kercim) kohaKercimit = Time.unscaledTime;
        if (rreshqitje) kohaRreshqitjes = Time.unscaledTime;
    }

    // në frame-in e parë kur Arta mund të veprojë sërish: shtypjet e ruajta (jo më të vjetra se buffer-i) zbatohen
    public static void Merr(ref bool kercim, ref bool rreshqitje)
    {
        if (!On) { kohaKercimit = kohaRreshqitjes = -1f; return; }
        float t = Time.unscaledTime;
        if (kohaKercimit >= 0f && t - kohaKercimit <= C.bufferKercimi) kercim = true;
        if (kohaRreshqitjes >= 0f && t - kohaRreshqitjes <= C.bufferRreshqitjeje) rreshqitje = true;
        kohaKercimit = kohaRreshqitjes = -1f;
    }

    // ---------------- hitbox-et ----------------
    // zëvendëson AddComponent<Obstacle>(): me çelësin ndezur collider-i bëhet më i vogël se pamja.
    // Pengesat në gjithë gjerësinë e shtegut (porta, trungu, rrënja) ngushtohen vetëm në lartësi e thellësi,
    // që të mos hapet kalim anash; muret (kthesat, hyrja sekrete) mbeten të plota.
    public static Obstacle Pengese(GameObject g)
    {
        var o = g.AddComponent<Obstacle>();
        if (!On || C.hitboxZvogelimi <= 0f) return o;
        if (g.name.StartsWith("Muri") || g.name.StartsWith("Porta_Sekrete")) return o;
        if (!g.TryGetComponent(out BoxCollider bc)) return o;
        float k = 1f - C.hitboxZvogelimi;
        Vector3 s = bc.size;
        if (s.x < 4f) s.x *= k;
        s.y *= k; s.z *= k;
        bc.size = s;
        return o;
    }

    // goditje nga përpara që e kap Artën vetëm me cep (mbivendosja anash nën pragun): pengim, jo vdekje.
    // normalja kthehet nga ana ku duhet shtyrë Arta (larg qendrës së pengesës).
    public static bool PrekjeELehte(Bounds b, Vector3 poz, float rrezja, Vector3 drejtimi, ref Vector3 normalja)
    {
        if (!On) return false;
        Vector3 side = Vector3.Cross(Vector3.up, drejtimi);
        float qendra = Vector3.Dot(b.center, side);
        float gjysma = Mathf.Abs(side.x) * b.extents.x + Mathf.Abs(side.z) * b.extents.z;
        float lat = Vector3.Dot(poz, side);
        float mbiv = rrezja + gjysma - Mathf.Abs(lat - qendra);
        if (mbiv <= 0f || mbiv >= C.prekjaLeheAnash) return false;
        normalja = side * (lat >= qendra ? 1f : -1f);
        return true;
    }

    // ---------------- theksi i pengesave ----------------
    public static Color NgjyraTheksit(Color eTemes, float mjegullaFillim)
    {
        if (!On || eTemes.maxColorComponent > 0f) return eTemes;
        return mjegullaFillim < C.mjegullaEDendurNen ? C.theksBotetMeMjegull : eTemes;
    }

    // shader pa mjegull: shiriti shihet me ngjyrë të plotë edhe kur pengesa vetë është ende në mjegull
    public static void TheksPaMjegull(Material m, Color c)
    {
        if (!On || !C.theksPaMjegull || C.theksShader == null || !C.theksShader.isSupported) return;
        m.shader = C.theksShader;
        m.SetColor("_EmissionColor", c);
    }

    // ---------------- rifillimi pas vdekjes ----------------
    public static float Vonesa(float vjeter) => On ? C.voneseRifillimi : vjeter;

    // butonat e panelit "TË KAPI!" (koordinata GUI): prekja mbi to e lë butonin të punojë vetë
    public static void Butonat(Rect luaj, Rect menuja) { rLuaj = luaj; rMenuja = menuja; }

    // një prekje ose klik kudo (jashtë butonave) = rifillim
    public static bool PrekjeRifillimi()
    {
        if (!On) return false;
        Vector2 p;
#if ENABLE_INPUT_SYSTEM
        var ts = Touchscreen.current; var ms = Mouse.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) p = ts.primaryTouch.position.ReadValue();
        else if (ms != null && ms.leftButton.wasPressedThisFrame) p = ms.position.ReadValue();
        else return false;
#else
        if (!Input.GetMouseButtonDown(0)) return false;
        p = Input.mousePosition;
#endif
        var g = new Vector2(p.x, Screen.height - p.y);
        return !rLuaj.Contains(g) && !rMenuja.Contains(g);
    }

    public static void TekstiRifillimit(Rect panel, float s, GUIStyle st, float kohaVdekjes)
    {
        if (!On || Time.unscaledTime - kohaVdekjes < C.voneseRifillimi) return;
#if ENABLE_INPUT_SYSTEM
        bool prekje = Application.isMobilePlatform || Touchscreen.current != null;
#else
        bool prekje = Application.isMobilePlatform || Input.touchSupported;
#endif
        Color ruaj = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.5f)));
        GUI.Label(new Rect(panel.x, panel.y + 392 * s, panel.width, 40 * s),
            prekje ? "Prek kudo për të rifilluar" : "Kliko ose shtyp Space për të rifilluar", st);
        GUI.color = ruaj;
    }
}
