// 02/12/2026 (lote 01/12, item 03): reassa o NavMesh da Vila (patamar) e da Laje Nova (Q2_4) depois da colisão exata do chão.
// Fora do Play, com a trava. Abre a cena ReeloCity se não estiver aberta e chama NavMeshBairros.Assar("Vila,LajeNova").
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
  const string cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  var at = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
  if (at.path != cena) {
    if (at.isDirty) return "ERRO: cena aberta (" + at.path + ") tem mudança não salva — não mexo";
    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cena, UnityEditor.SceneManagement.OpenSceneMode.Single);
  }
  var t = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
  if (t == null) return "ERRO: sem NavMeshBairros";
  var r = (string)t.GetMethod("Assar", new[] { typeof(string) }).Invoke(null, new object[] { "Vila,LajeNova" });
  UnityEditor.AssetDatabase.SaveAssets();
  return r + " | cena suja depois: " + UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty; } }
