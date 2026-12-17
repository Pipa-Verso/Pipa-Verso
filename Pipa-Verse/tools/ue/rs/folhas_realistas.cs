// [07/10/2026] Itens 8/9 (árvores "plastificadas"): folhas de cor lisa e folhas com alfa sem recorte.
//  • mata_folha_A(.001) (arbustos, LeafSet009 com alfa): recorte por alfa 0,45 + face dupla.
//  • Copa_verde_claro/escuro (variações das árvores médias/grandes, cor lisa): passam a usar a folhagem texturizada da árvore
//    realista (u_Image_1.006, com alfa) tingida clara/escura, recorte + face dupla. Backups em Backups/cena_antes_refinamento_0710/materiais_folha.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const string M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/"; var s = "";
  void Recorte(Material m, float corte) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", corte); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0); m.SetFloat("_Surface", 0);
    m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest; m.doubleSidedGI = true; EditorUtility.SetDirty(m); }
  foreach (var n in new[] { "mata_folha_A", "mata_folha_A.001" }) { var m = AssetDatabase.LoadAssetAtPath<Material>(M + n + ".mat"); if (!m) { s += "sem " + n + "; "; continue; } Recorte(m, 0.45f); s += n + " recorte; "; }
  var folha = AssetDatabase.LoadAssetAtPath<Material>(M + "MAT_FolhasArvoreVerde_001.mat");
  var tex = folha.GetTexture("_BaseMap"); var nrm = folha.HasProperty("_BumpMap") ? folha.GetTexture("_BumpMap") : null;
  foreach (var (n, tinta) in new[] { ("Copa_verde_claro", new Color(1.12f, 1.15f, 0.92f)), ("Copa_verde_escuro", new Color(0.72f, 0.80f, 0.70f)) }) {
    var m = AssetDatabase.LoadAssetAtPath<Material>(M + n + ".mat"); if (!m) { s += "sem " + n + "; "; continue; }
    m.shader = folha.shader; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", tinta); if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
    m.SetFloat("_Smoothness", 0.08f); m.SetFloat("_Metallic", 0f); Recorte(m, folha.HasProperty("_Cutoff") ? folha.GetFloat("_Cutoff") : 0.5f); s += n + " texturizado; "; }
  // as folhas da árvore realista também com face dupla (o verso das folhas sumia)
  foreach (var g in AssetDatabase.FindAssets("MAT_FolhasArvoreVerde t:Material", new[] { "Assets/PipaVerse/Cenario/ReeloCity/Materiais" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; EditorUtility.SetDirty(m); }
  AssetDatabase.SaveAssets(); return s;
} }
