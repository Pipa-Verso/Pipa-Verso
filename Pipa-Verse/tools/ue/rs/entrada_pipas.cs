// 20/10/2026: o ponto "entrada" da Reelo Pipas (Interiores/Interior_pipas, loja no mapa) ficava entre o vidro da vitrine e a ilha do
// meio (faixa de 1,6 m: o jogador parecia travado). Vai para o lado esquerdo da ilha (x 24.3), com caminho livre para dentro.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("Interiores"); Transform sala = null;
  if (raiz != null) sala = raiz.transform.Find("Interior_pipas");
  if (sala == null) { foreach (var t in Resources.FindObjectsOfTypeAll<Transform>()) if (t.name == "Interior_pipas" && t.parent != null && t.parent.name == "Interiores" && t.gameObject.scene.IsValid()) { sala = t; break; } }
  if (sala == null) return "Interior_pipas não achado";
  var e = sala.Find("entrada"); if (e == null) return "sem entrada";
  var antes = e.position; Undo.RecordObject(e, "entrada"); e.position = new Vector3(24.3f, antes.y, antes.z);
  var c = e.gameObject.scene; UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(c); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c);
  return $"entrada {antes} → {e.position}";
} }
