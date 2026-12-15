using UnityEngine;

// Tempulli i Humbur - animacionet e Artës mbi fizikën (asgjë këtu s'ndryshon lëvizjen, kërcimin apo rrëshqitjen).
// Shtresat dhe klipet procedurale i ndërton Tempulli > Animacionet > Përmirëso controller-in (TempulliAnimPermiresimi).
//  - Vrapi: RunSpeed 1.05–1.4× sipas shpejtësisë (ritëm natyral; ritmi i plotë pa rrëshqitje dukej si vrap i përshpejtuar)
//  - Korsia: parametri "Anash" (shtresa aditive Trupi) - trupi anohet, këmba e jashtme hap hapin
//  - Ulja: e butë / e fortë sipas shpejtësisë së goditjes; rrokullisje pas rënies së gjatë (rrotullimi i modelit vetëm vizual)
//  - Shikimi pas shpine: shtresa "Shikimi" (maskë trup + kokë) kur rojtari afrohet pas një pengimi
//  - Vdekja sipas shkakut: VdekjaLloji 0 pengesë, 1 humnerë, 2 rojtari
public partial class PlayerController
{
    [Header("Animacionet (vetëm pamja)")]
    // shpejtësia me të cilën këmba e klipit të vrapit shkon mbrapa kur luhet me shpejtësi 1 (m/s); u mat me
    // Tempulli > Animacionet > Testi: ~4.15 për Mx_Run dhe Mx_Sprint. Nëse ndërrohet klipi i vrapit, mate sërish.
    [System.NonSerialized] public float hapiIKlipit = 4.15f;
    // kufiri i sipërm i RunSpeed (ritmi i hapave); më i ulët = hapa më të qetë, por këmbët rrëshqasin pak
    [System.NonSerialized] public float maxRunSpeed = 1.55f;
    [Tooltip("Goditja (m/s) mbi të cilën ulja është plotësisht e fortë; nën pragun e butë ulja është e lehtë.")]
    public float uljaEButeNen = 11f, uljaEForteMbi = 17f;
    [Tooltip("Rrokullisje kur Arta godet tokën më shpejt se kjo (m/s): rënie nga ~2.3 m e lart.")]
    public float rrokullisjeMbi = 14.5f;
    public float rrokullisjaKohezgjatja = 0.55f;

    static readonly int A_Anash = Animator.StringToHash("Anash"), A_UljaForca = Animator.StringToHash("UljaForca"),
        A_UljaSpeed = Animator.StringToHash("UljaSpeed"), A_UljaFort = Animator.StringToHash("UljaFort"),
        A_Rrokullis = Animator.StringToHash("Rrokullis"), A_ZipKap = Animator.StringToHash("ZipKap"),
        A_VdekjaLloji = Animator.StringToHash("VdekjaLloji");

    bool kaAnimTeRe;                  // controller-i ka parametrat e rinj (pa to: sjellja e vjetër, pa paralajmërime)
    int shtresaShikimi = -1;
    float anashNow, rrokullisjaT = -1f;
    float hapiFundit;
    Vector3 modelPozBaze;
    bool kaModelPoz;
    public float ShikimPrapa { get; private set; }   // 0..1 (ArtaRig ul shikimin përpara)

    void AnimPergatit()
    {
        kaAnimTeRe = false;
        foreach (var p in animator.parameters) if (p.name == "VdekjaLloji") kaAnimTeRe = true;
        shtresaShikimi = animator.GetLayerIndex("Shikimi");
        if (!kaModelPoz) { modelPozBaze = animator.transform.localPosition; kaModelPoz = true; }
    }

    // ritmi i hapave sipas shpejtësisë së vërtetë përpara (këmba që shkel qëndron në vend)
    float RunSpeedPerHapin(float shpejtesia)
    {
        float t = Mathf.Clamp01((Speed - startSpeed) / Mathf.Max(0.01f, maxSpeed - startSpeed));
        if (!kaAnimTeRe) return Mathf.Lerp(1f, 1.15f, t);
        // ritmi i plotë "pa rrëshqitje" (2.4–4.3×) i bën këmbët të rrotullohen shumë shpejt me hapin e shkurtër të klipit;
        // ritmi natyral mbahet 1.05–1.4×, një pjesë e vogël e korrigjimit shtohet sipas hapit, por jo mbi maxRunSpeed
        float sipasHapit = shpejtesia / Mathf.Max(0.5f, hapiIKlipit);
        return Mathf.Clamp(Mathf.Lerp(1.05f, 1.4f, t) + 0.05f * (sipasHapit - 1f), 1f, maxRunSpeed);
    }

    // thirret në çdo frame pas parametrave bazë (Update)
    void AnimPerditeso(float dt)
    {
        if (!kaAnimTeRe) return;
        // korsia: -1..1 sipas shpejtësisë anash (pak para se Arta të arrijë shpejtësinë maksimale anash)
        float cak = zip != null || vagon ? 0f : Mathf.Clamp(lateralVel / (laneChangeSpeed * 0.55f), -1f, 1f);
        anashNow = Mathf.MoveTowards(anashNow, cak, dt * 7f);
        animator.SetFloat(A_Anash, anashNow);
        // shikimi pas shpine: pak pas pengimit (rojtari afrohet), deri sa ai mbetet sërish pas
        float tp = Time.time - LastStumbleTime;
        float deshira = !IsDead && zip == null && !vagon && tp > 0.45f && tp < 2.8f ? 1f : 0f;
        ShikimPrapa = Mathf.MoveTowards(ShikimPrapa, deshira, dt * (deshira > ShikimPrapa ? 3.5f : 2.5f));
        if (shtresaShikimi >= 0) animator.SetLayerWeight(shtresaShikimi, Mathf.SmoothStep(0f, 1f, ShikimPrapa));
    }

    public float Anash => anashNow;
    public bool Rrokulliset => rrokullisjaT >= 0f;

    // ulja: goditja = shpejtësia vertikale në prekje (m/s, pozitive)
    void AnimUlja(float goditja)
    {
        if (!kaAnimTeRe || animator == null || vagon) return;
        float forca = Mathf.InverseLerp(uljaEButeNen, uljaEForteMbi, goditja);
        animator.SetFloat(A_UljaSpeed, Mathf.Lerp(1.3f, 0.8f, forca));   // e butë: kalon shpejt te vrapi; e fortë: zgjat më shumë
        if (slideTimer > 0f || neAkull) return;                           // rrëshqitja / akulli kanë pozën e vet
        // rrokullisje vetëm pas rënies së gjatë (jo pas kërcimit të zakonshëm): nga litari ose pas > 0.75 s në ajër
        if (goditja >= rrokullisjeMbi && (ngaLitari || airTime > 0.75f))
        {
            rrokullisjaT = 0f;
            animator.SetTrigger(A_Rrokullis);
        }
        else if (forca > 0.05f)
        {
            animator.SetFloat(A_UljaForca, forca);
            animator.SetTrigger(A_UljaFort);
        }
    }

    // rrokullisja: modeli rrotullohet 360° rreth ijeve (vetëm pamja; CharacterController s'ndryshon)
    void AnimRrokullisja()
    {
        if (!kaModelPoz) return;
        var m = animator.transform;
        if (rrokullisjaT < 0f) { m.localPosition = modelPozBaze; return; }
        rrokullisjaT += Time.deltaTime;
        float u = Mathf.Clamp01(rrokullisjaT / rrokullisjaKohezgjatja);
        if (u >= 1f || IsDead || zip != null) { rrokullisjaT = -1f; m.localPosition = modelPozBaze; return; }
        float kendi = 360f * Mathf.SmoothStep(0f, 1f, u);
        var rr = Quaternion.AngleAxis(kendi, Vector3.right);
        var qendra = new Vector3(0f, 0.55f, 0f);                          // boshti i rrotullimit (afër ijeve të mbledhura)
        float ulje = Mathf.Sin(u * Mathf.PI) * 0.35f;                       // trupi i mbledhur afër tokës
        m.localPosition = modelPozBaze + qendra - rr * qendra + Vector3.down * ulje;
        m.localRotation = rr * m.localRotation;
    }

    int VdekjaLloji()
    {
        if (DeathReason.StartsWith("ra nga")) return 1;            // humnera
        if (DeathReason.StartsWith("u pengua dy")) return 2;       // rojtari e kap
        return 0;                                                  // përplasje me pengesë
    }

    // hapat: me ritëm të shpejtë zëri/pluhuri i çdo hapi do bëhej zhurmë e vazhdueshme
    bool HapiLejohet()
    {
        if (Time.time - hapiFundit < 0.11f) return false;
        hapiFundit = Time.time;
        return true;
    }
}

// vetëm për testin e animacioneve (ArtaAnimMatesi, modi "demo"): shfaq gjendjet që autopiloti rrallë i arrin
public partial class PlayerController
{
    public void TestoNgjarjen(string emri)
    {
        if (IsDead || !Application.isEditor) return;
        switch (emri)
        {
            case "pengim":   // pengim i vërtetë: rojtari afrohet, Arta shikon pas
                LastStumbleTime = Time.time;
                if (animator) animator.SetTrigger(A_Stumble);
                OnEvent?.Invoke("stumble");
                break;
            case "rrokullisje":
                if (animator && kaAnimTeRe) { rrokullisjaT = 0f; animator.SetTrigger(A_Rrokullis); }
                break;
            case "humnere": DeathReason = "ra nga shtegu (testi)"; Die(); break;
            case "rojtari": DeathReason = "u pengua dy herë radhazi (testi)"; Die(); break;
            case "pengese": DeathReason = "Porta (testi)"; Die(); break;
        }
    }
}
