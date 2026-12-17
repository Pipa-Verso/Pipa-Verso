// [21/10/2026 T07] Eduardo (print da Praça do Vento): "Essa quadra inteira tá vazia, precisa colocar casas, eu já te falei isso."
// Enche as faixas vazias de frente para a rua das quadras (lotes Quadras_novas_lotes, Bairro_Praca/Quarteirao_*, e o gramado
// das quadras em volta do Parque) com CÓPIAS das casas já aprovadas que estão em CasasNovas (Praca_Casa1 e Vila_Casa1/2/3 com
// as variantes de cor). Nada de modelo novo. Para cada eixo de rua (malha_viaria.json _eixos), dos dois lados, a cada 1 m:
// acha a borda do lote (1º ponto da normal em que o raio cai no lote), põe a frente da casa ali (até +1 m), exige que os
// 9 raios da pegada caiam no lote (sem nada por cima) com desnível < 0,3 m, OverlapBox sem colisor, nenhuma caixa de
// renderer (árvore, poste, fio) dentro da pegada e nenhuma casa já planejada. Planeja TUDO antes e só depois instancia.
// colocar = "listar" (só planeja e grava o plano em JSON) ou "colocar" (cria em CasasNovas/Quadras_T07, salva, conta !u!115).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq; using System.Text.RegularExpressions;
public static class Script {
  static Dictionary<Collider, int> cache = new Dictionary<Collider, int>();
  static string Cam(Transform t) { string s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
  static bool NoParque(float x, float z) => x > 575 && x < 985 && z > 205 && z < 515 && !(x > 620 && x < 940 && z > 240 && z < 465);
  // 1 = chão de lote livre; 0 = outra coisa
  static int Tipo(Collider c, Vector3 p) {
    if (!cache.TryGetValue(c, out var k)) { var l = Cam(c.transform).ToLowerInvariant();
      k = (l.Contains("quadras_novas_lotes") || l.Contains("bairro_praca/quarteirao_")) ? 1 : l.EndsWith("chao_grama_cidade") ? 2 : 0; cache[c] = k; }
    if (k == 2) return 0;   // gramado do Parque: não é quadra vazia (são recuos dos prédios do Parque) — fica fora
    return k;
  }
  static bool Lote(Vector3 xz, out float y) {
    y = 0; if (!Physics.Raycast(new Vector3(xz.x, 150, xz.z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) return false;
    y = h.point.y; return Tipo(h.collider, h.point) == 1;
  }
  class Mod { public Transform t; public string nome, tipo; public Vector3 frente; public float w, dep, alt; public Vector3 cLocal; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = "colocar"; bool colocar = modo == "colocar";
    var raiz = GameObject.Find("ReeloCityBairros"); var cn = raiz.transform.Find("CasasNovas");
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var eixos = new List<(string nome, List<Vector2> pts)>();
    foreach (var e in (JArray)J["_eixos"]) eixos.Add(((string)e["nome"], ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList()));
    Vector2 RuaMaisPerto(Vector2 q) { Vector2 best = Vector2.zero; float bd = float.MaxValue; foreach (var a in eixos) for (int i = 1; i < a.pts.Count; i++) { var ab = a.pts[i] - a.pts[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a.pts[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a.pts[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } return best; }
    // ---- modelos: casas já aprovadas em CasasNovas/Quadras e /Praca; frente local = voto de todas as instâncias do tipo
    var todas = cn.Find("Quadras").Cast<Transform>().Concat(cn.Find("Praca").Cast<Transform>()).ToList();
    string Var(Transform t) => Regex.Replace(t.name, @"^CasaNova_[A-Za-z]+_\d+_", "");
    string TipoDe(string v) => Regex.Replace(v, @"_c\d$", "");
    var votos = new Dictionary<string, Vector3>();
    foreach (var t in todas) { var tp = TipoDe(Var(t)); if (!(tp == "Praca_Casa1" || tp.StartsWith("Vila_Casa"))) continue;
      var r = RuaMaisPerto(new Vector2(t.position.x, t.position.z)); var dl = t.InverseTransformDirection(new Vector3(r.x - t.position.x, 0, r.y - t.position.z).normalized); dl.y = 0;
      var fl = Mathf.Abs(dl.x) > Mathf.Abs(dl.z) ? new Vector3(Mathf.Sign(dl.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(dl.z));
      votos[tp + "|" + fl] = (votos.TryGetValue(tp + "|" + fl, out var v0) ? v0 : Vector3.zero) + Vector3.one; }
    var frentePorTipo = new Dictionary<string, Vector3>(); var votoTxt = new List<string>();
    foreach (var g in votos.GroupBy(kv => kv.Key.Split('|')[0])) { var best = g.OrderByDescending(kv => kv.Value.x).First(); var s = best.Key.Split('|')[1].Trim('(', ')').Split(','); frentePorTipo[g.Key] = new Vector3(float.Parse(s[0], System.Globalization.CultureInfo.InvariantCulture), 0, float.Parse(s[2], System.Globalization.CultureInfo.InvariantCulture)); votoTxt.Add(g.Key + ":" + string.Join("/", g.Select(kv => kv.Key.Split('|')[1] + "=" + kv.Value.x))); }
    var mods = new List<Mod>();
    foreach (var grp in todas.GroupBy(Var)) { var tp = TipoDe(grp.Key); if (!frentePorTipo.ContainsKey(tp)) continue; var t = grp.First();
      var lod = t.GetComponent<LODGroup>(); var rs0 = lod ? lod.GetLODs()[0].renderers.Where(r => r).ToList() : t.GetComponentsInChildren<Renderer>().ToList();
      var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
      foreach (var r in rs0) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var b = f.sharedMesh.bounds;
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); var w_ = t.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w_); mx = Vector3.Max(mx, w_); } }
      var fl = frentePorTipo[tp]; var tam = mx - mn;
      mods.Add(new Mod { t = t, nome = grp.Key, tipo = tp, frente = fl, alt = tam.y, w = fl.x != 0 ? tam.z : tam.x, dep = fl.x != 0 ? tam.x : tam.z, cLocal = (mn + mx) / 2 }); }
    var porTipo = mods.GroupBy(m => m.tipo).ToDictionary(g => g.Key, g => g.ToList());
    // peso dos tipos da Vila = quantas casas de cada já existem nas quadras
    var pesoVila = todas.Select(t => TipoDe(Var(t))).Where(x => x.StartsWith("Vila_Casa")).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
    // ---- caixas dos renderers (árvores, postes, fios, muros...) num hash de 10 m
    var hash = new Dictionary<long, List<Bounds>>(); var nomes = new Dictionary<long, List<string>>(); var verts = new Dictionary<long, List<Vector3[]>>(); int nFios = 0; var dbg = new Dictionary<string,int>(); long K(int i, int j) => ((long)i << 32) ^ (uint)j;
    int nRend = 0;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var b = r.bounds; if (b.size.x > 60 || b.size.z > 60 || b.size.y < 0.25f) continue; if (r is ParticleSystemRenderer) continue;
      string cr = Cam(r.transform); Vector3[] vv = null;
      if (cr.Contains("RedeEletrica/RE_Fiacao") || cr.Contains("RedeEletrica/RE_Ramais")) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { try { var lv = mf.sharedMesh.vertices; if (lv.Length > 0) { vv = lv.Select(v => r.transform.TransformPoint(v)).ToArray(); nFios++; } } catch { } } }
      for (int i = Mathf.FloorToInt(b.min.x / 10); i <= Mathf.FloorToInt(b.max.x / 10); i++) for (int j = Mathf.FloorToInt(b.min.z / 10); j <= Mathf.FloorToInt(b.max.z / 10); j++) { if (!hash.TryGetValue(K(i, j), out var L)) { hash[K(i, j)] = L = new List<Bounds>(); nomes[K(i, j)] = new List<string>(); verts[K(i, j)] = new List<Vector3[]>(); } L.Add(b); nomes[K(i, j)].Add(cr); verts[K(i, j)].Add(vv); }
      nRend++; }
    var rnd = new System.Random(2110);
    var plano = new List<(Mod m, Vector2 c, Vector2 fwd, float y, string rua)>();
    var motivos = new Dictionary<string, int>(); void M(string k) { motivos[k] = (motivos.TryGetValue(k, out var v) ? v : 0) + 1; }
    bool Cruza(Vector2 c, Vector2 ax, Vector2 az, float hx, float hz, Bounds b) {   // OBB (c, eixos ax/az, meias hx/hz) × AABB 2D
      var bc = new Vector2(b.center.x, b.center.z); var bh = new Vector2(b.extents.x, b.extents.z); var d = bc - c;
      foreach (var n in new[] { Vector2.right, Vector2.up, ax, az }) { float ro = hx * Mathf.Abs(Vector2.Dot(ax, n)) + hz * Mathf.Abs(Vector2.Dot(az, n)); float rb = bh.x * Mathf.Abs(n.x) + bh.y * Mathf.Abs(n.y); if (Mathf.Abs(Vector2.Dot(d, n)) > ro + rb) return false; }
      return true; }
    bool ObbObb(Vector2 c1, Vector2 a1, Vector2 b1, float h1x, float h1z, Vector2 c2, Vector2 a2, Vector2 b2, float h2x, float h2z) {
      var d = c2 - c1; foreach (var n in new[] { a1, b1, a2, b2 }) { float r1 = h1x * Mathf.Abs(Vector2.Dot(a1, n)) + h1z * Mathf.Abs(Vector2.Dot(b1, n)); float r2 = h2x * Mathf.Abs(Vector2.Dot(a2, n)) + h2z * Mathf.Abs(Vector2.Dot(b2, n)); if (Mathf.Abs(Vector2.Dot(d, n)) > r1 + r2) return false; } return true; }
    foreach (var a in eixos) for (int lado = -1; lado <= 1; lado += 2) {
      float pular = 0f;
      for (int i = 1; i < a.pts.Count; i++) {
        var p0 = a.pts[i - 1]; var p1 = a.pts[i]; float L = Vector2.Distance(p0, p1); if (L < 0.01f) continue;
        var tg = (p1 - p0) / L; var nr = new Vector2(-tg.y, tg.x) * lado;
        for (float s = 0; s < L; s += 1f) {
          if (pular > 0) { pular -= 1f; continue; }
          var P = p0 + tg * s;
          // rua em frente tem que estar no nível do chão (as rampas LN_R1 da Laje sobem a 8–12 m: casa não pode ficar de cara para o barranco)
          if (Physics.Raycast(new Vector3(P.x, 150, P.y), Vector3.down, out var hRua, 300, ~0, QueryTriggerInteraction.Ignore) && (hRua.point.y > 1.0f || Cam(hRua.collider.transform).Contains("LN_R1"))) { M("rua_elevada"); continue; }
          // borda do lote: 1º ponto da normal (até 45 m) em que o raio cai em lote livre
          float dF = -1; for (float d = 1f; d <= 45f; d += 0.25f) { var q = P + nr * d; if (Lote(new Vector3(q.x, 0, q.y), out _)) { dF = d; break; }
            if (Physics.Raycast(new Vector3(q.x, 150, q.y), Vector3.down, out var hh, 300, ~0, QueryTriggerInteraction.Ignore) && Tipo(hh.collider, hh.point) == 0 && hh.point.y > 1.0f && !Cam(hh.collider.transform).Contains("MalhaViaria")) break; }
          if (dF < 0) continue;
          var Pf = P + nr * dF; bool naPraca = Pf.x > 575 && Pf.x < 990 && Pf.y > -140 && Pf.y < 180;
          // ordem de tentativa: na Praça a Praca_Casa1 (se couber), senão as da Vila (maior primeiro); fora dela, Vila sorteada pelo peso
          var ordem = new List<string>();
          if (naPraca) { ordem.Add("Praca_Casa1"); ordem.Add("Vila_Casa3"); ordem.AddRange(new[] { "Vila_Casa1", "Vila_Casa2" }.OrderBy(_ => rnd.Next())); }
          else { var tot = pesoVila.Values.Sum(); int r0 = rnd.Next(tot); string first = null; foreach (var kv in pesoVila) { if (r0 < kv.Value) { first = kv.Key; break; } r0 -= kv.Value; } ordem.Add(first); ordem.AddRange(pesoVila.Keys.Where(k => k != first).OrderBy(_ => rnd.Next())); }
          bool feito = false;
          foreach (var tp in ordem) { if (!porTipo.ContainsKey(tp)) continue; var vs = porTipo[tp]; var m = vs[rnd.Next(vs.Count)];
            for (float extra = 0f; extra <= 1.0f && !feito; extra += 0.25f) {
              float dd = dF + extra; var c2 = P + nr * (dd + m.dep / 2f); var ax = tg; var az = -nr; float hx = m.w / 2f, hz = m.dep / 2f;
              // 9 raios no lote, sem nada por cima, plano
              float yMin = float.MaxValue, yMax = float.MinValue; bool ok = true;
              foreach (var o in new[] { new Vector2(0, 0), new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) }) {
                var q = c2 + ax * (o.x * (hx - 0.15f)) + az * (o.y * (hz - 0.15f));
                if (!Lote(new Vector3(q.x, 0, q.y), out var y)) { ok = false; break; } yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y); }
              if (!ok) { M(tp+":raio"); continue; }
              if (yMax - yMin > 0.3f) { M(tp+":desnivel"); continue; }
              var qBox = Quaternion.LookRotation(new Vector3(-nr.x, 0, -nr.y));
              var centro = new Vector3(c2.x, yMin + 4.2f, c2.y);
              if (Physics.OverlapBox(centro, new Vector3(hx + 0.3f, 4f, hz + 0.3f), qBox, ~0, QueryTriggerInteraction.Collide).Any(c => Tipo(c, centro) == 0 && !(c.bounds.size.x > 60 || c.bounds.size.z > 60))) { M(tp+":colisor"); continue; }
              bool bate = false; var bmin = c2 - Vector2.one * (hx + hz); var bmax = c2 + Vector2.one * (hx + hz);
              for (int ii = Mathf.FloorToInt(bmin.x / 10); ii <= Mathf.FloorToInt(bmax.x / 10) && !bate; ii++) for (int jj = Mathf.FloorToInt(bmin.y / 10); jj <= Mathf.FloorToInt(bmax.y / 10) && !bate; jj++)
                if (hash.TryGetValue(K(ii, jj), out var Lb)) for (int kb = 0; kb < Lb.Count; kb++) { var b = Lb[kb]; if (b.max.y < yMin + 0.3f || b.min.y > yMin + m.alt + 0.5f) continue; if (Cruza(c2, ax, az, hx + 0.3f, hz + 0.3f, b)) {
                  var vv2 = verts[K(ii, jj)][kb]; if (vv2 != null && !vv2.Any(v => { var dv2 = new Vector2(v.x, v.z) - c2; return Mathf.Abs(Vector2.Dot(dv2, ax)) < hx + 0.3f && Mathf.Abs(Vector2.Dot(dv2, az)) < hz + 0.3f && v.y > yMin && v.y < yMin + m.alt + 0.5f; })) continue; bate = true; if (naPraca) { var nn = Regex.Replace(nomes[K(ii, jj)][kb], @"\d+", "#"); dbg[nn] = (dbg.TryGetValue(nn, out var dv) ? dv : 0) + 1; } break; } }
              if (bate) { M(tp+":renderer"); continue; }
              if (plano.Any(pp => Vector2.Distance(pp.c, c2) < 30f && ObbObb(pp.c, new Vector2(-pp.fwd.y, pp.fwd.x), pp.fwd, pp.m.w / 2f + 0.4f, pp.m.dep / 2f + 0.4f, c2, ax, az, hx + 0.4f, hz + 0.4f))) { M(tp+":outra"); continue; }
              plano.Add((m, c2, az, yMin, a.nome)); feito = true; pular = m.w + 0.8f;
            }
            if (feito) break; }
        }
      }
    }
    // relatório por região
    string Reg(Vector2 c) => (c.x > 575 && c.x < 990 && c.y > -140 && c.y < 180) ? "Praca_do_Vento" : (c.x > 575 && c.y > 200) ? "Parque_Solto" : (c.x < 185 && c.y > 185) ? "Laje_Nova/norte" : (c.x < 185) ? "Vila" : (c.y > 180) ? "Centro" : "Arena";
    var rel = string.Join("; ", plano.GroupBy(p => Reg(p.c)).Select(g => g.Key + "=" + g.Count() + " (" + string.Join(",", g.GroupBy(p => p.m.tipo).Select(h => h.Key + "×" + h.Count())) + ")"));
    var arr = new JArray(plano.Select(p => new JObject { ["modelo"] = p.m.nome, ["x"] = p.c.x, ["z"] = p.c.y, ["fx"] = p.fwd.x, ["fz"] = p.fwd.y, ["w"] = p.m.w, ["dep"] = p.m.dep, ["y"] = p.y, ["rua"] = p.rua, ["regiao"] = Reg(p.c) }));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/plano_" + modo + ".json", arr.ToString());
    string cab = $"fios_com_vertices={nFios} dims=[{string.Join(" ", porTipo.Select(kv => kv.Key + ":" + kv.Value[0].w.ToString("F1") + "x" + kv.Value[0].dep.ToString("F1") + "h" + kv.Value[0].alt.ToString("F1")))}] modelos={mods.Count} renderers_obst={nRend} frentes=[{string.Join(" ", votoTxt)}] plano={plano.Count} :: {rel} :: recusas {string.Join(",", motivos.Select(kv => kv.Key + "=" + kv.Value))}";
    if (!colocar) return cab + " DBG " + string.Join(" | ", dbg.OrderByDescending(kv => kv.Value).Take(25).Select(kv => kv.Key + "=" + kv.Value));
    // ---- colocar
    var cena = raiz.scene; if (cena.isDirty) return "ERRO: cena suja ao entrar :: " + cab;
    var pai = cn.Find("Quadras_T07"); if (pai) Object.DestroyImmediate(pai.gameObject);
    pai = new GameObject("Quadras_T07").transform; pai.SetParent(cn, false);
    int n = 0; float maxErrY = 0, maxErrXZ = 0;
    foreach (var p in plano) {
      n++; var go = Object.Instantiate(p.m.t.gameObject, pai); go.name = "CasaNova_T07_" + n.ToString("0000") + "_" + p.m.nome;
      var alvo = new Vector3(p.fwd.x, 0, p.fwd.y);
      go.transform.rotation = Quaternion.LookRotation(alvo) * Quaternion.Inverse(Quaternion.LookRotation(p.m.frente));
      go.transform.position = Vector3.zero; var cw = go.transform.TransformPoint(p.m.cLocal);
      var lod = go.GetComponent<LODGroup>(); var rs0 = lod ? lod.GetLODs()[0].renderers.Where(r => r).ToArray() : go.GetComponentsInChildren<Renderer>();
      var b = rs0.Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
      go.transform.position = new Vector3(p.c.x - cw.x, p.y - b.min.y, p.c.y - cw.z);
      var b2 = rs0.Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
      maxErrY = Mathf.Max(maxErrY, Mathf.Abs(b2.min.y - p.y)); maxErrXZ = Mathf.Max(maxErrXZ, new Vector2(b2.center.x - p.c.x, b2.center.z - p.c.y).magnitude);
    }
    Physics.SyncTransforms();
    var rsT = pai.GetComponentsInChildren<Renderer>(); long tris0 = 0; int r0n = 0, col = pai.GetComponentsInChildren<Collider>().Length, lods = pai.GetComponentsInChildren<LODGroup>().Length;
    foreach (var lg in pai.GetComponentsInChildren<LODGroup>()) foreach (var r in lg.GetLODs()[0].renderers) { if (!r) continue; r0n++; var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { var mm = mf.sharedMesh; for (int si = 0; si < mm.subMeshCount; si++) tris0 += (long)mm.GetIndexCount(si) / 3; } }
    cab = $"renderers={rsT.Length} (LOD0 {r0n}) tris_LOD0={tris0} colisores={col} LODGroups={lods} :: " + cab;
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"colocadas {n} casas em CasasNovas/Quadras_T07, base-chão máx {maxErrY:F3} m, centro máx {maxErrXZ:F2} m, salvo={salvo}, !u!115={u115} :: {cab}";
  }
}
