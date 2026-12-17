// [18/10/2026] só lê: caixas de perto x longe ("Longe") de uma casa Praca_Casa1, por renderer, para achar as faixas vistas do alto
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var raiz = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/Praca");
  var t = raiz.Cast<Transform>().First(x => x.name.Contains("Praca_Casa1"));
  var sb = new StringBuilder(t.name + " pos=" + t.position + " rot=" + t.eulerAngles.y + "\n");
  foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) {
    var mf = r.GetComponent<MeshFilter>();
    sb.Append($"{(r.transform.IsChildOf(t.Find("Longe")) ? "LONGE" : "perto")} {r.name} tam={r.bounds.size} centro-casa={(r.bounds.center - t.position)} mats={string.Join("|", r.sharedMaterials.Select(m => m ? m.name : "-"))} malha={(mf && mf.sharedMesh ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount : "-")}\n");
  }
  var lod = t.GetComponent<LODGroup>(); sb.Append("lods=" + string.Join(";", lod.GetLODs().Select(l => l.screenRelativeTransitionHeight + ":" + l.renderers.Length)));
  return sb.ToString(); } }
