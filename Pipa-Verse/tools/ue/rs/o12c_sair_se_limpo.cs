// O12C 15/11: fecha o editor só se nenhuma cena estiver suja (para reiniciar por memória)
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  string s = ""; bool suja = false;
  for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.path + (c.isDirty ? "(SUJA)" : "") + " "; suja |= c.isDirty; }
  if (suja) return "NAO FECHEI, cena suja: " + s;
  EditorApplication.delayCall += () => EditorApplication.Exit(0); return "fechando: " + s; } }
