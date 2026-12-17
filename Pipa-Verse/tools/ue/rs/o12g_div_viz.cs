// O12G — SÓ LÊ: posição dos postes da rede em volta do 93_mega e caixas dos prédios/pista perto.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
  var ids = new[] { "0563", "0564", "0565", "0566", "0576", "0577", "0578", "0591", "0592", "0452", "0480", "0479", "0481" };
  var ps = rede.GetComponentsInChildren<Transform>(true).Where(t => ids.Any(i => t.name == "Poste_RE_" + i)).Select(t => $"{t.name} {t.position.x:F1},{t.position.z:F1}");
  var cx = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.name.StartsWith("LP_") && (b.bounds.center - new Vector3(415, 0, 362)).magnitude < 60).Select(b => $"{b.name} x {b.bounds.min.x:F1}..{b.bounds.max.x:F1} z {b.bounds.min.z:F1}..{b.bounds.max.z:F1} h {b.bounds.max.y:F1}");
  var fios = rede.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.Contains("0565") || m.name.Contains("0576") || m.name.Contains("0480")).Select(m => $"{m.name} y {m.GetComponent<MeshRenderer>().bounds.min.y:F1}..{m.GetComponent<MeshRenderer>().bounds.max.y:F1}");
  return string.Join(" | ", ps) + " || " + string.Join(" | ", cx) + " || " + string.Join(" | ", fios);
} }
