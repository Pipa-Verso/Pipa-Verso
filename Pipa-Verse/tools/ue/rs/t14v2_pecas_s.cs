using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 2ª tentativa (21/10/2026). ARG: simular | aplicar
// Problema da 1ª: casco convexo de peça com vão (porta de vidro do elevador T4/T10/T12, portas de enrolar, janelas) fecha o vão.
// Correção: colisor convexo que tira espaço onde antes se ficava em pé é trocado por UM COLISOR POR PEÇA CONEXA da malha
// (filhos "T14_col_N"); a peça conexa que ainda tirar espaço fica como MALHA (igual ao original). Mede antes de salvar:
// espaço perdido = 0, os 12 elevadores acessíveis, sondas PRESO.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  const string DIR = "Assets/PipaVerse/Cenario/Colisao_T14";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly Vector3 PE0 = Vector3.up * 0.52f, PE1 = Vector3.up * 1.52f;

  static List<Mesh> Componentes(Mesh me) {
    var v = me.vertices; var t = me.triangles; var id = new int[v.Length]; var mapa = new Dictionary<Vector3Int,int>();
    for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x*1000), Mathf.RoundToInt(v[i].y*1000), Mathf.RoundToInt(v[i].z*1000)); if (!mapa.TryGetValue(k, out var q)) { q = mapa.Count; mapa[k] = q; } id[i] = q; }
    var pai = Enumerable.Range(0, mapa.Count).ToArray();
    int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
    for (int i = 0; i < t.Length; i += 3) { int a = Raiz(id[t[i]]), b = Raiz(id[t[i+1]]), c = Raiz(id[t[i+2]]); pai[b] = a; pai[Raiz(c)] = a; }
    var grupos = new Dictionary<int, List<int>>();
    for (int i = 0; i < t.Length; i += 3) { int r = Raiz(id[t[i]]); if (!grupos.TryGetValue(r, out var l)) grupos[r] = l = new List<int>(); l.Add(t[i]); l.Add(t[i+1]); l.Add(t[i+2]); }
    var res = new List<Mesh>(); int n = 0;
    foreach (var g in grupos.Values) {
      var remap = new Dictionary<int,int>(); var vv = new List<Vector3>(); var tt = new int[g.Count];
      for (int i = 0; i < g.Count; i++) { if (!remap.TryGetValue(g[i], out var q)) { q = vv.Count; remap[g[i]] = q; vv.Add(v[g[i]]); } tt[i] = q; }
      var m = new Mesh(); m.name = me.name + "_T14_" + (n++); if (vv.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      m.SetVertices(vv); m.SetTriangles(tt, 0); m.RecalculateBounds(); res.Add(m);
    }
    return res;
  }
  static float Espessura(Mesh me, Transform tr) {
    var v = me.vertices; var t = me.triangles; var m = tr.localToWorldMatrix; var wv = v.Select(p => m.MultiplyPoint3x4(p)).ToArray();
    var dirs = new List<Vector3> { tr.right, tr.up, tr.forward };
    var tris = new List<(float, Vector3)>();
    for (int i = 0; i < t.Length; i += 3) { var c = Vector3.Cross(wv[t[i+1]] - wv[t[i]], wv[t[i+2]] - wv[t[i]]); if (c.sqrMagnitude > 1e-10f) tris.Add((c.magnitude, c.normalized)); }
    foreach (var x in tris.OrderByDescending(x => x.Item1).Take(24)) dirs.Add(x.Item2);
    float melhor = float.MaxValue;
    foreach (var d in dirs) { float lo = float.MaxValue, hi = float.MinValue; foreach (var p in wv) { float q = Vector3.Dot(p, d); if (q < lo) lo = q; if (q > hi) hi = q; } melhor = Mathf.Min(melhor, hi - lo); }
    return melhor;
  }
  static bool CascoOk(MeshCollider mc) {
    var b = mc.bounds; var c = b.center; float r = b.extents.magnitude + 1f;
    foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up, Vector3.down })
      if (mc.Raycast(new Ray(c + d * r, -d), out _, r * 2f)) return true;
    return false;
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
  static Dictionary<Collider, List<Vector3>> Perdido(List<Vector3> pts, HashSet<Collider> alvo) {
    var r = new Dictionary<Collider, List<Vector3>>();
    foreach (var f in pts) foreach (var c in Physics.OverlapCapsule(f + PE0, f + PE1, 0.30f, MASK, QueryTriggerInteraction.Ignore)) {
      if (!alvo.Contains(c)) continue;
      if (!r.TryGetValue(c, out var l)) r[c] = l = new List<Vector3>(); l.Add(f);
    }
    return r;
  }

  public static string Run() {
    string modo = "simular"; var t0 = System.DateTime.Now; var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var lista = new List<MeshCollider>();
    foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) {
      var p = l.Split('\t'); var go = GameObject.Find(p[0]); if (!go) continue;
      var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex) lista.Add(mc);
    }
    if (lista.Count < 2700) return "ERRO: convexos encontrados=" + lista.Count;
    // 1) estado ORIGINAL: pontos onde a cápsula ficava em pé
    foreach (var mc in lista) mc.convex = false; Physics.SyncTransforms();
    var pts = PontosLivres(lista.Cast<Collider>());
    // 2) estado da 1ª tentativa (convexo inteiro): quem tira espaço
    foreach (var mc in lista) mc.convex = true; Physics.SyncTransforms();
    var perd1 = Perdido(pts, new HashSet<Collider>(lista.Cast<Collider>()));
    var prob = perd1.Keys.Cast<MeshCollider>().ToList();
    // 3) problemáticos: um colisor por peça conexa
    var novos = new List<(MeshCollider orig, MeshCollider filho, Mesh m)>(); var cacheComp = new Dictionary<Mesh, List<Mesh>>();
    var planas = 0;
    foreach (var mc in prob) {
      mc.convex = false; mc.enabled = false;
      if (!cacheComp.TryGetValue(mc.sharedMesh, out var comps)) cacheComp[mc.sharedMesh] = comps = Componentes(mc.sharedMesh);
      int k = 0;
      foreach (var cm in comps) {
        var go = new GameObject("T14_col_" + (k++)); go.layer = mc.gameObject.layer; go.isStatic = mc.gameObject.isStatic;
        go.transform.SetParent(mc.transform, false);
        var f = go.AddComponent<MeshCollider>(); f.sharedMesh = cm;
        bool plana = Espessura(cm, mc.transform) < 0.02f;
        f.convex = !plana; if (plana) planas++;
        novos.Add((mc, f, cm));
      }
    }
    Physics.SyncTransforms();
    int cascoFalhou = 0; foreach (var n in novos) if (n.filho.convex && !CascoOk(n.filho)) { n.filho.convex = false; cascoFalhou++; }
    Physics.SyncTransforms();
    // 4) peça conexa convexa que ainda tira espaço → malha (como o original)
    var setNovos = new HashSet<Collider>(novos.Where(n => n.filho.convex).Select(n => (Collider)n.filho));
    var perd2 = Perdido(pts, setNovos);
    foreach (var c in perd2.Keys) ((MeshCollider)c).convex = false;
    Physics.SyncTransforms();
    // 5) conferência final: nenhum colisor da correção tira espaço
    var todos = new HashSet<Collider>(lista.Where(m => m.enabled).Cast<Collider>().Concat(novos.Select(n => (Collider)n.filho)));
    var perd3 = Perdido(pts, todos);
    string elev = Elevadores();
    string vr = Varrer(modo);
    var sb = new StringBuilder();
    sb.AppendLine($"pontos_livres_original={pts.Count} convexo_inteiro_tirava={perd1.Count} colisores/{perd1.Values.Sum(v => v.Count)} pontos | pecas_conexas={novos.Count} planas(malha)={planas} casco_falhou={cascoFalhou} pecas_que_tiravam->malha={perd2.Count} | FINAL espaco_perdido={perd3.Count} colisores/{perd3.Values.Sum(v => v.Count)} pontos");
    foreach (var kv in perd3) sb.AppendLine("  AINDA " + Caminho(kv.Key.transform) + " n=" + kv.Value.Count + " ex=" + kv.Value[0]);
    sb.AppendLine("ELEVADORES:\n" + elev);
    sb.AppendLine("VARREDURA: " + vr);
    sb.AppendLine("TROCADOS:"); foreach (var mc in prob) sb.AppendLine("  " + Caminho(mc.transform) + "\t" + mc.sharedMesh.name + "\tpecas=" + novos.Count(n => n.orig == mc) + "\tconvexas=" + novos.Count(n => n.orig == mc && n.filho.convex));
    if (modo == "aplicar") {
      if (perd3.Count > 0 || elev.Contains("chegou=False")) { sb.Insert(0, "NAO APLICADO (falhou conferência)\n"); modo = "simular"; }
    }
    if (modo == "aplicar") {
      if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario", "Colisao_T14");
      int a = 0;
      foreach (var kv in cacheComp) {
        var cam = AssetDatabase.GenerateUniqueAssetPath(DIR + "/pecas_" + kv.Key.name.Replace("/", "_").Replace(":", "_").Replace("#", "") + ".asset");
        AssetDatabase.CreateAsset(kv.Value[0], cam); for (int i = 1; i < kv.Value.Count; i++) AssetDatabase.AddObjectToAsset(kv.Value[i], cam); a++;
      }
      AssetDatabase.SaveAssets();
      var bk = new StringBuilder();
      foreach (var mc in prob) { bk.AppendLine(Caminho(mc.transform) + "\t" + AssetDatabase.GetAssetPath(mc.sharedMesh) + "\t" + mc.sharedMesh.name); Undo.DestroyObjectImmediate(mc); }
      System.IO.File.WriteAllText(PASTA + "antes/v2_trocados_por_pecas.txt", bk.ToString());
      foreach (var n in novos) EditorUtility.SetDirty(n.filho);
      EditorSceneManager.MarkSceneDirty(cena); sb.Insert(0, "APLICADO assets=" + a + " salvo=" + EditorSceneManager.SaveScene(cena) + "\n");
    } else {
      foreach (var n in novos) Object.DestroyImmediate(n.filho.gameObject);
      foreach (var mc in prob) { mc.enabled = true; mc.convex = true; }
      Physics.SyncTransforms();
    }
    sb.Insert(0, $"modo={modo} tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s\n");
    System.IO.File.WriteAllText(PASTA + "v2_pecas_" + modo + ".txt", sb.ToString());
    return sb.ToString().Substring(0, Mathf.Min(3000, sb.Length));
  }

  static string Elevadores() {
    var sb = new StringBuilder();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetTypes().FirstOrDefault(t => t.Name == "ElevadorTorre")).FirstOrDefault(t => t != null);
    if (tipo == null) return "sem tipo";
    var go = new GameObject("t14_cc_elev"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    foreach (var o in Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mb = (MonoBehaviour)o;
      string torre = (string)tipo.GetField("torre").GetValue(mb);
      var entrada = (Vector3)tipo.GetField("entrada").GetValue(mb);
      var ter = tipo.GetField("terreo").GetValue(mb); var tt = ter.GetType();
      var c = (Vector3)tt.GetField("centro").GetValue(ter); var fr = (Vector3)tt.GetField("frente").GetValue(ter); fr.y = 0; fr.Normalize();
      var desl = new List<Collider>();
      foreach (var fv in (System.Array)tipo.GetField("vidro").GetValue(mb)) { var tf = (Transform)fv.GetType().GetField("folha").GetValue(fv); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var nm in new[] { "portaEsq", "portaDir" }) { var tf = (Transform)tt.GetField(nm).GetValue(ter); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var x in desl) x.enabled = false;
      Physics.SyncTransforms();
      var alvo = c + fr * 1.0f; Vector3 ini = entrada;
      if (Physics.Raycast(entrada + Vector3.up * 1.5f, Vector3.down, out var hc, 4f, MASK, QueryTriggerInteraction.Ignore)) ini = hc.point + Vector3.up * 0.03f;
      go.transform.position = ini; Physics.SyncTransforms();
      float melhor = 99; int s;
      for (s = 0; s < 600; s++) { var d = alvo - go.transform.position; d.y = 0; float dist = d.magnitude; melhor = Mathf.Min(melhor, dist); if (dist < 0.35f) break; cc.Move(d.normalized * Mathf.Min(0.12f, dist) + Vector3.down * 0.35f); }
      sb.AppendLine($"{torre}: chegou={(melhor < 0.35f)} falta={melhor:F2}");
      foreach (var x in desl) x.enabled = true;
    }
    Object.DestroyImmediate(go); Physics.SyncTransforms();
    return sb.ToString();
  }

  // ===== varredura de sondas (mesma da 1ª tentativa) =====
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
  public static string Varrer(string modo) {
    var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    Physics.SyncTransforms();
    var sb = new StringBuilder(); int nU = 0, nP = 0, nPres = 0;
    float[] passos = { 0.12f, 0.22f };
    for (int gi = 0; gi < Grupos.Length; gi++) foreach (var u in Unidades(Grupos[gi]).ToList()) {
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
      if (b.size.y < 2.2f) continue; nU++;
      for (int k = 0; k < 24; k++) foreach (var passo in passos) {
        float a = k * 15f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        var lado0 = Vector3.Cross(Vector3.up, d);
        var alvo = new Vector3(b.center.x, 0, b.center.z) + (k % 2 == 1 ? lado0 * (Mathf.Abs(lado0.x) * b.extents.x + Mathf.Abs(lado0.z) * b.extents.z) * 0.7f : Vector3.zero);
        var ini = alvo + d * (ext + 2.0f);
        if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var hc, 8f, MASK, QueryTriggerInteraction.Ignore)) continue;
        ini.y = hc.point.y + 0.03f;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
        if (Coberto(ini)) continue;
        nP++;
        go.transform.position = ini; Physics.SyncTransforms();
        int enc = 0; float maxD = ext + 4.0f;
        for (int s = 0; s < 400; s++) {
          var antes = go.transform.position; cc.Move(-d * passo + Vector3.down * 0.35f);
          var mv = go.transform.position - antes; mv.y = 0;
          if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0;
          if (Vector3.Dot(go.transform.position - ini, -d) > maxD) break;
        }
        var bate = go.transform.position; float melhor = 0f; var lado = Vector3.Cross(Vector3.up, d);
        foreach (var e in new[] { d, lado, -lado, (d + lado).normalized, (d - lado).normalized }) {
          go.transform.position = bate; Physics.SyncTransforms();
          for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f);
          var dd = go.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude); if (melhor > 1.0f) break;
        }
        if (melhor < 0.25f) {
          nPres++;
          var viz = Physics.OverlapCapsule(bate + Vector3.up * 0.30f, bate + Vector3.up * 1.54f, 0.36f, MASK, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(c => c.name + ((c is MeshCollider m && m.convex) ? "(CVX)" : "")).Distinct().Take(6);
          sb.AppendLine($"PRESO {Caminho(u)} dir{k*15} v{passo/0.02f:F0} sai={melhor:F2} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) viz={string.Join(",", viz)}");
        }
      }
    }
    Object.DestroyImmediate(go);
    var cab = $"unidades={nU} sondas={nP} PRESOS={nPres}";
    System.IO.File.WriteAllText(PASTA + "v2_varredura_" + modo + ".txt", cab + "\n" + sb.ToString());
    return cab + " " + sb.ToString().Replace("\n", " | ");
  }
  static bool Coberto(Vector3 p) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, MASK, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
}
