// [07/10/2026] Auditoria "slot vazio": giro/arvore_grande (Folhas01_Folhas01_0, Tronco_Tronco_0) sem material = copa/tronco invisíveis.
// Recebe os materiais da LIB_Arvore_grande (Folhas01 / Tronco.001).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var folha = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Folhas01.mat");
  var tronco = AssetDatabase.FindAssets("Tronco.001 t:Material").Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(m => m && m.name == "Tronco.001");
  var s = ""; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.sharedMaterials.Any(m => !m))) {
    var p = r.transform.parent ? r.transform.parent.name + "/" + r.name : r.name; var ms = r.sharedMaterials;
    for (int i = 0; i < ms.Length; i++) if (!ms[i]) ms[i] = r.name.ToLower().Contains("tronco") ? tronco : folha;
    Undo.RecordObject(r, "mat"); r.sharedMaterials = ms; s += p + "; "; }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); return "preenchidos: " + s; } }
