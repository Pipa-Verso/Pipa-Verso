using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 v3 (21/10/2026): varredura de "preso" com a cápsula do jogador + conserto local medido.
// ARG: acao;conjunto;gi0;gi1   acao = medir | simular | aplicar ; conjunto = 24 | fachada | troncos
//  24      = 24 direções × 2 velocidades por prédio (a varredura das rodadas anteriores)
//  fachada = sondas a cada 2 m ao longo de TODA a fachada, de frente e a ±45°, 6 e 11 m/s (entra em cada vão de porta/loja)
//  troncos = passar entre tronco/poste e parede
// Conserto (simular/aplicar): para cada sonda presa, os colisores de malha encostados na cápsula ganham colisão de face dupla
// (forma exata, não fecha vão); se não resolver, tenta casco convexo SEM perder espaço onde se ficava em pé; só aceita a opção
// que solta a sonda e não cria preso novo no mesmo prédio. Salva só em "aplicar" e só se tudo passar.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  const string DIR = "Assets/PipaVerse/Cenario/Colisao_T14/FaceDupla";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly Vector3 PE0 = Vector3.up * 0.52f, PE1 = Vector3.up * 1.52f;
  class Sonda { public string u, tipo; public Vector3 ini, m; public float passo, maxD; public int max; }
  static GameObject GO; static CharacterController CC;

  static bool Testar(Sonda s, out Vector3 bate, out float sai) {
    GO.transform.position = s.ini; Physics.SyncTransforms(); int enc = 0;
    for (int i = 0; i < s.max; i++) {
      var antes = GO.transform.position; CC.Move(s.m * s.passo + Vector3.down * 0.35f);
      var mv = GO.transform.position - antes; mv.y = 0;
      if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0;
      if (Vector3.Dot(GO.transform.position - s.ini, s.m) > s.maxD) break;
    }
    bate = GO.transform.position; sai = 0f; var lado = Vector3.Cross(Vector3.up, s.m);
    foreach (var e in new[] { -s.m, lado, -lado, (-s.m + lado).normalized, (-s.m - lado).normalized }) {
      GO.transform.position = bate; Physics.SyncTransforms();
      for (int i = 0; i < 25; i++) CC.Move(e * 0.12f + Vector3.down * 0.35f);
      var dd = GO.transform.position - bate; dd.y = 0; sai = Mathf.Max(sai, dd.magnitude); if (sai > 1.0f) break;
    }
    return sai < 0.25f;
  }
  static bool Coberto(Vector3 p) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, MASK, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
  static bool Chao(ref Vector3 p, float y0) {
    if (!Physics.Raycast(new Vector3(p.x, y0 + 2.5f, p.z), Vector3.down, out var hc, 8f, MASK, QueryTriggerInteraction.Ignore)) return false;
    p.y = hc.point.y + 0.03f;
    if (Physics.CheckCapsule(p + Vector3.up * 0.34f, p + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) return false;
    return !Coberto(p);
  }

  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_Centro/Terraco_*",
    "ReeloCityBairros/Bairro_LajeNova/Predio_*","ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Quarteirao*",
    "ReeloCityBairros/Bairro_Praca/Zeladoria*","ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pad = g.Substring(i + 1);
    if (pad.EndsWith("*")) { string pre = pad.TrimEnd('*'); foreach (Transform c in pai.transform) if (c.name.StartsWith(pre)) yield return c; }
    else { var t = pai.transform.Find(pad); if (t) yield return t; }
  }
  static bool Limites(Transform u, out Bounds b) {
    b = default; var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) return false;
    b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds); return b.size.y >= 2.2f;
  }
  static void Gerar(Transform u, string conj, List<Sonda> res) {
    if (!Limites(u, out var b)) return; string nome = Caminho(u);
    if (conj == "24") {
      for (int k = 0; k < 24; k++) foreach (var passo in new[] { 0.12f, 0.22f }) {
        float a = k * 15f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z; var lado0 = Vector3.Cross(Vector3.up, d);
        var alvo = new Vector3(b.center.x, 0, b.center.z) + (k % 2 == 1 ? lado0 * (Mathf.Abs(lado0.x) * b.extents.x + Mathf.Abs(lado0.z) * b.extents.z) * 0.7f : Vector3.zero);
        var ini = alvo + d * (ext + 2.0f); if (!Chao(ref ini, b.min.y)) continue;
        res.Add(new Sonda { u = nome, tipo = $"dir{k * 15}", ini = ini, m = -d, passo = passo, maxD = ext + 4f, max = 400 });
      }
    } else if (conj == "fachada") {
      var lados = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
      foreach (var n in lados) {
        var t = Vector3.Cross(Vector3.up, n); float en = Mathf.Abs(n.x) * b.extents.x + Mathf.Abs(n.z) * b.extents.z, et = Mathf.Abs(t.x) * b.extents.x + Mathf.Abs(t.z) * b.extents.z;
        var c0 = new Vector3(b.center.x, 0, b.center.z) + n * (en + 2.5f);
        for (float s = -et + 0.75f; s <= et - 0.75f + 0.01f; s += 2.0f) foreach (var ang in new[] { 0f, 45f, -45f }) {
          var ini = c0 + t * s; if (!Chao(ref ini, b.min.y)) continue;
          var m = Quaternion.Euler(0, ang, 0) * (-n);
          foreach (var passo in new[] { 0.12f, 0.22f })
            res.Add(new Sonda { u = nome, tipo = $"fachada n{n.x:F0},{n.z:F0} s{s:F1} a{ang:F0}", ini = ini, m = m, passo = passo, maxD = 2.5f + 10f, max = 120 });
        }
      }
    }
  }
  static void GerarTroncos(List<Sonda> res) {
    foreach (var l in System.IO.File.ReadAllLines(PASTA + "troncos_colados.txt")) {
      var p = l.Split('\t'); var tgo = GameObject.Find(p[0]); if (!tgo) continue; var cap = tgo.GetComponent<CapsuleCollider>(); if (!cap) continue;
      var b = cap.bounds; var c = new Vector3(b.center.x, b.min.y, b.center.z); float r = Mathf.Max(b.extents.x, b.extents.z);
      float melhorD = 9; Vector3 n = Vector3.zero;
      for (int k = 0; k < 24; k++) { var d = Quaternion.Euler(0, k * 15, 0) * Vector3.forward;
        foreach (var h in Physics.RaycastAll(c + Vector3.up * 1.0f + d * (r + 0.01f), d, 1.5f, MASK, QueryTriggerInteraction.Ignore)) if (h.collider != cap && h.collider.bounds.size.y > 2f && h.distance < melhorD) { melhorD = h.distance; n = -h.normal; n.y = 0; n.Normalize(); } }
      if (n == Vector3.zero) continue;
      var t = Vector3.Cross(Vector3.up, n).normalized; var fenda = c + n * (r + melhorD * 0.5f);
      var casos = new List<(Vector3, Vector3)>();
      foreach (var s in new[] { 1f, -1f }) { casos.Add((fenda + t * s * 3f, -t * s)); casos.Add((c - n * 2.5f + t * s * 1.5f, (fenda - (c - n * 2.5f + t * s * 1.5f)).normalized)); }
      foreach (var (ini0, dir) in casos) foreach (var passo in new[] { 0.12f, 0.22f }) {
        var ini = ini0; if (!Physics.Raycast(ini + Vector3.up * 2f, Vector3.down, out var hc, 4f, MASK, QueryTriggerInteraction.Ignore)) continue; ini.y = hc.point.y + 0.03f;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
        var dd = dir; dd.y = 0; dd.Normalize();
        res.Add(new Sonda { u = p[0], tipo = "tronco", ini = ini, m = dd, passo = passo, maxD = 99f, max = 40 });
      }
    }
  }

  // ===== conserto =====
  static readonly Dictionary<Mesh, Mesh> DUP = new Dictionary<Mesh, Mesh>();
  static bool EhDupla(Mesh m) => m && (m.name.EndsWith("_T14dupla") || m.name.StartsWith("colisao_face_dupla"));
  static void Ler(Mesh s, out Vector3[] v, out int[] t) {
    if (s.isReadable) { v = s.vertices; t = s.triangles; return; }
    using (var arr = Mesh.AcquireReadOnlyMeshData(s)) { var d = arr[0]; var nv = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(nv); v = nv.ToArray(); nv.Dispose();
      var l = new List<int>(); for (int k = 0; k < d.subMeshCount; k++) { var sm = d.GetSubMesh(k); if (sm.topology != MeshTopology.Triangles) continue; var ix = new Unity.Collections.NativeArray<int>(sm.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, k); l.AddRange(ix); ix.Dispose(); } t = l.ToArray(); }
  }
  static Mesh Dupla(Mesh s) {
    if (DUP.TryGetValue(s, out var r0)) return r0;
    var m = new Mesh(); m.name = s.name + "_T14dupla"; Ler(s, out var v, out var t); if (v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    var r = new int[t.Length * 2]; System.Array.Copy(t, r, t.Length);
    for (int i = 0; i < t.Length; i += 3) { r[t.Length + i] = t[i]; r[t.Length + i + 1] = t[i + 2]; r[t.Length + i + 2] = t[i + 1]; }
    m.vertices = v; m.triangles = r; m.RecalculateBounds(); DUP[s] = m; return m;
  }
  static List<Vector3> PontosLivres(IEnumerable<Collider> cols) {
    var pts = new List<Vector3>();
    foreach (var col in cols) {
      var b = col.bounds; b.Expand(new Vector3(0.7f, 0, 0.7f));
      float passo = 0.3f; while ((b.size.x / passo) * (b.size.z / passo) > 6000) passo *= 1.25f;
      for (float x = b.min.x; x <= b.max.x; x += passo) for (float z = b.min.z; z <= b.max.z; z += passo) {
        var o = new Vector3(x, b.max.y + 0.5f, z);
        foreach (var h in Physics.RaycastAll(o, Vector3.down, b.size.y + 2.5f, MASK, QueryTriggerInteraction.Ignore)) {
          if (h.normal.y < 0.7f) continue; var f = h.point; if (f.y < b.min.y - 1.0f) continue;
          if (Physics.CheckCapsule(f + PE0, f + PE1, 0.30f, MASK, QueryTriggerInteraction.Ignore)) continue;
          pts.Add(f);
        }
      }
    }
    return pts;
  }
  static int Perdidos(List<Vector3> pts, HashSet<Collider> alvo) {
    int n = 0; foreach (var f in pts) if (Physics.OverlapCapsule(f + PE0, f + PE1, 0.30f, MASK, QueryTriggerInteraction.Ignore).Any(c => alvo.Contains(c))) n++; return n;
  }
  class Mud { public MeshCollider mc; public Mesh meshAntes; public bool cvxAntes; public string tipo; }

  public static string Run() {
    // ARG: simular | aplicar. Devolve a Palmeira_362 e a Arvore_278 à posição ORIGINAL (a 1ª rodada as tinha afastado da parede)
    // e mede: troncos + as 24 direções e a fachada dos prédios vizinhos. Só salva se der 0 preso.
    string acao = "@ARG@"; var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    GO = new GameObject("t14_cc_tmp"); GO.hideFlags = HideFlags.HideAndDontSave; GO.layer = 9;
    CC = GO.AddComponent<CharacterController>(); CC.radius = 0.32f; CC.height = 1.84f; CC.center = new Vector3(0, 0.92f, 0); CC.stepOffset = 0.2f; CC.slopeLimit = 50; CC.skinWidth = 0.02f; CC.minMoveDistance = 0;
    var arv = new[] { ("ReeloCityBairros/Bairro_Centro/Palmeira_362", new Vector3(421.800f, 0.150f, 349.239f)), ("ReeloCityBairros/Bairro_Centro/Arvore_278", new Vector3(390.040f, 0.150f, 389.020f)) };
    var antes = new List<(Transform, Vector3)>(); var sb = new StringBuilder();
    foreach (var (c, p) in arv) { var t = GameObject.Find(c).transform; antes.Add((t, t.position)); sb.AppendLine($"{c}: {t.position.x:F3};{t.position.y:F3};{t.position.z:F3} -> {p.x:F3};{p.y:F3};{p.z:F3}"); t.position = p; }
    Physics.SyncTransforms();
    var sondas = new List<Sonda>(); GerarTroncos(sondas);
    foreach (var g in new[] { 4, 5 }) foreach (var u in Unidades(Grupos[g]).ToList()) { if (!Limites(u, out var bb)) continue; bool perto = arv.Any(x => bb.SqrDistance(x.Item2) < 25f); if (!perto) continue; Gerar(u, "24", sondas); Gerar(u, "fachada", sondas); }
    int presos = 0; foreach (var s in sondas) if (Testar(s, out var bt, out var sai)) { presos++; sb.AppendLine($"  PRESO {s.u} {s.tipo} v{s.passo / 0.02f:F0} pos=({bt.x:F2};{bt.y:F2};{bt.z:F2})"); }
    sb.Insert(0, $"arvores na posicao original: sondas={sondas.Count} PRESOS={presos}" + System.Environment.NewLine);
    if (acao == "aplicar" && presos == 0) { foreach (var (t, _) in antes) { Undo.RecordObject(t, "T14 arvore original"); EditorUtility.SetDirty(t); } EditorSceneManager.MarkSceneDirty(cena); sb.Insert(0, "APLICADO salvo=" + EditorSceneManager.SaveScene(cena) + System.Environment.NewLine); }
    else { foreach (var (t, p) in antes) t.position = p; Physics.SyncTransforms(); if (acao == "aplicar") sb.Insert(0, "NAO APLICADO" + System.Environment.NewLine); }
    Object.DestroyImmediate(GO);
    System.IO.File.WriteAllText(PASTA + "v3/arvores_" + acao + ".txt", sb.ToString());
    return sb.ToString().Replace("\"", "'");
  }
  static string Viz(Vector3 bate) => string.Join(",", Physics.OverlapCapsule(bate + Vector3.up * 0.05f, bate + Vector3.up * 2.3f, 0.5f, MASK, QueryTriggerInteraction.Ignore).Where(c => c != CC).Select(c => c.name + ((c is MeshCollider m && m.convex) ? "(CVX)" : (c is MeshCollider m2 && EhDupla(m2.sharedMesh)) ? "(DUPLA)" : "")).Distinct().Take(8));
}
