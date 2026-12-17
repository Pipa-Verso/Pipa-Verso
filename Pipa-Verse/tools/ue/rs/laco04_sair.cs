// 04/12/2026: fecha o editor já (reinício por memória), só fora do Play e com cena limpa
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada";
  for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "cena suja: nada";
  EditorApplication.Exit(0); return "saindo"; } }
