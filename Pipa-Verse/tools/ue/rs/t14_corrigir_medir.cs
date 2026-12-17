using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 21/10/2026 — jogador preso nos prédios. ARG: medir | simular | aplicar | desfazer
// Causa: MeshCollider = malha visual ABERTA e FINA (fachada do térreo com portas de enrolar, faixas de parede de 15–32 cm sem
// tampa nas pontas). A cápsula do CharacterController entra pela ponta/costas da peça e fica entalada entre as faces.
// Correção: essas peças viram colisor CONVEXO (sólido: o PhysX empurra a cápsula para fora e ela não entra).
public static class Script {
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
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static Dictionary<Mesh,int> bordasCache = new Dictionary<Mesh,int>();
  static int Bordas(Mesh me) {
    if (bordasCache.TryGetValue(me, out var r)) return r;
    r = -1;
    if (me.isReadable) {
      var v = me.vertices; var t = me.triangles; var id = new int[v.Length]; var mapa = new Dictionary<Vector3Int,int>();
      for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x*1000), Mathf.RoundToInt(v[i].y*1000), Mathf.RoundToInt(v[i].z*1000)); if (!mapa.TryGetValue(k, out var q)) { q = mapa.Count; mapa[k] = q; } id[i] = q; }
      var ar = new Dictionary<long,int>();
      for (int i = 0; i < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = id[t[i+e]], b = id[t[i+(e+1)%3]]; if (a == b) continue; long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; ar.TryGetValue(key, out var n); ar[key] = n + 1; }
      r = ar.Values.Count(n => n == 1);
    }
    bordasCache[me] = r; return r;
  }
  // peça candidata: devolve o motivo da recusa (null = converter para convexo)
  static string Avaliar(MeshCollider mc, float chaoUnidade) {
    if (mc.convex) return "ja_convexo";
    var me = mc.sharedMesh; if (!me) return "sem_malha";
    var lb = me.bounds.size; var sc = mc.transform.lossyScale; var ext = new Vector3(Mathf.Abs(lb.x*sc.x), Mathf.Abs(lb.y*sc.y), Mathf.Abs(lb.z*sc.z));
    int ax = ext.x <= ext.y && ext.x <= ext.z ? 0 : ext.y <= ext.z ? 1 : 2;
    float fino = ext[ax];
    if (fino < 0.03f) return "plana";
    if (fino > 0.60f) return "grossa";
    if (Bordas(me) == 0) return "fechada";
    var eixo = ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward;
    var dirW = mc.transform.TransformDirection(eixo).normalized;
    bool emPe = Mathf.Abs(dirW.y) < 0.5f;
    if (!emPe && mc.bounds.min.y < chaoUnidade + 2.2f) return "laje_baixa";
    if (emPe && Passagem(mc, dirW, fino)) return "passagem";
    return null;
  }
  // tem vão por onde a cápsula do jogador atravessa a peça (porta aberta para um lugar andável)? então não fecha
  static bool Passagem(MeshCollider mc, Vector3 n, float fino) {
    var wb = mc.bounds; var c = wb.center;
    n.y = 0; n.Normalize();
    var lado = Vector3.Cross(Vector3.up, n).normalized;
    float meio = Mathf.Abs(lado.x) * wb.extents.x + Mathf.Abs(lado.z) * wb.extents.z;
    float y0 = wb.min.y;
    if (wb.max.y - y0 < 1.9f) return false;
    for (float s = -meio + 0.35f; s <= meio - 0.35f; s += 0.25f) {
      var p = new Vector3(c.x, y0, c.z) + lado * s;
      foreach (var sentido in new[] { 1f, -1f }) {
        var ini = p - n * sentido * (fino * 0.5f + 1.0f);
        var a = ini + Vector3.up * 0.55f; var b = ini + Vector3.up * 1.55f;
        if (Physics.CheckCapsule(a, b, 0.30f, MASK, QueryTriggerInteraction.Ignore)) continue;
        if (!Physics.CapsuleCast(a, b, 0.30f, n * sentido, out _, fino + 2.0f, MASK, QueryTriggerInteraction.Ignore)) return true;
      }
    }
    return false;
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

  public static string Run() {
    string modo = "medir";
    var t0 = System.DateTime.Now;
    var lista = new List<MeshCollider>(); var recusa = new Dictionary<string,int>();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (modo == "desfazer") {
      int n = 0; string falta = "";
      foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) {
        var p = l.Split('\t'); var go = GameObject.Find(p[0]); if (!go) { falta += p[0] + ";"; continue; }
        var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex) { mc.convex = false; EditorUtility.SetDirty(mc); n++; }
      }
      EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
      return "desfeito " + n + " salvo=" + ok + " faltou=" + falta;
    }
    if (modo != "medir") {
      Physics.SyncTransforms();
      foreach (var g in Grupos) foreach (var u in Unidades(g).ToList()) {
        var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
        var bu = cols[0].bounds; foreach (var c in cols) bu.Encapsulate(c.bounds);
        if (bu.size.y < 2.2f) continue;
        foreach (var mc in u.GetComponentsInChildren<MeshCollider>(false)) {
          if (!mc.enabled) continue;
          var mot = Avaliar(mc, bu.min.y);
          if (mot == null) lista.Add(mc); else { recusa.TryGetValue(mot, out var q); recusa[mot] = q + 1; }
        }
      }
      var bk = new StringBuilder();
      foreach (var mc in lista) { var arr = mc.GetComponents<MeshCollider>(); bk.AppendLine($"{Caminho(mc.transform)}\t{System.Array.IndexOf(arr, mc)}\t{mc.convex}\t{mc.sharedMesh.name}\tv{mc.sharedMesh.vertexCount}"); }
      System.IO.File.WriteAllText(PASTA + "antes/colisores_convertidos" + (modo == "aplicar" ? "" : "_" + modo) + ".txt", bk.ToString());
      foreach (var mc in lista) mc.convex = true;
      Physics.SyncTransforms();
    }
    var res = Varrer(modo);
    string cab = $"modo={modo} convertidos={lista.Count} recusas={string.Join(",", recusa.Select(kv => kv.Key + ":" + kv.Value))} {res} tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s";
    if (modo == "simular") { foreach (var mc in lista) mc.convex = false; Physics.SyncTransforms(); }
    if (modo == "aplicar") {
      foreach (var mc in lista) EditorUtility.SetDirty(mc);
      EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena); cab += " salvo=" + ok;
    }
    System.IO.File.AppendAllText(PASTA + "log_corrigir.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + cab + "\n");
    return cab;
  }

  static string Varrer(string modo) {
    var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    Physics.SyncTransforms();
    int mask = MASK;
    var sb = new StringBuilder(); int nU = 0, nP = 0, nPres = 0, nDentro = 0;
    var porGrupo = new Dictionary<string,int>();
    float[] passos = { 0.12f, 0.22f };            // 6 m/s (correndo) e 11 m/s (bike em pé), a 50 Hz
    for (int gi = 0; gi < Grupos.Length; gi++) foreach (var u in Unidades(Grupos[gi]).ToList()) {
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
      if (b.size.y < 2.2f) continue; nU++;
      var presos = new List<string>();
      for (int k = 0; k < 24; k++) foreach (var passo in passos) {
        float a = k * 15f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        // direções ímpares miram um ponto deslocado para o lado (pega quinas e frentes de loja de raspão)
        var lado0 = Vector3.Cross(Vector3.up, d);
        var alvo = new Vector3(b.center.x, 0, b.center.z) + (k % 2 == 1 ? lado0 * (Mathf.Abs(lado0.x) * b.extents.x + Mathf.Abs(lado0.z) * b.extents.z) * 0.7f : Vector3.zero);
        var ini = alvo + d * (ext + 2.0f);
        if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var hc, 8f, mask, QueryTriggerInteraction.Ignore)) continue;
        ini.y = hc.point.y + 0.03f;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
        if (Coberto(ini, mask)) continue;
        nP++;
        go.transform.position = ini; Physics.SyncTransforms();
        int enc = 0; float maxD = ext + 4.0f;
        for (int s = 0; s < 400; s++) {
          var antes = go.transform.position;
          cc.Move(-d * passo + Vector3.down * 0.35f);
          var mv = go.transform.position - antes; mv.y = 0;
          if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0;
          if (Vector3.Dot(go.transform.position - ini, -d) > maxD) break;
        }
        var bate = go.transform.position;
        float melhor = 0f; var lado = Vector3.Cross(Vector3.up, d);
        foreach (var e in new[] { d, lado, -lado, (d + lado).normalized, (d - lado).normalized }) {
          go.transform.position = bate; Physics.SyncTransforms();
          for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f);
          var dd = go.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude);
          if (melhor > 1.0f) break;
        }
        go.transform.position = bate; Physics.SyncTransforms();
        var dentro = Physics.OverlapCapsule(bate + Vector3.up * 0.4f, bate + Vector3.up * 1.4f, 0.24f, mask, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(c => c.name).Distinct().ToArray();
        if (melhor < 0.25f || dentro.Length > 0) {
          if (melhor < 0.25f) { nPres++; var gk = Caminho(u.parent); porGrupo.TryGetValue(gk, out var q); porGrupo[gk] = q + 1; }
          if (dentro.Length > 0) nDentro++;
          var viz = Physics.OverlapCapsule(bate + Vector3.up * 0.30f, bate + Vector3.up * 1.54f, 0.36f, mask, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(Desc).Distinct().Take(6);
          presos.Add($"  dir{k*15} v{passo/0.02f:F0} {(melhor<0.25f?"PRESO ":"")}sai={melhor:F2} dentro={string.Join("/", dentro)} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) viz={string.Join(",", viz)}");
        }
      }
      if (presos.Count > 0) { sb.AppendLine($"{Caminho(u)} b=({b.center.x:F1};{b.center.z:F1}) tam=({b.size.x:F1}x{b.size.y:F1}x{b.size.z:F1}) cols={cols.Length}"); foreach (var s in presos) sb.AppendLine(s); }
    }
    Object.DestroyImmediate(go);
    var cab = $"unidades={nU} sondas={nP} PRESOS={nPres} dentro={nDentro} porGrupo=[{string.Join(" ", porGrupo.Select(kv => kv.Key.Replace("ReeloCityBairros/","") + ":" + kv.Value))}]";
    System.IO.File.WriteAllText(PASTA + "teste_capsula_" + modo + ".txt", cab + "\n" + sb.ToString());
    return cab;
  }
  static Dictionary<Mesh, string> cache = new Dictionary<Mesh, string>();
  public static string Desc(Collider c) {
    var m = c as MeshCollider; if (!m) return c.name + "[" + c.GetType().Name + "]";
    var me = m.sharedMesh; if (!me) return c.name + "[M null]";
    if (!cache.TryGetValue(me, out var info)) {
      var lb = me.bounds.size; var sc = c.transform.lossyScale; var ext = new Vector3(Mathf.Abs(lb.x*sc.x), Mathf.Abs(lb.y*sc.y), Mathf.Abs(lb.z*sc.z));
      float fino = Mathf.Min(ext.x, Mathf.Min(ext.y, ext.z));
      int bordas = -1;
      if (me.isReadable && me.vertexCount < 60000) {
        var v = me.vertices; var t = me.triangles; var id = new int[v.Length]; var mapa = new Dictionary<Vector3Int,int>();
        for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x*1000), Mathf.RoundToInt(v[i].y*1000), Mathf.RoundToInt(v[i].z*1000)); if (!mapa.TryGetValue(k, out var q)) { q = mapa.Count; mapa[k] = q; } id[i] = q; }
        var ar = new Dictionary<long,int>();
        for (int i = 0; i < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = id[t[i+e]], b = id[t[i+(e+1)%3]]; if (a == b) continue; long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; ar.TryGetValue(key, out var n); ar[key] = n + 1; }
        bordas = ar.Values.Count(n => n == 1);
      }
      info = $"v{me.vertexCount} fino{fino:F2} bordas{bordas}"; cache[me] = info;
    }
    return c.name + "[" + (m.convex ? "CVX " : "") + info + "]";
  }
  static bool Coberto(Vector3 p, int mask) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, mask, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
  static string GetPath(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
