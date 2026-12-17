// [cen_placas_ilha] Pedido 11/12 item 7 (CQ 12/12: "placa em ilha no meio da rua NÃO conta como fora da rua"). Passada do gerador das placas
// (Resources/GTA4/placas_transito.json é a fonte; tools/sinalizacao/plano_do_jogo.py copia para o plano). Chão lido nas MALHAS VISUAIS
// (material da face de cima): 1 pista (asfalto/faixa), 2 calçada, 3 canteiro, 4 guia (meio-fio).
//  - ILHA: o pé fica numa ilha / ponta de canteiro central quando a região sem pista em volta dele (raio 8 m) é estreita: nenhum ponto
//    dela fica a mais de 2 m da pista (ver Ilha). Placa em ilha SAI (apagada do JSON).
//  - BEIRA DA GUIA: pé na pista, em canteiro ou a < 0,5 m da pista: a placa anda para longe da pista até ficar na calçada (topo de
//    calçada ou de guia de quadra) a ≥ 1,2 m da pista e fora de ilha (até 3 m); sem lugar, SAI. As demais ficam onde estão.
// ARG = ANALISAR | APLICAR (grava o JSON; cópia datada antes feita pelo bash).
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  public class PlacaJ { public string codigo, modelo; public float[] pos; public float yaw; } public class ArquivoJ { public List<PlacaJ> placas; }
  const float C = 4f; static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  class Tri { public Vector2 a, b, c; public float y; public int tipo; public string nome; }
  static Dictionary<long, List<Tri>> grade = new Dictionary<long, List<Tri>>();
  static int TipoMat(string mat, string obj) { string m = (mat ?? "").ToLowerInvariant(), o = obj.ToLowerInvariant();
    if (m.Contains("grama_canteiro") || o.Contains("canteiro") || o.Contains("ilhas")) return 3;
    if (m.Contains("asfalt") || m.Contains("asphalt") || m.Contains("faixa") || o.StartsWith("asfalto")) return 1;
    if (m.Contains("meio_fio")) return 4;
    if (m.Contains("calcada") || m.Contains("passeio") || o.Contains("calcada")) return 2; return 0; }
  static bool Dentro(Vector2 p, Tri t) { float d1 = (p.x - t.b.x) * (t.a.y - t.b.y) - (t.a.x - t.b.x) * (p.y - t.b.y), d2 = (p.x - t.c.x) * (t.b.y - t.c.y) - (t.b.x - t.c.x) * (p.y - t.c.y), d3 = (p.x - t.a.x) * (t.c.y - t.a.y) - (t.c.x - t.a.x) * (p.y - t.a.y);
    return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0)); }
  static Tri Topo(Vector2 p) { if (!grade.TryGetValue(K(Mathf.FloorToInt(p.x / C), Mathf.FloorToInt(p.y / C)), out var l)) return null; Tri m = null; foreach (var t in l) if ((m == null || t.y > m.y) && Dentro(p, t)) m = t; return m; }
  static int Tipo(Vector2 p) { if (!grade.TryGetValue(K(Mathf.FloorToInt(p.x / C), Mathf.FloorToInt(p.y / C)), out var l)) return 0; Tri m = null; foreach (var t in l) if ((m == null || t.y > m.y) && Dentro(p, t)) m = t; return m == null ? 0 : m.tipo; }
  static float[] Raios(Vector2 p) { var d = new float[16]; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); d[i] = 99f; for (float s = 0.05f; s <= 6f; s += 0.05f) if (Tipo(p + u * s) == 1) { d[i] = s; break; } } return d; }
  /* ILHA pela LARGURA: grade de 0,25 m num quadrado de 16 m em volta do pé; distância (BFS 8-vizinhos) de cada célula até a pista; a região
     sem pista ligada ao pé (raio 8 m) é ilha se a maior distância até a pista dentro dela for ≤ LARG (canteiro/ilha estreita). Num quarteirão
     (mesmo na esquina arredondada) a região entra no quarteirão e a distância passa de LARG. */
  const float LARG = 2.0f, PASSO = 0.25f; const int N = 65;
  static bool Ilha(Vector2 p, out string pq) { var tp = new int[N, N]; var dist = new float[N, N]; var fila = new Queue<(int, int)>();
    for (int i = 0; i < N; i++) for (int k = 0; k < N; k++) { tp[i, k] = Tipo(p + new Vector2((i - 32) * PASSO, (k - 32) * PASSO)); dist[i, k] = tp[i, k] == 1 ? 0f : 1e9f; if (tp[i, k] == 1) fila.Enqueue((i, k)); }
    while (fila.Count > 0) { var (i, k) = fila.Dequeue(); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int x = i + a, z = k + b; if (x < 0 || z < 0 || x >= N || z >= N) continue; float nd = dist[i, k] + PASSO * ((a != 0 && b != 0) ? 1.414f : 1f); if (nd < dist[x, z] - 1e-4f) { dist[x, z] = nd; fila.Enqueue((x, z)); } } }
    if (tp[32, 32] == 1) { pq = "pé na pista"; return true; }
    var vis = new bool[N, N]; var f2 = new Queue<(int, int)>(); f2.Enqueue((32, 32)); vis[32, 32] = true; float mx = 0f; bool borda = false;
    while (f2.Count > 0) { var (i, k) = f2.Dequeue(); mx = Mathf.Max(mx, dist[i, k]); if (i == 0 || k == 0 || i == N - 1 || k == N - 1) borda = true;
      for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int x = i + a, z = k + b; if (x < 0 || z < 0 || x >= N || z >= N || vis[x, z] || tp[x, z] == 1) continue; if ((x - 32) * (x - 32) + (z - 32) * (z - 32) > 32 * 32) continue; vis[x, z] = true; f2.Enqueue((x, z)); } }
    pq = $"largura: maior distância até a pista {(mx > 1e8f ? 99f : mx):F2} m"; return mx <= LARG; }
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; int nTri = 0;
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var mats = mr.sharedMaterials; var m = mf.sharedMesh; int[] tipos = Enumerable.Range(0, m.subMeshCount).Select(s => TipoMat(s < mats.Length && mats[s] ? mats[s].name : null, mr.name)).ToArray(); if (tipos.All(t => t == 0)) continue;
      var W = mr.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { if (tipos[s] == 0) continue; var t = m.GetTriangles(s);
        for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var Cc = v[t[i+2]]; var n = Vector3.Cross(B - A, Cc - A); if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) < 0.8f) continue;
          var tr = new Tri{ a = new Vector2(A.x, A.z), b = new Vector2(B.x, B.z), c = new Vector2(Cc.x, Cc.z), y = (A.y + B.y + Cc.y) / 3f, tipo = tipos[s], nome = mr.name + "/" + (s < mats.Length && mats[s] ? mats[s].name : "?") }; nTri++;
          int x0 = Mathf.FloorToInt(Mathf.Min(A.x, B.x, Cc.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(A.x, B.x, Cc.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(A.z, B.z, Cc.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(A.z, B.z, Cc.z) / C);
          if ((x1 - x0 + 1) * (z1 - z0 + 1) > 400) continue;
          for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) { var k = K(x, z); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<Tri>(); l.Add(tr); } } } }
    if ("@ARG@".StartsWith("PONTO")) { var ci = System.Globalization.CultureInfo.InvariantCulture; string r = "";
      foreach (var s in "@ARG@".Substring(6).Split(';')) { var a = s.Split(','); var p = new Vector2(float.Parse(a[0], ci), float.Parse(a[1], ci)); var t0 = Topo(p); r += $"## ({p.x:F2};{p.y:F2}) pé {(t0 == null ? "nada" : t0.nome + " y" + t0.y.ToString("F2"))}: ";
        for (int i = 0; i < 16; i++) { float an = i * Mathf.PI / 8f; var u = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); for (float d = 0.05f; d <= 6f; d += 0.05f) { var t = Topo(p + u * d); if (t != null && t.tipo == 1) { r += $"[{i * 22.5f:F0}° {d:F1} {t.nome} y{t.y:F2}] "; break; } } } }
      return r; }
    const string ARQ = "Assets/PipaVerse/Resources/GTA4/placas_transito.json"; var arq = Newtonsoft.Json.JsonConvert.DeserializeObject<ArquivoJ>(System.IO.File.ReadAllText(ARQ));
    var fica = new List<PlacaJ>(); var sb = new StringBuilder(); int nIlha = 0, nMov = 0, nSem = 0;
    foreach (var pl in arq.placas) { var p = new Vector2(pl.pos[0], pl.pos[1]); var d = Raios(p); int tp = Tipo(p); float dmin = d.Min();
      if (Ilha(p, out var pq)) { nIlha++; sb.Append($"SAI ilha {pl.codigo}({p.x:F2};{p.y:F2}) chão {tp}, {pq}; "); continue; }
      if (tp != 1 && tp != 3 && dmin >= 0.5f) { fica.Add(pl); continue; }
      int ia = System.Array.IndexOf(d, dmin); float ang = ia * Mathf.PI / 8f + Mathf.PI; var u = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); bool ok = false;
      for (float s = 0.1f; s <= 3f; s += 0.1f) { var q = p + u * s; int tq = Tipo(q); if (tq != 2 && tq != 4) continue; var dq = Raios(q); if (dq.Min() < 1.2f || Ilha(q, out _)) continue;
        sb.Append($"ANDA {pl.codigo}({p.x:F2};{p.y:F2}) chão {tp} pista a {dmin:F2} -> ({q.x:F2};{q.y:F2}) {s:F1} m; "); pl.pos = new[] { (float)System.Math.Round(q.x, 2), (float)System.Math.Round(q.y, 2) }; ok = true; nMov++; break; }
      if (ok) fica.Add(pl); else { nSem++; sb.Append($"SAI sem calçada {pl.codigo}({p.x:F2};{p.y:F2}) chão {tp} pista a {dmin:F2}; "); } }
    if (ap) { arq.placas = fica; System.IO.File.WriteAllText(ARQ, Newtonsoft.Json.JsonConvert.SerializeObject(arq, Newtonsoft.Json.Formatting.Indented)); UnityEditor.AssetDatabase.ImportAsset(ARQ); }
    return $"{(ap ? "GRAVADO" : "ANÁLISE")} | triângulos {nTri} | placas {arq.placas.Count} -> ficam {fica.Count} | em ilha {nIlha} | andaram {nMov} | sem calçada {nSem} | {sb}"; } }
