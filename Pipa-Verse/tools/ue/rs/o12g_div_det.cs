// O12G — SÓ LÊ: caixas de EscadaLaje.006/Corrimao.006 (pai) e do Poste_053 x caixa do corpo dos prédios LP_93 e LP_B58.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  string B(Bounds b) => $"x {b.min.x:F1}..{b.max.x:F1} y {b.min.y:F1}..{b.max.y:F1} z {b.min.z:F1}..{b.max.z:F1}";
  var r = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(c => c.name == "EscadaLaje.006" || c.name == "Corrimao.006" || c.name == "Poste_053" || c.name == "LP_93_mega_moduler_apartment_building" || c.name == "LP_B58_apartamento_residencial")
    .Select(c => $"{c.name} [{(c.transform.parent ? c.transform.parent.name : "-")}] {c.GetType().Name} {B(c.bounds)} rotY {c.transform.eulerAngles.y:F0}");
  var pai = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => t.name == "EscadaLaje.006").Select(t => t.parent).FirstOrDefault();
  var irm = pai == null ? "" : string.Join(",", pai.GetComponentsInChildren<Collider>().Select(c => c.name + ":" + B(c.bounds)));
  return string.Join(" | ", r) + " || pai " + (pai ? pai.name : "-") + ": " + irm;
} }
