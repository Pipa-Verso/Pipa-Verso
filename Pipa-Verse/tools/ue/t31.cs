var sb = new System.Text.StringBuilder(); int livres = 0, total = 0; var mot = new System.Collections.Generic.Dictionary<string,int>();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Colisao").transform) {
  var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue; var s = UnityEngine.Vector3.Scale(b.size, t.lossyScale);
  if (s.y < 2.5f || s.y > 14f || System.Math.Min(s.x, s.z) < 3.5f || System.Math.Max(s.x, s.z) > 20f) continue;
  var c = t.TransformPoint(b.center); float baseY = c.y - s.y/2;
  foreach (var fo in new[]{ t.right, -t.right, t.forward, -t.forward }) {
    total++;
    float meia = System.Math.Abs(UnityEngine.Vector3.Dot(fo, t.right)) > 0.5f ? s.x/2 : s.z/2; float meiaL = System.Math.Abs(UnityEngine.Vector3.Dot(fo, t.right)) > 0.5f ? s.z/2 : s.x/2;
    var centro = new UnityEngine.Vector3(c.x, baseY + 1.2f, c.z) + fo * (meia + 0.02f + 0.45f);
    var cols = UnityEngine.Physics.OverlapBox(centro, new UnityEngine.Vector3(0.44f, 1.1f, meiaL - 0.3f), UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, fo)), ~0, UnityEngine.QueryTriggerInteraction.Ignore);
    string pior = null;
    foreach (var col in cols) { if (col == b || col.name == "Cuboid_0" || col.transform.root.name == "Vasos" || col.transform.root.name == "ChaoIrregular") continue;
      var n = col.name; if (col.gameObject.layer == 12 && (n.Contains("reboco") || n.Contains("tijolo"))) continue;
      pior = n.StartsWith("Cuboid") ? "vizinho" : (n.IndexOf("tri_") >= 0 ? n.Substring(n.IndexOf("tri_"), 14) : n); if (pior == "vizinho") break; }
    if (pior == null) livres++; else mot[pior] = mot.TryGetValue(pior, out var v) ? v + 1 : 1;
  }
}
sb.AppendLine("faces " + total + " livres " + livres);
foreach (var kv in mot) sb.AppendLine(kv.Value + " " + kv.Key);
return sb.ToString();
