// [20/10/2026] T1 — calçada emendada (só leitura). Varre todo renderer ativo com material de chão/calçada; rasteriza os triângulos
// horizontais numa grade de 0,5 m e acha células onde DUAS superfícies de materiais diferentes ficam a < 12 cm de altura uma da outra
// (sobreposição/z-fight) ou o mesmo objeto troca de material (divisão por bairro). Grava tools/agentes_20-10/T1_calcada/diag.tsv
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var I = System.Globalization.CultureInfo.InvariantCulture;
  var rx = new Regex("calc|cal[cç]ada|grama|terra|campao|piso|lajot|ladrilh|pedra|concret|chao|passeio|Rua_Calcada|mosaico", RegexOptions.IgnoreCase);
  var rends = new List<(Renderer r, string cam)>(); var objs = new List<string>(); var mats = new List<string>();
  // célula -> lista de (obj, mat, y)
  var grade = new Dictionary<long, List<(short o, short m, float y)>>(); const float G = 0.5f;
  var inv = new System.Text.StringBuilder(); int nr = 0, pul = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
    var sm = r.sharedMaterials; if (!sm.Any(m => m && rx.IsMatch(m.name))) continue;
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var mesh = mf.sharedMesh;
    string cam = r.name; for (var p = r.transform.parent; p; p = p.parent) cam = p.name + "/" + cam;
    if (!mesh.isReadable || mesh.name.StartsWith("Combined Mesh")) { pul++; inv.Append("PULADO\t" + cam + "\t" + mesh.name + "\n"); continue; }
    short oi = (short)objs.Count; objs.Add(cam); nr++;
    var V = mesh.vertices; var M = r.transform.localToWorldMatrix;
    for (int s = 0; s < mesh.subMeshCount && s < sm.Length; s++) {
      if (!sm[s]) continue; string mn = sm[s].name; if (!rx.IsMatch(mn)) continue;
      int mi = mats.IndexOf(mn); if (mi < 0) { mi = mats.Count; mats.Add(mn); }
      var tr = mesh.GetTriangles(s);
      for (int i = 0; i < tr.Length; i += 3) {
        var a = M.MultiplyPoint3x4(V[tr[i]]); var b = M.MultiplyPoint3x4(V[tr[i + 1]]); var c = M.MultiplyPoint3x4(V[tr[i + 2]]);
        var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize(); if (n.y < 0.85f) continue; // só face de cima
        int x0 = Mathf.CeilToInt(Mathf.Min(a.x, b.x, c.x) / G), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / G);
        int z0 = Mathf.CeilToInt(Mathf.Min(a.z, b.z, c.z) / G), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / G);
        float den = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z); if (Mathf.Abs(den) < 1e-9f) continue;
        for (int gx = x0; gx <= x1; gx++) for (int gz = z0; gz <= z1; gz++) {
          float px = gx * G, pz = gz * G;
          float u = ((px - a.x) * (c.z - a.z) - (c.x - a.x) * (pz - a.z)) / den, w = ((b.x - a.x) * (pz - a.z) - (px - a.x) * (b.z - a.z)) / den;
          if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) continue;
          float y = a.y + u * (b.y - a.y) + w * (c.y - a.y); long k = ((long)(gx + 100000) << 20) | (long)(gz + 100000 & 0xFFFFF);
          k = (long)(gx + 100000) * 1000000L + (gz + 100000);
          if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<(short, short, float)>(2); l.Add((oi, (short)mi, y));
        } } } }
  var dirB = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T1_calcada/"; System.IO.Directory.CreateDirectory(dirB);
  using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(dirB + "celulas.bin"))) { foreach (var kv in grade) { int gx = (int)(kv.Key / 1000000L - 100000), gz = (int)(kv.Key % 1000000L - 100000);
      foreach (var e in kv.Value) { bw.Write(gx); bw.Write(gz); bw.Write(e.o); bw.Write(e.m); bw.Write(e.y); } } }
  System.IO.File.WriteAllText(dirB + "mats.txt", string.Join("\n", mats));
  // conflitos: par (objA|matA , objB|matB) com |dy| < 0,12 e material diferente
  var conf = new Dictionary<string, (int n, float sx, float sz, float sy, float dy)>();
  foreach (var kv in grade) { var l = kv.Value; if (l.Count < 2) continue;
    float px = (kv.Key / 1000000L - 100000) * G, pz = (kv.Key % 1000000L - 100000) * G;
    for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++) {
      if (l[i].m == l[j].m) continue; float dy = Mathf.Abs(l[i].y - l[j].y); if (dy > 0.12f) continue;
      var A = objs[l[i].o] + "|" + mats[l[i].m]; var B = objs[l[j].o] + "|" + mats[l[j].m]; if (string.CompareOrdinal(A, B) > 0) { var t = A; A = B; B = t; }
      var key = A + "\t" + B; if (conf.TryGetValue(key, out var q)) conf[key] = (q.n + 1, q.sx, q.sz, q.sy, Mathf.Max(q.dy, dy)); else conf[key] = (1, px, pz, l[i].y, dy);
    } }
  var sb = new System.Text.StringBuilder("n_celulas\tA\tB\tx\ty\tz\tdy_max\n");
  foreach (var kv in conf.OrderByDescending(k => k.Value.n)) sb.Append($"{kv.Value.n}\t{kv.Key}\t{kv.Value.sx.ToString("F1", I)}\t{kv.Value.sy.ToString("F2", I)}\t{kv.Value.sz.ToString("F1", I)}\t{kv.Value.dy.ToString("F3", I)}\n");
  var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T1_calcada/"; System.IO.Directory.CreateDirectory(dir);
  System.IO.File.WriteAllText(dir + "diag.tsv", sb.ToString()); System.IO.File.WriteAllText(dir + "diag_objs.tsv", string.Join("\n", objs) + "\n" + inv);
  return $"renderers {nr}, pulados {pul}, materiais {mats.Count}, celulas {grade.Count}, pares em conflito {conf.Count}";
} }
