using UnityEngine;

// Stili i HUD-it (si te lojërat e vrapit në telefon): panele guri me buzë ari, emblemë e rrumbullakët prej guri,
// monedhë ari, shkëlqim, unazë që mbushet dhe shirit vertikal. Teksturat vizatohen me kod një herë (pa skedarë).
// Përdoret nga GameManager (pikët, pauza), MatesiFuqise (emblema e fuqisë) dhe Detyrat (shiriti i detyrës).
public static class HudStili
{
    static Texture2D panel, guriRreth, disk, shkelqim, segment, monedha, litari;
    static GUIStyle panelSt, panelDruriSt;
    static Texture2D druri;
    static readonly Color ari = new Color(1f, 0.82f, 0.42f);
    public static Color Ari => Identiteti.On ? Identiteti.Okra : ari;   // IDENTITETI: theksi okër në vend të arit

    // IDENTITETI: teksturat e stilit të ri (qilim: e kuqe e errët, e zezë, okër, motive rombesh dhe trekëndëshash)
    static Texture2D qilimFondi, qilimMotivi, emblemaIRe, monedhaIlire;
    static GUIStyle qilimSt;

    // shkalla e përbashkët (e njëjta me GameManager)
    public static float Shkalla => Mathf.Min(Screen.height / 720f, Screen.width / 1280f) * 1.1f;
    // hapësira e sigurt e ekranit (telefonat me "notch"), në koordinata GUI (y nga lart)
    public static float LartI => Screen.height - Screen.safeArea.yMax;
    public static float PoshteI => Screen.safeArea.yMin;
    public static float MajtasI => Screen.safeArea.xMin;
    public static float DjathtasI => Screen.width - Screen.safeArea.xMax;

    public static Texture2D Monedha { get { Pergatit(); return Identiteti.On ? monedhaIlire : monedha; } }
    public static Texture2D Disk { get { Pergatit(); return disk; } }

    static void Pergatit()
    {
        if (panel != null) return;
        // guri: gri-blu me zhurmë, më i errët në skaje (reliev), buzë ari me cepa të rrumbullakët
        panel = Vizato(64, 64, (x, y) =>
        {
            float d = RrRect(x, y, 64, 64, 14f);
            float mbushja = Mathf.Clamp01(0.5f - d);
            float zhurma = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.6f + Mathf.PerlinNoise(x * 0.6f + 9f, y * 0.6f) * 0.4f;
            float relievi = Mathf.Clamp01(-d / 9f);
            Color g = Color.Lerp(new Color(0.16f, 0.17f, 0.21f), new Color(0.36f, 0.37f, 0.43f), zhurma * 0.7f + relievi * 0.3f);
            g.a = 0.93f * mbushja;
            float buza = Mathf.Clamp01(1f - Mathf.Abs(d + 2.2f) / 1.6f);
            Color b = Color.Lerp(new Color(0.55f, 0.42f, 0.18f), Ari, Mathf.Clamp01(1f - y / 64f) * 0.6f + 0.4f);
            b.a = mbushja;
            return Color.Lerp(g, b, buza);
        });
        // druri i shiritit të detyrës: kafe e ngrohtë me fije
        druri = Vizato(64, 64, (x, y) =>
        {
            float d = RrRect(x, y, 64, 64, 12f);
            float mbushja = Mathf.Clamp01(0.5f - d);
            float fije = Mathf.PerlinNoise(x * 0.04f, y * 0.5f) * 0.7f + Mathf.PerlinNoise(x * 0.3f, y * 0.9f) * 0.3f;
            Color g = Color.Lerp(new Color(0.24f, 0.13f, 0.06f), new Color(0.45f, 0.27f, 0.12f), fije);
            g.a = 0.95f * mbushja;
            float buza = Mathf.Clamp01(1f - Mathf.Abs(d + 2.2f) / 1.6f);
            Color b = new Color(Ari.r, Ari.g, Ari.b, mbushja);
            return Color.Lerp(g, b, buza);
        });
        // emblema: disk guri me buzë ari të trashë dhe hije brenda
        guriRreth = Vizato(128, 128, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f));
            float mbushja = Mathf.Clamp01(63.5f - r);
            float zhurma = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.6f + Mathf.PerlinNoise(x * 0.3f + 4f, y * 0.3f) * 0.4f;
            float hija = Mathf.Clamp01((r - 30f) / 24f);
            Color g = Color.Lerp(new Color(0.3f, 0.31f, 0.37f), new Color(0.12f, 0.13f, 0.16f), hija * 0.8f) * (0.75f + 0.45f * zhurma);
            float buza = Mathf.Clamp01(1f - Mathf.Abs(r - 59f) / 4.2f);
            Color b = Color.Lerp(new Color(0.5f, 0.36f, 0.14f), Ari, Mathf.Clamp01(1f - y / 128f));
            Color c = Color.Lerp(g, b, buza);
            c.a = mbushja;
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
        // monedhë ari: disk me buzë më të errët, rreth i brendshëm dhe një shkëlqim
        monedha = Vizato(64, 64, (x, y) =>
        {
            float r = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
            float a = Mathf.Clamp01(30.5f - r);
            Color c = Color.Lerp(new Color(1f, 0.86f, 0.35f), new Color(0.85f, 0.55f, 0.1f), Mathf.Clamp01((r - 18f) / 12f));
            if (Mathf.Abs(r - 21f) < 1.6f) c = new Color(0.78f, 0.5f, 0.08f);
            float sh = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(24f, 42f)) / 9f);
            c = Color.Lerp(c, Color.white, sh * 0.7f);
            c.a = a;
            return c;
        });
        litari = Vizato(4, 16, (x, y) => Color.Lerp(new Color(0.42f, 0.3f, 0.16f), new Color(0.62f, 0.48f, 0.28f), (Mathf.Floor(y / 4f) % 2f) * 0.6f + 0.2f));
        panelSt = new GUIStyle { border = new RectOffset(18, 18, 18, 18) };
        panelSt.normal.background = panel;
        panelDruriSt = new GUIStyle { border = new RectOffset(16, 16, 16, 16) };
        panelDruriSt.normal.background = druri;
        PergatitIdentitetin();
    }

    // IDENTITETI: teksturat e reja vizatohen me kod (pa skedarë), si ato të vjetrat
    static void PergatitIdentitetin()
    {
        Color kuqe = Identiteti.Kuqe, zeze = Identiteti.Zeze, okra = Identiteti.Okra, kocke = Identiteti.Kocke;
        // fondi: e zezë-vishnje me thurje të lehtë (si leshi), cepa pak të rrumbullakët, vijë e hollë okër
        qilimFondi = Vizato(64, 64, (x, y) =>
        {
            float d = RrRect(x, y, 64, 64, 8f);
            float mbushja = Mathf.Clamp01(0.5f - d);
            float thurja = ((Mathf.Floor(x / 2f) + Mathf.Floor(y / 2f)) % 2f) * 0.5f + Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.5f;
            Color g = Color.Lerp(new Color(0.1f, 0.03f, 0.035f), new Color(0.2f, 0.05f, 0.06f), thurja * 0.6f);
            g.a = 0.94f * mbushja;
            float buza = Mathf.Clamp01(1f - Mathf.Abs(d + 1.6f) / 1.1f);
            Color b = new Color(okra.r, okra.g, okra.b, mbushja);
            return Color.Lerp(g, b, buza);
        });
        // motivi i brezit: romb i kuq me qendër kocke mbi të zezë, me dy trekëndësha okër anash (përsëritet horizontalisht)
        qilimMotivi = Vizato(32, 16, (x, y) =>
        {
            float romb = Mathf.Abs(x - 16f) / 9f + Mathf.Abs(y - 8f) / 6.5f;
            float qendra = Mathf.Abs(x - 16f) / 3f + Mathf.Abs(y - 8f) / 2.2f;
            float tr = Mathf.Min(x, 32f - x) / 4f + Mathf.Abs(y - 8f) / 8f;   // trekëndësha te skajet (bashkohen mes pllakave)
            Color c = zeze;
            if (tr < 1f) c = okra;
            if (romb < 1f) c = kuqe;
            if (romb < 1f && romb > 0.78f) c = kocke;
            if (qendra < 1f) c = kocke;
            if (y < 1.5f || y > 14.5f) c = okra;
            c.a = 1f;
            return c;
        });
        qilimMotivi.wrapMode = TextureWrapMode.Repeat;
        qilimMotivi.filterMode = FilterMode.Point;
        qilimSt = new GUIStyle { border = new RectOffset(12, 12, 12, 12) };
        qilimSt.normal.background = qilimFondi;
        // emblema: disk i errët (vishnje në mes), unazë me "dhëmbë" okër si dielli i gdhendur, rreth i hollë kocke
        emblemaIRe = Vizato(128, 128, (x, y) =>
        {
            Vector2 v = new Vector2(x - 64f, y - 64f);
            float r = v.magnitude;
            float mbushja = Mathf.Clamp01(63.5f - r);
            float kendi = Mathf.Atan2(v.y, v.x);
            Color g = Color.Lerp(new Color(0.24f, 0.05f, 0.06f), zeze, Mathf.Clamp01((r - 10f) / 46f));
            // 24 dhëmbë trekëndorë midis r = 50 dhe 60
            float faza = Mathf.Repeat(kendi / (2f * Mathf.PI) * 24f, 1f);
            float majaR = 50f + 10f * (1f - Mathf.Abs(faza - 0.5f) * 2f);
            if (r > 50f && r < majaR) g = okra * (0.85f + 0.15f * Mathf.Clamp01((r - 50f) / 10f));
            if (Mathf.Abs(r - 48f) < 1.3f) g = kocke;
            if (r > 61f) g = Color.Lerp(okra, zeze, 0.35f);
            g.a = mbushja;
            return g;
        });
        // monedha ilire: argjend, buzë e parregullt, rreth pikash dhe yll me 8 rreze në mes
        monedhaIlire = Vizato(64, 64, (x, y) =>
        {
            Vector2 v = new Vector2(x - 32f, y - 32f);
            float r = v.magnitude, kendi = Mathf.Atan2(v.y, v.x);
            float buza = 29.5f + 1.2f * Mathf.Sin(kendi * 5f) + 0.6f * Mathf.Sin(kendi * 11f + 1f);
            float a = Mathf.Clamp01(buza - r);
            Color c = Color.Lerp(new Color(0.9f, 0.91f, 0.94f), new Color(0.55f, 0.57f, 0.62f), Mathf.Clamp01((r - 14f) / 16f));
            float faza = Mathf.Repeat(kendi / (2f * Mathf.PI) * 16f, 1f);
            if (Mathf.Abs(r - 23.5f) < 2f && Mathf.Abs(faza - 0.5f) < 0.22f) c = new Color(0.42f, 0.44f, 0.5f);   // pikat
            float rreze = Mathf.Abs(Mathf.Cos(kendi * 4f));                                                    // yll me 8 rreze
            if (r < 6f + 10f * rreze * rreze * rreze) c = Color.Lerp(c, new Color(0.38f, 0.4f, 0.46f), 0.85f);
            if (r < 3f) c = new Color(0.92f, 0.93f, 0.96f);
            float sh = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(23f, 43f)) / 10f);
            c = Color.Lerp(c, Color.white, sh * 0.6f);
            c.a = a;
            return c;
        });
    }

    // IDENTITETI: paneli i qilimit: fondi + dy breza me motiv (lart dhe poshtë), që nuk shtrihen
    static void PanelQilim(UnityEngine.Rect r, float alfa)
    {
        var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, alfa);
        qilimSt.Draw(r, false, false, false, false);
        // brezat qëndrojnë mbi buzën lart e poshtë (gjysma jashtë), që të mos mbulojnë tekstin e panelit
        float h = Mathf.Clamp(r.height * 0.12f, 4f, 10f * Shkalla);
        float mb = h * 1.2f;
        if (r.height > h * 3.5f && r.width > mb * 4f)
        {
            float w = r.width - mb * 2f;
            var uv = new UnityEngine.Rect(0f, 0f, w / (h * 2f), 1f);
            GUI.DrawTextureWithTexCoords(new UnityEngine.Rect(r.x + mb, r.y - h * 0.5f, w, h), qilimMotivi, uv);
            GUI.DrawTextureWithTexCoords(new UnityEngine.Rect(r.x + mb, r.yMax - h * 0.5f, w, h), qilimMotivi, uv);
        }
        GUI.color = c;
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
        if (Identiteti.On) { PanelQilim(r, alfa); return; }   // IDENTITETI
        var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, alfa);
        panelSt.Draw(r, false, false, false, false);
        GUI.color = c;
    }

    // brezi i motivit vetëm (p.sh. si ndarës brenda panelit)
    public static void Brez(UnityEngine.Rect r, float alfa = 1f)
    {
        if (Event.current == null || Event.current.type != EventType.Repaint) return;
        Pergatit();
        var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTextureWithTexCoords(r, qilimMotivi, new UnityEngine.Rect(0f, 0f, r.width / (r.height * 2f), 1f));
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
        GUI.DrawTexture(new UnityEngine.Rect(c.x - R, c.y - R, R * 2f, R * 2f), Identiteti.On ? emblemaIRe : guriRreth);   // IDENTITETI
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
