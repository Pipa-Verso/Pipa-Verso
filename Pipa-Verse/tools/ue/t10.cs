var sb = new System.Text.StringBuilder();
var p = new UnityEngine.Vector3(0, 0.02f, 110.4f);
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
  if (r.enabled && r.bounds.Contains(p) && r.bounds.size.x < 500) sb.AppendLine(UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null) + " " + r.bounds.center + " " + r.bounds.size + " mat " + r.sharedMaterial?.name);
foreach (var c in UnityEngine.Physics.OverlapSphere(p, 0.5f)) sb.AppendLine("COL " + c.name + " " + c.bounds.center + " " + c.bounds.size);
return sb.ToString();
