// 18/11/2026 (T6): fora do Play, abre a cena da Abertura (menu) para o Play começar pelo menu, como o jogo
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  var a = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if (a.path.EndsWith("Abertura.unity")) return "já na Abertura";
  if (a.isDirty) return "ERRO: cena ativa suja (" + a.path + "), não troco";
  EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single); return "aberta a Abertura (antes: " + a.path + ")"; } }
