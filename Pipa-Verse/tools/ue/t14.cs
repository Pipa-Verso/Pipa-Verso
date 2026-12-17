var sb = new System.Text.StringBuilder();
var caixa = new UnityEngine.Bounds(new UnityEngine.Vector3(0, 0.2f, 110.5f), new UnityEngine.Vector3(10, 0.6f, 4f));
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None))
  if (r.enabled && r.gameObject.activeInHierarchy && r.bounds.Intersects(caixa) && !r.name.StartsWith("grama")) sb.AppendLine(UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null) + " " + r.bounds.center + " " + r.bounds.size + " sombra=" + r.shadowCastingMode + " mat " + r.sharedMaterial?.name);
return sb.ToString();
