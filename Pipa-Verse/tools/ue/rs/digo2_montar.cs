// 30/10/2026 — Digo novo APROVADO (roupa 0 + 3 conjuntos): monta Resources/DigoGenies2/Digo_genies2.prefab a partir do que o
// Blender exportou (tools/digo_genies/exportar_unity_digo.py -> tools/digo_genies/unity): malhas no espaço do corpo base do
// catálogo, presas ao esqueleto padrão (EsqueletoAvatar) pelos nomes dos ossos *Bind, com as bindposes da forma masculina do
// catálogo (a mesma pose de ligação em que o Digo foi feito); cabeça com as formas EYES_* (as "__50" viram quadro intermediário
// 50 da forma cheia); materiais URP Lit iguais aos das peças do catálogo; DigoRoupaDoDia com os 4 conjuntos.
// Só fora do Play e com a trava (tools/.trava_unity).
// 11/11/2026: + juntas próprias do Digo (unity/juntas_maos.json; juntas_bracos.json quando aprovado).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
using Newtonsoft.Json.Linq; using PipaVerse.AvatarProprio; using PipaVerse.Avatares;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/digo_genies/unity/";
  const string A = "Assets/PipaVerse/Personagens/digo_genies2";
  const string PF = "Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab";
  const string BASE = "Assets/PipaVerse/Resources/AvatarProprio/Pecas/AvatarBase_recmdZ4c4ENEO817.asset";
  const string MOLDE = "Assets/PipaVerse/AvatarProprio/Materiais/WardrobeGear_0afd6330787bf2a2_8_roupa.mat";
  const string ESQ = "Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab";
  static List<string> log = new List<string>();

  static void Pasta(string p) {
    if (AssetDatabase.IsValidFolder(p)) return;
    var pai = Path.GetDirectoryName(p).Replace('\\', '/'); Pasta(pai);
    AssetDatabase.CreateFolder(pai, Path.GetFileName(p));
  }
  static Vector3 V3(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);
  // *Bind colado: filho sem deslocamento nem giro de um osso que não é *Bind (o pivô de verdade é o pai)
  static bool Colado(Transform b) => b.parent != null && !b.parent.name.EndsWith("Bind") && b.localPosition.sqrMagnitude < 1e-10f && Quaternion.Angle(b.localRotation, Quaternion.identity) < 0.01f;
  // nome da bindpose que dá o referencial do osso t: a dele, a do <nome>Bind, ou a do *Bind colado nele
  static string NomeBind(Transform t, Dictionary<string, Matrix4x4> bp) {
    if (bp.ContainsKey(t.name)) return t.name;
    if (bp.ContainsKey(t.name + "Bind")) return t.name + "Bind";
    foreach (Transform c in t) if (c.name.EndsWith("Bind") && Colado(c) && bp.ContainsKey(c.name)) return c.name;
    return null;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "Unity em Play: nada feito";
    var man = JObject.Parse(File.ReadAllText(D + "digo_genies2.json"));
    Pasta(A + "/Texturas"); Pasta(A + "/Materiais"); Pasta(A + "/Malhas"); Pasta("Assets/PipaVerse/Resources/DigoGenies2");
    string raizProj = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/') + "/";

    // 1) texturas
    var texs = new Dictionary<string, Texture2D>();
    var mats = (JObject)man["materiais"];
    var arqs = new HashSet<string>();
    foreach (var kv in mats) foreach (var k in new[] { "cor", "normal", "metal" }) if (kv.Value[k] != null) arqs.Add((string)kv.Value[k]);
    AssetDatabase.StartAssetEditing();
    try { foreach (var a in arqs) File.Copy(D + "tex/" + a, raizProj + A + "/Texturas/" + a, true); }
    finally { AssetDatabase.StopAssetEditing(); }
    foreach (var a in arqs) {
      string p = A + "/Texturas/" + a; AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
      var ti = (TextureImporter)AssetImporter.GetAtPath(p);
      bool nor = a.Contains("Normal"), met = a.Contains("Metallic");
      ti.textureType = nor ? TextureImporterType.NormalMap : TextureImporterType.Default;
      ti.sRGBTexture = !(nor || met);
      ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.streamingMipmaps = true;
      ti.textureCompression = TextureImporterCompression.CompressedHQ;
      ti.alphaSource = met ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
      ti.SaveAndReimport();
      texs[a] = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }

    // 2) materiais
    var molde = AssetDatabase.LoadAssetAtPath<Material>(MOLDE);
    var lit = Shader.Find("Universal Render Pipeline/Lit");
    var matPor = new Dictionary<string, Material>();
    foreach (var kv in mats) {
      var e = kv.Value; Material m;
      bool pbr = e["metal"] != null && molde != null;
      m = pbr ? new Material(molde) : new Material(lit);
      m.name = kv.Key;
      if (e["cor"] != null) { var t = texs[(string)e["cor"]]; m.SetTexture("_BaseMap", t); if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t); }
      if (e["rgba"] != null) { var c = new Color((float)e["rgba"][0], (float)e["rgba"][1], (float)e["rgba"][2], 1f); m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c); }
      else { m.SetColor("_BaseColor", Color.white); if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white); }
      if (e["normal"] != null) { m.SetTexture("_BumpMap", texs[(string)e["normal"]]); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
      else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
      if (e["metal"] != null) { m.SetTexture("_MetallicGlossMap", texs[(string)e["metal"]]); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
      else {
        m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", kv.Key.Contains("olho") ? 0.8f : 0.3f);   // pele/cabelo do Digo: fosco; olhos: brilho
      }
      string p = A + "/Materiais/" + kv.Key + ".mat";
      if (AssetDatabase.LoadAssetAtPath<Material>(p) != null) AssetDatabase.DeleteAsset(p);
      AssetDatabase.CreateAsset(m, p);
      matPor[kv.Key] = m;
    }

    // 3) bindposes do corpo masculino do catálogo (pose de ligação do Digo no Blender)
    var basePeca = AssetDatabase.LoadAssetAtPath<PecaAvatar>(BASE);
    var partesBase = basePeca.partesMasculino.Count > 0 ? basePeca.partesMasculino : basePeca.partes;
    var bp = new Dictionary<string, Matrix4x4>(); string raizOsso = null;
    foreach (var pa in partesBase) {
      if (pa.malha == null) continue;
      raizOsso = raizOsso ?? pa.ossoRaiz;
      var b = pa.malha.bindposes;
      for (int i = 0; i < pa.ossos.Length && i < b.Length; i++) if (pa.ossos[i] != null && !bp.ContainsKey(pa.ossos[i])) bp[pa.ossos[i]] = b[i];
    }
    // 11/11/2026 — juntas próprias do Digo (mãos menores APROVADAS pelo Eduardo em 11/11): unity/juntas_maos.json traz, para cada
    // osso *Bind que mudou, a posição antiga (catálogo) e a nova, no espaço da malha. A bindpose nova = antiga com a junta
    // transladada (mesma rotação); no prefab, o osso humanoide dono do *Bind vai para a mesma posição (localPosition calculada
    // pela bindpose do pai), para os dedos dobrarem nas juntas novas.
    var bpAntigo = new Dictionary<string, Matrix4x4>(bp);
    var juntas = new Dictionary<string, (Vector3 a, Vector3 d)>();
    foreach (var arqJ in new[] { "juntas_maos.json", "juntas_bracos.json" }) {
      if (!File.Exists(D + arqJ)) continue;
      foreach (var kv in JObject.Parse(File.ReadAllText(D + arqJ))) juntas[kv.Key] = (V3(kv.Value["antes"]), V3(kv.Value["depois"]));
    }
    float erroCatalogo = 0f;
    foreach (var kv in juntas) {
      if (!bp.ContainsKey(kv.Key)) return "ERRO: junta sem bindpose no catálogo: " + kv.Key;
      erroCatalogo = Mathf.Max(erroCatalogo, ((Vector3)bp[kv.Key].inverse.GetColumn(3) - kv.Value.a).magnitude);
      bp[kv.Key] = bp[kv.Key] * Matrix4x4.Translate(-(kv.Value.d - kv.Value.a));
    }
    if (erroCatalogo > 0.002f) return $"ERRO: juntas 'antes' do Blender não batem com o catálogo ({erroCatalogo * 1000:F1} mm)";
    log.Add($"juntas do Digo: {juntas.Count} ossos movidos (antes x catálogo {erroCatalogo * 1000:F2} mm)");

    // 4) malhas
    var malhas = new Dictionary<string, (Mesh m, string[] ossos, string[] mats)>();
    var faltam = new HashSet<string>();
    foreach (var f in Directory.GetFiles(D + "dados", "*.json")) {
      var j = JObject.Parse(File.ReadAllText(f));
      string nome = (string)j["nome"];
      var ossos = j["ossos"].Select(x => (string)x).ToArray();
      foreach (var o in ossos) if (!bp.ContainsKey(o)) faltam.Add(o);
      var pos = j["pos"].Select(V3).ToArray();
      var me = new Mesh { name = nome, indexFormat = pos.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
      me.vertices = pos;
      me.normals = j["nor"].Select(V3).ToArray();
      me.uv = j["uv"].Select(t => new Vector2((float)t[0], (float)t[1])).ToArray();
      var wi = j["wi"]; var ww = j["ww"];
      var pesos = new BoneWeight[pos.Length];
      for (int i = 0; i < pos.Length; i++)
        pesos[i] = new BoneWeight { boneIndex0 = (int)wi[i][0], boneIndex1 = (int)wi[i][1], boneIndex2 = (int)wi[i][2], boneIndex3 = (int)wi[i][3],
                                    weight0 = (float)ww[i][0], weight1 = (float)ww[i][1], weight2 = (float)ww[i][2], weight3 = (float)ww[i][3] };
      me.boneWeights = pesos;
      me.bindposes = ossos.Select(o => bp.TryGetValue(o, out var mm) ? mm : Matrix4x4.identity).ToArray();
      var subs = (JArray)j["sub"];
      me.subMeshCount = subs.Count;
      for (int s = 0; s < subs.Count; s++) me.SetTriangles(subs[s].Select(x => (int)x).ToArray(), s);
      var formas = (JObject)j["formas"];
      if (formas != null)
        foreach (var kv in formas) {
          if (kv.Key.EndsWith("__50")) continue;
          var cheio = kv.Value.Select(V3).ToArray();
          var meio = formas[kv.Key + "__50"];
          if (meio != null) me.AddBlendShapeFrame(kv.Key, 50f, meio.Select(V3).ToArray(), null, null);
          me.AddBlendShapeFrame(kv.Key, 100f, cheio, null, null);
        }
      me.RecalculateTangents(); me.RecalculateBounds();
      string p = A + "/Malhas/" + nome + ".asset";
      if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
      AssetDatabase.CreateAsset(me, p);
      malhas[nome] = (me, ossos, j["mats"].Select(x => (string)x).ToArray());
      log.Add($"{nome}: {pos.Length} v, {me.triangles.Length / 3} t, {ossos.Length} ossos, {me.blendShapeCount} formas");
    }
    if (faltam.Count > 0) return "ERRO: ossos sem bindpose: " + string.Join(",", faltam);

    // 5) prefab (numa cena de prévia: a cena aberta não é tocada)
    var cena = EditorSceneManager.NewPreviewScene();
    try {
      var esq = AssetDatabase.LoadAssetAtPath<GameObject>(ESQ);
      var inst = (GameObject)PrefabUtility.InstantiatePrefab(esq, cena);
      PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
      inst.name = "Digo_genies2";
      var porNome = new Dictionary<string, Transform>();
      foreach (var t in inst.GetComponentsInChildren<Transform>(true)) if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
      // juntas do Digo no esqueleto do prefab (ver acima)
      float erroLocal = 0f;
      foreach (var kv in juntas) {
        if (!porNome.TryGetValue(kv.Key, out var hb)) return "ERRO: osso não achado: " + kv.Key;
        Transform alvo = Colado(hb) ? hb.parent : hb;   // *Bind colado no osso humanoide (dedos, LeftArm/ArmTwist1, ForeArm/Twist1, Hand) ou *Bind sozinho (twist 2/3)
        var pai = alvo.parent;
        string nPai = NomeBind(pai, bpAntigo);
        if (nPai == null) return "ERRO: pai sem bindpose: " + pai.name;
        var bpPaiA = bpAntigo[nPai]; var bpPai = bp[nPai];
        erroLocal = Mathf.Max(erroLocal, (bpPaiA.MultiplyPoint3x4(kv.Value.a) - alvo.localPosition).magnitude);
        alvo.localPosition = bpPai.MultiplyPoint3x4(kv.Value.d);
      }
      log.Add($"esqueleto: juntas antigas x prefab {erroLocal * 1000:F2} mm");
      if (erroLocal > 0.002f) return $"ERRO: esqueleto do prefab não bate com as bindposes ({erroLocal * 1000:F1} mm) — nada gravado";
      var modelo = inst.transform.Find("Model");
      if (modelo == null) { modelo = new GameObject("Model").transform; modelo.SetParent(inst.transform, false); }
      var objs = new Dictionary<string, GameObject>();
      foreach (var kv in malhas) {
        var go = new GameObject(kv.Key); go.transform.SetParent(modelo, false);
        var r = go.AddComponent<SkinnedMeshRenderer>();
        r.sharedMesh = kv.Value.m;
        r.bones = kv.Value.ossos.Select(o => porNome.TryGetValue(o, out var t) ? t : null).ToArray();
        r.rootBone = raizOsso != null && porNome.TryGetValue(raizOsso, out var rb) ? rb : null;
        r.sharedMaterials = kv.Value.mats.Select(n => matPor.TryGetValue(n, out var mm) ? mm : null).ToArray();
        r.updateWhenOffscreen = false;
        if (r.bones.Any(b => b == null)) return "ERRO: osso não achado no esqueleto em " + kv.Key;
        objs[kv.Key] = go;
      }
      var roupa = inst.AddComponent<DigoRoupaDoDia>();
      var cj = (JObject)man["conjuntos"];
      for (int n = 0; n < cj.Count; n++) {
        var c = new DigoRoupaDoDia.Conjunto { nome = "conjunto " + n };
        foreach (var o in cj[n.ToString()]) c.objetos.Add(objs[(string)o]);
        roupa.conjuntos.Add(c);
      }
      foreach (var kv in objs) kv.Value.SetActive(kv.Key == (string)man["cabeca"] || cj["0"].Any(o => (string)o == kv.Key));
      var anim = inst.GetComponent<Animator>();
      log.Add($"animator={anim != null} avatar={(anim && anim.avatar ? anim.avatar.name + " humano=" + anim.avatar.isHuman : "-")} raiz={raizOsso}");
      PrefabUtility.SaveAsPrefabAsset(inst, PF);
    }
    finally { EditorSceneManager.ClosePreviewScene(cena); }
    AssetDatabase.SaveAssets();
    return "OK " + PF + " | " + string.Join(" | ", log);
  }
}
