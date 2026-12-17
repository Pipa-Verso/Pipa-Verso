// 26/11/2026 lote: recarrega a ReeloCity do DISCO (descarta mudança não salva que o editor marcou sozinho ao abrir — tudo do
// lote já foi gravado no disco pelos aplicadores) e regera os derivados da cidade inteira (mesmo que o12f_gerar_cidade.cs).
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    var c = EditorSceneManager.GetActiveScene();
    string antes = c.path + " sujo=" + c.isDirty;
    EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
    return antes + " | recarregada | " + PipaVerse.EditorTools.Cidade.GeradorCidade.Gerar(null, false);
  }
}
