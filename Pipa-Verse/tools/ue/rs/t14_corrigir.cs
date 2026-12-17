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
  const bool CAIXAS = false;   // caixas fechadas: medido 21/10, não muda nenhum PRESO → não aplicado (mudança mínima)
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
    // caixa fechada (volume = volume da caixa envolvente): o convexo é idêntico à malha e é sólido de verdade (empurra a cápsula
    // para fora em vez de prendê-la dentro) — base de pedra do térreo, blocos, pilares
    if (CAIXAS && me.vertexCount <= 400 && Bordas(me) == 0) { float vol = Mathf.Abs(Volume(me)); float caixa = lb.x * lb.y * lb.z; if (caixa > 1e-6f && vol >= 0.97f * caixa && Mathf.Min(lb.x, Mathf.Min(lb.y, lb.z)) * Mathf.Min(Mathf.Abs(sc.x), Mathf.Min(Mathf.Abs(sc.y), Mathf.Abs(sc.z))) >= 0.03f) return null; }
    if (fino > 0.60f) return "grossa";
    if (EspessuraReal(me, mc.transform) < 0.03f) return "plana";      // plano inclinado (caixa grossa, malha chata): convexo falharia
    if (fino < 0.03f) return "plana";
    if (Bordas(me) == 0) return "fechada";
    var eixo = ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward;
    var dirW = mc.transform.TransformDirection(eixo).normalized;
    bool emPe = Mathf.Abs(dirW.y) < 0.5f;
    if (!emPe && mc.bounds.min.y < chaoUnidade + 2.2f) return "laje_baixa";
    if (emPe && Passagem(mc, dirW, fino)) return "passagem";
    // contorno recortado (laje em L, muro em degraus): o convexo criaria parede/piso invisível onde não há nada
    if (Entalhe(me, ax, emPe, mc.transform) > 0.03f) return "recorte";
    return null;
  }
  // fração da caixa da peça (no plano da peça) que é vazia e ligada à borda de cima (em pé) ou a qualquer borda (laje):
  // é o que o casco convexo encheria. Portas/janelas (buracos e vãos que tocam o chão) não contam.
  static float Entalhe(Mesh me, int ax, bool emPe, Transform tr) {
    int u = ax == 0 ? 1 : 0, w = ax == 2 ? 1 : 2;
    var b = me.bounds; float u0 = b.min[u], w0 = b.min[w], su = Mathf.Max(b.size[u], 1e-4f), sw = Mathf.Max(b.size[w], 1e-4f);
    float cel = Mathf.Max(0.1f, Mathf.Max(su * tr.lossyScale[u], sw * tr.lossyScale[w]) / 200f);
    int nu = Mathf.Clamp(Mathf.CeilToInt(su * Mathf.Abs(tr.lossyScale[u]) / cel), 2, 200), nw = Mathf.Clamp(Mathf.CeilToInt(sw * Mathf.Abs(tr.lossyScale[w]) / cel), 2, 200);
    var cheio = new bool[nu, nw];
    var v = me.vertices; var t = me.triangles;
    for (int i = 0; i < t.Length; i += 3) {
      var a = new Vector2((v[t[i]][u] - u0) / su * nu, (v[t[i]][w] - w0) / sw * nw);
      var bb = new Vector2((v[t[i+1]][u] - u0) / su * nu, (v[t[i+1]][w] - w0) / sw * nw);
      var c = new Vector2((v[t[i+2]][u] - u0) / su * nu, (v[t[i+2]][w] - w0) / sw * nw);
      int i0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(bb.x, c.x)))), i1 = Mathf.Min(nu - 1, Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(bb.x, c.x))));
      int j0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(bb.y, c.y)))), j1 = Mathf.Min(nw - 1, Mathf.FloorToInt(Mathf.Max(a.y, Mathf.Max(bb.y, c.y))));
      // arestas e vértices marcam a célula (peças finas como batentes não "vazam")
      foreach (var (p0, p1) in new[] { (a, bb), (bb, c), (c, a) }) { int ns = Mathf.CeilToInt((p1 - p0).magnitude * 2f) + 1; for (int k = 0; k <= ns; k++) { var pp = Vector2.Lerp(p0, p1, k / (float)ns); cheio[Mathf.Clamp((int)pp.x, 0, nu - 1), Mathf.Clamp((int)pp.y, 0, nw - 1)] = true; } }
      for (int x = i0; x <= i1; x++) for (int y = j0; y <= j1; y++) {
        var p = new Vector2(x + 0.5f, y + 0.5f);
        float e0 = (bb.x - a.x) * (p.y - a.y) - (bb.y - a.y) * (p.x - a.x);
        float e1 = (c.x - bb.x) * (p.y - bb.y) - (c.y - bb.y) * (p.x - bb.x);
        float e2 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
        if ((e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0)) cheio[x, y] = true;
      }
    }
    // sementes: em pé = linha de cima (eixo do plano mais alinhado com o "para cima" do mundo); laje = todas as bordas
    var vis = new bool[nu, nw]; var fila = new Queue<Vector2Int>();
    void Sem(int x, int y) { if (x < 0 || y < 0 || x >= nu || y >= nw || vis[x, y] || cheio[x, y]) return; vis[x, y] = true; fila.Enqueue(new Vector2Int(x, y)); }
    if (emPe) {
      var eu = tr.TransformDirection(u == 0 ? Vector3.right : u == 1 ? Vector3.up : Vector3.forward);
      var ew = tr.TransformDirection(w == 0 ? Vector3.right : w == 1 ? Vector3.up : Vector3.forward);
      if (Mathf.Abs(eu.y) > Mathf.Abs(ew.y)) { int x = eu.y > 0 ? nu - 1 : 0; for (int y = 0; y < nw; y++) Sem(x, y); }
      else { int y = ew.y > 0 ? nw - 1 : 0; for (int x = 0; x < nu; x++) Sem(x, y); }
    } else { for (int x = 0; x < nu; x++) for (int y = 0; y < nw; y++) Sem(x, y); }   // laje: qualquer furo (alçapão, poço de luz) também conta
    var vazio = new List<Vector2Int>();
    while (fila.Count > 0) { var q = fila.Dequeue(); vazio.Add(q); Sem(q.x + 1, q.y); Sem(q.x - 1, q.y); Sem(q.x, q.y + 1); Sem(q.x, q.y - 1); }
    if (vazio.Count == 0) return 0f;
    // o vão só é problema se for AR LIVRE dos dois lados do plano da peça (sem outra peça a até 0,6 m tapando)
    var eixoN = ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward;
    var nW = tr.TransformDirection(eixoN).normalized; var col = tr.GetComponent<MeshCollider>();
    bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
    int passo = Mathf.Max(1, vazio.Count / 300), testados = 0, livres = 0;
    for (int i = 0; i < vazio.Count; i += passo) {
      var q = vazio[i]; var lp = b.center; lp[u] = u0 + (q.x + 0.5f) / nu * su; lp[w] = w0 + (q.y + 0.5f) / nw * sw;
      var wp = tr.TransformPoint(lp); testados++;
      bool tapado = false;
      foreach (var sd in new[] { nW, -nW }) foreach (var h in Physics.RaycastAll(wp, sd, 0.6f, MASK, QueryTriggerInteraction.Ignore)) if (h.collider != col) { tapado = true; break; }
      if (!tapado && Physics.CheckSphere(wp, 0.05f, MASK, QueryTriggerInteraction.Ignore)) tapado = true;
      if (!tapado) livres++;
    }
    Physics.queriesHitBackfaces = hb;
    return vazio.Count / (float)(nu * nw) * (livres / (float)Mathf.Max(1, testados));
  }
  static float Volume(Mesh me) { var v = me.vertices; var t = me.triangles; double s = 0; for (int i = 0; i < t.Length; i += 3) s += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i+1]], v[t[i+2]])); return (float)(s / 6.0); }
  // menor espessura do conjunto de vértices (em metros do mundo) nas direções dos eixos e das normais dos maiores triângulos
  static float EspessuraReal(Mesh me, Transform tr) {
    var v = me.vertices; var t = me.triangles; var m = tr.localToWorldMatrix;
    var wv = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) wv[i] = m.MultiplyPoint3x4(v[i]);
    var dirs = new List<Vector3> { tr.right, tr.up, tr.forward };
    var tris = new List<(float, Vector3)>();
    for (int i = 0; i < t.Length; i += 3) { var c = Vector3.Cross(wv[t[i+1]] - wv[t[i]], wv[t[i+2]] - wv[t[i]]); if (c.sqrMagnitude > 1e-10f) tris.Add((c.magnitude, c.normalized)); }
    foreach (var x in tris.OrderByDescending(x => x.Item1).Take(48)) dirs.Add(x.Item2);
    float melhor = float.MaxValue;
    foreach (var d in dirs) { float lo = float.MaxValue, hi = float.MinValue; foreach (var p in wv) { float q = Vector3.Dot(p, d); if (q < lo) lo = q; if (q > hi) hi = q; } melhor = Mathf.Min(melhor, hi - lo); }
    return melhor;
  }
  // depois de virar convexo o PhysX tem que ter criado o sólido: um raio de fora para o centro tem que acertar a peça
  static bool CascoOk(MeshCollider mc) {
    var b = mc.bounds; var c = b.center; float r = b.extents.magnitude + 1f;
    foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up, Vector3.down })
      if (mc.Raycast(new Ray(c + d * r, -d), out _, r * 2f)) return true;
    return false;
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
        // passagem de verdade = de céu aberto para céu aberto (quintal, beco). Vão que dá no oco do prédio (coberto) não conta.
        var fim = ini + n * sentido * (fino + 2.0f);
        if (Coberto(ini, MASK) || Coberto(fim, MASK)) continue;
        if (!Physics.CapsuleCast(a, b, 0.30f, n * sentido, out _, fino + 2.0f, MASK, QueryTriggerInteraction.Ignore)) return true;
      }
    }
    return false;
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }

  public static string Run() {
    string modo = "@ARG@";
    var t0 = System.DateTime.Now;
    var lista = new List<MeshCollider>(); var recusa = new Dictionary<string,int>(); var rec = new StringBuilder();
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (modo.StartsWith("diag:")) {
      var u = GameObject.Find(modo.Substring(5)).transform; var cols = u.GetComponentsInChildren<Collider>(false); var bu = cols[0].bounds; foreach (var c in cols) bu.Encapsulate(c.bounds);
      var sbd = new StringBuilder();
      foreach (var mc in u.GetComponentsInChildren<MeshCollider>(false)) { var me = mc.sharedMesh; var lb = me.bounds.size; var sc = mc.transform.lossyScale; var ex = new Vector3(Mathf.Abs(lb.x*sc.x), Mathf.Abs(lb.y*sc.y), Mathf.Abs(lb.z*sc.z)); int axd = ex.x <= ex.y && ex.x <= ex.z ? 0 : ex.y <= ex.z ? 1 : 2; var dW = mc.transform.TransformDirection(axd == 0 ? Vector3.right : axd == 1 ? Vector3.up : Vector3.forward); sbd.Append($"{mc.name}={Avaliar(mc, bu.min.y) ?? "CONVERTE"} ext=({lb.x*sc.x:F2},{lb.y*sc.y:F2},{lb.z*sc.z:F2}) bordas={Bordas(me)} ent={Entalhe(me, axd, Mathf.Abs(dW.y) < 0.5f, mc.transform):F3} ax={axd} rot={mc.transform.rotation.eulerAngles} | "); }
      return sbd.ToString();
    }
    if (modo.StartsWith("teto_")) {
      // prédios do Sketchfab com faces viradas para BAIXO a 0–0,6 m do chão (base/sacada rente à calçada): viram "teto" no
      // tornozelo e prendem a cápsula (Above). O colisor ganha uma cópia só com posições e sem esses triângulos; o visual não muda.
      const string DIR = "Assets/PipaVerse/Cenario/Colisao_T14";
      var predios = new[] { "Predio_B116_edificio_residencial_costa", "Predio_15_nine_story_building_of_the_post_soviet", "Predio_137_pr_dio_para_sketchfab", "Predio_167_a_bim_solution_residential_building_mode" };
      var pn = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos").transform;
      var trocados = new List<(MeshCollider, Mesh)>(); var log = new StringBuilder(); int tirados = 0;
      foreach (var pnome in predios) {
        var pr = pn.Find(pnome); if (!pr) { log.AppendLine("SEM " + pnome); continue; }
        foreach (var mc in pr.GetComponentsInChildren<MeshCollider>(false)) {
          if (!mc.enabled || mc.convex || !mc.sharedMesh || !mc.sharedMesh.isReadable) continue;
          var m = mc.sharedMesh; var v = m.vertices; var t = m.triangles; var mt = mc.transform.localToWorldMatrix; var fica = new List<int>(t.Length); int ruins = 0;
          for (int i = 0; i < t.Length; i += 3) {
            var a = mt.MultiplyPoint3x4(v[t[i]]); var b = mt.MultiplyPoint3x4(v[t[i+1]]); var c = mt.MultiplyPoint3x4(v[t[i+2]]);
            var cr = Vector3.Cross(b - a, c - a); bool ruim = false;
            if (cr.sqrMagnitude > 1e-10f && cr.normalized.y <= -0.7f) { var ce = (a + b + c) / 3f;
              if (ce.y < 1.2f && Physics.Raycast(ce + Vector3.up * 0.01f, Vector3.down, out var h, 1.2f, MASK, QueryTriggerInteraction.Ignore) && h.collider != mc) { float alt = ce.y - h.point.y; ruim = alt > -0.005f && alt < 0.6f; } }
            if (ruim) ruins++; else { fica.Add(t[i]); fica.Add(t[i+1]); fica.Add(t[i+2]); }
          }
          if (ruins == 0) continue;
          var nm = new Mesh(); nm.name = m.name + "_colisao_T14"; nm.indexFormat = v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
          nm.vertices = v; nm.triangles = fica.ToArray(); nm.RecalculateBounds();
          if (modo == "teto_aplicar") { var cam = AssetDatabase.GenerateUniqueAssetPath(DIR + "/" + pnome.Substring(0, Mathf.Min(24, pnome.Length)) + "_" + mc.name.Replace("/", "_").Replace(":", "_") + "_colisao.asset"); AssetDatabase.CreateAsset(nm, cam); nm = AssetDatabase.LoadAssetAtPath<Mesh>(cam); }
          log.AppendLine(Caminho(mc.transform) + " | " + AssetDatabase.GetAssetPath(m) + " | " + m.name + " | tirados=" + ruins);
          tirados += ruins; trocados.Add((mc, m)); mc.sharedMesh = nm;
        }
      }
      System.IO.File.WriteAllText(PASTA + "antes/teto_trocado_" + modo + ".txt", log.ToString());
      Physics.SyncTransforms();
      var r4 = Varrer(modo);
      if (modo == "teto_simular") { foreach (var (mc, orig) in trocados) mc.sharedMesh = orig; Physics.SyncTransforms(); }
      else { foreach (var (mc, _) in trocados) EditorUtility.SetDirty(mc); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); r4 += " salvo=" + EditorSceneManager.SaveScene(cena); }
      return modo + " colisores=" + trocados.Count + " triangulos_tirados=" + tirados + " " + r4;
    }
    if (modo.StartsWith("arvores_")) {
      // tronco colado na parede do prédio (vão menor que a cápsula de 0,64 m): o jogador entala entre tronco e parede.
      // Afasta o tronco da parede até o vão ficar com 0,90 m, sempre em cima da mesma calçada.
      var log = new StringBuilder(); var movidos = new List<(Transform, Vector3)>();
      foreach (var nome in new[] { "ReeloCityBairros/Bairro_Centro/Palmeira_362", "ReeloCityBairros/Bairro_Centro/Arvore_278" }) {
        var g = GameObject.Find(nome); var cap = g.GetComponent<CapsuleCollider>(); var b = cap.bounds; float r = Mathf.Max(b.extents.x, b.extents.z);
        var c = new Vector3(b.center.x, g.transform.position.y, b.center.z);
        float gap = 9; Vector3 n = Vector3.zero;
        for (int k = 0; k < 72; k++) { var d = Quaternion.Euler(0, k * 5, 0) * Vector3.forward;
          foreach (var hy in new[] { 0.5f, 1.0f, 1.6f })
            foreach (var h in Physics.RaycastAll(c + Vector3.up * hy + d * (r + 0.01f), d, 2f, MASK, QueryTriggerInteraction.Ignore))
              if (h.collider != cap && !(h.collider is CapsuleCollider) && h.collider.bounds.size.y > 0.9f && !h.collider.name.StartsWith("Calcada") && h.distance < gap) { gap = h.distance; n = d; } }
        if (n == Vector3.zero) { log.AppendLine(nome + " sem parede"); continue; }
        float mover = Mathf.Max(0f, 0.90f - gap); var novo = g.transform.position - n * mover;
        bool chaoOk = Physics.Raycast(novo + Vector3.up * 2f, Vector3.down, out var hc, 3f, MASK, QueryTriggerInteraction.Ignore) && Mathf.Abs(hc.point.y - g.transform.position.y) < 0.06f;
        log.AppendLine($"{nome}	antes={g.transform.position.x:F3};{g.transform.position.y:F3};{g.transform.position.z:F3}	vao={gap:F2}	move={mover:F2}	dir={-n:F2}	chao={(chaoOk ? hc.collider.name : "FALHOU")}");
        if (!chaoOk || mover <= 0f) continue;
        movidos.Add((g.transform, g.transform.position)); g.transform.position = novo;
      }
      System.IO.File.WriteAllText(PASTA + "antes/arvores_" + modo + ".txt", log.ToString());
      Physics.SyncTransforms();
      var r3 = Varrer(modo);
      if (modo.EndsWith("_simular")) { foreach (var (t, p0) in movidos) t.position = p0; Physics.SyncTransforms(); }
      else { foreach (var (t, _) in movidos) EditorUtility.SetDirty(t); EditorSceneManager.MarkSceneDirty(cena); r3 += " salvo=" + EditorSceneManager.SaveScene(cena); }
      return modo + " movidos=" + movidos.Count + " " + r3 + " || " + log.ToString().Replace('\t', ' ').Replace(System.Environment.NewLine, " | ");
    }
    if (modo.StartsWith("chao_") || modo.StartsWith("mural_")) {
      // chão com as faces viradas para BAIXO (normais invertidas): de cima a cápsula atravessa, de lado ela entra embaixo da
      // "tampa" e fica presa (Above). Colisor ganha uma CÓPIA da malha com a ordem dos triângulos invertida; o visual não muda.
      const string DIR = "Assets/PipaVerse/Cenario/Colisao_T14";
      if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario", "Colisao_T14");
      var alvosMc = new List<MeshCollider>();
      if (modo.StartsWith("chao_")) alvosMc.Add(GameObject.Find("ReeloCityBairros/Bairro_Parque/Calcada_externa").GetComponent<MeshCollider>());
      if (modo.StartsWith("mural_")) {
        // murais da Arena: plano a 3–4 cm da parede com a face virada PARA a parede (de fora a cápsula atravessa e entala)
        bool hb0 = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
        foreach (var mc in GameObject.Find("ReeloCityBairros/Bairro_Arena").GetComponentsInChildren<MeshCollider>(false)) {
          if (!mc.name.Contains("_Mural") || mc.convex || !mc.sharedMesh || !mc.sharedMesh.isReadable) continue;
          var v = mc.sharedMesh.vertices; var t = mc.sharedMesh.triangles; var mt = mc.transform.localToWorldMatrix; Vector3 ns = Vector3.zero;
          for (int i = 0; i < t.Length; i += 3) ns += Vector3.Cross(mt.MultiplyPoint3x4(v[t[i+1]]) - mt.MultiplyPoint3x4(v[t[i]]), mt.MultiplyPoint3x4(v[t[i+2]]) - mt.MultiplyPoint3x4(v[t[i]]));
          var nn = ns.normalized; if (Mathf.Abs(nn.y) > 0.5f) continue;
          var c = mc.bounds.center;
          if (Physics.RaycastAll(c - nn * 0.01f, nn, 0.25f, MASK, QueryTriggerInteraction.Ignore).Any(h => h.collider != mc)) alvosMc.Add(mc);
        }
        Physics.queriesHitBackfaces = hb0;
      }
      var trocados = new List<(MeshCollider, Mesh)>(); var log = new StringBuilder(); var feitos = new Dictionary<Mesh, Mesh>();
      foreach (var mc in alvosMc) {
        var nome = Caminho(mc.transform); var orig = mc.sharedMesh;
        if (feitos.TryGetValue(orig, out var pronto)) { log.AppendLine(nome + " | " + AssetDatabase.GetAssetPath(orig) + " | " + orig.name); trocados.Add((mc, orig)); mc.sharedMesh = pronto; continue; }
        var m = Object.Instantiate(orig); m.name = orig.name + "_colisao";
        for (int sm = 0; sm < m.subMeshCount; sm++) { var tri = m.GetTriangles(sm); for (int i = 0; i < tri.Length; i += 3) { var q = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = q; } m.SetTriangles(tri, sm); }
        m.RecalculateNormals();
        if (modo.EndsWith("_aplicar")) { var cam = DIR + "/" + mc.gameObject.name + "_colisao.asset"; AssetDatabase.CreateAsset(m, cam); m = AssetDatabase.LoadAssetAtPath<Mesh>(cam); }
        feitos[orig] = m;
        log.AppendLine(nome + " | " + AssetDatabase.GetAssetPath(orig) + " | " + orig.name);
        trocados.Add((mc, orig)); mc.sharedMesh = m;
      }
      System.IO.File.WriteAllText(PASTA + "antes/chao_trocado_" + modo + ".txt", log.ToString());
      Physics.SyncTransforms();
      var r2 = Varrer(modo);
      if (modo.EndsWith("_simular")) { foreach (var (mc, orig) in trocados) mc.sharedMesh = orig; Physics.SyncTransforms(); }
      else { foreach (var (mc, _) in trocados) EditorUtility.SetDirty(mc); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); r2 += " salvo=" + EditorSceneManager.SaveScene(cena); }
      System.IO.File.AppendAllText(PASTA + "log_corrigir.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + modo + " " + r2 + System.Environment.NewLine);
      return modo + " " + r2;
    }
    if (modo == "desfazer") {
      int n = 0; string falta = "";
      foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) {
        var p = l.Split('\t'); var go = GameObject.Find(p[0]); if (!go) { falta += p[0] + ";"; continue; }
        var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex) { mc.convex = false; EditorUtility.SetDirty(mc); n++; }
      }
      EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
      return "desfeito " + n + " salvo=" + ok + " faltou=" + falta;
    }
    var antigos = new List<MeshCollider>();
    if (modo.StartsWith("refazer")) {
      foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) {
        var p = l.Split('	'); var go = GameObject.Find(p[0]); if (!go) continue;
        var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex) { mc.convex = false; antigos.Add(mc); }
      }
      if (modo == "refazer_aplicar") System.IO.File.Copy(PASTA + "antes/colisores_convertidos.txt", PASTA + "antes/colisores_convertidos_v1.txt", true);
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
          if (mot == null) lista.Add(mc); else { recusa.TryGetValue(mot, out var q); recusa[mot] = q + 1; if (mot == "recorte" || mot == "passagem") rec.AppendLine(mot + "	" + Caminho(mc.transform)); }
        }
      }
      System.IO.File.WriteAllText(PASTA + "recusas_" + modo + ".txt", rec.ToString());
      var bk = new StringBuilder();
      foreach (var mc in lista) { var arr = mc.GetComponents<MeshCollider>(); bk.AppendLine($"{Caminho(mc.transform)}\t{System.Array.IndexOf(arr, mc)}\t{mc.convex}\t{mc.sharedMesh.name}\tv{mc.sharedMesh.vertexCount}"); }
      System.IO.File.WriteAllText(PASTA + "antes/colisores_convertidos" + (modo == "aplicar" || modo == "refazer_aplicar" ? "" : "_" + modo) + ".txt", bk.ToString());
      foreach (var mc in lista) mc.convex = true;
      Physics.SyncTransforms();
      // casco que o PhysX não conseguiu criar volta a ser malha (nunca deixar peça sem colisão)
      var falhou = lista.Where(mc => !CascoOk(mc)).ToList();
      foreach (var mc in falhou) { mc.convex = false; lista.Remove(mc); }
      recusa["casco_falhou"] = falhou.Count;
      if (falhou.Count > 0) Physics.SyncTransforms();
      bk.Clear(); foreach (var mc in lista) { var arr = mc.GetComponents<MeshCollider>(); bk.AppendLine($"{Caminho(mc.transform)}	{System.Array.IndexOf(arr, mc)}	False	{mc.sharedMesh.name}	v{mc.sharedMesh.vertexCount}"); }
      System.IO.File.WriteAllText(PASTA + "antes/colisores_convertidos" + (modo == "aplicar" || modo == "refazer_aplicar" ? "" : "_" + modo) + ".txt", bk.ToString());
    }
    var res = Varrer(modo);
    string cab = $"modo={modo} convertidos={lista.Count} recusas={string.Join(",", recusa.Select(kv => kv.Key + ":" + kv.Value))} {res} tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s";
    if (modo == "simular" || modo == "refazer_simular") { foreach (var mc in lista) mc.convex = false; foreach (var mc in antigos) mc.convex = true; Physics.SyncTransforms(); }
    if (modo == "refazer_aplicar") { foreach (var mc in antigos) EditorUtility.SetDirty(mc); }
    if (modo == "aplicar" || modo == "refazer_aplicar") {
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
