using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder(); var bf = BindingFlags.NonPublic | BindingFlags.Instance;
  foreach (var n in new[] { "Trafego_Kia_01", "Trafego_Chevette_00", "Trafego_Fusca_02", "Trafego_Onibus_08" }) { var go = GameObject.Find("TrafegoCidade/" + n); if (!go) continue; var m = go.GetComponent<PipaVerse.Motorista>();
    float ar = (float)typeof(PipaVerse.Motorista).GetField("alturaRoda", bf).GetValue(m);
    sb.Append($"{n}: raizY {go.transform.position.y:F3} alturaRoda {ar:F3} | ");
    foreach (var r in go.GetComponentsInChildren<Renderer>().Where(r => r.name.ToLower().Contains("roda")).Take(2)) { var c = r.bounds.center;
      var hs = Physics.RaycastAll(c + Vector3.up * 0.8f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(go.transform)).OrderBy(h => h.distance).Take(3);
      sb.Append($"   {r.name} min {r.bounds.min.y:F3} centro {c.y:F3} tam {r.bounds.size.y:F3} chão: {string.Join(", ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F3")))} | "); } }
  return sb.ToString(); } }
