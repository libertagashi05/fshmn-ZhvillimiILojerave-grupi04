using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Tempulli i Humbur - Faza 7 e zgjimit: zëri i ri (çelësi AudioIRi).
//  - Muzika shpejtohet pak bashkë me vrapin (pitch 1 → 1 + muzikaShpejtimi).
//  - Shtresa e tensionit (daulle të thella + dron), e krijuar me kod: hyn me shkallët e zgjimit, plot gjatë boss-it.
//  - Butoni "Pa zë" gjatë lojës (mbi butonin e pauzës): prekje ose klikim; ruhet si M / "Zëri" në menu (PlayerPrefs "PaZe").
// Me çelësin fikur muzika mbetet si më parë (pitch 1, pa shtresë, pa buton).
public class AudioIRi : MonoBehaviour
{
    public PlayerController player;
    public static bool On => ZgjimiCilesimet.Ndezur(ZgjimiCilesimet.Celesi.AudioIRi);
    static ZgjimiCilesimet C => ZgjimiCilesimet.I;

    AudioSource muzika, tensioni;
    bool ndryshova;
    float vol;
    static AudioClip klipTensioni;
    public static Rect ButoniRect;   // koordinata GUI (edhe MatesiFuqise mund ta shmangë)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { ButoniRect = default; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Regjistro()
    {
        ZgjimiSistemet.UKrijuaLojtari += p => p.gameObject.AddComponent<AudioIRi>().player = p;
        ZgjimiPaneli.ShenoGati(ZgjimiCilesimet.Celesi.AudioIRi);
    }

    void Awake() { useGUILayout = false; }

    void Update()
    {
        var gm = GameManager.Instance;
        if (muzika == null && gm != null)
        {
            var s = gm.GetComponent<SoundFX>();
            if (s != null) muzika = s.Muzika;
        }
        if (!On)
        {
            ButoniRect = default;
            if (ndryshova) { if (muzika != null) muzika.pitch = 1f; if (tensioni != null) tensioni.Stop(); ndryshova = false; }
            return;
        }
        if (muzika == null || player == null) return;
        ndryshova = true;
        bool luan = gm != null && gm.Playing && !player.IsDead;
        float sh = Mathf.InverseLerp(player.startSpeed, player.maxSpeed, player.Speed);
        float pitch = 1f + C.muzikaShpejtimi * sh;
        muzika.pitch = Mathf.MoveTowards(muzika.pitch, pitch, Time.unscaledDeltaTime * 0.2f);

        // shtresa e tensionit
        if (tensioni == null)
        {
            if (klipTensioni == null) klipTensioni = Tensioni();
            tensioni = gameObject.AddComponent<AudioSource>();
            tensioni.playOnAwake = false; tensioni.loop = true; tensioni.volume = 0f; tensioni.clip = klipTensioni;
        }
        float cak = 0f;
        if (luan && !SoundFX.Muted && TempulliZgjohet.On)
            cak = Boss.Aktiv ? 1f : Mathf.Clamp01(TempulliZgjohet.Shkalla / 3f) * 0.75f;
        vol = Mathf.MoveTowards(vol, cak, Time.unscaledDeltaTime * 0.5f);
        tensioni.volume = vol * C.tensioniZeri;
        tensioni.pitch = muzika.pitch;
        if (vol > 0.001f && !tensioni.isPlaying) tensioni.Play();
        else if (vol <= 0.001f && tensioni.isPlaying) tensioni.Stop();

        if (luan && Prekur()) NdryshoZerin(gm);
    }

    static void NdryshoZerin(GameManager gm)
    {
        SoundFX.Muted = !SoundFX.Muted;
        PlayerPrefs.SetInt("PaZe", SoundFX.Muted ? 1 : 0);
        var s = gm.GetComponent<SoundFX>();
        if (s != null) s.SetMusic(gm.Playing);
    }

    // prekja/klikimi lexohet drejtpërdrejt (si butoni i pauzës), që të punojë edhe kur IMGUI s'e merr
    bool Prekur()
    {
        if (ButoniRect.width <= 0f) return false;
        var r = ButoniRect; r.xMin -= r.width * 0.15f; r.yMin -= r.height * 0.15f; r.xMax += r.width * 0.15f; r.yMax += r.height * 0.15f;
#if ENABLE_INPUT_SYSTEM
        var ts = Touchscreen.current;
        if (ts != null)
            foreach (var t in ts.touches)
                if (t.press.wasPressedThisFrame)
                {
                    Vector2 p = t.position.ReadValue();
                    if (r.Contains(new Vector2(p.x, Screen.height - p.y))) return true;
                }
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame)
        {
            Vector2 p = m.position.ReadValue();
            if (r.Contains(new Vector2(p.x, Screen.height - p.y))) return true;
        }
#endif
        return false;
    }

    void OnGUI()
    {
        if (!On || Event.current.type != EventType.Repaint) return;
        var gm = GameManager.Instance;
        if (gm == null || !gm.HudVisible || !gm.Playing || player == null || player.IsDead || GameManager.PauzaRect.width <= 0f) { ButoniRect = default; return; }
        float s = HudStili.Shkalla;
        var p = GameManager.PauzaRect;
        float R = p.width * 0.36f;
        var c = new Vector2(p.center.x, p.yMin - 14 * s - R);
        ButoniRect = new Rect(c.x - R, c.y - R, R * 2f, R * 2f);
        HudStili.GuriRreth(c, R, 0.85f);
        // altoparlanti: trup + kon, me valë (PO) ose me vijë të kuqe (JO)
        var ngj = SoundFX.Muted ? new Color(1f, 0.55f, 0.45f) : HudStili.Ari;
        var gc = GUI.color; GUI.color = ngj;
        GUI.DrawTexture(new Rect(c.x - R * 0.5f, c.y - R * 0.18f, R * 0.28f, R * 0.36f), Texture2D.whiteTexture);
        for (int i = 0; i < 4; i++)
        {
            float h = R * (0.36f + 0.16f * i);
            GUI.DrawTexture(new Rect(c.x - R * 0.22f + i * R * 0.07f, c.y - h * 0.5f, R * 0.08f, h), Texture2D.whiteTexture);
        }
        GUI.color = gc;
        if (SoundFX.Muted) HudStili.Litar(new Vector2(c.x - R * 0.55f, c.y + R * 0.5f), new Vector2(c.x + R * 0.55f, c.y - R * 0.5f), 3f * s);
        else for (int i = 1; i <= 2; i++) HudStili.Unaze(new Vector2(c.x + R * 0.05f, c.y), R * (0.25f + 0.2f * i), 2f * s, 0.25f, ngj);
    }

    // daulle të thella (2 goditje në sekondë, theks në të parën) mbi një dron të ulët; 4 s, skajet bashkohen
    static AudioClip Tensioni()
    {
        float lp = 0f; var r = new System.Random(41);
        return ZgjimiZerat.Krijo("tensioni", 4f, t =>
        {
            lp += (((float)r.NextDouble() * 2f - 1f) - lp) * 0.02f;
            float tb = t % 0.5f; int nr = (int)(t / 0.5f) % 4;
            float daulle = ZgjimiZerat.Sin(58f - 25f * tb, tb) * ZgjimiZerat.Env(tb, 0.003f, nr == 0 ? 0.35f : 0.2f) * (nr == 0 ? 0.9f : 0.55f);
            float dron = (ZgjimiZerat.Sin(55f, t) + 0.5f * ZgjimiZerat.Sin(82.5f, t)) * (0.6f + 0.4f * Mathf.Sin(Mathf.PI * t / 2f)) * 0.18f;
            return daulle + dron + lp * 1.5f;
        });
    }
}
