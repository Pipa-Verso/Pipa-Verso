// OO: fecha o editor SEM salvar (descarta cena suja)
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  string s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.name + (c.isDirty ? "(suja)" : "") + " "; }
  EditorApplication.delayCall += () => EditorApplication.Exit(0); return "saindo sem salvar: " + s; } }
