// coordenador 02/12: recarrega a ReeloCity do disco (descarta sobra não salva de prints; todos os itens já gravados) e regera os derivados.
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
  var cena = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene(cena, UnityEditor.SceneManagement.OpenSceneMode.Single);
  var suja = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty;
  return "recarregada suja=" + suja + " | " + PipaVerse.EditorTools.Cidade.GeradorCidade.Gerar(null, false); } }
