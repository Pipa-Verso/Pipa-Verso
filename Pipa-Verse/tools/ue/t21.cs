var sb = new System.Text.StringBuilder();
foreach (var d in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
  sb.AppendLine("DECAL " + UnityEditor.AnimationUtility.CalculateTransformPath(d.transform, null) + " " + d.transform.position + " size " + d.size + " ativo " + d.isActiveAndEnabled);
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) {
  var b = r.bounds; if (b.min.z < 111.5f && b.max.z > 109 && b.min.y < 0.3f && b.max.y > -0.2f && b.size.x < 850 && !r.name.StartsWith("grama")) sb.AppendLine("R " + UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null) + " " + b.center + " " + b.size + " en=" + r.enabled + " act=" + r.gameObject.activeInHierarchy + " " + r.GetType().Name);
}
return sb.Length == 0 ? "nada" : sb.ToString();
