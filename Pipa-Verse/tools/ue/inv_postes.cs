var sb = new System.Text.StringBuilder(); int n = 0;
foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None)) {
    var nm = t.name.ToLowerInvariant();
    if (nm.Contains("poste") || nm.Contains("lamp") || nm.Contains("lumin") || nm.Contains("ilumin") || nm.Contains("pole")) {
        n++; if (sb.Length < 1500) { string cam = t.name; var p = t.parent; while (p != null) { cam = p.name + "/" + cam; p = p.parent; } sb.AppendLine(cam + " pos=" + t.position.ToString("F1") + " filhos=" + t.childCount + " mf=" + (t.GetComponent<UnityEngine.MeshFilter>() != null)); }
    }
}
return "total=" + n + "\n" + sb.ToString();
