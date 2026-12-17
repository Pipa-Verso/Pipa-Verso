// [20/10/2026] T6 — só leitura: para cada Renderer da Laje Nova (Bairro_LajeNova + CasasNovas/LajeNova*, malha única por nome)
// separa a malha em ilhas (triângulos ligados por vértice na mesma posição) e grava cada ilha pequena (< 4 m de maior lado)
// em mundo: objeto, nº tris, centro, tamanho, material. Saída: tools/agentes_20-10/T6_laje_lixo/ilhas.tsv
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static int Achar(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder(); int n = 0, nr = 0;
    var raiz = GameObject.Find("ReeloCityBairros").transform;
    var alvos = new List<Renderer>();
    alvos.AddRange(raiz.Find("Bairro_LajeNova").GetComponentsInChildren<MeshRenderer>());
    var vistos = new HashSet<Mesh>();
    foreach (var g in new[] { "CasasNovas/LajeNova", "CasasNovas/LajeNova_mais" }) foreach (var r in raiz.Find(g).GetComponentsInChildren<MeshRenderer>()) {
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || r.transform.parent.name == "Longe") continue; if (vistos.Add(mf.sharedMesh)) alvos.Add(r); }
    foreach (var r in alvos) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh; if (!m.isReadable) { sb.Append("NAO_LEGIVEL\t" + r.name + "\n"); continue; }
      nr++; var V = m.vertices; var mapa = new Dictionary<Vector3Int, int>(); var id = new int[V.Length];
      for (int i = 0; i < V.Length; i++) { var k = Vector3Int.RoundToInt(V[i] * 1000); if (!mapa.TryGetValue(k, out var j)) mapa[k] = j = mapa.Count; id[i] = j; }
      var p = Enumerable.Range(0, mapa.Count).ToArray();
      var tris = new List<(int a, int b, int c, int s)>();
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { tris.Add((t[i], t[i + 1], t[i + 2], s)); int a = Achar(p, id[t[i]]), b = Achar(p, id[t[i + 1]]), c = Achar(p, id[t[i + 2]]); p[b] = a; p[Achar(p, c)] = a; } }
      var ilhas = new Dictionary<int, (Bounds b, int n, int s)>();
      foreach (var t in tris) { int k = Achar(p, id[t.a]); var wa = r.transform.TransformPoint(V[t.a]); var wb = r.transform.TransformPoint(V[t.b]); var wc = r.transform.TransformPoint(V[t.c]);
        if (!ilhas.TryGetValue(k, out var il)) { il = (new Bounds(wa, Vector3.zero), 0, t.s); }
        il.b.Encapsulate(wa); il.b.Encapsulate(wb); il.b.Encapsulate(wc); il.n++; ilhas[k] = il; }
      string cam = r.name; for (var q = r.transform.parent; q && q != raiz; q = q.parent) cam = q.name + "/" + cam;
      foreach (var il in ilhas.Values) { var b = il.b; if (Mathf.Max(b.size.x, b.size.y, b.size.z) > 4f) continue;
        var mat = il.s < r.sharedMaterials.Length && r.sharedMaterials[il.s] ? r.sharedMaterials[il.s].name : "?";
        sb.Append(string.Join("\t", cam, ilhas.Count, il.n, b.center.x.ToString("F2", I), b.center.y.ToString("F2", I), b.center.z.ToString("F2", I), b.size.x.ToString("F3", I), b.size.y.ToString("F3", I), b.size.z.ToString("F3", I), mat)); sb.Append("\n"); n++; }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T6_laje_lixo/ilhas.tsv", sb.ToString());
    return $"renderers {nr} ilhas pequenas {n}";
  }
}
