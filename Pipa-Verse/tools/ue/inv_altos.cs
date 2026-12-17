var sb = new System.Text.StringBuilder(); int n = 0; var porRaiz = new System.Collections.Generic.Dictionary<string, int>();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.size.y < 4.5f || UnityEngine.Mathf.Max(b.size.x, b.size.z) > 3.0f) continue;
    var t = r.transform; string cam = t.name; while (t.parent != null) { t = t.parent; cam = t.name + "/" + cam; }
    string raiz = cam.Split('/')[0]; porRaiz[raiz] = porRaiz.ContainsKey(raiz) ? porRaiz[raiz] + 1 : 1; n++;
    if (sb.Length < 2500) sb.AppendLine(cam.Length > 90 ? cam.Substring(0, 90) : cam + " | min=" + b.min.ToString("F1") + " size=" + b.size.ToString("F1") + " mat=" + (r.sharedMaterial ? r.sharedMaterial.name : "-"));
}
var s2 = new System.Text.StringBuilder(); foreach (var kv in porRaiz) s2.Append(kv.Key + "=" + kv.Value + " ");
return "altos e finos: " + n + " | por raiz: " + s2 + "\n" + sb.ToString();
