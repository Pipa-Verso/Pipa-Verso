// T04 v3: exploração (só leitura) — canteiros de palmeira da Arena + platibandas da Vila (telhados x 9 e x 18)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    var pais = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo");
    var cants = pais.transform.Cast<Transform>().Where(t => t.name.StartsWith("Canteiro_palma")).ToList();
    sb.AppendLine($"canteiros: {cants.Count}");
    foreach (var c in cants.Take(2)) {
      sb.AppendLine($"{P(c)} pos={c.position:F3} rot={c.eulerAngles:F1} esc={c.lossyScale:F3} comps={string.Join(",", c.GetComponents<Component>().Select(k => k.GetType().Name))} filhos={c.childCount} static={GameObjectUtility.GetStaticEditorFlags(c.gameObject)} layer={c.gameObject.layer}");
      foreach (Transform f in c) sb.AppendLine($"   filho {f.name} pos={f.position:F3} comps={string.Join(",", f.GetComponents<Component>().Select(k => k.GetType().Name))}");
      var mf = c.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { var m = mf.sharedMesh; sb.AppendLine($"   malha {m.name} v={m.vertexCount} sub={m.subMeshCount} path={AssetDatabase.GetAssetPath(m)} mats={string.Join(",", c.GetComponent<Renderer>().sharedMaterials.Select(x => x ? x.name + "@" + AssetDatabase.GetAssetPath(x) : "-"))} b={c.GetComponent<Renderer>().bounds.min:F3}..{c.GetComponent<Renderer>().bounds.max:F3}");
        var v = m.vertices; var M = c.localToWorldMatrix;
        for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); sb.AppendLine($"   sub{s} tris={t.Length / 3}");
          for (int i = 0; i < t.Length && i < 3 * 40; i += 3) { var a = M.MultiplyPoint3x4(v[t[i]]); var b = M.MultiplyPoint3x4(v[t[i + 1]]); var d = M.MultiplyPoint3x4(v[t[i + 2]]); sb.AppendLine($"     {a:F3} {b:F3} {d:F3} n={Vector3.Cross(b - a, d - a).normalized:F2}"); } } }
      // o que há em volta (colisores e renderers num raio de 1,5 m)
      var bb = new Bounds(c.position, Vector3.one * 3);
      foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.bounds.Intersects(bb))) sb.AppendLine($"   perto R {P(r.transform)} {r.bounds.min:F2}..{r.bounds.max:F2}");
      foreach (var k in Physics.OverlapBox(c.position + Vector3.up, new Vector3(1.5f, 1.5f, 1.5f))) sb.AppendLine($"   perto C {P(k.transform)} {k.GetType().Name} {k.bounds.min:F2}..{k.bounds.max:F2}");
      if (Physics.Raycast(c.position + Vector3.up * 5, Vector3.down, out var h, 10)) sb.AppendLine($"   chão no centro: {h.point.y:F3} {P(h.collider.transform)}");
      if (Physics.Raycast(c.position + new Vector3(1.2f, 5, 0), Vector3.down, out var h2, 10)) sb.AppendLine($"   chão fora: {h2.point.y:F3} {P(h2.collider.transform)}");
    }
    // resumo de todos: posição, giro, bounds
    foreach (var c in cants) { var r = c.GetComponent<Renderer>(); sb.AppendLine($"C {c.name} pos={c.position:F3} rot={c.eulerAngles.y:F1} b={(r ? r.bounds.size.ToString("F3") : "-")} filhos={c.childCount}"); }
    // platibandas: telhados embaixo
    foreach (var p in new[] { new Vector3(12, 20, 34), new Vector3(22, 20, 34), new Vector3(9.5f, 20, 34), new Vector3(18.5f, 20, 34), new Vector3(8.5f, 20, 34), new Vector3(17.5f, 20, 34), new Vector3(12, 20, 27.2f), new Vector3(12, 20, 40.8f), new Vector3(22, 20, 27.2f) }) {
      var hs = Physics.RaycastAll(p, Vector3.down, 25).OrderBy(h => h.distance).Take(3); sb.AppendLine($"raio ↓ {p}: " + string.Join(" | ", hs.Select(h => $"{h.point.y:F3} {P(h.collider.transform)}"))); }
    var caixa = new Bounds(new Vector3(17.5f, 10, 34), new Vector3(20, 6, 18));
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.bounds.Intersects(caixa) && r.bounds.max.y > 8.3f)) sb.AppendLine($"telhado R {P(r.transform)} {r.bounds.min:F2}..{r.bounds.max:F2} col={(r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")}");
    // escadas que chegam aos telhados
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.ToLower().Contains("escada") && Vector3.Distance(new Vector3(t.position.x, 0, t.position.z), new Vector3(17, 0, 34)) < 20)) sb.AppendLine($"escada {P(t)} {t.position:F2}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/exp3.txt", sb.ToString());
    return "ok";
  }
}
