// Pedido 06/12/2026 (postes): CONFERÊNCIA numérica, só leitura, fora do Play. Grava conferir_<rotulo>.txt (rótulo em p06_conferir_rotulo.txt).
//  - postes de LUZ (sem fio): Poste_praca_, Praca_redonda_poste_, Poste_alameda_/bosque_/contorno_/palco_, Vila Poste_##_Liso,
//    e os ornamentais da Laje Nova (postes dentro da malha fundida: pedaços agrupados a <= 3 m);
//  - postes de ENERGIA (com fio): Poste_RE_####, PosteEnergia_LN_###, postes do item 11 (PosteGLB / LIB_Poste_rua / Postes fora da
//    Vila) e Vila_Rua/Poste_## (PosteGLB);
//  - cada ponta de cabo (pedaço ligado da malha) de RE_Fiacao e Vila_Fiacao: distância até a MALHA do poste de energia mais perto
//    (> 5 cm = falha; nenhum poste a <= 3 m = fio sem poste); poste de energia com fio = alguma ponta a <= 15 cm da malha dele;
//  - cabos dos vãos novos (I06) contra colisores reais (prédio, muro...): 0 batidas.
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/postes/";
  static readonly Regex NAO_BATE = new Regex(@"(?i)(poste|fio|cabo|ramal|descida|isolador|chao|terreno|grama|calcada|asfalto|^rua|_rua|piso|guia|meio_fio|arvore|tree|folha|copa|veg|LuzLED|lumin|pipa)");
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static Vector3 PontoTri(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a;
    Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
    float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
    Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
    float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
    float va = d3 * d6 - d5 * d4; if (va <= 0 && (d4 - d3) >= 0 && (d5 - d6) >= 0) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
    float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den);
  }
  static readonly Dictionary<Mesh, (Vector3[] v, int[] t)> cacheM = new Dictionary<Mesh, (Vector3[], int[])>();
  static float DistMalha(Transform poste, Vector3 p) {
    float best = float.MaxValue;
    foreach (var mf in poste.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; if (m == null || mf.name.StartsWith("LuzLED")) continue;
      if (!cacheM.TryGetValue(m, out var mt)) { mt = (m.vertices, m.triangles); cacheM[m] = mt; }
      var lp = mf.transform.InverseTransformPoint(p); float esc = Mathf.Abs(mf.transform.lossyScale.x);
      var (V, T) = mt; float bl = float.MaxValue;
      for (int i = 0; i < T.Length; i += 3) { var q = PontoTri(lp, V[T[i]], V[T[i + 1]], V[T[i + 2]]); float d = (q - lp).sqrMagnitude; if (d < bl) bl = d; }
      if (bl < float.MaxValue) best = Mathf.Min(best, Mathf.Sqrt(bl) * esc);
    }
    return best;
  }
  /// <summary>Pontas (centro do anel extremo) de cada pedaço ligado da malha.</summary>
  static List<(Vector3 a, Vector3 b, List<Vector3> linha)> Cabos(MeshFilter mf) {
    var outl = new List<(Vector3, Vector3, List<Vector3>)>(); var m = mf.sharedMesh; if (m == null) return outl;
    var Vv = m.vertices; var W = Vv.Select(v => mf.transform.TransformPoint(v)).ToArray(); int n = Vv.Length;
    var pai = Enumerable.Range(0, n).ToArray();
    int R(int i) { while (pai[i] != i) { pai[i] = pai[pai[i]]; i = pai[i]; } return i; }
    void U(int a, int b) { a = R(a); b = R(b); if (a != b) pai[a] = b; }
    var solda = new Dictionary<Vector3Int, int>();
    for (int i = 0; i < n; i++) { var k = Vector3Int.RoundToInt(Vv[i] * 1000f); if (solda.TryGetValue(k, out var j)) U(i, j); else solda[k] = i; }
    for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) { U(T[i], T[i + 1]); U(T[i], T[i + 2]); } }
    var grupos = new Dictionary<int, List<int>>();
    for (int i = 0; i < n; i++) { int r = R(i); if (!grupos.TryGetValue(r, out var l)) grupos[r] = l = new List<int>(); l.Add(i); }
    foreach (var g in grupos.Values) {
      var c = Vector3.zero; foreach (var i in g) c += W[i]; c /= g.Count;
      int a = g.OrderByDescending(i => (W[i] - c).sqrMagnitude).First(); int b = g.OrderByDescending(i => (W[i] - W[a]).sqrMagnitude).First();
      var dir = W[b] - W[a]; float L = dir.magnitude; if (L < 0.3f) continue; dir /= L; float tol = Mathf.Max(0.03f, 0.01f * L);
      var pa = Vector3.zero; var pb = Vector3.zero; int na = 0, nb = 0;
      var faixas = new SortedDictionary<int, (Vector3 s, int n)>();
      foreach (var i in g) {
        float t = Vector3.Dot(W[i] - W[a], dir);
        if (t < tol) { pa += W[i]; na++; } else if (t > L - tol) { pb += W[i]; nb++; }
        int f = Mathf.FloorToInt(t / L * 16f); faixas[f] = faixas.TryGetValue(f, out var x) ? (x.s + W[i], x.n + 1) : (W[i], 1);
      }
      outl.Add((pa / Mathf.Max(1, na), pb / Mathf.Max(1, nb), faixas.Values.Select(x => x.s / x.n).ToList()));
    }
    return outl;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    string rot = File.Exists(DIR + "p06_conferir_rotulo.txt") ? File.ReadAllText(DIR + "p06_conferir_rotulo.txt").Trim() : "agora";
    var cidade = GameObject.Find("ReeloCityBairros"); if (cidade == null) return "ERRO: sem ReeloCityBairros";
    var sb = new StringBuilder($"P06 CONFERÊNCIA ({rot}) {System.DateTime.Now:dd/MM HH:mm:ss} cena {SceneManager.GetActiveScene().path}\n");
    var todos = cidade.GetComponentsInChildren<Transform>(true);
    // ---- luz
    var rxLuz = new Regex(@"^(Poste_praca_|Praca_redonda_poste_|Poste_alameda_|Poste_bosque_|Poste_contorno_|Poste_palco_|Poste_\d+_Liso$)");
    var luz = todos.Where(t => rxLuz.IsMatch(t.name) && t.parent != null && !t.parent.name.StartsWith("Poste")).ToList();
    var porTipo = luz.GroupBy(t => Regex.Replace(t.name, @"[\d.]+(_Liso)?$", "#")).OrderBy(g => g.Key).Select(g => g.Key + " " + g.Count());
    int orn = 0; var mfO = cidade.transform.Find("Bairro_LajeNova/Postes_ornamentais")?.GetComponent<MeshFilter>();
    if (mfO && mfO.sharedMesh) {
      var cab = Cabos(mfO);   // pedaços ligados (só o centro importa aqui)
      var centros = new List<Vector2>();
      foreach (var c in cab) { var m = (c.a + c.b) * 0.5f; var p = new Vector2(m.x, m.z); if (!centros.Any(q => (q - p).magnitude <= 3f)) centros.Add(p); }
      orn = centros.Count;
    }
    sb.Append($"POSTES DE LUZ: objetos {luz.Count} ({string.Join(", ", porTipo)}) + ornamentais na malha {orn} = {luz.Count + orn}\n");
    // ---- energia
    var rxI11 = new Regex("PosteGLB|LIB_Poste_rua|^Postes");
    var energia = new List<Transform>();
    foreach (var t in todos) {
      if (Regex.IsMatch(t.name, @"^(Poste_RE_\d{4}|PosteEnergia_LN_\d{3})$")) { energia.Add(t); continue; }
      if (t.parent == null) continue; var pn = Caminho(t.parent);
      if (Regex.IsMatch(t.name, @"^Poste_(rua_)?\d+(\.\d+)?$") && Regex.IsMatch(pn, "Bairro_(Praca|Parque|Centro|Arena/Mobiliario|Vila/Vila_Rua)$")) {
        var mf = t.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && rxI11.IsMatch(mf.sharedMesh.name)) energia.Add(t);
      }
    }
    int nVila = energia.Count(t => Caminho(t).Contains("/Vila_Rua/"));
    sb.Append($"POSTES DE ENERGIA: {energia.Count} (RE {energia.Count(t => t.name.StartsWith("Poste_RE_"))}, LN {energia.Count(t => t.name.StartsWith("PosteEnergia_LN_"))}, item 11 {energia.Count - nVila - energia.Count(t => t.name.StartsWith("Poste_RE_") || t.name.StartsWith("PosteEnergia_LN_"))}, Vila {nVila})\n");
    // ---- pontas de cabo
    var fiacoes = new[] { cidade.transform.Find("RedeEletrica/RE_Fiacao"), cidade.transform.Find("Bairro_Vila/Vila_Fiacao") };
    var comFio = new HashSet<Transform>(); int pontas = 0, longe5 = 0, semPoste = 0, pontasNovas = 0, longe5Novas = 0, semPosteNovas = 0; float maxNova = 0f;
    var exLonge = new List<string>(); var exSem = new List<string>(); int batidas = 0; var exBat = new List<string>();
    var xzE = energia.Select(t => (t, new Vector2(t.position.x, t.position.z))).ToList();
    foreach (var raiz in fiacoes) {
      if (raiz == null) { sb.Append("  FALTOU fiação\n"); continue; }
      foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) {
        if (!mf.gameObject.activeInHierarchy) continue;
        bool nova = Caminho(mf.transform).Contains("I06_");
        foreach (var (a, b, linha) in Cabos(mf)) {
          foreach (var p in new[] { a, b }) {
            pontas++; if (nova) pontasNovas++;
            var p2 = new Vector2(p.x, p.z);
            var perto = xzE.Where(e => (e.Item2 - p2).magnitude <= 3f).OrderBy(e => (e.Item2 - p2).magnitude).Take(3).ToList();
            if (perto.Count == 0) { semPoste++; if (nova) semPosteNovas++; if (exSem.Count < 15) exSem.Add($"{Caminho(mf.transform)} ({p.x:F1}; {p.y:F1}; {p.z:F1})"); continue; }
            float best = float.MaxValue; Transform dono = null;
            foreach (var e in perto) { float d = DistMalha(e.t, p); if (d < best) { best = d; dono = e.t; } }
            if (best <= 0.15f) comFio.Add(dono);
            if (nova) maxNova = Mathf.Max(maxNova, best);
            if (best > 0.05f) { longe5++; if (nova) longe5Novas++; if (exLonge.Count < 15) exLonge.Add($"{Caminho(mf.transform)} ponta a {best * 100:F1} cm do {dono.name}"); }
          }
          if (!nova) continue;
          for (int k = 0; k < linha.Count - 1; k++) {
            var d = linha[k + 1] - linha[k];
            foreach (var h in Physics.RaycastAll(linha[k], d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore)) {
              var ht = h.collider.transform; if (NAO_BATE.IsMatch(ht.name) || (ht.parent != null && NAO_BATE.IsMatch(ht.parent.name))) continue;
              batidas++; if (exBat.Count < 10) exBat.Add($"{mf.name} bate em {Caminho(ht)}"); break;
            }
          }
        }
      }
    }
    var semFio = energia.Where(t => !comFio.Contains(t)).ToList();
    sb.Append($"PONTAS DE CABO: {pontas}; a > 5 cm da malha do poste: {longe5}; sem poste a <= 3 m (fio sem poste): {semPoste}\n");
    sb.Append($"  dos vãos novos I06: pontas {pontasNovas}, a > 5 cm: {longe5Novas}, sem poste: {semPosteNovas}, maior distância {maxNova * 100:F1} cm\n");
    sb.Append($"POSTES DE ENERGIA SEM FIO (nenhuma ponta a <= 15 cm da malha): {semFio.Count} {string.Join(", ", semFio.Take(20).Select(t => t.name))}\n");
    sb.Append($"VÃOS NOVOS ATRAVESSANDO PRÉDIO/OBJETO (colisor real): {batidas} {string.Join(" | ", exBat)}\n");
    foreach (var e in exLonge) sb.Append("  longe: " + e + "\n");
    foreach (var e in exSem) sb.Append("  sem poste: " + e + "\n");
    File.WriteAllText(DIR + "conferir_" + rot + ".txt", sb.ToString());
    return sb.ToString();
  }
}
