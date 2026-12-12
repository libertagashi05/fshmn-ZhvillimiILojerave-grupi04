using UnityEngine;

// Stili i HUD-it "Ishujt e agimit": panele xhami të errët (indigo) me buzë drite të kaltër, shirit koral për detyrat,
// emblemë e rrumbullakët prej xhami, kristal drite (në vend të monedhës), shkëlqim, unazë që mbushet dhe shirit vertikal.
// Teksturat vizatohen me kod një herë (pa skedarë).
// Përdoret nga GameManager (pikët, pauza), MatesiFuqise (emblema e fuqisë) dhe Detyrat (shiriti i detyrës).
public static class HudStili
{
    static Texture2D panel, guriRreth, disk, shkelqim, segment, monedha, litari;
    static GUIStyle panelSt, panelDruriSt;
    static Texture2D druri;
    // ngjyra kryesore e theksit (emri "Ari" mbeti nga stili i vjetër): dritë e kaltër
    public static readonly Color Ari = new Color(0.52f, 0.93f, 1f);
    public static readonly Color Korali = new Color(1f, 0.56f, 0.46f);
    static readonly Color IndigoErret = new Color(0.07f, 0.07f, 0.17f), IndigoCelet = new Color(0.17f, 0.15f, 0.33f);

    // shkalla e përbashkët (e njëjta me GameManager)
    public static float Shkalla => Mathf.Min(Screen.height / 720f, Screen.width / 1280f) * 1.1f;
    // hapësira e sigurt e ekranit (telefonat me "notch"), në koordinata GUI (y nga lart)
    public static float LartI => Screen.height - Screen.safeArea.yMax;
    public static float PoshteI => Screen.safeArea.yMin;
    public static float MajtasI => Screen.safeArea.xMin;
    public static float DjathtasI => Screen.width - Screen.safeArea.xMax;

    public static Texture2D Monedha { get { Pergatit(); return monedha; } }
    public static Texture2D Disk { get { Pergatit(); return disk; } }

    static void Pergatit()
    {
        if (panel != null) return;
        // xhami: indigo i errët, pak më i çelët lart, me buzë të hollë drite të kaltër dhe një vijë shkëlqimi sipër
        panel = Vizato(64, 64, (x, y) =>
        {
            float d = RrRect(x, y, 64, 64, 14f);
            float mbushja = Mathf.Clamp01(0.5f - d);
            Color g = Color.Lerp(IndigoErret, IndigoCelet, Mathf.Clamp01(y / 64f) * 0.8f);
            g.a = 0.84f * mbushja;
            float buza = Mathf.Clamp01(1f - Mathf.Abs(d + 1.6f) / 1.1f);
            Color b = Color.Lerp(Ari, Color.white, Mathf.Clamp01(y / 64f) * 0.35f);
            b.a = mbushja * 0.9f;
            Color c = Color.Lerp(g, b, buza);
            // shkëlqimi i xhamit: rrip i hollë i bardhë pak poshtë buzës së sipërme
            float rrip = Mathf.Clamp01(1f - Mathf.Abs(y - 55f) / 1.2f) * Mathf.Clamp01(-d / 6f);
            return Color.Lerp(c, new Color(1f, 1f, 1f, c.a), rrip * 0.25f);
        });
        // shiriti i detyrës: xham koral-vjollcë me buzë korali
        druri = Vizato(64, 64, (x, y) =>
        {
            float d = RrRect(x, y, 64, 64, 12f);
            float mbushja = Mathf.Clamp01(0.5f - d);
            Color g = Color.Lerp(new Color(0.22f, 0.09f, 0.22f), new Color(0.46f, 0.18f, 0.30f), Mathf.Clamp01(y / 64f));
            g.a = 0.9f * mbushja;
            float buza = Mathf.Clamp01(1f - Mathf.Abs(d + 1.6f) / 1.1f);
            Color b = new Color(Korali.r, Korali.g, Korali.b, mbushja);
            return Color.Lerp(g, b, buza);
        });
        // emblema: disk xhami indigo me unazë drite të kaltër dhe pak dritë në qendër
        guriRreth = Vizato(128, 128, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f));
            float mbushja = Mathf.Clamp01(63.5f - r);
            Color g = Color.Lerp(IndigoCelet, IndigoErret, Mathf.Clamp01(r / 60f));
            g.a = 0.9f;
            float buza = Mathf.Clamp01(1f - Mathf.Abs(r - 60f) / 2.6f);
            Color b = Color.Lerp(Ari, Color.white, Mathf.Clamp01(y / 128f) * 0.4f);
            Color c = Color.Lerp(g, b, buza);
            c.a = mbushja * Mathf.Max(g.a, buza);
            return c;
        });
        disk = Vizato(64, 64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(31.5f - Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)))));
        shkelqim = Vizato(64, 64, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) / 32f;
            float a = Mathf.Clamp01(1f - r);
            return new Color(1, 1, 1, a * a);
        });
        segment = Vizato(24, 12, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(0.5f - RrRect(x, y, 24, 12, 5.5f))));
        // kristal drite: romb i kaltër, ana e majtë më e çelët (faqe), me një shkëndijë të bardhë
        monedha = Vizato(64, 64, (x, y) =>
        {
            float dx = Mathf.Abs(x - 32f) / 20f, dy = Mathf.Abs(y - 32f) / 30f;
            float d = dx + dy;                        // < 1 brenda rombit
            float a = Mathf.Clamp01((1f - d) * 22f);
            Color c = x < 32f ? new Color(0.62f, 0.96f, 1f) : new Color(0.25f, 0.68f, 0.95f);
            if (y > 32f) c = Color.Lerp(c, Color.white, 0.18f);
            if (Mathf.Abs(x - 32f) < 0.9f || Mathf.Abs(y - 32f) < 0.7f) c = Color.Lerp(c, Color.white, 0.35f);   // brinjët
            float sh = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(25f, 44f)) / 6f);
            c = Color.Lerp(c, Color.white, sh * 0.8f);
            c.a = a;
            return c;
        });
        litari = Vizato(4, 16, (x, y) => Color.Lerp(new Color(0.25f, 0.45f, 0.75f), new Color(0.6f, 0.92f, 1f), (Mathf.Floor(y / 4f) % 2f) * 0.7f + 0.15f));
        panelSt = new GUIStyle { border = new RectOffset(18, 18, 18, 18) };
        panelSt.normal.background = panel;
        panelDruriSt = new GUIStyle { border = new RectOffset(16, 16, 16, 16) };
        panelDruriSt.normal.background = druri;
    }

    static Texture2D Vizato(int w, int h, System.Func<float, float, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x + 0.5f, y + 0.5f);
        t.SetPixels(px); t.Apply(false, true);
        return t;
    }

    // distanca me shenjë nga drejtkëndëshi me cepa të rrumbullakët (negative brenda)
    static float RrRect(float x, float y, float w, float h, float r)
    {
        float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r), qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r);
        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    // ---------------- vizatimi (vetëm brenda OnGUI, Repaint) ----------------
    public static void Panel(UnityEngine.Rect r, float alfa = 1f)
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;   // GUIStyle.Draw vetëm në Repaint
        Pergatit();
        var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, alfa);
        panelSt.Draw(r, false, false, false, false);
        GUI.color = c;
    }

    public static void PanelDruri(UnityEngine.Rect r, float alfa = 1f)
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        Pergatit();
        var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, alfa);
        panelDruriSt.Draw(r, false, false, false, false);
        GUI.color = c;
    }

    // litar i varur nga a te b (koordinata GUI)
    public static void Litar(Vector2 a, Vector2 b, float trash, float alfa = 1f)
    {
        Pergatit();
        var m = GUI.matrix; var c = GUI.color;
        Vector2 d = b - a;
        float kendi = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
        GUIUtility.RotateAroundPivot(kendi, a);
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(new UnityEngine.Rect(a.x - trash * 0.5f, a.y, trash, d.magnitude), litari);
        GUI.matrix = m; GUI.color = c;
    }

    public static void GuriRreth(Vector2 c, float R, float alfa = 1f)
    {
        Pergatit();
        var k = GUI.color; GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(new UnityEngine.Rect(c.x - R, c.y - R, R * 2f, R * 2f), guriRreth);
        GUI.color = k;
    }

    public static void Shkelqim(Vector2 c, float R, Color ngjyra)
    {
        Pergatit();
        var k = GUI.color; GUI.color = ngjyra;
        GUI.DrawTexture(new UnityEngine.Rect(c.x - R, c.y - R, R * 2f, R * 2f), shkelqim);
        GUI.color = k;
    }

    public static void RrethPlot(Vector2 c, float R, Color ngjyra)
    {
        Pergatit();
        var k = GUI.color; GUI.color = ngjyra;
        GUI.DrawTexture(new UnityEngine.Rect(c.x - R, c.y - R, R * 2f, R * 2f), disk);
        GUI.color = k;
    }

    // unazë që mbushet nga lart, në drejtim të akrepave (segmente të rrotulluara)
    public static void Unaze(Vector2 c, float R, float trash, float mbushja, Color ngjyra, int segmente = 48)
    {
        Pergatit();
        var m = GUI.matrix; var k = GUI.color;
        float sa = Mathf.Clamp01(mbushja) * segmente, gjat = 2f * Mathf.PI * R / segmente * 1.3f;
        GUI.color = ngjyra;
        for (int i = 0; i < segmente && i < sa; i++)
        {
            float pjesa = Mathf.Min(1f, sa - i);
            float kendi = -90f + (i + 0.5f * pjesa) * 360f / segmente;
            float rad = kendi * Mathf.Deg2Rad;
            var p = new Vector2(c.x + Mathf.Cos(rad) * R, c.y + Mathf.Sin(rad) * R);
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(kendi + 90f, p);
            float l = gjat * pjesa;
            GUI.DrawTexture(new UnityEngine.Rect(p.x - l * 0.5f, p.y - trash * 0.5f, l, trash), segment);
        }
        GUI.matrix = m; GUI.color = k;
    }

    // shirit progresi me sfond të errët dhe mbushje me ngjyrë (horizontal ose vertikal nga poshtë)
    public static void Shirit(UnityEngine.Rect r, float mbushja, Color ngjyra, bool vertikal = false, float alfa = 1f)
    {
        float rr = Mathf.Min(r.width, r.height) * 0.5f;
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.55f * alfa), 0f, rr);
        mbushja = Mathf.Clamp01(mbushja);
        if (mbushja > 0.001f)
        {
            var f = vertikal
                ? new UnityEngine.Rect(r.x + 2f, r.yMax - 2f - (r.height - 4f) * mbushja, r.width - 4f, (r.height - 4f) * mbushja)
                : new UnityEngine.Rect(r.x + 2f, r.y + 2f, (r.width - 4f) * mbushja, r.height - 4f);
            var c = ngjyra; c.a *= alfa;
            GUI.DrawTexture(f, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, 0f, Mathf.Max(0f, rr - 2f));
            // shkëlqim i hollë sipër mbushjes
            var sh = vertikal ? new UnityEngine.Rect(f.x + f.width * 0.2f, f.y, f.width * 0.25f, f.height) : new UnityEngine.Rect(f.x, f.y + f.height * 0.15f, f.width, f.height * 0.25f);
            GUI.DrawTexture(sh, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.28f * alfa), 0f, 0f);
        }
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(Ari.r, Ari.g, Ari.b, 0.7f * alfa), 1.5f, rr);
    }

    // tekst me hije, që lexohet mbi çdo sfond
    public static void Tekst(UnityEngine.Rect r, string t, GUIStyle st, float s, float alfa = 1f)
    {
        Color c = st.normal.textColor;
        var k = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa);
        st.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
        GUI.Label(new UnityEngine.Rect(r.x + 2f * s, r.y + 2f * s, r.width, r.height), t, st);
        st.normal.textColor = c;
        GUI.Label(r, t, st);
        GUI.color = k;
    }
}
