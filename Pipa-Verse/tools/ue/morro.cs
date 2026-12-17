var sb = new System.Text.StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
foreach (var raiz in new[] { "ReeloCity", "ModelosCenario", "Vasos", "ChaoIrregular", "Moradores" })
{
    var g = UnityEngine.GameObject.Find(raiz); if (g == null) continue;
    int nAlto = 0; float zmin = 999, zmax = -999, xmin = 999, xmax = -999; var nomes = new System.Collections.Generic.Dictionary<string, int>();
    foreach (UnityEngine.Transform c in g.transform)
    {
        var rs = c.GetComponentsInChildren<UnityEngine.Renderer>(true); if (rs.Length == 0) continue;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.min.y > 16f) { nAlto++; zmin = UnityEngine.Mathf.Min(zmin, b.min.z); zmax = UnityEngine.Mathf.Max(zmax, b.max.z); xmin = UnityEngine.Mathf.Min(xmin, b.min.x); xmax = UnityEngine.Mathf.Max(xmax, b.max.x);
            string pref = System.Text.RegularExpressions.Regex.Replace(c.name, @"[_\d]+$", ""); nomes[pref] = (nomes.TryGetValue(pref, out var v) ? v : 0) + 1; }
    }
    sb.Append(raiz + ": filhos acima de 16 m = " + nAlto + string.Format(ci, " x[{0:F0},{1:F0}] z[{2:F0},{3:F0}] ", xmin, xmax, zmin, zmax));
    foreach (var kv in nomes) sb.Append(kv.Key + "x" + kv.Value + " ");
    sb.Append(" || ");
}
return sb.ToString();
