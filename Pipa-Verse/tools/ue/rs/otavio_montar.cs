// 11/12/2026 — Otávio (NPC 01) APROVADO pelo Eduardo ("esse chinelo ta bom ... exporte esse avatar e leve ao unity ... troque o npc
// que ta como otavio hoje por esse ai"). Monta Resources/OtavioNPC01/Otavio_NPC01.prefab a partir do FBX exportado PELA INTERFACE do
// Blender (tools/otavio_unity/Otavio_NPC01.fbx + .fbm). Nada da aparência muda: as malhas vêm como estão no Blender.
//  - Todas as malhas vão para o espaço do corpo do catálogo (o mesmo esqueleto padrão dos NPCs, ossos *Bind), com as bindposes do corpo
//    masculino do catálogo; a transformação FBX -> catálogo é medida pelos ossos (melhor rotação de eixo + translação, erro no log).
//  - O motor (NPC montado pelo MontadorAvatar, forma "menino") anda com as juntas deslocadas pela FormaCorpo; por isso cada vértice
//    recebe -Σ peso·desloc(osso) (a mesma conta da FormaCorpo.Deformar), e em repouso a malha fica exatamente onde está no Blender.
//  - Cabelo e brinco: rígidos na cabeça (MeshRenderer filho do HeadBind, sem custo de pele). Chinelos, tiras, pinos, remendos sem pele:
//    pesos do vértice de pele mais próximo. Estampa: pesos do vértice da camiseta mais próximo.
//  - Degradê (material de nós no Blender): shader PipaVerse/DegradeCabelo com Generated.Z e o Color Attribute em uv2 (mesma conta).
// Só fora do Play e com a trava (tools/.trava_unity).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
using PipaVerse.AvatarProprio;
public static class Script {
  const string SRC = "D:/Pipa Verse/Pipa-Verse/tools/otavio_unity/";
  const string A = "Assets/PipaVerse/Personagens/otavio_npc01";
  const string PF = "Assets/PipaVerse/Resources/OtavioNPC01/Otavio_NPC01.prefab";
  const string BASE = "Assets/PipaVerse/Resources/AvatarProprio/Pecas/AvatarBase_recmdZ4c4ENEO817.asset";
  const string ESQ = "Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab";
  static List<string> log = new List<string>();

  static void Pasta(string p) {
    if (AssetDatabase.IsValidFolder(p)) return;
    var pai = Path.GetDirectoryName(p).Replace('\\', '/'); Pasta(pai);
    AssetDatabase.CreateFolder(pai, Path.GetFileName(p));
  }
  static Transform Achar(Transform t, string n) {
    if (t.name == n) return t;
    foreach (Transform c in t) { var r = Achar(c, n); if (r != null) return r; }
    return null;
  }
  static bool Rigido(string n) => n.Contains("Cacho") || n.Contains("Brinco");
  static bool DaCamiseta(string n) => n.Contains("Pipa_Decal");

  class Peca { public string nome; public Vector3[] v, n; public Vector2[] uv; public Color[] cor; public BoneWeight[] w; public string[] ossos;
               public List<int[]> subs = new List<int[]>(); public Material[] mats; public bool pele;
               public List<(string nome, Vector3[] dv, Vector3[] dn)> formas = new List<(string, Vector3[], Vector3[])>(); }

  public static string Run() {
    log.Clear();
    if (EditorApplication.isPlaying) return "Unity em Play: nada feito";
    string raizProj = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/') + "/";
    Pasta(A + "/Otavio_NPC01.fbm"); Pasta(A + "/Materiais"); Pasta(A + "/Malhas"); Pasta("Assets/PipaVerse/Resources/OtavioNPC01");

    // 1) FBX + texturas (texturas primeiro, para o importador do FBX achá-las na pasta .fbm)
    var texArqs = Directory.GetFiles(SRC + "Otavio_NPC01.fbm", "*.png").Select(Path.GetFileName).ToArray();
    foreach (var a in texArqs) File.Copy(SRC + "Otavio_NPC01.fbm/" + a, raizProj + A + "/Otavio_NPC01.fbm/" + a, true);
    var tex = new Dictionary<string, Texture2D>();
    foreach (var a in texArqs) {
      string p = A + "/Otavio_NPC01.fbm/" + a; AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
      var ti = (TextureImporter)AssetImporter.GetAtPath(p);
      bool nor = a.Contains("Normal");
      ti.textureType = nor ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = !nor; ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.streamingMipmaps = true;
      ti.textureCompression = TextureImporterCompression.CompressedHQ;
      ti.alphaSource = a.Contains("Decal") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
      ti.alphaIsTransparency = a.Contains("Decal");
      ti.SaveAndReimport();
      tex[Path.GetFileNameWithoutExtension(a)] = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    string fbx = A + "/Otavio_NPC01.fbx";
    File.Copy(SRC + "Otavio_NPC01.fbx", raizProj + fbx, true);
    AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceSynchronousImport);
    var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
    mi.importCameras = false; mi.importLights = false; mi.importVisibility = false;
    mi.isReadable = true; mi.importBlendShapes = true; mi.importAnimation = false;
    mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
    mi.meshCompression = ModelImporterMeshCompression.Off; mi.importNormals = ModelImporterNormals.Import;
    mi.indexFormat = ModelImporterIndexFormat.Auto; mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
    mi.SaveAndReimport();
    var fbxGo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
    if (fbxGo == null) return "ERRO: FBX não importou";

    // 2) catálogo: bindposes do corpo masculino e deslocamento das juntas da forma "menino"
    var basePeca = AssetDatabase.LoadAssetAtPath<PecaAvatar>(BASE);
    var partesBase = basePeca.partesMasculino.Count > 0 ? basePeca.partesMasculino : basePeca.partes;
    var bp = new Dictionary<string, Matrix4x4>(); string raizOsso = null;
    foreach (var pa in partesBase) {
      if (pa.malha == null) continue;
      raizOsso = raizOsso ?? pa.ossoRaiz;
      var b = pa.malha.bindposes;
      for (int i = 0; i < pa.ossos.Length && i < b.Length; i++) if (pa.ossos[i] != null && !bp.ContainsKey(pa.ossos[i])) bp[pa.ossos[i]] = b[i];
    }
    var D = new Dictionary<string, Vector3>();
    foreach (var kv in bp) D[kv.Key] = FormaCorpo.Deslocamento(FormaCorpo.Tipo.Menino, kv.Value.inverse.GetColumn(3));

    var cena = EditorSceneManager.NewPreviewScene();
    try {
      var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxGo, cena);
      inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
      var rendsAll = inst.GetComponentsInChildren<Renderer>(true);
      var corpo = rendsAll.OfType<SkinnedMeshRenderer>().FirstOrDefault(r => r.name == "Menino_novo_3_pele");
      if (corpo == null) return "ERRO: Menino_novo_3_pele não achado no FBX";
      var esqFbx = Achar(inst.transform, "Esq_Menino_novo");
      // osso do FBX -> osso do esqueleto do jogo: o mesmo nome; sem ele, o osso onde o *Bind fica colado (HeadBind -> Head);
      // sem os dois, o pai no esqueleto do FBX (RightEarBind -> ... -> Head)
      var resolvidos = new Dictionary<string, string>();
      string Res(string n) {
        if (n == null) return null;
        if (resolvidos.TryGetValue(n, out var r0)) return r0;
        string r = null;
        if (bp.ContainsKey(n)) r = n;
        else if (n.EndsWith("Bind") && bp.ContainsKey(n.Substring(0, n.Length - 4))) r = n.Substring(0, n.Length - 4);
        else if ((n == "HeadBind" || n.Contains("Ear")) && bp.ContainsKey("FaceBind")) r = "FaceBind";   // esqueleto do jogo: Head > Face > FaceBind
        else { var t = esqFbx != null ? Achar(esqFbx, n) : null; if (t != null && t.parent != null && t.parent != esqFbx) r = Res(t.parent.name); }
        resolvidos[n] = r;
        if (r != n) log.Add($"osso {n} -> {r ?? "NENHUM"}");
        return r;
      }
      // 3) ossos do FBX na pose de ligação (espaço do modelo) x catálogo
      var bpF = corpo.sharedMesh.bindposes; var L = corpo.transform.localToWorldMatrix;
      var P = new List<Vector3>(); var Q = new List<Vector3>(); var QD = new List<Vector3>(); var bindF = new Dictionary<string, Matrix4x4>();
      for (int i = 0; i < corpo.bones.Length; i++) {
        var nb = corpo.bones[i] != null ? corpo.bones[i].name : null;
        if (nb == null) continue;
        bindF[nb] = L * bpF[i].inverse;
        if (!bp.ContainsKey(nb)) continue;
        P.Add(bindF[nb].GetColumn(3)); var q = (Vector3)bp[nb].inverse.GetColumn(3); Q.Add(q); QD.Add(q + D[nb]);
      }
      if (P.Count < 10) return "ERRO: poucos ossos em comum com o catálogo: " + P.Count;
      Matrix4x4 T = Matrix4x4.identity; float melhor = float.MaxValue; string hip = "";
      var eixos = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
      foreach (var alvo in new[] { ("juntas do catálogo", Q), ("juntas da forma menino", QD) })
        foreach (var f in eixos) foreach (var u in eixos) {
          if (Mathf.Abs(Vector3.Dot(f, u)) > 0.1f) continue;
          var R = Quaternion.LookRotation(f, u);
          Vector3 cp = Vector3.zero, cq = Vector3.zero;
          for (int i = 0; i < P.Count; i++) { cp += R * P[i]; cq += alvo.Item2[i]; }
          cp /= P.Count; cq /= P.Count;
          float sp = 0, sq = 0; for (int i = 0; i < P.Count; i++) { sp += (R * P[i] - cp).sqrMagnitude; sq += (alvo.Item2[i] - cq).sqrMagnitude; }
          float s = Mathf.Sqrt(sq / sp);
          float err = 0; for (int i = 0; i < P.Count; i++) err = Mathf.Max(err, ((R * P[i] - cp) * s + cq - alvo.Item2[i]).magnitude);
          if (err < melhor) { melhor = err; hip = alvo.Item1 + $", escala {s:F4}, rot {R.eulerAngles}"; T = Matrix4x4.Translate(cq) * Matrix4x4.Scale(Vector3.one * s) * Matrix4x4.Rotate(R) * Matrix4x4.Translate(-cp); }
        }
      if (esqFbx != null) { float dp = 0; foreach (var kv in bindF) { var t = Achar(esqFbx, kv.Key); if (t != null) dp = Mathf.Max(dp, ((Vector3)t.position - (Vector3)kv.Value.GetColumn(3)).magnitude); }
        log.Add($"esqueleto do FBX: pose atual x pose de ligação {dp * 1000:F2} mm (peças soltas usam a pose atual)"); }
      log.Add($"FBX x catálogo: {P.Count} ossos, erro máx {melhor * 1000:F2} mm ({hip})");
      if (melhor > 0.004f) return "ERRO: esqueleto do FBX não bate com o do catálogo (" + (melhor * 1000).ToString("F1") + " mm) — nada gravado\n" + string.Join("\n", log);
      var Tr = Matrix4x4.Rotate(T.rotation);

      // 4) peças
      var pecas = new List<Peca>();
      foreach (var r in rendsAll) {
        if (r is SkinnedMeshRenderer == false && r is MeshRenderer == false) continue;
        var sm = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
        if (sm == null) continue;
        var pc = new Peca { nome = r.name, mats = r.sharedMaterials };
        var M = T * r.transform.localToWorldMatrix; var Mr = Tr * Matrix4x4.Rotate(r.transform.rotation);
        bool pele = r is SkinnedMeshRenderer s2 && s2.bones.Length > 0;
        if (Rigido(r.name) && esqFbx != null) {
          var cab = Achar(esqFbx, "HeadBind");
          if (cab != null && bindF.ContainsKey("HeadBind")) {
            var paraLig = bindF["HeadBind"] * cab.localToWorldMatrix.inverse;
            M = T * paraLig * r.transform.localToWorldMatrix; Mr = Matrix4x4.Rotate((T * paraLig * r.transform.localToWorldMatrix).rotation);
          }
        }
        pc.v = sm.vertices.Select(x => M.MultiplyPoint3x4(x)).ToArray();
        var nn = sm.normals; pc.n = nn != null && nn.Length == pc.v.Length ? nn.Select(x => Mr.MultiplyVector(x).normalized).ToArray() : null;
        pc.uv = sm.uv; pc.cor = sm.colors != null && sm.colors.Length == pc.v.Length ? sm.colors : null;
        for (int s = 0; s < sm.subMeshCount; s++) pc.subs.Add(sm.GetTriangles(s));
        for (int b = 0; b < sm.blendShapeCount; b++) {
          var dv = new Vector3[sm.vertexCount]; var dn = new Vector3[sm.vertexCount]; var dt = new Vector3[sm.vertexCount];
          int fr = sm.GetBlendShapeFrameCount(b) - 1;
          sm.GetBlendShapeFrameVertices(b, fr, dv, dn, dt);
          pc.formas.Add((sm.GetBlendShapeName(b), dv.Select(x => M.MultiplyVector(x)).ToArray(), dn.Select(x => Mr.MultiplyVector(x)).ToArray()));
        }
        if (pele) {
          var sk3 = (SkinnedMeshRenderer)r;
          pc.ossos = sk3.bones.Select(b => b != null ? b.name : null).ToArray();
          pc.w = sm.boneWeights; pc.pele = true;
          // a malha da peça vem no espaço dela na pose de ligação dela: conferir que os ossos dela batem com os do corpo
          var bpp = sm.bindposes; float e = 0;
          for (int i = 0; i < pc.ossos.Length; i++) if (pc.ossos[i] != null && bindF.ContainsKey(pc.ossos[i]))
            e = Mathf.Max(e, ((Vector3)(sk3.transform.localToWorldMatrix * bpp[i].inverse).GetColumn(3) - (Vector3)bindF[pc.ossos[i]].GetColumn(3)).magnitude);
          if (e > 0.002f) log.Add($"AVISO {r.name}: ossos da peça x ossos do corpo {e * 1000:F1} mm");
        }
        pecas.Add(pc);
      }
      // pesos para quem não tem pele: vértice mais próximo (pele do corpo ou camiseta)
      var fontesPele = pecas.Where(p => p.pele && p.nome.StartsWith("Menino_novo_") && (p.nome.Contains("pele"))).ToList();
      var camiseta = pecas.FirstOrDefault(p => p.pele && p.nome.StartsWith("Camiseta"));
      foreach (var pc in pecas) {
        if (pc.pele) continue;
        if (Rigido(pc.nome)) { pc.ossos = new[] { Res("HeadBind") }; pc.w = Enumerable.Repeat(new BoneWeight { boneIndex0 = 0, weight0 = 1 }, pc.v.Length).ToArray(); continue; }
        var fontes = DaCamiseta(pc.nome) && camiseta != null ? new List<Peca> { camiseta } : fontesPele;
        var ossos = new List<string>(); var w = new BoneWeight[pc.v.Length]; float dmax = 0;
        int Idx(string n) { int k = ossos.IndexOf(n); if (k < 0) { ossos.Add(n); k = ossos.Count - 1; } return k; }
        for (int i = 0; i < pc.v.Length; i++) {
          float best = float.MaxValue; Peca bf = null; int bi = -1;
          foreach (var f in fontes) for (int j = 0; j < f.v.Length; j++) { float d = (f.v[j] - pc.v[i]).sqrMagnitude; if (d < best) { best = d; bf = f; bi = j; } }
          dmax = Mathf.Max(dmax, Mathf.Sqrt(best));
          var s = bf.w[bi];
          w[i] = new BoneWeight { boneIndex0 = Idx(bf.ossos[s.boneIndex0]), weight0 = s.weight0, boneIndex1 = Idx(bf.ossos[s.boneIndex1]), weight1 = s.weight1,
                                  boneIndex2 = Idx(bf.ossos[s.boneIndex2]), weight2 = s.weight2, boneIndex3 = Idx(bf.ossos[s.boneIndex3]), weight3 = s.weight3 };
        }
        pc.ossos = ossos.ToArray(); pc.w = w; pc.pele = true;
        log.Add($"{pc.nome}: pesos do mais próximo em {string.Join("+", fontes.Select(f => f.nome))} (dist. máx {dmax * 1000:F1} mm)");
      }
      // forma menino: -Σ peso·desloc(osso)
      var faltam = new HashSet<string>();
      foreach (var pc in pecas) {
        pc.ossos = pc.ossos.Select(o => Res(o) ?? o).ToArray();
        foreach (var o in pc.ossos) if (o != null && !bp.ContainsKey(o)) faltam.Add(o);
        for (int i = 0; i < pc.v.Length; i++) {
          var s = pc.w[i];
          Vector3 Dd(int k) => k >= 0 && k < pc.ossos.Length && pc.ossos[k] != null && D.TryGetValue(pc.ossos[k], out var d) ? d : Vector3.zero;
          pc.v[i] -= s.weight0 * Dd(s.boneIndex0) + s.weight1 * Dd(s.boneIndex1) + s.weight2 * Dd(s.boneIndex2) + s.weight3 * Dd(s.boneIndex3);
        }
      }
      if (faltam.Count > 0) return "ERRO: ossos sem bindpose no catálogo: " + string.Join(",", faltam) + "\n" + string.Join("\n", log);

      // 5) materiais
      var matPor = new Dictionary<string, Material>();
      var lit = Shader.Find("Universal Render Pipeline/Lit"); var deg = Shader.Find("PipaVerse/DegradeCabelo");
      if (deg == null) return "ERRO: shader PipaVerse/DegradeCabelo não compilou";
      Texture Tx(Material m, string a, string b) => m.HasProperty(a) && m.GetTexture(a) != null ? m.GetTexture(a) : m.HasProperty(b) ? m.GetTexture(b) : null;
      Color Cr(Material m) => m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
      foreach (var src in pecas.SelectMany(p => p.mats).Where(m => m != null).Distinct()) {
        string n = src.name; Material m;
        if (n == "Otavio_Degrade") {
          m = new Material(deg) { name = n };
          m.SetColor("_Cor", new Color32(58, 43, 36, 255)); m.SetFloat("_Ini", 0.05f); m.SetFloat("_Fim", 0.20f); m.SetFloat("_Suavidade", 0.1f);
        } else {
          m = new Material(lit) { name = n };
          // o FBX do Blender grava a cor base LINEAR e o importador a põe como se fosse sRGB (pele 168,106,72 virava 100,37,17)
          var cl = Cr(src); var c = new Color(cl.r, cl.g, cl.b).gamma; c.a = cl.a;
          var t = Tx(src, "_BaseMap", "_MainTex"); var nt = Tx(src, "_BumpMap", "_NormalMap");
          if (t == null) foreach (var kv in tex) if (!kv.Key.Contains("Normal") && n.Contains(kv.Key.Split('_')[0]) && kv.Key.Contains("Albedo")) t = kv.Value;
          if (t == null && n.Contains("Pipa_Decal") && tex.ContainsKey("Otavio_Pipa_Decal")) t = tex["Otavio_Pipa_Decal"];
          if (nt == null) foreach (var kv in tex) if (kv.Key.Contains("Normal") && n.Contains(kv.Key.Split('_')[0])) nt = kv.Value;
          if (t != null) { m.SetTexture("_BaseMap", t); m.SetTexture("_MainTex", t); c = new Color(1, 1, 1, c.a); }
          m.SetColor("_BaseColor", c); m.SetColor("_Color", c);
          if (nt != null) { m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
          bool prata = n.Contains("Prata");
          m.SetFloat("_Metallic", prata ? 1f : 0f);
          m.SetFloat("_Smoothness", prata ? 0.8f : n.Contains("olho") ? 0.8f : n.Contains("Cabelo") ? 0.2f : 0.3f);
          bool decal = n.Contains("Pipa_Decal");
          bool transp = !decal && c.a < 0.99f;
          // decalque: recorte por alfa (opaco). Em alfa misturado o URP mantém o brilho especular nos pixels transparentes
          // ("preserve specular") e o retângulo do plano aparecia claro em volta da pipa
          if (decal) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Smoothness", 0f);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout"); }
          if (transp) {
            m.SetFloat("_BlendModePreserveSpecular", 0f); m.DisableKeyword("_BLENDMODE_PRESERVE_SPECULAR_LIGHTING"); m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
          }
          log.Add($"material {n}: cor {(Color32)c} tex {(t != null ? t.name : "-")} normal {(nt != null ? nt.name : "-")}{(transp ? " transparente" : decal ? " recorte por alfa" : "")}");
        }
        string p = A + "/Materiais/" + n.Replace('.', '_') + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(m, p);
        matPor[src.name] = m;
      }

      // 6) malhas (assets) e prefab sobre o esqueleto padrão
      var esq = AssetDatabase.LoadAssetAtPath<GameObject>(ESQ);
      var pre = (GameObject)PrefabUtility.InstantiatePrefab(esq, cena);
      PrefabUtility.UnpackPrefabInstance(pre, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
      pre.name = "Otavio_NPC01";
      var porNome = new Dictionary<string, Transform>();
      foreach (var t in pre.GetComponentsInChildren<Transform>(true)) if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
      var modelo = new GameObject("Model_Otavio").transform; modelo.SetParent(pre.transform, false);
      int tris = 0;
      foreach (var pc in pecas) {
        bool rig = Rigido(pc.nome);
        var me = new Mesh { name = "Otavio_" + pc.nome.Replace('.', '_'), indexFormat = pc.v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        Vector3[] vv = pc.v; Vector3[] nn = pc.n;
        if (rig) { var B = bp[pc.ossos[0]]; vv = pc.v.Select(x => B.MultiplyPoint3x4(x)).ToArray(); if (nn != null) nn = nn.Select(x => B.MultiplyVector(x).normalized).ToArray(); }
        me.vertices = vv; if (nn != null) me.normals = nn; if (pc.uv != null && pc.uv.Length == vv.Length) me.uv = pc.uv;
        if (pc.nome == "Otavio_Degrade") {
          float y0 = pc.v.Min(x => x.y), y1 = pc.v.Max(x => x.y);
          me.uv2 = pc.v.Select((x, i) => new Vector2((x.y - y0) / Mathf.Max(1e-6f, y1 - y0), pc.cor != null ? Mathf.GammaToLinearSpace(pc.cor[i].r) : 0f)).ToArray();
          log.Add($"degradê: altura {(y1 - y0) * 1000:F0} mm, cor do atributo {(pc.cor != null ? "sim" : "não (0)")}");
        }
        me.subMeshCount = pc.subs.Count;
        for (int s = 0; s < pc.subs.Count; s++) me.SetTriangles(pc.subs[s], s);
        if (!rig) {
          me.boneWeights = pc.w;
          me.bindposes = pc.ossos.Select(o => o != null && bp.ContainsKey(o) ? bp[o] : Matrix4x4.identity).ToArray();
          foreach (var f in pc.formas) me.AddBlendShapeFrame(f.nome, 100f, f.dv, f.dn, null);
        }
        if (pc.uv != null && pc.uv.Length == vv.Length && nn != null) me.RecalculateTangents();
        me.RecalculateBounds();
        string p = A + "/Malhas/" + me.name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(me, p);
        tris += pc.subs.Sum(x => x.Length) / 3;
        var go = new GameObject(pc.nome);
        var mats = pc.mats.Select(x => x != null && matPor.TryGetValue(x.name, out var mm) ? mm : null).ToArray();
        if (rig) {
          go.transform.SetParent(porNome[pc.ossos[0]], false);
          go.AddComponent<MeshFilter>().sharedMesh = me;
          var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
        } else {
          go.transform.SetParent(modelo, false);
          var r = go.AddComponent<SkinnedMeshRenderer>();
          r.sharedMesh = me; r.sharedMaterials = mats;
          r.bones = pc.ossos.Select(o => porNome.TryGetValue(o, out var t) ? t : null).ToArray();
          r.rootBone = raizOsso != null && porNome.TryGetValue(raizOsso, out var rb) ? rb : null;
          r.updateWhenOffscreen = false;
          if (r.bones.Any(b => b == null)) return "ERRO: osso não achado no esqueleto em " + pc.nome;
        }
        log.Add($"{pc.nome}: {vv.Length} v, {pc.subs.Sum(x => x.Length) / 3} t{(rig ? " (rígido na cabeça)" : $", {pc.ossos.Length} ossos, {pc.formas.Count} formas")}");
      }
      // Eduardo 11/12: nenhuma sombra no jogo (padrão T04 26/11 dos NPCs) — nem projeta nem recebe.
      foreach (var rr in pre.GetComponentsInChildren<Renderer>(true)) {
        rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rr.receiveShadows = false;
      }
      var anim = pre.GetComponent<Animator>(); if (anim != null) Object.DestroyImmediate(anim);
      PrefabUtility.SaveAsPrefabAsset(pre, PF);
      log.Add($"PREFAB {PF}: {pecas.Count} peças, {tris} triângulos");
    } finally { EditorSceneManager.ClosePreviewScene(cena); }
    AssetDatabase.SaveAssets();
    return string.Join("\n", log);
  }
}
