// 05/11/2026 agente Z — SÓ LEITURA: lista os Z_Rodape do Predio_137 (caminho, ligado, vértices, caixa, LODGroup).
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_137_pr_dio_para_sketchfab"); var sb = new StringBuilder();
  foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Z_Rodape")) { var t = mr.transform; string c = t.name; while (t.parent && t.parent != go.transform) { t = t.parent; c = t.name + "/" + c; }
    var lg = mr.GetComponentInParent<LODGroup>(); int li = -1; if (lg) { var ls = lg.GetLODs(); for (int i = 0; i < ls.Length; i++) if (ls[i].renderers.Contains(mr)) li = i; }
    sb.AppendLine($"{c} en={mr.enabled} act={mr.gameObject.activeInHierarchy} v={mr.GetComponent<MeshFilter>().sharedMesh.vertexCount} b={mr.bounds.min.ToString("F2")}..{mr.bounds.max.ToString("F2")} lod={li}"); }
  return sb.ToString(); } }
