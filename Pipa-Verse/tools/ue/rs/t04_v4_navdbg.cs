using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    foreach (var x in new[] { 22.58f, 37f }) {
      var o = new Vector3(x, 12f, -11.6f);
      sb.AppendLine($"x={x}: raios para baixo: " + string.Join(" | ", Physics.RaycastAll(o, Vector3.down, 15f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance).Select(h => $"{h.point.y:F3} {P(h.collider.transform).Replace("ReeloCityBairros/Bairro_Vila/", "")}[{h.collider.GetType().Name},camada {h.collider.gameObject.layer},trig {h.collider.isTrigger}]")));
      foreach (float y in new[] { 2.5f, 3.0f, 3.1f, 4f, 5.2f }) { bool ok = NavMesh.SamplePosition(new Vector3(x, y, -11.6f), out var h, 0.3f, NavMesh.AllAreas); sb.AppendLine($"   Sample y={y}: {(ok ? h.position.ToString("F3") + " dist " + h.distance.ToString("F3") : "nada")}"); }
    }
    foreach (float z in new[] { -12.2f, -12.0f, -11.9f, -11.8f, -11.6f, -11.4f, -11.25f, -11.1f, -10.9f }) { bool ok = NavMesh.SamplePosition(new Vector3(37f, 3.05f, z), out var h, 0.05f, NavMesh.AllAreas); sb.AppendLine($"   z={z}: {(ok ? "NavMesh em " + h.position.ToString("F3") : "sem")}"); }
    var m = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04/Muro_Canteiro_Fundo"); foreach (var bc in m.GetComponents<BoxCollider>()) sb.AppendLine($"colisor {bc.bounds.min:F3}..{bc.bounds.max:F3} camada {m.layer} static {m.isStatic} ativo {bc.enabled}");
    var surf = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>(); sb.AppendLine($"surface mask={surf.layerMask.value} inclui camada {m.layer}? {((surf.layerMask.value >> m.layer) & 1) == 1}");
    return sb.ToString(); } }
