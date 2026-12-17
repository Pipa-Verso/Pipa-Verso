// t34 (12/11/2026): SÓ LEITURA. Abre ReeloCity aditiva (se preciso), mede cada tufo do G1 por raio, agrupa os flutuantes
// e, para os maiores grupos, lista e exporta (OBJ, mundo) as malhas em volta. Fecha a cena sem gravar.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t34_solo/medir/";
  static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    Directory.CreateDirectory(P);
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
    var res = new StringBuilder();
    try {
      Physics.SyncTransforms();
      var b = File.ReadAllBytes("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes");
      int n = System.BitConverter.ToInt32(b, 0); var tsv = new StringBuilder(); var flut = new List<Vector3>();
      int nFl = 0, nNada = 0, nAlto = 0;
      for (int i = 0; i < n; i++) { int o = 4 + i * 21;
        float x = System.BitConverter.ToSingle(b, o), y = System.BitConverter.ToSingle(b, o + 4), z = System.BitConverter.ToSingle(b, o + 8);
        var hs = Physics.RaycastAll(new Vector3(x, y + 0.6f, z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore);
        float best = 99; string nome = "-"; float acima = 99;
        foreach (var h in hs) { float d = y - h.point.y; if (d > -0.6f && d < best) { best = d; nome = Cam(h.collider.transform); } }
        if (best < -0.03f) nAlto++;
        tsv.Append($"{i}\t{x:F3}\t{y:F3}\t{z:F3}\t{b[o+20]}\t{best:F3}\t{nome}\n");
        if (best > 0.06f) { nFl++; if (best > 90) nNada++; flut.Add(new Vector3(x, y, z)); } }
      File.WriteAllText(P + "tufos.tsv", tsv.ToString());
      // grupos por grade de 3 m (vizinhança 8)
      var cel = new Dictionary<Vector2Int, List<Vector3>>();
      foreach (var p in flut) { var k = new Vector2Int(Mathf.FloorToInt(p.x / 3), Mathf.FloorToInt(p.z / 3)); if (!cel.TryGetValue(k, out var l)) cel[k] = l = new List<Vector3>(); l.Add(p); }
      var vis = new HashSet<Vector2Int>(); var grupos = new List<List<Vector3>>();
      foreach (var k0 in cel.Keys) { if (vis.Contains(k0)) continue; var g = new List<Vector3>(); var f = new Queue<Vector2Int>(); f.Enqueue(k0); vis.Add(k0);
        while (f.Count > 0) { var k = f.Dequeue(); g.AddRange(cel[k]); for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { var v = new Vector2Int(k.x + dx, k.y + dz); if (cel.ContainsKey(v) && vis.Add(v)) f.Enqueue(v); } }
        grupos.Add(g); }
      grupos = grupos.OrderByDescending(g => g.Count).ToList();
      res.Append($"n={n} flutuando(>6cm)={nFl} semChao4m={nNada} enterrados(<-3cm)={nAlto} grupos={grupos.Count}\n");
      var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
      int gi = 0;
      foreach (var g in grupos) {
        var bb = new Bounds(g[0], Vector3.zero); foreach (var p in g) bb.Encapsulate(p);
        res.Append($"G{gi} n={g.Count} min={bb.min.x:F1},{bb.min.y:F1},{bb.min.z:F1} max={bb.max.x:F1},{bb.max.y:F1},{bb.max.z:F1}\n");
        if (gi < 12 && g.Count >= 3) {
          var cx = new Bounds(bb.center, bb.size + new Vector3(16, 30, 16));
          var obj = new StringBuilder(); var lst = new StringBuilder(); int vbase = 1;
          foreach (var r in rends) { if (!r.bounds.Intersects(cx)) continue; var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) { lst.Append("(ilegivel) "); }
            lst.Append($"{Cam(r.transform)} | {string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name))} | {r.bounds.min} {r.bounds.max} | col={(r.GetComponent<Collider>() ? r.GetComponent<Collider>().GetType().Name : "-")}\n");
            if (!mf || !mf.sharedMesh || r.bounds.size.magnitude > 2000) continue;
            var m = mf.sharedMesh; var vs = m.vertices; var M = r.transform.localToWorldMatrix; var tr = m.triangles;
            var mapa = new Dictionary<int, int>(); var faces = new StringBuilder();
            for (int t = 0; t < tr.Length; t += 3) { var a = M.MultiplyPoint3x4(vs[tr[t]]); var c2 = M.MultiplyPoint3x4(vs[tr[t+1]]); var d = M.MultiplyPoint3x4(vs[tr[t+2]]);
              var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(c2); tb.Encapsulate(d); if (!tb.Intersects(cx)) continue;
              faces.Append("f"); foreach (var ix in new[] { tr[t], tr[t+1], tr[t+2] }) { if (!mapa.TryGetValue(ix, out var nv)) { var w = M.MultiplyPoint3x4(vs[ix]); obj.Append($"v {w.x:F3} {w.y:F3} {w.z:F3}\n"); nv = vbase++; mapa[ix] = nv; } faces.Append(" " + nv); } faces.Append("\n"); }
            if (faces.Length > 0) { obj.Append("o " + Cam(r.transform).Replace(' ', '_') + "\n"); obj.Append(faces); } }
          File.WriteAllText(P + $"G{gi}.obj", obj.ToString()); File.WriteAllText(P + $"G{gi}_objetos.txt", lst.ToString()); }
        gi++; if (gi > 60) break; }
    } finally { if (abri) EditorSceneManager.CloseScene(cena, true); }
    File.WriteAllText(P + "resumo.txt", res.ToString());
    return res.ToString().Substring(0, Mathf.Min(3000, res.Length)).Replace("\n", " | ");
  } }
