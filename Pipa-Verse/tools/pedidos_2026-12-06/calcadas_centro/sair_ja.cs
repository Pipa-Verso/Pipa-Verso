// 06/12 calçadas centro: fecha o editor JÁ (sem delayCall), só se nenhuma cena estiver suja e fora do Play.
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "NAO FECHEI, cena suja: " + SceneManager.GetSceneAt(i).path;
  EditorApplication.Exit(0); return "saindo"; } }
