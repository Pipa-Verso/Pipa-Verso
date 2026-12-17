// 18/10/2026 (Eduardo escolheu): diminui SÓ a luz da Reelo Pipas que estoura a amarela de plástico (Painel_2_2) e a vermelha de
// tecido abaixo (Painel_1_2): a luz pontual/spot mais forte sobre esse ponto (intensidade ÷ distância²) cai para FATOR e o alcance
// encolhe um pouco, para o resto da loja não escurecer. Fora do Play; recusa cena suja; salva e confere !u!115.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text;
public static class Script {
  const float FATOR = 0.65f, ALCANCE = 1f;   // 1,6 -> 1,04: tira o estouro sem escurecer a loja (a Luz_1 fica igual)
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (cena.isDirty) return "RECUSADO: a cena já estava suja";
    var alvo = new Vector3(29.72f, 2.08f, 53.08f);
    var l = Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
      .Where(x => x.isActiveAndEnabled && x.type != LightType.Directional && (x.transform.position - alvo).magnitude < x.range)
      .OrderByDescending(x => x.intensity / Mathf.Max(0.05f, (x.transform.position - alvo).sqrMagnitude)).FirstOrDefault();
    if (!l) return "nenhuma luz local alcança o painel";
    var sb = new StringBuilder($"{l.name} pos={l.transform.position.ToString("F2")} int {l.intensity:F2} -> ");
    Undo.RecordObject(l, "luz do painel"); l.intensity *= FATOR; l.range *= ALCANCE; EditorUtility.SetDirty(l);
    sb.AppendLine($"{l.intensity:F2}, alcance -> {l.range:F1}");
    EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    int n = 0; foreach (var s in System.IO.File.ReadLines(cena.path)) if (s.StartsWith("--- !u!115 ")) n++;
    sb.AppendLine($"cena salva; !u!115 = {n}"); return sb.ToString(); } }
