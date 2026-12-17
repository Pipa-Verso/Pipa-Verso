// t24 (12/11/2026): abre a cena pedida (ARG = caminho Assets/...unity) no editor, fora do Play, só se a cena aberta não tiver mudança sem salvar.
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
  for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); if (s.isDirty) return "ERRO: cena " + s.path + " com mudança sem salvar"; }
  var c = EditorSceneManager.OpenScene("@ARG@", OpenSceneMode.Single);
  return "aberta " + c.path + " loaded=" + c.isLoaded;
} }
