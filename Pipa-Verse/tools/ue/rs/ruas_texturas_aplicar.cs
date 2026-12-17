// [19/10/2026] Pedido do Eduardo: asfalto e calçada com texturas do ambientCG por bairro + faixas sem sobrepor a faixa de pedestre.
//   Asfalto: Vila = Asphalt016, Centro = Asphalt026B, Laje Nova = Asphalt011, restante = Road014B.
//   Calçada: Vila = Concrete044C, Laje Nova = Concrete025, Centro = Concrete014, Arena = Concrete018, restante = Concrete026.
// Fora do Play. 1) importa as texturas (tools/mapeamento/ruas_tex_staging -> Cenario/ReeloCity/Texturas/Ruas); 2) cria os materiais
// Materiais/Ruas/Rua_*; 3) MalhaViaria: o topo do Asfalto*/Calcada* é dividido em submalhas por bairro (centro do triângulo nas
// caixas _bairros_novos), a parede/meio-fio fica como estava; 4) troca a malha das faixas pela nova (malha_viaria.bin);
// 5) renderers fora da MalhaViaria com os materiais antigos de rua (lista @ARG@) trocam pelo do bairro onde estão; 6) salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string R = "D:/Pipa Verse/Pipa-Verse/";
  const string TEX = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/Ruas/";
  const string MATS = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/";
  static readonly (string n, float x0, float x1, float z0, float z1)[] CX = {
    ("Vila", -95, 90, -110, 74), ("LajeNova", -180, 160, 208, 439), ("Centro", 203, 539, 208, 534), ("Arena", 199, 542, -105, 168) };
  static string Bairro(float x, float z) { foreach (var b in CX) if (x >= b.x0 && x <= b.x1 && z >= b.z0 && z <= b.z1) return b.n; return ""; }
  // [26/11/2026 T05/T11] asfalto do jogo inteiro = UM plano: a mesma textura (Asphalt026B) nos 4 materiais de bairro e no Asfalto.002,
  // projetada pelas coordenadas de MUNDO (PipaVerse/Triplanar), mesma escala -> sem emenda/tom diferente entre bairros e pecas.
  static readonly Dictionary<string, string> ASF = new Dictionary<string, string> { { "Vila", "Asphalt026B" }, { "Centro", "Asphalt026B" }, { "LajeNova", "Asphalt026B" }, { "", "Asphalt026B" } };
  const float ASF_METROS = 3f, ASF_RUGOSIDADE = 0.57f, ASF_SUAVIDADE_MAX = 0.43f;   // 3 m = a repeticao que o Centro ja tinha (UV mundo/6 x tiling 2); 0,43 = media do alfa do MetalSuave
  static void AsfaltoMundo(Material m) {
    var sh = Shader.Find("PipaVerse/Triplanar"); if (!sh || !m) return;
    m.shader = sh;
    m.SetColor("_Cor", Color.white);
    m.SetTexture("_MapaCor", Tex("Asphalt026B", "Cor", true, false));
    m.SetTexture("_MapaNormal", Tex("Asphalt026B", "Normal", false, true));
    m.SetTexture("_MapaRugosidade", null);
    m.SetFloat("_Metros", ASF_METROS); m.SetFloat("_Rugosidade", ASF_RUGOSIDADE); m.SetFloat("_SuavidadeMax", ASF_SUAVIDADE_MAX);
    m.SetFloat("_EscalaNormal", 1f); m.SetFloat("_Potencia", 6f); m.SetFloat("_Desgaste", 0f); m.SetFloat("_TrocaPiso", 0f);
    m.SetVector("_DeslocaPiso", Vector4.zero);
    EditorUtility.SetDirty(m);
  }
  static readonly Dictionary<string, string> CAL = new Dictionary<string, string> { { "Vila", "Concrete044C" }, { "LajeNova", "Concrete025" }, { "Centro", "Concrete014" }, { "Arena", "Concrete018" }, { "", "Concrete026" } };

  static Texture2D Tex(string id, string suf, bool cor, bool normal) {
    string p = TEX + id + "/" + id + "_" + suf + (suf == "MetalSuave" ? ".png" : ".jpg");
    if (!System.IO.File.Exists(R + "PipaVerse-Unity63/" + p)) return null;
    var imp = (TextureImporter)AssetImporter.GetAtPath(p); bool mudou = false;
    if (normal && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; mudou = true; }
    if (!cor && !normal && imp.sRGBTexture) { imp.sRGBTexture = false; mudou = true; }
    if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; mudou = true; }
    if (mudou) imp.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static Material Mat(string nome, string id, float metrosPorTile, Material modelo) {
    string p = MATS + "Ruas/" + nome + ".mat";
    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
    if (!m) { m = new Material(modelo) { name = nome }; AssetDatabase.CreateAsset(m, p); }
    m.shader = Shader.Find("Universal Render Pipeline/Lit");
    m.SetColor("_BaseColor", Color.white);
    m.SetTexture("_BaseMap", Tex(id, "Cor", true, false));
    var n = Tex(id, "Normal", false, true); m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 1f); if (n) m.EnableKeyword("_NORMALMAP");
    var ms = Tex(id, "MetalSuave", false, false); m.SetTexture("_MetallicGlossMap", ms); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 0f);
    if (ms) m.EnableKeyword("_METALLICSPECGLOSSMAP");
    var ao = Tex(id, "AO", false, false); m.SetTexture("_OcclusionMap", ao); m.SetFloat("_OcclusionStrength", 1f);
    if (ao) m.EnableKeyword("_OCCLUSIONMAP"); else m.DisableKeyword("_OCCLUSIONMAP");
    m.SetTextureScale("_BaseMap", Vector2.one * metrosPorTile); m.SetTextureOffset("_BaseMap", Vector2.zero);
    EditorUtility.SetDirty(m); return m;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var log = new System.Text.StringBuilder();
    // 1) texturas
    string stg = R + "tools/mapeamento/ruas_tex_staging/", dst = R + "PipaVerse-Unity63/" + TEX;
    foreach (var d in System.IO.Directory.GetDirectories(stg)) {
      var id = System.IO.Path.GetFileName(d); System.IO.Directory.CreateDirectory(dst + id);
      foreach (var f in System.IO.Directory.GetFiles(d)) { var alvo = dst + id + "/" + System.IO.Path.GetFileName(f); if (!System.IO.File.Exists(alvo)) System.IO.File.Copy(f, alvo); }
    }
    AssetDatabase.ImportAsset(TEX.TrimEnd('/'), ImportAssetOptions.ImportRecursive);
    // 2) materiais (UV da malha viária: asfalto = mundo/6, calçada = mundo/2; tile ~3 m no asfalto e ~2 m na calçada)
    if (!AssetDatabase.IsValidFolder(MATS + "Ruas")) AssetDatabase.CreateFolder(MATS.TrimEnd('/'), "Ruas");
    var asfVelho = AssetDatabase.LoadAssetAtPath<Material>(MATS + "Asfalto.002.mat"); var calVelho = AssetDatabase.LoadAssetAtPath<Material>(MATS + "calcada.mat");
    if (!asfVelho || !calVelho) return "ERRO: material antigo não achado";
    var mAsf = ASF.ToDictionary(k => k.Key, k => Mat("Rua_Asfalto" + (k.Key == "" ? "" : "_" + k.Key), k.Value, 2f, asfVelho));
    foreach (var m in mAsf.Values) AsfaltoMundo(m); AsfaltoMundo(asfVelho);   // [26/11 T05/T11] um plano so
    var mCal = CAL.ToDictionary(k => k.Key, k => Mat("Rua_Calcada" + (k.Key == "" ? "" : "_" + k.Key), k.Value, 1f, calVelho));
    AssetDatabase.SaveAssets();
    // 3) MalhaViaria por bairro
    var raiz = GameObject.Find("ReeloCityBairros")?.transform.Find("MalhaViaria"); if (!raiz) return "ERRO: sem MalhaViaria";
    foreach (Transform t in raiz) {
      var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>(); if (!mr || !mf || !mf.sharedMesh) continue;
      var m0 = mr.sharedMaterials[0];
      bool asf = m0 == asfVelho || mAsf.Values.Contains(m0), cal = (m0 == calVelho || mCal.Values.Contains(m0)) && (t.name.StartsWith("Calcada") || t.name == "Calcadas");
      if (!asf && !cal) continue;
      var mesh = mf.sharedMesh; var V = mesh.vertices; int nsub = mesh.subMeshCount;
      var parede = mesh.GetTriangles(nsub - 1); var paredeMat = mr.sharedMaterials[nsub - 1];
      var topo = new List<int>(); for (int s = 0; s < nsub - 1; s++) topo.AddRange(mesh.GetTriangles(s));
      var grupos = new Dictionary<string, List<int>>();
      for (int i = 0; i < topo.Count; i += 3) {
        var c = (V[topo[i]] + V[topo[i + 1]] + V[topo[i + 2]]) / 3f; var b = Bairro(c.x, c.z);
        if (asf && b == "Arena") b = "";
        if (!grupos.ContainsKey(b)) grupos[b] = new List<int>(); grupos[b].AddRange(new[] { topo[i], topo[i + 1], topo[i + 2] });
      }
      var chaves = grupos.Keys.OrderBy(k => k).ToList();
      mesh.subMeshCount = chaves.Count + 1;
      for (int s = 0; s < chaves.Count; s++) mesh.SetTriangles(grupos[chaves[s]], s, false);
      mesh.SetTriangles(parede, chaves.Count, false); mesh.RecalculateBounds();
      var mats = chaves.Select(k => asf ? mAsf[k] : mCal[k]).ToList(); mats.Add(asf ? (paredeMat == asfVelho ? mAsf[chaves.Count == 1 ? chaves[0] : ""] : paredeMat) : paredeMat);
      mr.sharedMaterials = mats.ToArray(); EditorUtility.SetDirty(mesh); EditorUtility.SetDirty(mr);
      log.Append($"{t.name}: " + string.Join("+", chaves.Select(k => (k == "" ? "resto" : k) + " " + grupos[k].Count / 3)) + "; ");
    }
    // 4) faixas novas
    var J = JObject.Parse(System.IO.File.ReadAllText(R + "tools/malha/unity/malha_viaria.json"));
    using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(R + "tools/malha/unity/malha_viaria.bin")))
      foreach (var nome in new[] { "Sinalizacao_branca", "Sinalizacao_amarela" }) {
        var info = (JObject)J["malhas"][nome]; br.BaseStream.Seek((long)info["pos"], System.IO.SeekOrigin.Begin);
        int nv = br.ReadInt32(), ntopo = br.ReadInt32(), npar = br.ReadInt32(); var vb = br.ReadBytes(nv * 12); var ub = br.ReadBytes(nv * 8);
        var Vn = new Vector3[nv]; var UV = new Vector2[nv];
        for (int i = 0; i < nv; i++) { Vn[i] = new Vector3(System.BitConverter.ToSingle(vb, i * 12), System.BitConverter.ToSingle(vb, i * 12 + 4), System.BitConverter.ToSingle(vb, i * 12 + 8)); UV[i] = new Vector2(System.BitConverter.ToSingle(ub, i * 8), System.BitConverter.ToSingle(ub, i * 8 + 4)); }
        var mf = raiz.Find(nome)?.GetComponent<MeshFilter>(); if (!mf) { log.Append("SEM " + nome + "; "); continue; }
        var mesh = mf.sharedMesh; mesh.Clear(); mesh.indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(Vn); mesh.SetUVs(0, UV); mesh.subMeshCount = 2;
        mesh.SetTriangles(Enumerable.Range(0, ntopo * 3).ToArray(), 0, false); mesh.SetTriangles(Enumerable.Range(ntopo * 3, npar * 3).ToArray(), 1, false);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents(); EditorUtility.SetDirty(mesh);
        log.Append($"{nome}: {ntopo + npar} tri; ");
      }
    // 5) outros renderers com materiais antigos de rua/calçada (nomes em @ARG@, separados por |; vazio = nenhum)
    var outros = "@ARG@".Split('|').Where(s => s.Length > 0 && !s.StartsWith("@")).ToList(); int trocas = 0;
    if (outros.Count > 0)
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (r.transform.IsChildOf(raiz)) continue;
        var ms = r.sharedMaterials; bool mudou = false; var c = r.bounds.center; var b = Bairro(c.x, c.z);
        for (int k = 0; k < ms.Length; k++) {
          if (!ms[k]) continue; var e = outros.FirstOrDefault(o => o.Substring(2) == ms[k].name); if (e == null) continue;
          ms[k] = e[0] == 'A' ? mAsf[b == "Arena" ? "" : b] : mCal[b]; mudou = true; trocas++;
        }
        if (mudou) { r.sharedMaterials = ms; EditorUtility.SetDirty(r); }
      }
    AssetDatabase.SaveAssets();
    var cena = raiz.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    return log + $" | outros trocados {trocas} | cena salva={ok}";
  }
}
