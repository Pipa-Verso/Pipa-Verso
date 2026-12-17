// t06 (12/11/2026, janelas acesas à noite): mede os VIDROS das casas e prédios da ReeloCity e grava
// Assets/PipaVerse/Resources/Noite/janelas_noite.bytes (lido pelo JanelasNoite.cs). Não muda a cena (abre aditiva se precisar e fecha sem gravar).
// Por vidro: centro (1,2 cm à frente da face de fora), normal para fora, "cima", largura, altura, grupo (casa/prédio), janela (vidros juntos).
// @MODO@ = "seco" (só relatório) ou "gravar".
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.Linq; using System.Text.RegularExpressions; using System.IO;
public static class Script {
  const string MODO = "@MODO@";
  static readonly Regex VIDRO = new Regex("vidro|glass|vidrio|window|janela", RegexOptions.IgnoreCase);
  static readonly Regex NAO_MAT = new Regex("guarda|carglass|fibra|metal|abas|borda|moldura|frame|grade|alumin|steel|profil|blk|esquadria|caixilho|isolador|vitrine|loja|reelopipas|mecanica", RegexOptions.IgnoreCase);
  static readonly Regex NAO_CAMINHO = new Regex("interior|vitrine|lod1|lod2|_lod|veicul|carro|onibus|prologo|quarto", RegexOptions.IgnoreCase);
  const float AFASTA = 0.012f;

  class Patch { public Vector3[] v; public Vector3 n; }
  struct Vid { public Vector3 c, n, up; public float w, h, prof; public int grupo, jan; }
  static readonly Dictionary<(Mesh, int), List<Patch>> cache = new Dictionary<(Mesh, int), List<Patch>>();
  static System.Text.StringBuilder log = new System.Text.StringBuilder();

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var path = "Assets/PipaVerse/Cenas/ReeloCity.unity";
    var cena = SceneManager.GetSceneByPath(path); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); abri = true; }
    try { return Medir(cena); }
    finally { if (abri) EditorSceneManager.CloseScene(cena, true); cache.Clear(); }
  }

  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

  /// <summary>Raiz da casa/prédio: o ancestral mais alto com LODGroup; sem LODGroup, o filho direto de um pai com ≥ 20 filhos.</summary>
  static Transform RaizGrupo(Transform t) {
    Transform lod = null, cheio = null;
    for (var p = t; p != null; p = p.parent) {
      if (p.GetComponent<LODGroup>() != null) lod = p;
      if (cheio == null && p.parent != null && p.parent.childCount >= 20) cheio = p;
    }
    return lod ?? cheio ?? t;
  }

  static List<Patch> Patches(Mesh m, int sub) {
    if (cache.TryGetValue((m, sub), out var r)) return r;
    r = new List<Patch>(); cache[(m, sub)] = r;
    var vs = m.vertices; var tr = m.GetTriangles(sub); if (tr.Length == 0) return r;
    // solda por posição (0,5 mm)
    var solda = new Dictionary<Vector3Int, int>(); var id = new int[vs.Length];
    for (int i = 0; i < vs.Length; i++) { var k = Vector3Int.RoundToInt(vs[i] * 2000f); if (!solda.TryGetValue(k, out var s)) solda[k] = s = solda.Count; id[i] = s; }
    var pai = Enumerable.Range(0, solda.Count).ToArray();
    int Ach(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
    for (int t = 0; t < tr.Length; t += 3) { int a = Ach(id[tr[t]]), b = Ach(id[tr[t + 1]]), c = Ach(id[tr[t + 2]]); pai[b] = a; pai[Ach(c)] = a; }
    // por componente → grupos de normal
    var porComp = new Dictionary<int, List<(Vector3 n, List<int> tris)>>();
    for (int t = 0; t < tr.Length; t += 3) {
      Vector3 a = vs[tr[t]], b = vs[tr[t + 1]], c = vs[tr[t + 2]]; var cr = Vector3.Cross(b - a, c - a); if (cr.sqrMagnitude < 1e-14f) continue;
      var n = cr.normalized; int comp = Ach(id[tr[t]]);
      if (!porComp.TryGetValue(comp, out var gs)) porComp[comp] = gs = new List<(Vector3, List<int>)>();
      int gi = -1; for (int g = 0; g < gs.Count; g++) if (Vector3.Dot(gs[g].n, n) > 0.9f) { gi = g; break; }
      if (gi < 0) { gs.Add((n, new List<int>())); gi = gs.Count - 1; }
      gs[gi].tris.Add(t);
    }
    foreach (var gs in porComp.Values) foreach (var g in gs) {
      var hs = new HashSet<int>(); var nn = Vector3.zero;
      foreach (int t in g.tris) { hs.Add(tr[t]); hs.Add(tr[t + 1]); hs.Add(tr[t + 2]); nn += Vector3.Cross(vs[tr[t + 1]] - vs[tr[t]], vs[tr[t + 2]] - vs[tr[t]]); }
      r.Add(new Patch { v = hs.Select(i => vs[i]).ToArray(), n = nn.normalized });
    }
    return r;
  }

  /// <summary>Patch local → vidro(s) no mundo; fora = direção para fora (zero = decidir depois).</summary>
  static void Vidros(Patch p, Matrix4x4 M, Vector3 centroGrupo, int grupo, List<Vid> saida, ref int descartados) {
    var n = M.inverse.transpose.MultiplyVector(p.n).normalized;
    if (Mathf.Abs(n.y) > 0.4f) { descartados++; return; }
    n.y = 0; n.Normalize();
    var w = new Vector3[p.v.Length]; var cen = Vector3.zero;
    for (int i = 0; i < w.Length; i++) { w[i] = M.MultiplyPoint3x4(p.v[i]); cen += w[i]; }
    cen /= w.Length;
    var fora = cen - centroGrupo; fora.y = 0;
    if (Vector3.Dot(fora, n) < 0) n = -n;
    var dir = Vector3.Cross(Vector3.up, n).normalized; var up = Vector3.up;
    float r0 = 1e9f, r1 = -1e9f, u0 = 1e9f, u1 = -1e9f, d1 = -1e9f;
    foreach (var x in w) { float a = Vector3.Dot(x, dir), b = Vector3.Dot(x, up), d = Vector3.Dot(x, n); r0 = Mathf.Min(r0, a); r1 = Mathf.Max(r1, a); u0 = Mathf.Min(u0, b); u1 = Mathf.Max(u1, b); d1 = Mathf.Max(d1, d); }
    float L = r1 - r0, H = u1 - u0;
    if (L < 0.22f || H < 0.22f || L * H < 0.08f) { descartados++; return; }
    if (L > 40f || H > 60f) { descartados++; return; }
    // vidro grande (fachada de vidro): ladrilhos de ~2,6 × 3 m (um cômodo por andar)
    int nx = Mathf.Max(1, Mathf.CeilToInt(L / 3.2f)), ny = Mathf.Max(1, Mathf.CeilToInt(H / 3.4f));
    float cl = L / nx, ch = H / ny, enc = nx * ny > 1 ? 0.86f : 0.97f;
    for (int ix = 0; ix < nx; ix++) for (int iy = 0; iy < ny; iy++) {
      var c = dir * (r0 + cl * (ix + 0.5f)) + up * (u0 + ch * (iy + 0.5f)) + n * (d1 + AFASTA);
      saida.Add(new Vid { c = c, n = n, up = up, w = cl * enc, h = ch * enc, prof = d1, grupo = grupo, jan = -1 });
    }
  }

  static string Medir(Scene cena) {
    var t0 = System.DateTime.Now;
    var vids = new List<Vid>(); int descartados = 0, rends = 0, rendsVidro = 0; var grupos = new Dictionary<Transform, int>();
    var matsUsados = new Dictionary<string, int>(); var porRaiz = new Dictionary<string, int>();
    var lodAlto = new HashSet<Renderer>();
    foreach (var r in cena.GetRootGameObjects()) foreach (var lg in r.GetComponentsInChildren<LODGroup>(true)) { var ls = lg.GetLODs(); for (int i = 1; i < ls.Length; i++) foreach (var x in ls[i].renderers) if (x) lodAlto.Add(x); }
    foreach (var raiz in cena.GetRootGameObjects()) {
      if (!raiz.activeInHierarchy) continue;
      foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(false)) {
        rends++;
        if (!mr.enabled || lodAlto.Contains(mr)) continue;
        var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
        var mats = mr.sharedMaterials; bool tem = false;
        for (int s = 0; s < mats.Length; s++) if (mats[s] != null && VIDRO.IsMatch(mats[s].name) && !NAO_MAT.IsMatch(mats[s].name)) { tem = true; break; }
        if (!tem) continue;
        var cam = Caminho(mr.transform); if (NAO_CAMINHO.IsMatch(cam)) continue;
        rendsVidro++;
        var g = RaizGrupo(mr.transform);
        if (!grupos.TryGetValue(g, out int gid)) grupos[g] = gid = grupos.Count;
        // centro do grupo: caixa de todos os renderers da casa/prédio
        var bb = new Bounds(mr.bounds.center, Vector3.zero); foreach (var x in g.GetComponentsInChildren<Renderer>(false)) bb.Encapsulate(x.bounds);
        var mesh = mf.sharedMesh; var M = mr.transform.localToWorldMatrix;
        int antes = vids.Count;
        for (int s = 0; s < mats.Length && s < mesh.subMeshCount; s++) {
          if (mats[s] == null || !VIDRO.IsMatch(mats[s].name) || NAO_MAT.IsMatch(mats[s].name)) continue;
          matsUsados[mats[s].name] = matsUsados.TryGetValue(mats[s].name, out var q) ? q + 1 : 1;
          foreach (var p in Patches(mesh, s)) Vidros(p, M, bb.center, gid, vids, ref descartados);
        }
        var k = string.Join("/", cam.Split('/').Take(2)); porRaiz[k] = (porRaiz.TryGetValue(k, out var q2) ? q2 : 0) + vids.Count - antes;
      }
    }
    // (aberturas instanciadas da Vila: @ABERTURAS@)
    int nAbert = Aberturas(vids, grupos.Count, ref descartados, porRaiz);

    // dedup: mesma casa, mesmo plano (±6 cm) e sobreposição ≥ 60 % da menor → fica o de fora
    var final = new List<Vid>(); var porGrupo = vids.GroupBy(v => v.grupo);
    int dup = 0, nj = 0;
    foreach (var gg in porGrupo) {
      var l = gg.OrderByDescending(v => v.prof).ToList(); var ok = new List<Vid>();
      foreach (var v in l) {
        bool repetido = false;
        foreach (var o in ok) {
          if (Vector3.Dot(o.n, v.n) < 0.95f) continue;
          if (Mathf.Abs(Vector3.Dot(o.c - v.c, v.n)) > 0.12f) continue;
          var dir = Vector3.Cross(Vector3.up, v.n).normalized;
          float dx = Mathf.Abs(Vector3.Dot(o.c - v.c, dir)), dy = Mathf.Abs(o.c.y - v.c.y);
          float ox = Mathf.Max(0, (o.w + v.w) / 2 - dx), oy = Mathf.Max(0, (o.h + v.h) / 2 - dy);
          if (ox * oy >= 0.6f * Mathf.Min(o.w * o.h, v.w * v.h)) { repetido = true; break; }
        }
        if (repetido) { dup++; continue; }
        ok.Add(v);
      }
      // janelas: vidros vizinhos no mesmo plano (vão ≤ 25 cm) formam uma janela
      var jan = new int[ok.Count]; for (int i = 0; i < jan.Length; i++) jan[i] = i;
      int A(int x) { while (jan[x] != x) x = jan[x] = jan[jan[x]]; return x; }
      for (int i = 0; i < ok.Count; i++) for (int j = i + 1; j < ok.Count; j++) {
        Vid a = ok[i], b = ok[j]; if (Vector3.Dot(a.n, b.n) < 0.95f || Mathf.Abs(Vector3.Dot(a.c - b.c, a.n)) > 0.15f) continue;
        if (a.w > 2.6f || b.w > 2.6f) continue;   // ladrilho de fachada de vidro = cômodo próprio
        var dir = Vector3.Cross(Vector3.up, a.n).normalized;
        float gx = Mathf.Abs(Vector3.Dot(a.c - b.c, dir)) - (a.w + b.w) / 2, gy = Mathf.Abs(a.c.y - b.c.y) - (a.h + b.h) / 2;
        if (gx < 0.25f && gy < 0.25f) jan[A(j)] = A(i);
      }
      var ids = new Dictionary<int, int>();
      for (int i = 0; i < ok.Count; i++) { int raizJ = A(i); if (!ids.TryGetValue(raizJ, out int jj)) ids[raizJ] = jj = nj++; var v = ok[i]; v.jan = jj; final.Add(v); }
    }
    var txt = new System.Text.StringBuilder();
    txt.Append($"t06 bake {System.DateTime.Now:HH:mm:ss} ({(System.DateTime.Now - t0).TotalSeconds:F0}s): renderers {rends}, com vidro {rendsVidro}, grupos {final.Select(v => v.grupo).Distinct().Count()}, ");
    txt.Append($"vidros brutos {vids.Count} (aberturas {nAbert}), descartados {descartados}, repetidos {dup}, FINAL {final.Count} vidros em {nj} janelas\n");
    txt.Append("materiais: " + string.Join(", ", matsUsados.OrderByDescending(x => x.Value).Select(x => x.Key + "×" + x.Value)) + "\n");
    txt.Append("por raiz:\n" + string.Join("\n", porRaiz.OrderByDescending(x => x.Value).Select(x => $"  {x.Value} {x.Key}")) + "\n");
    txt.Append(log);
    var dirOut = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t06_janelas_noite/";
    File.WriteAllText(dirOut + "bake_" + MODO + ".txt", txt.ToString());
    // amostra para conferência (csv)
    File.WriteAllLines(dirOut + "bake_vidros.csv", new[] { "x;y;z;nx;nz;w;h;grupo;jan" }.Concat(final.Select(v => string.Join(";", new[] { v.c.x, v.c.y, v.c.z, v.n.x, v.n.z, v.w, v.h }.Select(f => f.ToString("F2", System.Globalization.CultureInfo.InvariantCulture))) + $";{v.grupo};{v.jan}")));
    if (MODO == "gravar") {
      var ms = new MemoryStream(); var bw = new BinaryWriter(ms);
      bw.Write(final.Count);
      foreach (var v in final) { bw.Write(v.c.x); bw.Write(v.c.y); bw.Write(v.c.z); bw.Write(v.n.x); bw.Write(v.n.y); bw.Write(v.n.z); bw.Write(v.up.x); bw.Write(v.up.y); bw.Write(v.up.z); bw.Write(v.w); bw.Write(v.h); bw.Write(v.grupo); bw.Write(v.jan); }
      Directory.CreateDirectory("Assets/PipaVerse/Resources/Noite");
      File.WriteAllBytes("Assets/PipaVerse/Resources/Noite/janelas_noite.bytes", ms.ToArray());
      AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/Noite/janelas_noite.bytes");
      txt.Append($"GRAVADO {ms.Length} bytes\n");
    }
    return txt.ToString().Substring(0, Mathf.Min(1500, txt.Length));
  }

  /// <summary>
  /// Janelas da Vila desenhadas por instância (AberturasInstanciadas): a peça é janela inteira (caixilho+vidro, um material só).
  /// Vidro = face plana grande da peça virada para o eixo fino (≥ 12 % da face da peça); fora = lado em que o raio horizontal anda mais
  /// (dentro bate na parede do fundo da casa). Grupo = lote de 7 m.
  /// </summary>
  static int Aberturas(List<Vid> vids, int grupo0, ref int descartados, Dictionary<string, int> porRaiz) {
    Physics.SyncTransforms();
    int n0 = vids.Count; var grupoLote = new Dictionary<Vector2Int, int>(); int semFora = 0;
    var re = new Regex("janela|window|vitro|basculante", RegexOptions.IgnoreCase);
    foreach (var a in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (a.Dados == null || a.Pecas == null) continue;
      var b = a.Dados.bytes; int pp = 0;
      for (int q = 0; q < a.Pecas.Length && pp < b.Length; q++) {
        var pc = a.Pecas[q]; int n = System.BitConverter.ToInt32(b, pp); pp += 4;
        var me = pc.Perto; bool janela = me != null && re.IsMatch(me.name);
        log.Append($"  ABERT {a.name}[{q}] {(me ? me.name : "-")} n={n} sub={(me ? me.subMeshCount : 0)} tam={(me ? me.bounds.size.ToString("F2") : "-")} janela={janela}\n");
        if (!janela) { pp += n * 64; continue; }
        // faces candidatas (local)
        var bs = me.bounds.size; int fino = bs.x < bs.y && bs.x < bs.z ? 0 : bs.y < bs.z ? 1 : 2;
        float faceArea = fino == 0 ? bs.y * bs.z : fino == 1 ? bs.x * bs.z : bs.x * bs.y;
        var cand = new List<Patch>();
        for (int s = 0; s < me.subMeshCount; s++) foreach (var p in Patches(me, s)) {
          if (Mathf.Abs(p.n[fino]) < 0.95f || p.v.Length > 6) continue;   // vidro = placa de 4 cantos; caixilho é anel (muitos vértices)
          var mn = p.v[0]; var mx = p.v[0]; foreach (var v in p.v) { mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); }
          var e = mx - mn; float area = fino == 0 ? e.y * e.z : fino == 1 ? e.x * e.z : e.x * e.y;
          if (area >= 0.12f * faceArea) cand.Add(p);
        }
        log.Append($"     candidatas {cand.Count}\n");
        var ax = fino == 0 ? Vector3.right : fino == 1 ? Vector3.up : Vector3.forward;
        var lidas = new List<(Matrix4x4 M, Vector3 centro, float sinal)>(); int pos = 0, neg = 0;
        for (int i = 0; i < n; i++) {
          var M = new Matrix4x4(); for (int k = 0; k < 16; k++) { M[k / 4, k % 4] = System.BitConverter.ToSingle(b, pp); pp += 4; }
          var centro = M.MultiplyPoint3x4(me.bounds.center);
          var eixo = M.MultiplyVector(ax); eixo.y = 0;
          if (eixo.sqrMagnitude < 1e-6f) { descartados++; continue; }
          eixo.Normalize();
          float dA = Physics.Raycast(centro + eixo * 0.25f, eixo, out var hA, 14f) ? hA.distance : 99f;
          float dB = Physics.Raycast(centro - eixo * 0.25f, -eixo, out var hB, 14f) ? hB.distance : 99f;
          float sinal = Mathf.Abs(dA - dB) < 0.5f ? 0f : dA > dB ? 1f : -1f;   // dentro é o lado curto (parede do fundo)
          if (sinal > 0) pos++; else if (sinal < 0) neg++;
          lidas.Add((M, centro, sinal));
        }
        // a peça é sempre colocada do mesmo jeito na parede: sem raio decisivo, vale o lado da maioria (se ≥ 85 %)
        float maioria = pos + neg >= 10 && Mathf.Max(pos, neg) >= 0.85f * (pos + neg) ? (pos > neg ? 1f : -1f) : 0f;
        log.Append($"     lado de fora pelo raio: +{pos} / -{neg}; sem raio {lidas.Count - pos - neg} → maioria {maioria}
");
        foreach (var (M, centro, s0) in lidas) {
          float sinal = s0 != 0 ? s0 : maioria;
          if (sinal == 0) { semFora++; continue; }
          var fora = M.MultiplyVector(ax) * sinal; fora.y = 0; fora.Normalize();
          var lote = new Vector2Int(Mathf.FloorToInt(centro.x / 7f), Mathf.FloorToInt(centro.z / 7f));
          if (!grupoLote.TryGetValue(lote, out int g)) grupoLote[lote] = g = grupo0 + 100000 + grupoLote.Count;
          if (cand.Count > 0) { foreach (var p in cand) Vidros(p, M, centro - fora * 5f, g, vids, ref descartados); continue; }
          // janela sem placa de vidro (Vila: folhas, grade e caixilho): luz no fundo da peça, 1,2 cm à frente da face de dentro —
          // caixilho, folhas e grade ficam todos na frente da luz
          var bmin = me.bounds.min; var bmax = me.bounds.max; float zin = (sinal > 0 ? bmin[fino] : bmax[fino]) + sinal * 0.012f;
          int a1 = (fino + 1) % 3, a2 = (fino + 2) % 3; var vs4 = new Vector3[4]; int kq = 0;
          foreach (var s1 in new[] { 0, 1 }) foreach (var s2 in new[] { 0, 1 }) {
            var v = Vector3.zero; v[fino] = zin;
            v[a1] = s1 == 0 ? bmin[a1] + 0.04f : bmax[a1] - 0.04f; v[a2] = s2 == 0 ? bmin[a2] + 0.04f : bmax[a2] - 0.04f; vs4[kq++] = v; }
          Vidros(new Patch { v = vs4, n = ax * sinal }, M, centro - fora * 5f, g, vids, ref descartados);
        }
      }
    }
    log.Append($"  aberturas: {vids.Count - n0} vidros, sem lado de fora definido {semFora}\n");
    porRaiz["AberturasInstanciadas"] = vids.Count - n0;
    return vids.Count - n0;
  }
}
