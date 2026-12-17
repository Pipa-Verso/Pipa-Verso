// 05/11/2026 agente Z — religa (enabled=true) todos os Z_Rodape do Predio_137 (o modo testar desliga os antigos). Não salva.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_137_pr_dio_para_sketchfab"); int n = 0;
  foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Z_Rodape")) { mr.enabled = true; n++; } return "religados " + n; } }
