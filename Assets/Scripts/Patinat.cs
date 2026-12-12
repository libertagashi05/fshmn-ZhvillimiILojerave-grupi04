using UnityEngine;

// Tempulli i Humbur - patinat e akullit: në botën e akullit Arta mbath çizme patinazhi.
// Çizmet ndërtohen me kod (si vagoni dhe rojtari) dhe ngjiten te kockat e këmbëve (Humanoid: LeftFoot/RightFoot),
// prandaj ndjekin çdo animacion. Madhësia llogaritet nga gjatësia e këmbës së Artës (kyçi -> gishtat).
//  - çizme e bardhë me qafë leshi, lidhëse të kuqe, shollë e errët dhe teh argjendi që shkëlqen lehtë
//  - Arta ngrihet sa lartësia e tehut (nuk "fundoset" në akull)
//  - gjurmë të holla akulli pas tehut kur këmba është në tokë, ashkla akulli në çdo hap, në ulje dhe kur kthehet anash
//  - PlayerController.Patina: rrëshqitje anash më e butë dhe lëkundje si në patinazh; zëri i hapit bëhet gërvishtje teh
// Shtohet nga BotaAplikuesi kur tema e botës ka akull (Mali i akullit).
[DefaultExecutionOrder(950)]   // pas PlayerController (anon modelin) dhe ArtaZbutesi (900): pozicionet e kockave janë përfundimtare
public class Patinat : MonoBehaviour
{
    public PlayerController player;

    readonly Transform[] patina = new Transform[2], kemba = new Transform[2], tehu = new Transform[2];
    readonly TrailRenderer[] gjurma = new TrailRenderer[2];
    ParticleSystem ashkla;
    Transform modeli;
    Vector3 modeliBaza;
    float ngritja, shkalla = 1f, sole, ashklaKoha;
    bool gati;
    static Material mCizme, mLesh, mSholle, mLidhese, mTeh, mShkelqim;

    // gjatësia e këmbës "standarde" (kyçi -> gishtat) për të cilën janë matur pjesët më poshtë (në metra)
    const float KembaStandarde = 0.13f, TehuPoshte = 0.094f;

    void Start()
    {
        if (player == null) player = GetComponent<PlayerController>();
        var anim = player != null ? player.animator : null;
        if (anim == null || !anim.isHuman) { enabled = false; return; }
        modeli = anim.transform;
        modeliBaza = modeli.localPosition;
        kemba[0] = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        kemba[1] = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        if (kemba[0] == null || kemba[1] == null) { enabled = false; return; }
        var gishtat = new[] { anim.GetBoneTransform(HumanBodyBones.LeftToes), anim.GetBoneTransform(HumanBodyBones.RightToes) };

        // madhësia nga këmbët (në pozën fillestare, para animacionit të parë, këmbët janë të sheshta)
        Vector3 lart = modeli.up;
        float gjat = 0f, kyci = 0f;
        for (int i = 0; i < 2; i++)
        {
            Vector3 f = kemba[i].position;
            Vector3 d = gishtat[i] != null ? Vector3.ProjectOnPlane(gishtat[i].position - f, lart) : Vector3.zero;
            gjat += d.magnitude > 0.02f ? d.magnitude : KembaStandarde * modeli.lossyScale.y;
            kyci += Vector3.Dot(f - modeli.position, lart);
        }
        gjat *= 0.5f; kyci *= 0.5f;
        shkalla = Mathf.Clamp(gjat / KembaStandarde, 0.4f, 3f) * 1.08f;   // pak më e madhe: çizmja mbulon këpucën
        sole = kyci / shkalla;
        if (sole < 0.04f || sole > 0.2f) sole = 0.085f;
        ngritja = TehuPoshte * shkalla;

        Materialet();
        for (int i = 0; i < 2; i++)
        {
            Vector3 f = kemba[i].position;
            Vector3 para = gishtat[i] != null ? Vector3.ProjectOnPlane(gishtat[i].position - f, lart) : Vector3.zero;
            if (para.sqrMagnitude < 0.0004f) para = Vector3.ProjectOnPlane(modeli.forward, lart);
            var r = new GameObject(i == 0 ? "Patina_Majtas" : "Patina_Djathtas").transform;
            r.SetPositionAndRotation(f, Quaternion.LookRotation(para.normalized, lart));
            r.localScale = Vector3.one * shkalla;
            r.SetParent(kemba[i], true);   // ndjek kockën e këmbës (edhe kthimin e saj)
            patina[i] = r;
            Nderto(r, i);
        }
        Ashklat();

        // pluhuri i hapave bëhet pluhur akulli i kaltër
        if (player.dust != null) { var m = player.dust.main; m.startColor = new Color(0.86f, 0.94f, 1f, 0.85f); }
        player.Patina = true;
        player.OnEvent += Ngjarje;
        gati = true;
    }

    void OnDestroy()
    {
        if (player != null) { player.OnEvent -= Ngjarje; player.Patina = false; }
    }

    // ---------------- materialet ----------------
    static Material Mat(Color c, float metal, float smooth, Color emision)
    {
        var sp = TrackSpawner.Instance;
        var baza = sp != null ? (sp.gold != null ? sp.gold : sp.stone) : null;
        var m = baza != null ? new Material(baza) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Patina_Mat";
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (emision.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emision); }
        else { m.DisableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black); }
        return m;
    }

    static void Materialet()
    {
        if (mCizme != null) return;
        mCizme = Mat(new Color(0.96f, 0.95f, 0.97f), 0f, 0.62f, Color.black);                       // lëkurë e bardhë e lëmuar
        mLesh = Mat(new Color(0.85f, 0.93f, 1f), 0f, 0.1f, new Color(0.05f, 0.08f, 0.12f));           // qafa me lesh të kaltër
        mSholle = Mat(new Color(0.22f, 0.15f, 0.12f), 0f, 0.4f, Color.black);                        // shollë dhe takë
        mLidhese = Mat(new Color(0.78f, 0.1f, 0.16f), 0f, 0.35f, Color.black);                        // lidhëse të kuqe
        mTeh = Mat(new Color(0.86f, 0.9f, 0.95f), 1f, 0.93f, new Color(0.06f, 0.1f, 0.14f));          // teh çeliku
        mShkelqim = Mat(new Color(0.75f, 0.92f, 1f), 0f, 1f, new Color(0.9f, 1.6f, 2.4f));            // buza e tehut (bloom)
    }

    // ---------------- çizmja (koordinatat: origjina te kyçi, +z drejt gishtave, +y lart; njësia = metra për këmbë standarde) ----------------
    void Nderto(Transform r, int i)
    {
        float S = -sole;   // lartësia e shollës nën kyç
        // qafa e çizmes rreth kyçit dhe buza me lesh
        Pjese(r, PrimitiveType.Cylinder, new Vector3(0f, S + 0.15f, -0.015f), new Vector3(0.125f, 0.1f, 0.135f), mCizme);
        Pjese(r, PrimitiveType.Cylinder, new Vector3(0f, S + 0.255f, -0.015f), new Vector3(0.15f, 0.022f, 0.16f), mLesh);
        // pjesa e këmbës (kapsulë përgjatë këmbës) dhe thembra
        Pjese(r, PrimitiveType.Capsule, new Vector3(0f, S + 0.05f, 0.065f), new Vector3(0.1f, 0.125f, 0.085f), mCizme, new Vector3(90f, 0f, 0f));
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S + 0.065f, -0.035f), new Vector3(0.095f, 0.11f, 0.07f), mCizme);
        // lidhëset (kryq mbi këmbë) dhe një fjongo e vogël lart
        for (int k = 0; k < 4; k++)
        {
            float z = 0.015f + k * 0.035f;
            var l = Pjese(r, PrimitiveType.Cube, new Vector3(0f, S + 0.1f - k * 0.009f, z), new Vector3(0.072f, 0.008f, 0.012f), mLidhese);
            l.localRotation = Quaternion.Euler(-14f, (k % 2 == 0 ? 18f : -18f), 0f);
        }
        Pjese(r, PrimitiveType.Sphere, new Vector3(0f, S + 0.205f, 0.06f), new Vector3(0.035f, 0.03f, 0.03f), mLidhese);
        // sholla dhe taka
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S + 0.004f, 0.065f), new Vector3(0.09f, 0.016f, 0.255f), mSholle);
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - 0.012f, -0.03f), new Vector3(0.072f, 0.03f, 0.065f), mSholle);
        // mbajtëset e tehut
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - 0.045f, -0.03f), new Vector3(0.016f, 0.05f, 0.04f), mTeh);
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - 0.04f, 0.15f), new Vector3(0.016f, 0.07f, 0.04f), mTeh);
        // tehu, kthesa përpara dhe dhëmbët e majës
        var teh = Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - 0.08f, 0.06f), new Vector3(0.007f, 0.026f, 0.31f), mTeh);
        tehu[i] = teh;
        var kth = Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - 0.064f, 0.226f), new Vector3(0.007f, 0.026f, 0.055f), mTeh);
        kth.localRotation = Quaternion.Euler(-38f, 0f, 0f);
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - 0.058f, 0.2f), new Vector3(0.009f, 0.02f, 0.02f), mTeh);
        Pjese(r, PrimitiveType.Cube, new Vector3(0f, S - TehuPoshte + 0.002f, 0.06f), new Vector3(0.009f, 0.004f, 0.3f), mShkelqim);

        // gjurma pas tehut (vija të holla akulli që shuhen)
        var gm = new GameObject("Patina_Gjurma");
        gm.transform.SetParent(r, false);
        gm.transform.localPosition = new Vector3(0f, S - TehuPoshte + 0.004f, -0.09f);
        var tr = gm.AddComponent<TrailRenderer>();
        var matG = player.dust != null ? player.dust.GetComponent<ParticleSystemRenderer>().sharedMaterial
                 : player.sparkle != null ? player.sparkle.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;
        if (matG != null) tr.sharedMaterial = matG;
        tr.time = 0.55f;
        tr.minVertexDistance = 0.08f;
        tr.widthMultiplier = 0.05f * shkalla;
        tr.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f);
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 0.95f, 1f), 0f), new GradientColorKey(new Color(0.6f, 0.85f, 1f), 1f) },
                   new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = gr;
        tr.textureMode = LineTextureMode.Stretch;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        tr.emitting = false;
        gjurma[i] = tr;
    }

    static Transform Pjese(Transform prind, PrimitiveType lloji, Vector3 pos, Vector3 madhesia, Material m, Vector3 rrot = default)
    {
        var g = GameObject.CreatePrimitive(lloji);
        g.name = "Patina_Pjese";
        DestroyImmediate(g.GetComponent<Collider>());   // menjëherë: CharacterController nuk duhet të përplaset me to
        g.transform.SetParent(prind, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(rrot);
        g.transform.localScale = madhesia;
        var rend = g.GetComponent<Renderer>();
        rend.sharedMaterial = m;
        rend.receiveShadows = false;
        return g.transform;
    }

    // ---------------- ashklat e akullit ----------------
    void Ashklat()
    {
        Material mat = player.dust != null ? player.dust.GetComponent<ParticleSystemRenderer>().sharedMaterial : null;
        if (mat == null && player.sparkle != null) mat = player.sparkle.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        if (mat == null) return;
        var go = new GameObject("Patina_Ashklat");
        go.transform.SetParent(transform, false);
        ashkla = go.AddComponent<ParticleSystem>();
        ashkla.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ashkla.main;
        main.loop = false; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.085f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.9f, 0.96f, 1f, 0.95f), new Color(0.65f, 0.85f, 1f, 0.8f));
        main.gravityModifier = 1.3f;
        main.maxParticles = 300;
        var sh = ashkla.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 32f; sh.radius = 0.04f;
        var sz = ashkla.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    // ashkla nga tehu i këmbës i: mbrapa, lart dhe pak jashtë
    void Sperko(int i, int sa)
    {
        if (ashkla == null || tehu[i] == null) return;
        Vector3 f = player.Forward, ana = Vector3.Cross(Vector3.up, f) * (i == 0 ? -1f : 1f);
        Vector3 p = tehu[i].position - Vector3.up * 0.01f;
        ashkla.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-f * 0.7f + Vector3.up * 0.55f + ana * 0.45f));
        ashkla.Emit(sa);
    }

    // këmba që është më poshtë (ajo që shtyn)
    int KembaPoshte() => tehu[0] != null && tehu[1] != null && tehu[0].position.y <= tehu[1].position.y ? 0 : 1;

    void Ngjarje(string e)
    {
        if (!gati || player.IsDead) return;
        if (e == "step") { if (!player.PatinaPoze) Sperko(KembaPoshte(), 9); }   // gjatë patinazhit ashklat vijnë nga shtytjet
        else if (e == "land") { Sperko(0, 16); Sperko(1, 16); }
        else if (e == "turn" && player.IsGrounded) Sperko(KembaPoshte(), 14);
        else if (e == "stumble") { Sperko(0, 10); Sperko(1, 10); }
    }

    // ================= lëvizja e patinazhit (poza procedurale) =================
    // Animacioni i vrapit zëvendësohet në tokë me një cikël patinazhi të ndërtuar me kod (muskujt Humanoid):
    //  - trupi i përkulur përpara, gjunjët e përkulur
    //  - këmbët shtyjnë me radhë anash e mbrapa (këmba që shtyn shtrihet, tjetra mban trupin dhe rrëshqet)
    //  - krahët lëkunden anash, në kundërfazë me këmbët (ekuilibër), legeni zhvendoset mbi këmbën që rrëshqet
    // Shenjat e muskujve (cili drejtim është "përpara", "jashtë" etj.) maten një herë në fillim, që të punojë me çdo model.
    [Header("Patinazhi")]
    [Range(0f, 1f)] public float poza = 1f;            // 0 = vrapi i zakonshëm, 1 = patinazh i plotë
    public float hapiHz = 0.62f;                        // shtytje në sekondë (për çdo këmbë) me shpejtësinë fillestare
    public float perkulja = 0.42f, gjunjet = 0.3f, shtytjaJashte = 0.55f, krahet = 0.55f;

    HumanPoseHandler poseH;
    HumanPose hp;
    float pesha, faza, korrigjim, fazaPara;
    int[] mi;          // indekset e muskujve (-1 kur mungon)
    float[] sh;        // shenja e secilit muskul (+1/-1) në kuptimin "përpara / jashtë / drejt / lart"
    bool poseGati;

    enum M { KurrizFB, KurrizLR, KurrizRrot, GjoksFB, GjoksLR,
             KofshaL_FB, KofshaL_IO, GjuriL, KembaL_UD, KofshaR_FB, KofshaR_IO, GjuriR, KembaR_UD,
             KrahuL_DU, KrahuL_FB, BrryliL, KrahuR_DU, KrahuR_FB, BrryliR, Numri }

    static readonly string[] EmratM =
    {
        "Spine Front-Back", "Spine Left-Right", "Spine Twist Left-Right", "Chest Front-Back", "Chest Left-Right",
        "Left Upper Leg Front-Back", "Left Upper Leg In-Out", "Left Lower Leg Stretch", "Left Foot Up-Down",
        "Right Upper Leg Front-Back", "Right Upper Leg In-Out", "Right Lower Leg Stretch", "Right Foot Up-Down",
        "Left Arm Down-Up", "Left Arm Front-Back", "Left Forearm Stretch", "Right Arm Down-Up", "Right Arm Front-Back", "Right Forearm Stretch",
    };

    void PergatitPozen()
    {
        var anim = player.animator;
        if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return;
        try { poseH = new HumanPoseHandler(anim.avatar, anim.transform); }
        catch (System.Exception e) { Debug.LogWarning("Tempulli: patinazhi pa pozë (" + e.Message + ")"); return; }
        var emrat = HumanTrait.MuscleName;
        mi = new int[(int)M.Numri]; sh = new float[(int)M.Numri];
        for (int k = 0; k < mi.Length; k++) { mi[k] = System.Array.IndexOf(emrat, EmratM[k]); sh[k] = 1f; }

        Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
        Vector3 L(Transform t) => t != null ? modeli.InverseTransformPoint(t.position) : Vector3.zero;
        var kokaT = B(HumanBodyBones.Head);   // për matjen e kurrizit
        var gjuL = B(HumanBodyBones.LeftLowerLeg); var gjuR = B(HumanBodyBones.RightLowerLeg);
        var kofL = B(HumanBodyBones.LeftUpperLeg); var kofR = B(HumanBodyBones.RightUpperLeg);
        var kemL = B(HumanBodyBones.LeftFoot); var kemR = B(HumanBodyBones.RightFoot);
        var gisL = B(HumanBodyBones.LeftToes); var gisR = B(HumanBodyBones.RightToes);
        var krL = B(HumanBodyBones.LeftUpperArm); var krR = B(HumanBodyBones.RightUpperArm);
        var dorL = B(HumanBodyBones.LeftHand); var dorR = B(HumanBodyBones.RightHand);

        // matja: muskuli +0.3 / -0.3 nga poza fillestare, sa lëviz kocka në drejtimin që duam
        poseH.GetHumanPose(ref hp);
        var baza = (float[])hp.muscles.Clone();
        void Mat(M m, System.Func<float> masa)
        {
            int i = mi[(int)m];
            if (i < 0) return;
            hp.muscles = (float[])baza.Clone(); hp.muscles[i] = Mathf.Clamp(baza[i] + 0.3f, -1f, 1f); poseH.SetHumanPose(ref hp);
            float a = masa();
            hp.muscles = (float[])baza.Clone(); hp.muscles[i] = Mathf.Clamp(baza[i] - 0.3f, -1f, 1f); poseH.SetHumanPose(ref hp);
            float b = masa();
            if (Mathf.Abs(a - b) > 1e-5f) sh[(int)m] = Mathf.Sign(a - b);
        }
        Mat(M.KurrizFB, () => L(kokaT).z);                     // përpara
        Mat(M.KurrizLR, () => L(kokaT).x);                     // djathtas
        Mat(M.KurrizRrot, () => L(krL).z - L(krR).z);          // supi i majtë përpara
        Mat(M.GjoksFB, () => L(kokaT).z);
        Mat(M.GjoksLR, () => L(kokaT).x);
        Mat(M.KofshaL_FB, () => L(gjuL).z);                    // gjuri përpara
        Mat(M.KofshaR_FB, () => L(gjuR).z);
        Mat(M.KofshaL_IO, () => -L(gjuL).x);                   // gjuri jashtë (majtas)
        Mat(M.KofshaR_IO, () => L(gjuR).x);                    // gjuri jashtë (djathtas)
        Mat(M.GjuriL, () => Vector3.Distance(L(kofL), L(kemL)));   // këmba drejt
        Mat(M.GjuriR, () => Vector3.Distance(L(kofR), L(kemR)));
        Mat(M.KembaL_UD, () => L(gisL).y);                     // maja e këmbës lart
        Mat(M.KembaR_UD, () => L(gisR).y);
        Mat(M.KrahuL_DU, () => L(dorL).y);                     // dora lart
        Mat(M.KrahuR_DU, () => L(dorR).y);
        Mat(M.KrahuL_FB, () => L(dorL).z);                     // dora përpara
        Mat(M.KrahuR_FB, () => L(dorR).z);
        Mat(M.BrryliL, () => Vector3.Distance(L(krL), L(dorL))); // krahu drejt
        Mat(M.BrryliR, () => Vector3.Distance(L(krR), L(dorR)));
        hp.muscles = baza; poseH.SetHumanPose(ref hp);          // poza fillestare kthehet
        poseGati = true;
    }

    // vendos muskulin m drejt vlerës "semantike" v (në kuptimin e matur: përpara / jashtë / drejt / lart)
    void Vendos(M m, float v, float w)
    {
        int i = mi[(int)m];
        if (i < 0) return;
        hp.muscles[i] = Mathf.Lerp(hp.muscles[i], Mathf.Clamp(v * sh[(int)m], -1f, 1f), w);
    }

    void PozaPatinazhit(float dt)
    {
        if (!poseGati) return;
        bool duhet = poza > 0f && player.VrapNeToke;
        player.PatinaPoze = duhet && pesha > 0.5f;
        pesha = Mathf.MoveTowards(pesha, duhet ? poza : 0f, dt * (duhet ? 3.5f : 7f));
        if (pesha <= 0.001f) { korrigjim = Mathf.MoveTowards(korrigjim, 0f, dt * 0.5f); return; }

        // ritmi: më i shpejtë kur rritet shpejtësia, por gjithmonë rrëshqitje e gjatë
        float shp = player.Speed * Sfidat.TuneliMul;
        faza = Mathf.Repeat(faza + dt * hapiHz * Mathf.Lerp(1f, 1.45f, Mathf.InverseLerp(player.startSpeed, player.maxSpeed, shp)), 1f);
        float s = Mathf.Sin(faza * Mathf.PI * 2f);
        // shtytja e secilës këmbë: 0 = rrëshqet nën trup, 1 = e shtrirë anash-mbrapa (e butë në skaje)
        float pL = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s * 1.15f));
        float pR = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(-s * 1.15f));

        poseH.GetHumanPose(ref hp);
        float w = pesha;
        // trupi: i përkulur përpara, anohet mbi këmbën që rrëshqet, rrotullohet pak me shtytjen
        Vendos(M.KurrizFB, perkulja, w);
        Vendos(M.GjoksFB, perkulja * 0.55f, w);
        Vendos(M.KurrizLR, (pL - pR) * 0.16f, w);    // shtyn majtas -> trupi mbi këmbën e djathtë
        Vendos(M.GjoksLR, (pL - pR) * 0.08f, w);
        Vendos(M.KurrizRrot, (pL - pR) * 0.12f, w);
        // këmbët
        Kemba(M.KofshaL_FB, M.KofshaL_IO, M.GjuriL, M.KembaL_UD, pL, w);
        Kemba(M.KofshaR_FB, M.KofshaR_IO, M.GjuriR, M.KembaR_UD, pR, w);
        // krahët: lëkunden përpara/mbrapa në kundërfazë dhe pak jashtë (ekuilibër)
        float k = krahet;
        Vendos(M.KrahuL_FB, Mathf.Lerp(-0.35f, 0.55f, pR) * k, w);
        Vendos(M.KrahuR_FB, Mathf.Lerp(-0.35f, 0.55f, pL) * k, w);
        Vendos(M.KrahuL_DU, -0.25f + 0.25f * pL, w);
        Vendos(M.KrahuR_DU, -0.25f + 0.25f * pR, w);
        Vendos(M.BrryliL, 0.55f, w);
        Vendos(M.BrryliR, 0.55f, w);
        // legeni ulet (gjunjët e përkulur) dhe zhvendoset mbi këmbën që rrëshqet
        hp.bodyPosition += new Vector3((pL - pR) * 0.07f, -0.11f, 0f) * w;
        poseH.SetHumanPose(ref hp);

        // shtytja: zë gërvishtjeje dhe ashkla akulli nga tehu që shtyn (kur shtytja arrin majën)
        if (w > 0.6f)
        {
            bool kaloiL = fazaPara < 0.25f && faza >= 0.25f, kaloiR = fazaPara < 0.75f && faza >= 0.75f;
            if (kaloiL || kaloiR)
            {
                Sperko(kaloiL ? 0 : 1, 10);
                player.OnEvent?.Invoke("shtytje");
            }
        }
        fazaPara = faza;
    }

    // këmba që shtyn: shtrihet, del jashtë dhe pak mbrapa; këmba që rrëshqet: e përkulur nën trup
    void Kemba(M fb, M io, M gjuri, M kemba, float p, float w)
    {
        Vendos(fb, Mathf.Lerp(0.5f, -0.12f, p), w);
        Vendos(io, Mathf.Lerp(0.02f, shtytjaJashte, p), w);
        Vendos(gjuri, Mathf.Lerp(gjunjet, 0.92f, p), w);
        Vendos(kemba, Mathf.Lerp(0.05f, -0.15f, p), w);
    }

    void LateUpdate()
    {
        if (!gati || player == null || modeli == null) return;
        float dt = Time.deltaTime;
        if (poseH == null && !poseGati && poza > 0f) { PergatitPozen(); if (!poseGati) poza = 0f; }
        PozaPatinazhit(dt);

        // Arta qëndron mbi tehun (jo brenda akullit); gjatë patinazhit tehu më i ulët prek gjithmonë akullin
        float shkallaPrind = Mathf.Max(0.0001f, modeli.parent != null ? modeli.parent.lossyScale.y : 1f);
        bool neToke = player.IsGrounded && !player.IsDead && !player.IsSliding && !player.Fshehur && !player.OnZipline;
        float y0 = player.transform.position.y;
        if (modeli != player.transform)
        {
            modeli.localPosition = modeliBaza + Vector3.up * ((ngritja + korrigjim) / shkallaPrind);
            if (pesha > 0.01f && neToke && tehu[0] != null && tehu[1] != null)
            {
                float poshte = Mathf.Min(tehu[0].position.y, tehu[1].position.y) - TehuPoshte * 0.15f * shkalla - y0;
                korrigjim = Mathf.Lerp(korrigjim, korrigjim - poshte, 1f - Mathf.Exp(-14f * dt));
                korrigjim = Mathf.Clamp(korrigjim, -0.3f, 0.3f);
            }
            else korrigjim = Mathf.MoveTowards(korrigjim, 0f, dt * 0.6f);
        }
        for (int i = 0; i < 2; i++)
        {
            if (gjurma[i] == null || tehu[i] == null) continue;
            float h = tehu[i].position.y - y0;
            bool shkel = neToke && h < 0.07f * shkalla + 0.03f;
            if (gjurma[i].emitting != shkel) gjurma[i].emitting = shkel;
        }
        // kthim i fortë anash: ashkla të vazhdueshme nga tehu (si "frenim" në patinazh)
        float anash = Mathf.Abs(player.LateralVel);
        if (neToke && anash > 2.2f && ashkla != null)
        {
            ashklaKoha -= dt * Mathf.InverseLerp(2.2f, 9f, anash) * 60f;
            if (ashklaKoha <= 0f)
            {
                ashklaKoha = 1f;
                Sperko(player.LateralVel > 0f ? 1 : 0, 2);   // tehu i jashtëm i kthesës
            }
        }
    }
}
