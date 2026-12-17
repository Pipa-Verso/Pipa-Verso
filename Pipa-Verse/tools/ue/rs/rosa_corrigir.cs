// 20/10/2026: material vazio = rosa chapado no jogo. Cada espaço vazio recebe o outro material da própria peça (se houver) ou um
// reboco neutro (Assets/PipaVerse/Config/Material_Neutro.mat, URP Lit cinza-claro fosco). Salva a cena.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  const string ARQ = "Assets/PipaVerse/Config/Material_Neutro.mat";
  var neutro = AssetDatabase.LoadAssetAtPath<Material>(ARQ);
  if (neutro == null) { neutro = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Material_Neutro" }; neutro.SetColor("_BaseColor", new Color(0.72f, 0.70f, 0.66f)); neutro.SetFloat("_Smoothness", 0.15f); neutro.enableInstancing = true; AssetDatabase.CreateAsset(neutro, ARQ); }
  int n = 0; var quem = new System.Collections.Generic.List<string>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials; if (!ms.Any(m => m == null)) continue;
    var outro = ms.FirstOrDefault(m => m != null) ?? neutro;
    for (int i = 0; i < ms.Length; i++) if (ms[i] == null) { ms[i] = outro; n++; }
    r.sharedMaterials = ms; EditorUtility.SetDirty(r); if (quem.Count < 40) quem.Add(r.name + (outro == neutro ? "(neutro)" : "")); }
  AssetDatabase.SaveAssets(); var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c);
  return $"espaços vazios preenchidos: {n} | " + string.Join(", ", quem);
} }
