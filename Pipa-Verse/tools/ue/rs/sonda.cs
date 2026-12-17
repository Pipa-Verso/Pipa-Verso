using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var s = "";
  foreach (var z in new[]{257f,258.5f,259.5f,260.5f,262f,265f,266.5f,267.5f,268.5f,270f}) {
    var hs = Physics.RaycastAll(new Vector3(20, 50, z), Vector3.down, 100f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(4);
    s += z + ": " + string.Join(" ; ", hs.Select(h => $"{h.collider.transform.parent.name}/{h.collider.name} y{h.point.y:F2}")) + "\n";
  }
  return s;
} }
