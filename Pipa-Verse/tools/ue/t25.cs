var sb = new System.Text.StringBuilder(); sb.Append("[");
var chao = UnityEngine.GameObject.Find("ChaoIrregular").transform; int n = 0;
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) {
  if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
  if (r.transform.IsChildOf(chao) || r.name == "Panorama" || r is UnityEngine.ParticleSystemRenderer) continue;
  var p = UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null);
  if (p.StartsWith("Jogador") || p.StartsWith("Moradores") || p.StartsWith("CameraPrincipal")) continue;
  var b = r.bounds; if (b.size.x > 300 || b.size.z > 300) { continue; }
  sb.Append(n++ > 0 ? "," : "").Append("[").Append(b.min.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(b.min.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(b.min.z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(b.max.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(b.max.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(",").Append(b.max.z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(",\"").Append(p.Replace("\"","")).Append("\"]");
}
sb.Append("]");
System.IO.File.WriteAllText("C:/Users/BREDA/Documents/Pipa Verse/tools/cena_objetos.json", sb.ToString());
return "objetos " + n;
