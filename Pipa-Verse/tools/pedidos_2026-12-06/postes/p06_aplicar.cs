// Pedido 06/12/2026 — Eduardo: "tirar mais da metade dos postes" (os dois tipos: luz e energia). APLICADOR, fora do Play.
// Plano pela conta (tools/pedidos_2026-12-06/postes/plano.py + plano_final.py -> plano_unity.json):
//  - postes de energia: "um sim, um não" em cada linha; o fio dos dois vãos vizinhos vira UM vão aéreo esticado entre os postes que
//    ficam, preso nas MESMAS pontas de hoje (lidas da malha); vãos/ramais/descidas dos postes que saem são apagados;
//  - postes de luz (sem fio): um sim, um não por fileira + amontoados; ornamentais da Laje Nova (malha fundida) recortados um sim, um não;
//  - Fios_RE_ligacao_LajeNova (pedaço de fio solto no ar, sem poste) apagado.
// Modo em p06_modo.txt: "medir" (padrão: confere tudo, cabos novos contra colisores reais e altura do chão real; grava recusa_unity.txt)
// ou "aplicar" (exige tools/.trava_unity/dono.txt com "postes 06/12", 0 problemas no medir; cópia da cena antes em antes/).
// Rodar: bash tools/rs.sh "<este arquivo>" 1800
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
using System.Globalization; using Newtonsoft.Json.Linq;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I06";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string OBST = "Assets/PipaVerse/Resources/obstaculos_pipa.bytes";
  static readonly Regex NAO_BATE = new Regex(@"(?i)(poste|fio|cabo|ramal|descida|isolador|chao|terreno|grama|calcada|asfalto|^rua|_rua|piso|guia|meio_fio|arvore|tree|folha|copa|veg|LuzLED|lumin|pipa)");
  static readonly Regex NAO_CHAO = new Regex(@"(?i)(fio|cabo|ramal|poste|descida|arvore|tree|folha|copa|veg|LuzLED|lumin)");
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static Vector3 V(JToken a) => new Vector3((float)a[0], (float)a[1], (float)a[2]);

  static List<Vector3> Catenaria(Vector3 a, Vector3 b, float flecha, int seg) {
    var l = new List<Vector3>();
    for (int k = 0; k <= seg; k++) { float t = k / (float)seg; l.Add(Vector3.Lerp(a, b, t) - Vector3.up * (4f * flecha * t * (1f - t))); }
    return l;
  }
  class Buf { public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Vector2> UV = new List<Vector2>(); public List<int> T = new List<int>(); }
  /// <summary>Tubo pela polilinha (mesma construção dos vãos I02/I11), vértices no espaço do dono.</summary>
  static void Tubo(Buf b, List<Vector3> pts, float raio, int lados, Transform dono) {
    int v0 = b.V.Count; var aneis = new List<Vector3[]>(); var nrm = new List<Vector3[]>();
    for (int k = 0; k < pts.Count; k++) {
      var d = (pts[Mathf.Min(k + 1, pts.Count - 1)] - pts[Mathf.Max(k - 1, 0)]).normalized;
      var u = Vector3.Cross(d, Vector3.up); if (u.magnitude < 1e-4f) u = Vector3.right; u.Normalize();
      var v = Vector3.Cross(d, u).normalized; var r = new Vector3[lados]; var n = new Vector3[lados];
      for (int q = 0; q < lados; q++) { float an = 2f * Mathf.PI * q / lados; n[q] = (u * Mathf.Cos(an) + v * Mathf.Sin(an)).normalized; r[q] = pts[k] + n[q] * raio; }
      aneis.Add(r); nrm.Add(n);
    }
    var a0 = aneis[0][0]; var b0 = aneis[0][1]; var c0 = aneis[1][1];
    bool inv = Vector3.Dot(Vector3.Cross(b0 - a0, c0 - a0), nrm[0][0] + nrm[0][1]) < 0f;
    for (int k = 0; k < aneis.Count; k++) for (int q = 0; q < lados; q++) { b.V.Add(dono.InverseTransformPoint(aneis[k][q])); b.N.Add(dono.InverseTransformDirection(nrm[k][q]).normalized); b.UV.Add(new Vector2(q / (float)lados, k / (float)(aneis.Count - 1))); }
    for (int k = 0; k < aneis.Count - 1; k++) for (int q = 0; q < lados; q++) {
      int a = v0 + k * lados + q, bb = v0 + k * lados + (q + 1) % lados, c = v0 + (k + 1) * lados + (q + 1) % lados, e = v0 + (k + 1) * lados + q;
      if (!inv) { b.T.Add(a); b.T.Add(bb); b.T.Add(c); b.T.Add(a); b.T.Add(c); b.T.Add(e); } else { b.T.Add(a); b.T.Add(c); b.T.Add(bb); b.T.Add(a); b.T.Add(e); b.T.Add(c); }
    }
  }
  static Mesh Malha(string nome, Buf b) {
    var m = new Mesh { name = nome }; if (b.V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    m.SetVertices(b.V); m.SetNormals(b.N); m.SetUVs(0, b.UV); m.SetTriangles(b.T, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m;
  }
  static Transform Achar(Transform raiz, string caminho) {
    var partes = caminho.Split('/'); if (partes[0] != raiz.name) return null; var t = raiz;
    for (int i = 1; i < partes.Length; i++) { Transform f = null; foreach (Transform c in t) if (c.name == partes[i]) { f = c; break; } if (f == null) return null; t = f; }
    return t;
  }
  static List<Transform> Filhos(Transform raiz, string pai, string nome) {
    var p = Achar(raiz, pai); var l = new List<Transform>(); if (p == null) return l;
    foreach (Transform c in p) if (c.name == nome) l.Add(c); return l;
  }

  static Vector3 PontoTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
  }
  /// <summary>Ponto da malha do poste (fora a LuzLED) mais perto de p, em coordenada de mundo.</summary>
  static Vector3 NaMalha(Transform poste, Vector3 p) {
    float best = float.MaxValue; Vector3 bq = p;
    foreach (var mf in poste.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; if (m == null || mf.name.StartsWith("LuzLED")) continue;
      var V = m.vertices; var T = m.triangles; var lp = mf.transform.InverseTransformPoint(p);
      for (int i = 0; i < T.Length; i += 3) { var q = PontoTri(lp, V[T[i]], V[T[i + 1]], V[T[i + 2]]); var w = mf.transform.TransformPoint(q); float d = (w - p).sqrMagnitude; if (d < best) { best = d; bq = w; } }
    }
    return bq;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    string modo = File.Exists(DIR + "p06_modo.txt") ? File.ReadAllText(DIR + "p06_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"P06 POSTES modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).Contains("postes 06/12"))) return "RECUSADO: trava sem 'postes 06/12'";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var cidadeGo = GameObject.Find("ReeloCityBairros"); if (cidadeGo == null) return "ERRO: sem ReeloCityBairros";
    var cidade = cidadeGo.transform;
    var fiacaoRE = Achar(cidade, "ReeloCityBairros/RedeEletrica/RE_Fiacao"); var fiacaoV = Achar(cidade, "ReeloCityBairros/Bairro_Vila/Vila_Fiacao");
    if (fiacaoRE == null || fiacaoV == null) return "ERRO: RE_Fiacao / Vila_Fiacao não achado";
    var J = JObject.Parse(File.ReadAllText(DIR + "plano_unity.json"));
    int prob = 0; void Prob(string s) { prob++; sb.Append("  PROBLEMA: " + s + "\n"); }
    var apagar = new List<GameObject>(); var porque = new Dictionary<string, int>();
    void Ap(Transform t, string k) { if (t == null || apagar.Contains(t.gameObject)) return; apagar.Add(t.gameObject); porque[k] = porque.TryGetValue(k, out var c) ? c + 1 : 1; }

    // ---- postes de energia
    var postesSai = new Dictionary<string, Transform>();
    foreach (var p in J["postes_sai"]) {
      var t = Achar(cidade, (string)p["caminho"]);
      if (t == null) { Prob("poste a apagar não achado: " + p["caminho"]); continue; }
      int irm = t.parent.Cast<Transform>().Count(x => x.name == t.name); if (irm != 1) { Prob($"poste com nome repetido ({irm}): {p["caminho"]}"); continue; }
      postesSai[(string)p["nome"]] = t; Ap(t, "poste de energia");
    }
    foreach (var v in J["vaos_sai"]) { var l = Filhos(cidade, (string)v["pai"], (string)v["nome"]); if (l.Count == 0) Prob($"vão a apagar não achado: {v["pai"]}/{v["nome"]}"); foreach (var t in l) Ap(t, "vão de poste que sai"); }
    foreach (var v in J["ramais_sai"]) { var l = Filhos(cidade, (string)v["pai"], (string)v["nome"]); if (l.Count == 0) Prob($"ramal/descida não achado: {v["nome"]}"); foreach (var t in l) Ap(t, v["nome"].ToString().StartsWith("Descida") ? "descida (eletroduto) de poste que sai" : "ramal de poste que sai"); }
    foreach (var v in J["luz_sai"]) {
      var l = Filhos(cidade, (string)v["pai"], (string)v["nome"]);
      if (l.Count != 1) { Prob($"poste de luz não achado/repetido ({l.Count}): {v["pai"]}/{v["nome"]}"); continue; }
      if (l[0].GetComponentsInChildren<MeshFilter>(true).Any(f => f.sharedMesh && Regex.IsMatch(f.sharedMesh.name, "PosteRE|PosteGLB|LIB_Poste_rua"))) { Prob("poste de 'luz' parece de energia: " + v["nome"]); continue; }
      Ap(l[0], "poste de luz");
    }
    foreach (var c in J["enfeites_sai"]) { var t = Achar(cidade, (string)c); if (t == null) Prob("enfeite não achado: " + c); else Ap(t, "enfeite pendurado em vão que sai"); }
    foreach (var c in J["fios_soltos_sai"]) { var t = Achar(cidade, (string)c); if (t == null) Prob("fio solto não achado: " + c); else Ap(t, "fio solto sem poste"); }
    var apagarSet = new HashSet<Transform>(apagar.Select(g => g.transform));
    bool Apagado(Transform t) { for (; t != null; t = t.parent) if (apagarSet.Contains(t)) return true; return false; }

    // ---- referências de material por nome (antes de apagar)
    var refR = new Dictionary<string, MeshRenderer>();
    foreach (var raiz in new[] { fiacaoRE, fiacaoV })
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) if (mr.sharedMaterial && !refR.ContainsKey(mr.sharedMaterial.name)) refR[mr.sharedMaterial.name] = mr;

    // ---- todos os postes de energia que ficam (para as pontas dos vãos novos)
    var nos = new Dictionary<string, Transform>();
    foreach (var t in cidade.GetComponentsInChildren<Transform>(true)) {
      var n = t.name;
      if (Regex.IsMatch(n, @"^(Poste_RE_\d{4}|PosteEnergia_LN_\d{3})$")) { if (!nos.ContainsKey(n)) nos[n] = t; }
    }
    Transform No(string n) {
      if (nos.TryGetValue(n, out var t)) return t;
      if (n.StartsWith("Vila:")) return Achar(cidade, "ReeloCityBairros/Bairro_Vila/Vila_Rua/" + n.Substring(5));
      foreach (var b in new[] { "Bairro_Praca", "Bairro_Parque", "Bairro_Centro", "Bairro_Arena/Mobiliario" }) { var x = Achar(cidade, "ReeloCityBairros/" + b + "/" + n); if (x != null) return x; }
      return null;
    }
    Physics.SyncTransforms();
    // ---- vãos novos: conferência contra colisores reais + chão real
    var recusa = new List<string>(); var planos = new List<(JToken v, Transform A, Transform B, List<(string mat, List<Vector3> pts, float r, int lados)> cab)>();
    float Lmax = 0f, folgaMin = 99f, dPresaMax = 0f; int nCab = 0, nPresas = 0;
    foreach (var v in J["vaos_novos"]) {
      string a = (string)v["a"], b = (string)v["b"]; var A = No(a); var B = No(b);
      if (A == null || B == null) { Prob($"ponta do vão novo não achada: {a} / {b}"); continue; }
      if (Apagado(A) || Apagado(B)) { Prob($"ponta do vão novo é poste que sai: {a} / {b}"); continue; }
      var cabs = new List<(string, List<Vector3>, float, int)>(); string motivo = null; float folga = 99f;
      foreach (var c in v["cabos"]) {
        var pa = V(c["a"]); var pb = V(c["b"]);
        foreach (var lado in new[] { 0, 1 }) {
          var P = lado == 0 ? A : B; var pt = lado == 0 ? pa : pb; var q = NaMalha(P, pt); float d = Vector3.Distance(q, pt);
          if (d > 0.04f && d < 0.6f) { pt = q + (pt - q).normalized * 0.02f; nPresas++; dPresaMax = Mathf.Max(dPresaMax, d); }
          if (d >= 0.6f) motivo = motivo ?? $"ponta a {d:F2} m da malha do {P.name}";
          if (lado == 0) pa = pt; else pb = pt;
        }
        float L = Vector3.Distance(pa, pb); Lmax = Mathf.Max(Lmax, L);
        int seg = Mathf.Clamp(Mathf.RoundToInt(L / 2.5f), 16, 32);
        var pts = Catenaria(pa, pb, (float)c["flecha"], seg);
        cabs.Add(((string)c["mat"], pts, (float)c["r"], (int)c["lados"])); nCab++;
        if (!refR.ContainsKey((string)c["mat"])) Prob("material de cabo sem referência: " + c["mat"]);
        // pontas presas no poste que fica (a ponta é a de hoje; o poste não mexe): até 1,5 m do pivô em planta
        foreach (var (pt, P) in new[] { (pa, A), (pb, B) }) { var d = new Vector2(pt.x - P.position.x, pt.z - P.position.z).magnitude; if (d > 1.6f) motivo = motivo ?? $"ponta a {d:F2} m do poste {P.name}"; }
        for (int k = 0; k < pts.Count - 1 && motivo == null; k++) {
          var dir = pts[k + 1] - pts[k];
          foreach (var h in Physics.RaycastAll(pts[k], dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore)) {
            var ht = h.collider.transform;
            if (ht.IsChildOf(A) || ht.IsChildOf(B) || Apagado(ht)) continue;
            if (NAO_BATE.IsMatch(ht.name) || (ht.parent != null && NAO_BATE.IsMatch(ht.parent.name))) continue;
            motivo = $"cabo bate em {Caminho(ht)} ({h.point.x:F1}, {h.point.y:F1}, {h.point.z:F1})"; break;
          }
        }
        // chão real embaixo do cabo (só os pontos de dentro do vão)
        for (int k = 2; k < pts.Count - 2; k++) {
          foreach (var hc in Physics.RaycastAll(pts[k], Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
            var ht = hc.collider.transform; if (Apagado(ht) || NAO_CHAO.IsMatch(ht.name) || (ht.parent != null && NAO_CHAO.IsMatch(ht.parent.name))) continue;
            folga = Mathf.Min(folga, hc.distance); break;
          }
        }
      }
      if (motivo == null && folga < 4.5f) motivo = $"cabo a {folga:F2} m do que está embaixo";
      folgaMin = Mathf.Min(folgaMin, folga);
      if (motivo != null) { recusa.Add($"{a}|{b}|{motivo}"); Prob($"vão novo {a}–{b}: {motivo}"); continue; }
      planos.Add((v, A, B, cabs));
    }
    File.WriteAllLines(DIR + "recusa_unity_ultima.txt", recusa);
    if (recusa.Count > 0) {   // acumula para o plano (plano.py lê recusa_unity.txt)
      var ja = File.Exists(DIR + "recusa_unity.txt") ? File.ReadAllLines(DIR + "recusa_unity.txt").ToList() : new List<string>();
      foreach (var r in recusa) if (!ja.Contains(r)) ja.Add(r);
      File.WriteAllLines(DIR + "recusa_unity.txt", ja);
    }

    // ---- ornamentais da Laje Nova: malha fundida -> postes (pedaços com centro a <= 3 m; postes a ~16 m um do outro) -> um sim, um não
    var orn = Achar(cidade, "ReeloCityBairros/Bairro_LajeNova/Postes_ornamentais"); var mfO = orn ? orn.GetComponent<MeshFilter>() : null;
    Mesh malhaNovaO = null; int ornTot = 0, ornSai = 0, vertTirados = 0;
    if (mfO == null || mfO.sharedMesh == null) Prob("Postes_ornamentais não achado");
    else {
      var mo = mfO.sharedMesh; var Vv = mo.vertices; var W = Vv.Select(x => orn.TransformPoint(x)).ToArray();
      var pai = Enumerable.Range(0, Vv.Length).ToArray();
      int R(int i) { while (pai[i] != i) { pai[i] = pai[pai[i]]; i = pai[i]; } return i; }
      void U(int x, int y) { x = R(x); y = R(y); if (x != y) pai[x] = y; }
      var solda = new Dictionary<Vector3Int, int>();
      for (int i = 0; i < Vv.Length; i++) { var k = Vector3Int.RoundToInt(Vv[i] * 1000f); if (solda.TryGetValue(k, out var j)) U(i, j); else solda[k] = i; }
      for (int s = 0; s < mo.subMeshCount; s++) { var T = mo.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) { U(T[i], T[i + 1]); U(T[i], T[i + 2]); } }
      var usado = new bool[Vv.Length]; for (int s = 0; s < mo.subMeshCount; s++) foreach (var ti in mo.GetTriangles(s)) usado[ti] = true;
      var comp = new Dictionary<int, (Vector2 mn, Vector2 mx, int n)>();
      for (int i = 0; i < Vv.Length; i++) { if (!usado[i]) continue; int r = R(i); var p = new Vector2(W[i].x, W[i].z); comp[r] = comp.TryGetValue(r, out var c) ? (Vector2.Min(c.mn, p), Vector2.Max(c.mx, p), c.n + 1) : (p, p, 1); }
      // agrupa pedaços em postes
      var grupos = new List<(Vector2 c, List<int> raizes, int nv)>();
      foreach (var kv in comp) {
        var cen = (kv.Value.mn + kv.Value.mx) * 0.5f; int gi = grupos.FindIndex(g => (g.c - cen).magnitude <= 3.0f);
        if (gi < 0) grupos.Add((cen, new List<int> { kv.Key }, kv.Value.n)); else { var g = grupos[gi]; g.raizes.Add(kv.Key); grupos[gi] = (g.c, g.raizes, g.nv + kv.Value.n); }
      }
      ornTot = grupos.Count;
      File.WriteAllLines(DIR + "ornamentais_grupos.txt", grupos.Select(g => $"{g.c.x:F2} {g.c.y:F2} pedaços {g.raizes.Count} vértices {g.nv}"));
      // árvore geradora mínima + profundidade -> ordem da fileira; sai índice par
      int n = grupos.Count; var dentro = new HashSet<int> { 0 }; var filhos = new Dictionary<int, List<int>>();
      while (dentro.Count < n) {
        float best = float.MaxValue; int bi = -1, bj = -1;
        foreach (var i in dentro) for (int j = 0; j < n; j++) if (!dentro.Contains(j)) { float d = (grupos[i].c - grupos[j].c).magnitude; if (d < best) { best = d; bi = i; bj = j; } }
        if (!filhos.ContainsKey(bi)) filhos[bi] = new List<int>(); filhos[bi].Add(bj); dentro.Add(bj);
      }
      var ordem = new List<int>(); var pilha = new Stack<int>(); pilha.Push(0);
      while (pilha.Count > 0) { int i = pilha.Pop(); ordem.Add(i); if (filhos.TryGetValue(i, out var f)) foreach (var j in f.OrderByDescending(j => (grupos[i].c - grupos[j].c).magnitude)) pilha.Push(j); }
      var tirar = new HashSet<int>(); var tirados = new List<string>();
      for (int q = 0; q < ordem.Count; q += 2) { var g = grupos[ordem[q]]; foreach (var r in g.raizes) tirar.Add(r); vertTirados += g.nv; ornSai++; tirados.Add($"({g.c.x:F1}; {g.c.y:F1})"); }
      sb.Append($"  ornamentais: malha {mo.name} v{Vv.Length}, {comp.Count} pedaços em {ornTot} postes; saem {ornSai} ({vertTirados} vértices): {string.Join(" ", tirados)}\n");
      if (ornTot < 10 || ornTot > 80) Prob($"ornamentais: {ornTot} postes achados (esperado ~41)");
      malhaNovaO = Object.Instantiate(mo); malhaNovaO.name = "Postes_ornamentais_I06";
      for (int s = 0; s < mo.subMeshCount; s++) {
        var T = mo.GetTriangles(s); var nt = new List<int>(T.Length);
        for (int i = 0; i < T.Length; i += 3) if (!tirar.Contains(R(T[i]))) { nt.Add(T[i]); nt.Add(T[i + 1]); nt.Add(T[i + 2]); }
        malhaNovaO.SetTriangles(nt, s);
      }
      malhaNovaO.RecalculateBounds();
    }
    foreach (var kv in porque.OrderBy(k => k.Key)) sb.Append($"  apagar {kv.Key}: {kv.Value}\n");
    sb.Append($"  vãos novos ok {planos.Count} de {J["vaos_novos"].Count()} (cabos {nCab}); maior cabo {Lmax:F1} m; menor folga do cabo ao chão {folgaMin:F2} m; recusados {recusa.Count}; pontas puxadas para a malha do poste (estavam a > 4 cm): {nPresas}, a maior estava a {dPresaMax * 100:F1} cm\n");
    sb.Append($"problemas {prob}\n");
    if (!ap || prob > 0) {
      if (ap) sb.Append("RECUSADO: há problemas; nada gravado\n");
      File.WriteAllText(DIR + "p06_" + modo + ".txt", sb.ToString()); return sb.ToString();
    }

    // ================= APLICAR
    string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
    var copia = DIR + "antes/ReeloCity_antes_p06_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
    if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
    var ornAsset = mfO ? AssetDatabase.GetAssetPath(mfO.sharedMesh) : "";
    if (ornAsset.EndsWith(".asset")) File.Copy(Path.GetFullPath(ornAsset), DIR + "antes/" + Path.GetFileName(ornAsset), true);
    if (File.Exists(OBST)) File.Copy(Path.GetFullPath(OBST), DIR + "antes/obstaculos_pipa_antes_p06.bytes", true);
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "I06");
    try {
      // 1) vãos novos (antes de apagar: as referências de material ainda existem)
      int nv = 0;
      foreach (var (v, A, B, cabs) in planos) {
        string a = (string)v["a"], b = (string)v["b"]; bool vila = (string)v["rede"] == "Vila";
        string Curto(string s) => s.StartsWith("Vila:") ? s.Substring(5) : s;
        string nome = (vila ? "Fios_I06_" : "Fios_RE_I06_") + Curto(a) + "_" + Curto(b);
        var pai = vila ? fiacaoV : fiacaoRE;
        var porMat = cabs.GroupBy(c => c.mat).OrderBy(g => g.Key.Contains("BT") ? 0 : g.Key.Contains("MT") ? 1 : 2).ToList();
        GameObject topo = null; string arq = PASTA + "/" + nome + ".asset"; int k = 0;
        foreach (var g in porMat) {
          var go = new GameObject(k == 0 ? nome : nome + "_" + k);
          if (k == 0) { go.transform.SetParent(pai, false); topo = go; } else go.transform.SetParent(topo.transform, false);
          var rf = refR[g.Key]; go.layer = rf.gameObject.layer;
          var buf = new Buf(); foreach (var c in g) Tubo(buf, c.pts, c.r, c.lados, go.transform);
          var m = Malha(go.name, buf);
          if (k == 0) AssetDatabase.CreateAsset(m, arq); else AssetDatabase.AddObjectToAsset(m, arq);
          go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>();
          mr.sharedMaterials = new[] { rf.sharedMaterial }; mr.shadowCastingMode = rf.shadowCastingMode; mr.receiveShadows = rf.receiveShadows;
          GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(rf.gameObject));
          k++;
        }
        nv++;
      }
      // 2) apagar
      int ok = 0; foreach (var g in apagar) { if (g != null) { Object.DestroyImmediate(g); ok++; } }
      // 3) ornamentais
      AssetDatabase.CreateAsset(malhaNovaO, PASTA + "/Postes_ornamentais_I06.asset"); var velha = mfO.sharedMesh; mfO.sharedMesh = malhaNovaO;
      foreach (var mc in orn.GetComponents<MeshCollider>()) if (mc.sharedMesh == velha) mc.sharedMesh = malhaNovaO;
      AssetDatabase.SaveAssets();
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: {ok} objetos apagados, {nv} vãos novos, ornamentais −{ornSai} postes (−{vertTirados} vértices); cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
    } catch (System.Exception e) {
      EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
      sb.Append("FALHOU, cena NÃO gravada (reaberta do disco): " + e + "\n");
    }
    File.WriteAllText(DIR + "p06_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
}
