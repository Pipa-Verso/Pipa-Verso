// pt06 (06/12): fecha o editor na hora (o delayCall do o12c não roda com o editor em segundo plano), só se nenhuma cena estiver suja.
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "NAO FECHEI, cena suja: " + SceneManager.GetSceneAt(i).path;
  EditorApplication.Exit(0); return "saindo"; } }
