var sb = new System.Text.StringBuilder();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("ColisaoCamera").transform) sb.Append(t.name.Replace("cam_","") + " | ");
var n = 0; int parapeito = 0, total = 0;
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("Colisao").transform) {
  var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue; var bb = b.bounds;
  if (bb.size.y < 2.5f || bb.size.y > 14 || System.Math.Min(bb.size.x, bb.size.z) < 3.5f || System.Math.Max(bb.size.x, bb.size.z) > 20) continue;
  total++;
}
sb.AppendLine(); sb.AppendLine("predios candidatos " + total);
return sb.ToString();
