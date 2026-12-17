// bounds dos renderizadores dentro do objeto cujo nome contém ARG (mundo) + materiais
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var t = Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(x => x.name.Contains("@ARG@") && x.gameObject.scene.IsValid()); if (!t) return "nao";
  return string.Join(" | ", t.GetComponentsInChildren<Renderer>(true).Select(r => $"{r.name} c={r.bounds.center:F1} s={r.bounds.size:F1} on={r.enabled&&r.gameObject.activeInHierarchy} m={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))}")); } }
