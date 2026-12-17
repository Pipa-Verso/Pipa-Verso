using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += $"{c.name}(carregada={c.isLoaded} suja={c.isDirty}) "; }
  return $"play={EditorApplication.isPlaying} modoCidade={PipaVerse.EditorTools.Cidade.PlayCidade.Atual} cenas: {s}"; } }
