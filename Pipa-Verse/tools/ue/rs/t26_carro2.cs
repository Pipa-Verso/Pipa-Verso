// T26 (23/11): o que é o "kiri86" (carro parado?) perto de (20.14,0.29,69.53): colisor, Rigidbody, caixa desenhada
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    var p = new Vector3(20.14f, 0.29f, 69.53f); var sb = new System.Text.StringBuilder();
    foreach (var c in Physics.OverlapSphere(p, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
      sb.Append($"{c.transform.root.name}/{c.transform.parent?.name}/{c.name} {c.GetType().Name} rb={(c.attachedRigidbody != null)} caixa={c.bounds.min}-{c.bounds.max} | ");
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.Contains("kiri86") && r.bounds.SqrDistance(p) < 9f).Take(3))
      sb.Append($"REN {r.transform.root.name}/{r.transform.parent?.parent?.name}/{r.transform.parent?.name}/{r.name} caixa={r.bounds.min}-{r.bounds.max} col no pai={(r.GetComponentInParent<Collider>() != null ? r.GetComponentInParent<Collider>().name : "-")} rb={(r.GetComponentInParent<Rigidbody>() != null)} | ");
    return sb.ToString();
  }
}
