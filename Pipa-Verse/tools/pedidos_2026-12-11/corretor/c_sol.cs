// direção da luz do sol (para onde a luz vai) e yaw/pitch para olhar CONTRA o sol (convenção do c_cam: yaw 0 = -z, 90 = +x)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var l = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(x => x.type == LightType.Directional && x.isActiveAndEnabled).OrderByDescending(x => x.intensity).FirstOrDefault(); if (!l) return "sem sol";
  var d = -l.transform.forward; float yaw = Mathf.Atan2(d.x, -d.z) * Mathf.Rad2Deg; if (yaw < 0) yaw += 360; float pit = Mathf.Asin(d.y);
  return $"{l.name} int={l.intensity:F2} paraSol={d:F2} yaw={yaw:F0} pitch={pit:F2}"; } }
