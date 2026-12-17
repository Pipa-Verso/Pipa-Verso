// 16/10/2026: antes de reiniciar o Unity — grava uma CÓPIA da cena com as alterações não salvas (origem desconhecida) e reabre a
// ReeloCity do disco (descarta só na memória; a cena oficial não muda). Fora do Play.
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var s = EditorSceneManager.GetActiveScene(); string orig = s.path;
  string dir = orig.Substring(0, orig.LastIndexOf((char)47));
  string copia = dir + "/" + s.name + "_naosalvo_2026-10-16.unity";
  bool ok = EditorSceneManager.SaveScene(s, copia, true);
  if (!ok) return "FALHOU ao gravar a cópia: nada descartado";
  EditorSceneManager.OpenScene(orig, OpenSceneMode.Single);
  var s2 = EditorSceneManager.GetActiveScene();
  return $"cópia={copia} · reaberta={s2.path} sujo={s2.isDirty}";
} }
