// 18/10/2026: grava uma CÓPIA da cena aberta (suja) fora de Assets (Temp/) para comparar com a ReeloCity.unity do disco
// antes de salvar. Não salva a cena de verdade. Fora do Play.
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não mexo";
  var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var dest = "Temp/ReeloCity_copia_suja.unity";
  bool ok = EditorSceneManager.SaveScene(cena, dest, true);
  return $"suja={cena.isDirty} copia={ok} -> {System.IO.Path.GetFullPath(dest)}"; } }
