// 13/11/2026 o12h (FORA do Play): liga os low poly aprovados dos arbustos/vincas.
//  - atlas Cenario/PlantasPraca/LowPoly/<planta>_folhas.png: 1024, comprimido, mips, alfa = transparência (um por um, sem carregar em massa);
//  - material <planta>_LP_folhas.mat = cópia do Arbusto_folha.mat (URP/Lit cutout 2 lados) com o atlas e sem normal map;
//  - casca dos arbustos = Arbusto_casca.mat original;
//  - Resources/PlantasLowPoly.asset (PipaVerse.PlantasLowPolyLista) com malha (de dentro do .glb) e materiais.
// Devolve também a caixa da malha low poly x a do LOD0 do tipo na cena (conferir orientação/escala).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string D = "Assets/PipaVerse/Cenario/PlantasPraca/";
    var nomes = new[] { "Arbusto_A", "Arbusto_B", "Vinca_vermelha", "Vinca_rosa", "Vinca_branca" };
    var modelo = AssetDatabase.LoadAssetAtPath<Material>(D + "Arbusto_folha.mat");
    var casca = AssetDatabase.LoadAssetAtPath<Material>(D + "Arbusto_casca.mat");
    var lista = AssetDatabase.LoadAssetAtPath<PipaVerse.PlantasLowPolyLista>("Assets/PipaVerse/Resources/PlantasLowPoly.asset");
    bool novo = lista == null; if (novo) lista = ScriptableObject.CreateInstance<PipaVerse.PlantasLowPolyLista>();
    var itens = new List<PipaVerse.PlantasLowPolyLista.Item>(); var log = new System.Text.StringBuilder();
    foreach (var n in nomes) {
      string png = D + "LowPoly/" + n + "_folhas.png";
      var ti = AssetImporter.GetAtPath(png) as TextureImporter;
      if (ti == null) return "sem importador: " + png;
      ti.textureType = TextureImporterType.Default; ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed;
      ti.mipmapEnabled = true; ti.alphaIsTransparency = true; ti.sRGBTexture = true; ti.streamingMipmaps = true; ti.wrapMode = TextureWrapMode.Clamp;
      ti.SaveAndReimport();
      var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
      string mp = D + "LowPoly/" + n + "_LP_folhas.mat";
      var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
      if (mat == null) { mat = new Material(modelo); AssetDatabase.CreateAsset(mat, mp); }
      else mat.CopyPropertiesFromMaterial(modelo);
      mat.shader = modelo.shader;
      mat.SetTexture("_BaseMap", tex); mat.SetTexture("_MainTex", tex);
      mat.SetTexture("_BumpMap", null); mat.DisableKeyword("_NORMALMAP");
      mat.SetFloat("_Cutoff", 0.5f); mat.SetFloat("_AlphaClip", 1f); mat.EnableKeyword("_ALPHATEST_ON");
      if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
      if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
      mat.SetColor("_BaseColor", Color.white);
      mat.enableInstancing = true;
      EditorUtility.SetDirty(mat);
      string glb = D + "LowPoly/" + n + "_LowPoly.glb";
      // o glTFast põe cada primitiva (folhas / casca) numa malha própria: junta numa só, folhas = submalha 0, casca = 1
      var partes = AssetDatabase.LoadAllAssetsAtPath(glb).OfType<Mesh>().OrderByDescending(m => m.GetIndexCount(0)).ToList();
      if (partes.Count == 0) return "sem malha em " + glb;
      string ap = D + "LowPoly/" + n + "_LowPoly_malha.asset";
      var malha = AssetDatabase.LoadAssetAtPath<Mesh>(ap); bool nova = malha == null; if (nova) malha = new Mesh();
      malha.Clear();
      var ci = partes.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity, subMeshIndex = 0 }).ToArray();
      malha.CombineMeshes(ci, false, false, false);
      malha.name = n + "_LowPoly"; malha.RecalculateBounds();
      // normais das folhas: sempre "para fora e para cima" (nenhuma para baixo: na sombra viravam cartão preto)
      {
        var vs = malha.vertices; var nr = malha.normals; var b = malha.bounds; var c = b.center; var e = b.extents;
        var folha = new bool[vs.Length]; foreach (var ix in malha.GetIndices(0)) folha[ix] = true;
        for (int v = 0; v < vs.Length; v++) {
          if (!folha[v]) continue;
          var d = new Vector3((vs[v].x - c.x) / e.x, (vs[v].y - c.y) / e.y, (vs[v].z - c.z) / e.z);
          d.y = Mathf.Max(d.y, 0f) + 0.6f; nr[v] = d.normalized; }
        malha.normals = nr;
      }
      malha.UploadMeshData(false);
      if (nova) AssetDatabase.CreateAsset(malha, ap); else EditorUtility.SetDirty(malha);
      var mats = malha.subMeshCount > 1 ? new[] { mat, casca } : new[] { mat };
      itens.Add(new PipaVerse.PlantasLowPolyLista.Item { Nome = n, Malha = malha, Materiais = mats });
      long tri = 0; for (int s = 0; s < malha.subMeshCount; s++) tri += malha.GetIndexCount(s) / 3;
      log.Append($"{n}: {tri} tri, {malha.subMeshCount} sub, caixa {malha.bounds.size.x:F2}x{malha.bounds.size.y:F2}x{malha.bounds.size.z:F2} centro {malha.bounds.center} | ");
    }
    lista.Itens = itens.ToArray();
    if (novo) AssetDatabase.CreateAsset(lista, "Assets/PipaVerse/Resources/PlantasLowPoly.asset"); else EditorUtility.SetDirty(lista);
    AssetDatabase.SaveAssets();
    // comparação com o LOD0 dos tipos na cena aberta (sem gravar a cena)
    var pi = Object.FindObjectsByType<PipaVerse.PlantasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    foreach (var c in pi) if (c.Tipos != null) foreach (var tp in c.Tipos.GroupBy(x => x.Nome).Select(g => g.First())) {
      var p0 = tp.Niveis?[0]?.Partes?[0]; if (p0?.Malha == null) continue;
      var b = p0.Malha.bounds; log.Append($"cena {tp.Nome} LOD0 {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2} centro {b.center} local_ident={p0.Local == Matrix4x4.identity} niveis={tp.Niveis.Length} | ");
    }
    return $"ok ({pi.Length} PlantasInstanciadas na cena aberta) " + log;
  }
}
