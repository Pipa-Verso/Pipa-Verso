// 16/10/2026: reabre a cena oficial do disco (descarta as alterações não salvas, já copiadas em *_naosalvo_*) e fecha o Unity
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var p = EditorSceneManager.GetActiveScene().path;
  EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
  var s = EditorSceneManager.GetActiveScene();
  if (s.isDirty) return "cena ainda suja: não fechei";
  EditorApplication.delayCall += () => EditorApplication.Exit(0);
  return "reaberta " + s.path + " sujo=" + s.isDirty + " · fechando";
} }
