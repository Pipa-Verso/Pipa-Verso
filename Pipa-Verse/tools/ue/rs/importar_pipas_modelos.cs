// 28/10/2026: importa as 49 pipas-modelo APROVADAS (Pipas_Modelos_Referencia.blend; preparo em tools/historia/cap2/pipa/modelos_ref).
// Antes (cópia feita pelo bash, só com play=False): glb em Assets/PipaVerse/PipasModelos/FonteGlb, texturas em PipasModelos/tex,
// catalogo.json em Resources/PipasModelos. Este script (modo de edição, numa cena de prévia: a cena aberta não suja):
//  - texturas: cor sRGB ≤ 1024 comprimida com mips; normal como Normal Map ≤ 1024; faixas das fitas em ponto (sem borrar as listras);
//  - materiais (cópias do MatBase/LitOpaco, URP Lit dois lados) em PipasModelos/mat; bambu, linha e sacola = os da pipa aprovada;
//  - um prefab por pipa em Resources/PipasModelos/<nome>.prefab: LOD0/LOD1/LOD2 (glb) + LODGroup (50 % · 8 % · 0,2 % da tela desde 18/11, T8;
//    o mesmo corte da PipaRealista); peças VelaRef, Varetas, Linha, Enfeite e Cauda; só o LOD0 projeta sombra.
// ARG: "fazer" grava; "medir" só confere os arquivos.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  const string B = "Assets/PipaVerse/PipasModelos", R = "Assets/PipaVerse/Resources/PipasModelos";
  const string MATS_JSON = "D:/Pipa Verse/Pipa-Verse/cenarios/pipa_realista/modelos_ref/unity/materiais.json";
  static Color Gama(float r, float g, float b) => new Color(Mathf.LinearToGammaSpace(r), Mathf.LinearToGammaSpace(g), Mathf.LinearToGammaSpace(b));
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder(); bool gravar = ARG == "fazer";
    var glbs = Directory.GetFiles(B + "/FonteGlb", "*_LOD0.glb").Select(p => Path.GetFileName(p).Replace("_LOD0.glb", "")).OrderBy(x => x).ToList();
    sb.AppendLine($"{glbs.Count} pipas com glb; catálogo {(File.Exists(R + "/catalogo.json") ? "ok" : "FALTA")}");
    if (!gravar) return sb.ToString();
    AssetDatabase.ImportAsset(B, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
    AssetDatabase.ImportAsset(R, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
    // ---------------- texturas
    foreach (var p in Directory.GetFiles(B + "/tex", "*.png")) {
      var ti = (TextureImporter)AssetImporter.GetAtPath(p.Replace('\\', '/')); if (ti == null) continue;
      var n = Path.GetFileNameWithoutExtension(p);
      ti.streamingMipmaps = false; ti.anisoLevel = 4; ti.textureCompression = TextureImporterCompression.Compressed;
      if (n.EndsWith("_normal")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; ti.maxTextureSize = 1024; ti.mipmapEnabled = true; }
      else if (n.StartsWith("Ref_faixas_")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Repeat; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; }
      else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.maxTextureSize = 1024; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; }
      ti.SaveAndReimport();
    }
    // ---------------- materiais
    if (!AssetDatabase.IsValidFolder(B + "/mat")) AssetDatabase.CreateFolder(B, "mat");
    var bas = Resources.Load<Material>("MatBase/LitOpaco");
    var bambu = Resources.Load<Material>("PipaRealista/mat/Pipa_vareta"); var linha = Resources.Load<Material>("PipaRealista/mat/Pipa_linha");
    var sacola = Resources.Load<Material>("PipaRealista/mat/Pipa_sacola");
    var info = (Newtonsoft.Json.Linq.JObject)Newtonsoft.Json.JsonConvert.DeserializeObject(File.ReadAllText(MATS_JSON));
    var mats = new Dictionary<string, Material>();
    Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{B}/tex/{n}.png");
    Material Novo(string nome, Material de) { var m = new Material(de) { name = nome }; var c = $"{B}/mat/{nome}.mat"; AssetDatabase.DeleteAsset(c); AssetDatabase.CreateAsset(m, c); return m; }
    foreach (var kv in info) {
      var nome = kv.Key; var d = (Newtonsoft.Json.Linq.JObject)kv.Value; string tipo = (string)d["tipo"]; Material m = null;
      float[] cor = d["cor"] != null ? d["cor"].ToObject<float[]>() : new[] { 1f, 1f, 1f };
      switch (tipo) {
        case "vela": {
          string mt = (string)d["material"], pp = (string)d["pipa"];
          m = Novo(nome, bas);
          m.SetTexture("_BaseMap", Tex(pp + "_cor")); m.SetColor("_BaseColor", Color.white);
          m.SetTexture("_BumpMap", Tex(pp + "_normal")); m.EnableKeyword("_NORMALMAP");
          m.SetFloat("_BumpScale", mt == "nylon" ? 0.6f : mt == "plastico" ? 0.55f : 0.35f);
          m.SetFloat("_Smoothness", mt == "nylon" ? 0.42f : mt == "plastico" ? 0.72f : 0.3f); m.SetFloat("_Metallic", 0f);
          // seda/plástico/nylon finos: contra o sol a vela acende na própria cor (como a PipaRealista: emissão = a própria textura × força)
          float br = mt == "seda" ? 0.18f : mt == "plastico" ? 0.05f : 0.08f;
          m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap")); m.SetColor("_EmissionColor", Color.white * br);
          m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
          break; }
        case "bambu": m = bambu; break;
        case "linha": m = linha; break;
        case "sacola": m = Novo(nome, sacola); var cs = (bool)d["preta"] ? new Color(0.16f, 0.16f, 0.17f) : Gama(cor[0], cor[1], cor[2]);
          m.SetColor("_BaseColor", cs); m.SetColor("_EmissionColor", cs * 0.12f); break;
        case "fibra": m = Novo(nome, bas); m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.055f)); m.SetFloat("_Smoothness", 0.78f); m.SetFloat("_Metallic", 0f); break;
        case "manga": m = Novo(nome, bas); m.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.065f)); m.SetFloat("_Smoothness", 0.25f); m.SetFloat("_Metallic", 0f); break;
        case "faixas": m = Novo(nome, bas); m.SetTexture("_BaseMap", Tex(nome)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.4f); m.SetFloat("_Metallic", 0f); break;
        default: m = Novo(nome, bas); m.SetColor("_BaseColor", Gama(cor[0], cor[1], cor[2])); m.SetFloat("_Smoothness", 0.4f); m.SetFloat("_Metallic", 0f); break;   // fita lisa
      }
      mats[nome] = m;
    }
    AssetDatabase.SaveAssets();
    sb.AppendLine($"{mats.Count} materiais");
    // ---------------- prefabs
    var ps = EditorSceneManager.NewPreviewScene(); var faltas = new List<string>(); float[] tela = { 0.5f, 0.08f, 0.002f };   // 18/11 (T8): LOD0 só até 50 % da tela (com lodBias 2 o LOD0 ficava até ~40 m: 64 mil tri por quadrada)
    try {
      foreach (var nome in glbs) {
        var raiz = new GameObject(nome); EditorSceneManager.MoveGameObjectToScene(raiz, ps);
        var lods = new LOD[3]; int tris0 = 0, ossos = 0; Bounds bv = new Bounds(); bool temB = false;
        for (int k = 0; k < 3; k++) {
          var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{B}/FonteGlb/{nome}_LOD{k}.glb");
          if (src == null) { faltas.Add($"{nome}_LOD{k}"); continue; }
          var g = (GameObject)PrefabUtility.InstantiatePrefab(src, ps);
          PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
          g.name = "LOD" + k; g.transform.SetParent(raiz.transform, false);
          var rs = new List<Renderer>();
          foreach (var mr in g.GetComponentsInChildren<Renderer>(true)) {   // 28/10: a Cauda vem com pele (SkinnedMeshRenderer + ossos)
            var peca = mr.name; if (peca == "Vela") { mr.name = "VelaRef"; peca = "VelaRef"; }
            var ms = mr.sharedMaterials.Select(x => x != null && mats.TryGetValue(x.name, out var mm) ? mm : null).ToArray();
            for (int i = 0; i < ms.Length; i++) if (ms[i] == null) { faltas.Add($"{nome}/{peca}: material {(mr.sharedMaterials[i] ? mr.sharedMaterials[i].name : "-")}"); ms[i] = bas; }
            mr.sharedMaterials = ms;
            if (k > 0) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rs.Add(mr);
            var mf = mr.GetComponent<MeshFilter>(); var smr = mr as SkinnedMeshRenderer;
            var malha = mf ? mf.sharedMesh : smr ? smr.sharedMesh : null;
            if (smr) { smr.updateWhenOffscreen = false; if (k == 0) ossos += smr.bones.Length; }
            if (k == 0 && malha) { tris0 += malha.triangles.Length / 3; if (peca == "VelaRef") { var b = malha.bounds; b = new Bounds(mr.transform.TransformPoint(b.center), Vector3.Scale(b.size, mr.transform.lossyScale)); bv = b; temB = true; } }
          }
          lods[k] = new LOD(tela[k], rs.ToArray());
        }
        var lg = raiz.AddComponent<LODGroup>(); lg.SetLODs(lods); lg.RecalculateBounds();
        PrefabUtility.SaveAsPrefabAsset(raiz, $"{R}/{nome}.prefab");
        Object.DestroyImmediate(raiz);
        sb.AppendLine($"{nome}: LOD0 {tris0} tri, {ossos} ossos na cauda; vela min=({bv.min.x:0.000},{bv.min.y:0.000},{bv.min.z:0.000}) max=({bv.max.x:0.000},{bv.max.y:0.000},{bv.max.z:0.000}){(temB ? "" : " SEM VELA")}");
      }
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    AssetDatabase.SaveAssets();
    sb.AppendLine(faltas.Count == 0 ? "faltas: nenhuma" : "FALTAS: " + string.Join("; ", faltas.Take(30)));
    return sb.ToString();
  }
}
