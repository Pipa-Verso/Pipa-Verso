// T22 (21/10/2026) fase B3 (todas as malhas: sem chanfro objeto x arquitetura + caixa com chanfro de 1 passo): analisa POR ILHA (peça conectada) as malhas de mapa_lista.tsv a partir do índice @ARG@, até ~40 s por chamada,
// em várias threads. SÓ LEITURA. Acrescenta em mapa_ilhas3.tsv; devolve o próximo índice.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/";
  class Job { public string[] lin; public Vector3[] V; public int[] T; public float esc; public Matrix4x4 M; public string saida = ""; public long tris; }
  class Ilha { public int t0; public List<int> tris = new List<int>(); }
  static void Analisar(Job j) {
    var V = j.V; var T = j.T; float esc = j.esc;
    var b = new Bounds(V.Length > 0 ? V[0] : Vector3.zero, Vector3.zero); foreach (var v in V) b.Encapsulate(v);
    float q = Mathf.Max(b.size.magnitude * 1e-5f, 1e-7f);
    var solda = new Dictionary<Vector3Int, int>(V.Length); var wid = new int[V.Length]; var wpos = new List<Vector3>(V.Length);
    for (int i = 0; i < V.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(V[i].x / q), Mathf.RoundToInt(V[i].y / q), Mathf.RoundToInt(V[i].z / q)); if (!solda.TryGetValue(k, out var w)) { w = wpos.Count; solda[k] = w; wpos.Add(V[i]); } wid[i] = w; }
    // ilhas por união de vértices soldados
    var pai = new int[wpos.Count]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
    int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
    int nt = T.Length / 3;
    for (int t = 0; t < nt; t++) { int a = Raiz(wid[T[3 * t]]), c = Raiz(wid[T[3 * t + 1]]), d = Raiz(wid[T[3 * t + 2]]); pai[c] = a; pai[Raiz(d)] = Raiz(a); }
    var ilhas = new Dictionary<int, List<int>>(); for (int t = 0; t < nt; t++) { int r = Raiz(wid[T[3 * t]]); if (!ilhas.TryGetValue(r, out var l)) { l = new List<int>(); ilhas[r] = l; } l.Add(t); }
    var fn = new Vector3[nt]; var area = new float[nt];
    for (int t = 0; t < nt; t++) { var c = Vector3.Cross(V[T[3 * t + 1]] - V[T[3 * t]], V[T[3 * t + 2]] - V[T[3 * t]]); area[t] = c.magnitude * 0.5f * esc * esc; fn[t] = c.normalized; }
    var cont = new Dictionary<string, int>(); var locais = new Dictionary<string, List<string>>(); var piorAng = new Dictionary<string, float>();
    foreach (var il in ilhas.Values) {
      if (il.Count < 4) continue;
      var bi = new Bounds(V[T[3 * il[0]]], Vector3.zero); var vs = new HashSet<int>();
      foreach (var t in il) for (int e = 0; e < 3; e++) { bi.Encapsulate(V[T[3 * t + e]]); vs.Add(wid[T[3 * t + e]]); }
      var bs = bi.size * esc; var dims = new[] { bs.x, bs.y, bs.z }.OrderBy(x => x).ToArray(); float L = dims[1], menor = dims[0], tam = dims[2];
      float larMin = Mathf.Max(0.03f * L, 0.004f);
      var arestas = new Dictionary<long, int>(il.Count * 3);
      int nFac = 0, chanf = 0, n45 = 0, nMeio = 0; float totLen = 0, facLen = 0, somaAng = 0, vivas = 0;
      foreach (var t in il) {
        if (area[t] <= 1e-10f) continue;
        for (int e = 0; e < 3; e++) {
          int a = wid[T[3 * t + e]], c = wid[T[3 * t + (e + 1) % 3]]; if (a == c) continue;
          long key = a < c ? ((long)a << 32) | (uint)c : ((long)c << 32) | (uint)a;
          if (!arestas.TryGetValue(key, out var t2)) { arestas[key] = t; continue; }
          if (t2 < 0) continue; arestas[key] = -1;
          float len = (wpos[a] - wpos[c]).magnitude * esc; totLen += len;
          float ang = Vector3.Angle(fn[t], fn[t2]);
          if (ang >= 60f && ang <= 135f) vivas += len;
          if (ang > 20f && ang < 60f) chanf++;
          if (ang > 40f && ang < 50f) n45++; else if ((ang > 6f && ang <= 40f) || (ang >= 50f && ang < 85f)) nMeio++;
          if (ang > 6f && ang < 50f && len > 1e-4f) { float l1 = 2f * area[t] / len, l2 = 2f * area[t2] / len; if (Mathf.Min(l1, l2) >= larMin) { nFac++; facLen += len; somaAng += ang; } }
        }
      }
      float frac = totLen > 0 ? facLen / totLen : 0, angMed = nFac > 0 ? somaAng / nFac : 0, cv = 1;
      if (vs.Count >= 12) { var c = Vector3.zero; foreach (var p in vs) c += wpos[p]; c /= vs.Count; float sm = 0, sq = 0; foreach (var p in vs) { float d = (wpos[p] - c).magnitude; sm += d; sq += d * d; } sm /= vs.Count; cv = sm > 0 ? Mathf.Sqrt(Mathf.Max(0, sq / vs.Count - sm * sm)) / sm : 1; }
      var cats = new List<string>();
      if (cv < 0.06f && nFac >= 8 && angMed > 8f) cats.Add("esfera_facetada");
      else if (nFac >= 8 && frac >= 0.08f && angMed > 8f) cats.Add("curva_facetada");
      if (vivas >= 0.2f && chanf == 0 && il.Count <= 2000 && menor > 0.004f) cats.Add(tam <= 3f && il.Count <= 300 ? "sem_chanfro_objeto" : "sem_chanfro_arquitetura");
      if (n45 >= 8 && nMeio == 0 && il.Count <= 300 && !cats.Contains("esfera_facetada") && !cats.Contains("curva_facetada")) cats.Add("caixa_chanfro_1_passo");
      if (menor < 0.002f * Mathf.Max(tam, 1e-4f) && il.Count <= 8 && tam > 0.2f) cats.Add("plano_2d");
      foreach (var k in cats) {
        cont[k] = cont.TryGetValue(k, out var n) ? n + 1 : 1;
        if (!locais.ContainsKey(k)) locais[k] = new List<string>();
        if (locais[k].Count < 3) { var w = j.M.MultiplyPoint3x4(bi.center); locais[k].Add($"({w.x:F2};{w.y:F2};{w.z:F2}) {tam:F2}m"); }
        piorAng[k] = Mathf.Max(piorAng.TryGetValue(k, out var pa) ? pa : 0, angMed);
      }
    }
    if (cont.Count == 0) return;
    var cs = string.Join("+", cont.Keys.OrderBy(x => x));
    j.saida = $"{cs}\t{j.lin[1]}\t{j.lin[2]}\t{j.tris}\t{ilhas.Count}\t{string.Join(" ", cont.Select(kv => kv.Key + "=" + kv.Value))}\t{string.Join(" ", piorAng.Select(kv => kv.Key + "=" + kv.Value.ToString("F0")))}\t{string.Join(" | ", locais.SelectMany(kv => kv.Value.Select(s => kv.Key.Substring(0, 3) + " " + s)).Take(4))}\t{j.lin[4]}\t{j.lin[5]}\t{j.lin[6]}\t{j.lin[7]}\n";
  }
  public static string Run() {
    var t0 = System.DateTime.Now; int ini = int.Parse("@ARG@");
    var linhas = System.IO.File.ReadAllLines(DIR + "mapa_lista.tsv");
    var ci = System.Globalization.CultureInfo.InvariantCulture; int i = ini; int pulados = 0;
    var sb = new StringBuilder();
    while (i < linhas.Length && (System.DateTime.Now - t0).TotalSeconds < 22) {
      var jobs = new List<Job>(); long somaTris = 0;
      while (i < linhas.Length && somaTris < 150000) {
        var c = linhas[i].Split('\t'); i++;
        if (!GlobalObjectId.TryParse(c[0], out var gid)) { pulados++; continue; }
        var m = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as Mesh; if (m == null || m.subMeshCount == 0 || m.GetTopology(0) != MeshTopology.Triangles) { pulados++; continue; }
        long tris = 0; for (int s = 0; s < m.subMeshCount; s++) tris += m.GetIndexCount(s) / 3;
        if (tris > 300000) { sb.Append($"grande_nao_analisada\t{c[1]}\t{c[2]}\t{tris}\t\t\t\t\t{c[4]}\t{c[5]}\t{c[6]}\t{c[7]}\n"); continue; }
        var mm = new Matrix4x4(); var f = c[8].Split(','); for (int k = 0; k < 16; k++) mm[k] = float.Parse(f[k], ci);
        jobs.Add(new Job { lin = c, V = m.vertices, T = m.triangles, esc = float.Parse(c[3], ci), M = mm, tris = tris }); somaTris += tris;
      }
      System.Threading.Tasks.Parallel.ForEach(jobs, j => { try { Analisar(j); } catch (System.Exception e) { j.saida = $"erro\t{j.lin[1]}\t{j.lin[2]}\t{e.Message}\n"; } j.V = null; j.T = null; });
      foreach (var j in jobs) sb.Append(j.saida);
    }
    System.IO.File.AppendAllText(DIR + "mapa_ilhas3.tsv", sb.ToString());
    return $"proximo={i} de {linhas.Length} pulados={pulados} tempo={(System.DateTime.Now - t0).TotalSeconds:F1}s";
  }
}
