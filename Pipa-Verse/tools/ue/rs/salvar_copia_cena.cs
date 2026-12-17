// 16/10/2026: grava só uma CÓPIA da cena ativa como está (alterações não salvas de origem desconhecida); a oficial não muda
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var s = EditorSceneManager.GetActiveScene();
  string copia = s.path.Substring(0, s.path.Length - 6) + "_naosalvo_2026-10-16.unity";
  return (EditorSceneManager.SaveScene(s, copia, true) ? "cópia gravada: " : "FALHOU: ") + copia + " · oficial sujo=" + s.isDirty;
} }
