using UnityEngine; using System.Linq;
// 29/10 T31: SÓ LEITURA — colisores que contêm/encostam em pontos (raio 0,3 m) e raio horizontal de dentro do lote do 23
public static class Script { static string C(Transform t) { var s = t.name; for (int k = 0; k < 2 && t.parent; k++) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() { var r = "";
  foreach (var p in new[] { new Vector3(499.4f, 5, 284f), new Vector3(499.4f, 5, 287.5f), new Vector3(499.4f, 15, 284f) })
    r += p + ": " + string.Join(", ", Physics.OverlapSphere(p, 0.3f).Select(c => C(c.transform)).Take(5)) + " ; ";
  foreach (var h in Physics.RaycastAll(new Vector3(499.4f, 5, 300f), Vector3.back, 30).OrderBy(h => h.distance)) r += $" hit z={h.point.z:F2} {C(h.collider.transform)};";
  return r; } }
