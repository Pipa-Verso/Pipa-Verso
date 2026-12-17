var sb = new System.Text.StringBuilder();
foreach (var n in new[]{"Escada_1461","Escada_1467","Escada_1480","Escada_1543"}) {
  var g = UnityEngine.GameObject.Find(n); if (g == null) { sb.AppendLine(n+" null"); continue; }
  var b = g.GetComponent<UnityEngine.Renderer>().bounds; sb.AppendLine(n + " " + b.center + " " + b.size);
  var d = new UnityEngine.Vector3(b.size.x + 3f, 2.2f, b.size.z + 3f);
  sb.AppendLine(Foto(n + "_a", b.center + d, b.center));
  sb.AppendLine(Foto(n + "_b", b.center + new UnityEngine.Vector3(-d.x, 1.2f, d.z * 0.3f), b.center));
}
return sb.ToString();
