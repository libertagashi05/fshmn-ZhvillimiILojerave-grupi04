using UnityEngine;

// Tempulli i Humbur - paneli "Cilësimet (test)" në menunë kryesore: një buton PO/JO për secilin çelës të zgjimit.
// E vizaton GameManager (OnGUI, gjendja Menu). Butona të mëdhenj, që të shtypen lehtë edhe në telefon.
public static class ZgjimiPaneli
{
    public static bool Hapur;
    static Rect rButoni;   // koordinata GUI
    static GUIStyle stButoni, stTitulli, stShenim;

    // veçoritë që kanë kod deri tani (të tjerat shfaqen, por s'bëjnë ende asgjë)
    static readonly bool[] gati = new bool[ZgjimiCilesimet.NrCelesave];
    public static void ShenoGati(ZgjimiCilesimet.Celesi c) => gati[(int)c] = true;   // e thërret çdo sistem kur regjistrohet

    // butoni i vogël mbi cepin e djathtë të panelit të menusë
    public static void Butoni(Rect panel, float s, GUIStyle button)
    {
        Stilet(s, button);
        rButoni = new Rect(panel.xMax - 192 * s, panel.y - 42 * s, 192 * s, 36 * s);   // mbi panel, larg titullit
        if (GUI.Button(rButoni, "Cilësimet (test)", stButoni)) Hapur = true;
    }

    // prekja në menu (koordinata ekrani) i takon panelit: s'duhet të nisë lojën
    public static bool PrekjeEPanelit(Vector2 ekran)
    {
        if (Hapur) return true;
        var r = rButoni; r.xMin -= 10f; r.yMin -= 10f; r.xMax += 10f; r.yMax += 10f;
        return r.Contains(new Vector2(ekran.x, Screen.height - ekran.y));
    }

    // kthen true kur paneli është hapur dhe u vizatua (menuja nuk vizatohet atëherë)
    public static bool Vizato(Rect panel, float s, GUIStyle button, GUIStyle panelStyle)
    {
        if (!Hapur) return false;
        Stilet(s, button);
        GUI.Box(panel, GUIContent.none, panelStyle);
        GUI.Label(new Rect(panel.x, panel.y + 12 * s, panel.width, 44 * s), "CILËSIMET (TEST)", stTitulli);
        GUI.Label(new Rect(panel.x + 20 * s, panel.y + 54 * s, panel.width - 40 * s, 26 * s),
            "Me të gjitha JO, loja sillet si para zgjimit.", stShenim);
        float bw = (panel.width - 60 * s) * 0.5f, bh = 42 * s;   // 42 (ishte 46): 10 çelësa + tutoriali para butonave të poshtëm
        for (int k = 0; k < ZgjimiCilesimet.NrCelesave; k++)
        {
            var c = (ZgjimiCilesimet.Celesi)k;
            float x = panel.x + 20 * s + (k % 2) * (bw + 20 * s), y = panel.y + 88 * s + (k / 2) * (bh + 8 * s);
            bool on = ZgjimiCilesimet.Ndezur(c);
            string t = ZgjimiCilesimet.Emrat[k] + (on ? ": PO" : ": JO") + (gati[k] ? "" : " *");
            Color ruaj = GUI.color;
            if (!on) GUI.color = new Color(0.65f, 0.65f, 0.65f);
            if (GUI.Button(new Rect(x, y, bw, bh), t, stButoni)) ZgjimiCilesimet.Vendos(c, !on);
            GUI.color = ruaj;
        }
        bool teGjithaGati = true;
        for (int k = 0; k < gati.Length; k++) teGjithaGati &= gati[k];
        // rreshti pas çelësave: me numër tek çelësash, butoni i tutorialit zë vendin bosh djathtas
        float yT = panel.y + 88 * s + ((ZgjimiCilesimet.NrCelesave + 1) / 2) * (bh + 8 * s);
        var rT = ZgjimiCilesimet.NrCelesave % 2 == 1 ? new Rect(panel.x + 40 * s + bw, yT - (bh + 8 * s), bw, bh) : new Rect(panel.x + 20 * s, yT, panel.width - 40 * s, 32 * s);
        if (!teGjithaGati) GUI.Label(rT, "* ende pa kod (faza e ardhshme)", stShenim);
        else if (GUI.Button(rT, "Tutoriali sërish", stButoni)) Tutoriali.Rinis();
        float yb = panel.yMax - 66 * s, b3 = (panel.width - 80 * s) / 3f;
        if (GUI.Button(new Rect(panel.x + 20 * s, yb, b3, bh), "Të gjitha PO", stButoni)) TeGjitha(true);
        if (GUI.Button(new Rect(panel.x + 40 * s + b3, yb, b3, bh), "Të gjitha JO", stButoni)) TeGjitha(false);
        if (GUI.Button(new Rect(panel.x + 60 * s + b3 * 2, yb, b3, bh), "MBYLL", stButoni)) Hapur = false;
        return true;
    }

    static void TeGjitha(bool v)
    {
        for (int k = 0; k < ZgjimiCilesimet.NrCelesave; k++) ZgjimiCilesimet.Vendos((ZgjimiCilesimet.Celesi)k, v);
    }

    static void Stilet(float s, GUIStyle button)
    {
        if (stButoni == null)
        {
            stButoni = new GUIStyle(button) { wordWrap = false, clipping = TextClipping.Clip };
            stTitulli = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            stTitulli.normal.textColor = new Color(1f, 0.85f, 0.45f);
            stShenim = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            stShenim.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
        }
        stButoni.fontSize = Mathf.RoundToInt(19 * s);
        stTitulli.fontSize = Mathf.RoundToInt(34 * s);
        stShenim.fontSize = Mathf.RoundToInt(16 * s);
    }
}
