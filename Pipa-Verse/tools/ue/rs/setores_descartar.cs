// 04/11/2026: descarta o protótipo dos setores — reabre a ReeloCity do disco SEM salvar (fora do Play)
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: saia do Play";
  EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
  return "cena reaberta do disco (protótipo descartado), suja=" + EditorSceneManager.GetActiveScene().isDirty;
} }
