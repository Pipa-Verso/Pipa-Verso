// fios da rede 0812 (rede_unity.json) que atravessam algum colisor que não seja chão/poste: lista (só mede)
using UnityEngine; using System.Linq; using System.Text; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() { Physics.SyncTransforms();
  var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/energia/rede_0812/unity/rede_unity.json")); var sb = new StringBuilder(); int i = 0, n = 0;
  foreach (var f in J["fios"]) { var p = f["pts"].Select(q => new Vector3((float)q[0], (float)q[1], (float)q[2])).ToList();
    for (int k = 2; k < p.Count - 2; k++) { var hs = Physics.RaycastAll(p[k], p[k + 1] - p[k], Vector3.Distance(p[k], p[k + 1]), ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.name.StartsWith("RE0812") && h.collider.attachedRigidbody == null).ToArray();
      if (hs.Length > 0) { n++; sb.Append($"fio {i:000} em {p[k]:F1} bate {hs[0].collider.name}; "); break; } }
    i++; }
  return $"fios batendo {n}: " + sb; } }
