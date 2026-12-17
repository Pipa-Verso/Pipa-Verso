// [18/10/2026] Casas novas — em Play: "@ARG@" = 1 força a versão de longe (LOD1) nas casas da Praça, -1 solta (volta ao normal).
// Também lista os renderers de longe de uma casa (malha, materiais, caixa) para achar as faixas coloridas vistas do alto.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  int n = int.Parse("@ARG@");
  var raiz = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Praca");
  int k = 0; foreach (Transform t in raiz) { var l = t.GetComponent<LODGroup>(); if (l) { l.ForceLOD(n); k++; } }
  var c = raiz.Cast<Transform>().Where(x => x.name.Contains("Praca_Casa1")).Skip(20).First();
  var sb = new StringBuilder($"ForceLOD({n}) em {k} casas; {c.name} pos={c.position}\n");
  foreach (var r in c.Find("Longe").GetComponentsInChildren<MeshRenderer>(true)) {
    var mf = r.GetComponent<MeshFilter>();
    sb.Append($"LONGE {r.name} tam={r.bounds.size} desloc={(r.bounds.center - c.position)} mats={string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "-"))} malha={(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")} batch={r.isPartOfStaticBatch}\n");
  }
  return sb.ToString(); } }
