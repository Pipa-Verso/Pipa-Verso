// 18/10/2026 (Eduardo aprovou as impermeáveis e mandou pôr nas lojas): no painel de pipas da Reelo Pipas, 8 das pipas expostas
// passam a ser de plástico liso (fileira de cima: vermelha, azul, amarela, fumê) e de tecido de guarda-chuva (bicolor na de cima;
// vermelha, azul e verde na do meio), nas cores do catálogo. Mesmos lugares já aprovados (afastadas da parede). Fora do Play.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text;
public static class Script {
  static Color H(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (cena.isDirty) return "RECUSADO: a cena já estava suja (mudança de outra sessão?)";
    var g = GameObject.Find("PF_Shop_ReeloPipas"); var gr = g ? g.transform.Find("Pipas_Realistas") : null; if (!gr) return "sem Pipas_Realistas";
    var M = PipaVerse.MaterialPipa.Plastico; var T = PipaVerse.MaterialPipa.Tecido;
    var lista = new (string nome, PipaVerse.MaterialPipa m, string cima, string baixo)[] {
      ("Painel_2_0", M, "CC120F", "CC120F"), ("Painel_2_1", M, "0F40C7", "0F40C7"), ("Painel_2_2", M, "F7C714", "F7C714"), ("Painel_2_3", M, "4D4D52", "4D4D52"),
      ("Painel_2_4", T, "CC120F", "F7C714"), ("Painel_1_2", T, "CC120F", "CC120F"), ("Painel_1_3", T, "0F40C7", "0F40C7"), ("Painel_1_4", T, "1F9438", "1F9438") };
    var sb = new StringBuilder();
    foreach (var (nome, m, cima, baixo) in lista) {
      var t = gr.Find("PipaRealista_" + nome); if (!t) { sb.AppendLine("falta " + nome); continue; }
      var d = t.GetComponent<PipaVerse.PipaDecorativa>(); Undo.RecordObject(d, "pipa impermeável");
      d.material = m; d.cima = H(cima); d.baixo = H(baixo); EditorUtility.SetDirty(d);
      sb.AppendLine($"{nome}: {m} {cima}/{baixo}"); }
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    int n115 = 0; foreach (var l in System.IO.File.ReadLines(cena.path)) if (l.StartsWith("--- !u!115 ")) n115++;
    sb.AppendLine($"cena salva; blocos !u!115 = {n115}");
    return sb.ToString(); } }
