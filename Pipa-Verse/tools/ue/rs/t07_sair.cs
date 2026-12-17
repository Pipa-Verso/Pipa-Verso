// T7 12/12: fecha o editor (reinício por memória, > 8 GB) só se nenhuma cena estiver suja e fora do Play. Exit direto (o delayCall do o12c não disparou).
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "em Play/compilando: nada feito";
  string s = ""; bool suja = false;
  for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.path + (c.isDirty ? "(SUJA)" : "") + " "; suja |= c.isDirty; }
  if (suja) return "NAO FECHEI, cena suja: " + s;
  EditorApplication.Exit(0); return "fechando: " + s; } }
