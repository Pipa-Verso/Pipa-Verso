// 30/10/2026 (Eduardo: "As pipas também devem colidir com os postes ... se pegar a pipa ou a linha no poste elas devem ficar grudadas
// no poste e nos fios"): lê da cena (fora do Play) os postes e os fios da cidade e grava Resources/obstaculos_pipa.bytes, que o
// ObstaculosPipa lê no jogo. Só percorre os grupos de poste/fio por nome (nunca a cena inteira: o editor passa de 10 GB).
// Postes: cápsula vertical (colisor do poste quando há; senão a base da malha). Fios: cada cabo (pedaço ligado da malha) vira uma
// linha pelo meio do cabo, em trechos de ~1 m. Formato: "PVOB1", nPostes × (x, z, y0, y1, r), nFios × (n, n × (x, y, z)).
using System.Collections.Generic; using System.IO; using UnityEngine; using UnityEditor;
public static class Script {
  static readonly List<float[]> postes = new List<float[]>(); static readonly List<Vector3[]> fios = new List<Vector3[]>();
  static int malhasFio, malhasPoste, semMalha; static readonly System.Text.StringBuilder log = new System.Text.StringBuilder();

  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    postes.Clear(); fios.Clear(); malhasFio = malhasPoste = semMalha = 0; log.Length = 0;
    var cidade = GameObject.Find("ReeloCityBairros"); if (cidade == null) return "ERRO: sem ReeloCityBairros (cena aberta?)";
    var c = cidade.transform;
    // ---- fios
    Fios(c.Find("RedeEletrica/RE_Fiacao"), null);
    Fios(c.Find("RedeEletrica/RE_Ramais"), "Ramal");
    Fios(c.Find("RedeEletrica/RE_Linha_Transmissao"), "Cabos");
    Fios(c.Find("Bairro_Vila/Vila_Fiacao"), null);
    Fios(c.Find("Bairro_Vila/Vila_Casas"), "Ramal_Casa_G", "Casa_G131_Eletroduto_Ramal");
    Fios(c.Find("Bairro_LajeNova"), "Fios_LN", "Ramal_LN");
    // ---- postes
    Postes(c.Find("RedeEletrica/RE_Postes"), null);
    Postes(c.Find("Bairro_Vila/Vila_Rua"), "Poste");
    Postes(c.Find("Bairro_Vila/Oficina_Quintal_G125"), "OF_poste");
    Postes(c.Find("Bairro_LajeNova"), "PosteEnergia_LN", "Postes_ornamentais");
    Postes(c.Find("Bairro_Centro"), "Poste");
    Postes(c.Find("Bairro_Praca"), "Poste_");
    Postes(c.Find("Bairro_Praca/Praca_redonda"), "Praca_redonda_poste");
    Postes(c.Find("Bairro_Parque"), "Poste_");
    Postes(c.Find("Bairro_Arena/Mobiliario"), "Poste");
    Postes(c, "Poste_Rua_");
    // ---- grava
    var ms = new MemoryStream(); var w = new BinaryWriter(ms);
    w.Write(System.Text.Encoding.ASCII.GetBytes("PVOB1"));
    w.Write(postes.Count); foreach (var p in postes) foreach (var f in p) w.Write(f);
    w.Write(fios.Count); int pts = 0; foreach (var l in fios) { w.Write(l.Length); pts += l.Length; foreach (var v in l) { w.Write(v.x); w.Write(v.y); w.Write(v.z); } }
    const string ARQ = "Assets/PipaVerse/Resources/obstaculos_pipa.bytes";
    File.WriteAllBytes(ARQ, ms.ToArray());
    AssetDatabase.ImportAsset(ARQ);
    return $"postes {postes.Count} (malhas {malhasPoste}), fios {fios.Count} com {pts} pontos (malhas {malhasFio}), sem malha {semMalha}, {ms.Length / 1024} KB | {log}";
  }

  static bool Nome(Transform t, string[] pre) { if (pre == null || pre.Length == 0 || pre[0] == null) return true; foreach (var p in pre) if (t.name.StartsWith(p)) return true; return false; }

  // ------------------------------------------------------------------ fios
  static void Fios(Transform raiz, params string[] pre) {
    if (raiz == null) { log.Append("faltou fio; "); return; }
    int antes = fios.Count;
    foreach (Transform t in raiz) {
      if (!Nome(t, pre)) continue;
      foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) { if (mf.sharedMesh == null) { semMalha++; continue; } malhasFio++; Cabos(mf); }
    }
    log.Append($"{raiz.name}{(pre != null && pre.Length > 0 && pre[0] != null ? "/" + pre[0] : "")}: {fios.Count - antes} cabos; ");
  }

  /// <summary>Cada pedaço ligado da malha (um cabo) vira uma linha pelo meio dele.</summary>
  static void Cabos(MeshFilter mf) {
    var m = mf.sharedMesh; var vs = m.vertices; var tri = m.triangles; if (vs.Length < 2) return;
    var M = mf.transform.localToWorldMatrix; for (int i = 0; i < vs.Length; i++) vs[i] = M.MultiplyPoint3x4(vs[i]);
    var pai = new int[vs.Length]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
    for (int i = 0; i + 2 < tri.Length; i += 3) { Unir(pai, tri[i], tri[i + 1]); Unir(pai, tri[i], tri[i + 2]); }
    // vértices iguais em lugares iguais (costura da malha) também ligam
    var porPos = new Dictionary<Vector3Int, int>();
    for (int i = 0; i < vs.Length; i++) { var k = Vector3Int.RoundToInt(vs[i] * 500f); if (porPos.TryGetValue(k, out int o)) Unir(pai, i, o); else porPos[k] = i; }
    var grupos = new Dictionary<int, List<int>>();
    for (int i = 0; i < vs.Length; i++) { int r = Raiz(pai, i); if (!grupos.TryGetValue(r, out var l)) grupos[r] = l = new List<int>(); l.Add(i); }
    foreach (var g in grupos.Values) Linha(vs, g);
  }

  static void Linha(Vector3[] vs, List<int> g) {
    if (g.Count < 6) return;
    var cen = Vector3.zero; foreach (var i in g) cen += vs[i]; cen /= g.Count;
    int a = g[0]; float da = -1f; foreach (var i in g) { float d = (vs[i] - cen).sqrMagnitude; if (d > da) { da = d; a = i; } }
    int b = a; float db = -1f; foreach (var i in g) { float d = (vs[i] - vs[a]).sqrMagnitude; if (d > db) { db = d; b = i; } }
    var eixo = vs[b] - vs[a]; float L = eixo.magnitude; if (L < 0.8f) return;   // isolador, presilha: não é cabo
    eixo /= L;
    int n = Mathf.Clamp(Mathf.CeilToInt(L / 1f), 1, 80);
    var soma = new Vector3[n + 1]; var cont = new int[n + 1];
    foreach (var i in g) { float t = Mathf.Clamp01(Vector3.Dot(vs[i] - vs[a], eixo) / L); int k = Mathf.RoundToInt(t * n); soma[k] += vs[i]; cont[k]++; }
    var pts = new List<Vector3>(); for (int k = 0; k <= n; k++) if (cont[k] > 0) pts.Add(soma[k] / cont[k]);
    if (pts.Count < 2) return;
    // grossura: é cabo (fino), não peça (trafo, caixa)
    float esp = 0f; foreach (var i in g) { float dm = float.MaxValue; for (int k = 0; k + 1 < pts.Count; k++) dm = Mathf.Min(dm, Dist(vs[i], pts[k], pts[k + 1])); esp = Mathf.Max(esp, dm); }
    if (esp > 0.35f) return;
    fios.Add(pts.ToArray());
  }

  static float Dist(Vector3 p, Vector3 a, Vector3 b) { var ab = b - a; float l2 = ab.sqrMagnitude; float t = l2 > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f; return Vector3.Distance(p, a + ab * t); }
  static int Raiz(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
  static void Unir(int[] p, int a, int b) { a = Raiz(p, a); b = Raiz(p, b); if (a != b) p[a] = b; }

  // ------------------------------------------------------------------ postes
  static void Postes(Transform raiz, params string[] pre) {
    if (raiz == null) { log.Append("faltou poste; "); return; }
    int antes = postes.Count;
    foreach (Transform t in raiz) {
      if (!Nome(t, pre)) continue;
      if (t.name.StartsWith("Postes") && t.GetComponent<MeshFilter>() == null) { foreach (Transform f in t) Poste(f); }   // grupo (Postes_ornamentais): cada filho é um
      else Poste(t);
    }
    log.Append($"{raiz.name}{(pre != null && pre.Length > 0 && pre[0] != null ? "/" + pre[0] : "")}: {postes.Count - antes} postes; ");
  }

  static void Poste(Transform t) {
    var cap = t.GetComponent<CapsuleCollider>();
    if (cap != null && cap.direction == 1) {
      var c = t.TransformPoint(cap.center); float h = cap.height * Mathf.Abs(t.lossyScale.y) * 0.5f;
      postes.Add(new[] { c.x, c.z, c.y - h, c.y + h, cap.radius * Mathf.Max(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.z)) });
      return;
    }
    var mfs = t.GetComponentsInChildren<MeshFilter>(true); if (mfs.Length == 0) { semMalha++; return; }
    var vs = new List<Vector3>();
    foreach (var mf in mfs) { if (mf.sharedMesh == null) continue; malhasPoste++; var M = mf.transform.localToWorldMatrix; foreach (var v in mf.sharedMesh.vertices) vs.Add(M.MultiplyPoint3x4(v)); }
    if (vs.Count < 4) return;
    float y0 = float.MaxValue; foreach (var v in vs) y0 = Mathf.Min(y0, v.y);
    // a base (último meio metro de baixo) dá o eixo e a grossura do poste
    var bmin = new Vector2(float.MaxValue, float.MaxValue); var bmax = -bmin;
    foreach (var v in vs) if (v.y < y0 + 0.5f) { bmin = Vector2.Min(bmin, new Vector2(v.x, v.z)); bmax = Vector2.Max(bmax, new Vector2(v.x, v.z)); }
    var eixo = (bmin + bmax) * 0.5f; float r = Mathf.Clamp(Mathf.Min(bmax.x - bmin.x, bmax.y - bmin.y) * 0.5f, 0.08f, 0.35f);
    float y1 = y0; foreach (var v in vs) if (Vector2.Distance(new Vector2(v.x, v.z), eixo) < 0.6f) y1 = Mathf.Max(y1, v.y);
    if (y1 - y0 < 2f) return;   // não é poste (base, banco)
    postes.Add(new[] { eixo.x, eixo.y, y0, y1, r });
  }
}
