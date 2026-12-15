using UnityEngine;

// Tempulli i Humbur - zërat e zgjimit, të krijuar me kod si te SoundFX (pa skedarë audio; punon njësoj në WebGL).
// Klipet krijohen një herë (në nisje) dhe ruhen; luhen me PlayOneShot nga burimet e sistemeve.
public static class ZgjimiZerat
{
    const int SR = 44100;
    static AudioClip afer, kombo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { afer = kombo = null; }

    // "AFËR!": fëshfërimë e shpejtë që ngjitet + tingull i pastër kristali
    public static AudioClip Afer()
    {
        if (afer != null) return afer;
        float lp = 0f; var rnd = new System.Random(11);   // System.Random: s'prek Random-in e shtegut
        return afer = Krijo("afer", 0.55f, t =>
        {
            lp += (((float)rnd.NextDouble() * 2f - 1f) - lp) * (0.08f + 0.5f * t);
            float fesh = lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f)) * 1.4f;
            float kr = t < 0.12f ? 0f : (Sin(1567.98f, t) + 0.5f * Sin(2349.3f, t)) * Env(t - 0.12f, 0.003f, 0.4f) * 0.35f;
            return fesh + kr;
        });
    }

    // kombo: dy nota që ngjiten (pitch-i i burimit e ngre sipas nivelit)
    public static AudioClip Kombo()
    {
        if (kombo != null) return kombo;
        return kombo = Krijo("kombo", 0.4f, t =>
        {
            float f = t < 0.09f ? 880f : 1318.5f;
            float t2 = t < 0.09f ? t : t - 0.09f;
            return (Sin(f, t) + 0.3f * Sin(f * 2f, t)) * Env(t2, 0.003f, 0.25f) * 0.38f;
        });
    }

    // ---------- sinteza ----------
    public static float Sin(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
    public static float Env(float t, float a, float d) => t < 0f ? 0f : t < a ? t / a : Mathf.Exp(-(t - a) / (d * 0.35f));

    public static AudioClip Krijo(string emri, float kohezgjatja, System.Func<float, float> f)
    {
        int n = Mathf.CeilToInt(kohezgjatja * SR);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
        var c = AudioClip.Create(emri, n, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }
}
