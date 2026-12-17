// [21/10/2026 T07 v3] Complemento da v2 (mantém as 639 casas da v2): enche o que ainda está vazio, inclusive o miolo das quadras da
// Praça do Vento (só Praca_Casa1) e, se @PRACAS@=1, as áreas MalhaViaria/Pracas_novas vazias (lote sem nada em cima). Nada é apagado da v2.
// [texto original da v2] Eduardo: "Essa quadra inteira tá vazia, precisa colocar casas, eu já te falei isso."
// Refaz o enchimento das quadras (a v1 foi reprovada): apaga Quadras_T07 (só o que o próprio T07 pôs) e replaneja:
//  - estilo do bairro: em volta de cada ponto conta as casas aprovadas existentes (60 m); se a maioria é Praca_Casa1 → só
//    Praca_Casa1 (sobrado colorido da Praça), senão casas da Vila. Nada de modelo novo, escala 1.
//  - fileira 0: de frente para a rua, encostada na borda do lote, casas lado a lado (vão 0,5 m Praça / 0,3 m Vila).
//    Se o lote é raso para o sobrado (quadra de 32 m com fileira de costas), a frente avança no máximo 3 m sobre a calçada,
//    desde que sobrem ≥ 5 m de calçada até o asfalto.
//  - fileiras do miolo: costas com costas (encostada nas costas de uma casa) virada para dentro, ou de frente para uma viela
//    de 2,5 m que fica livre (faixa reservada, nenhuma casa entra nela).
//  - nada entra em nada: raios da pegada no lote, OverlapBox (folga 0,1 m), fios principais bloqueiam, árvores/ramais que
//    ficam dentro de uma casa planejada são APAGADOS (lista em v2/apagados.json). Planeja tudo antes, instancia uma vez, salva.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq; using System.Text.RegularExpressions;
public static class Script {
  const string MODO = "@MODO@";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T07_quadra_vazia/v3/";
  const bool PRACAS = "@PRACAS@" == "1";
  static Dictionary<Collider, int> cache = new Dictionary<Collider, int>();
  static string Cam(Transform t) { string s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
  // 1 lote livre; 3 calçada; 4 asfalto; 2 gramado do parque; 0 outra coisa
  static int Tipo(Collider c) {
    if (!cache.TryGetValue(c, out var k)) { var l = Cam(c.transform).ToLowerInvariant();
      k = (l.Contains("quadras_novas_lotes") || (PRACAS && l.Contains("malhaviaria/pracas_novas")) || l.Contains("bairro_praca/quarteirao_")) ? 1 : l.EndsWith("malhaviaria/calcadas") ? 3 : (l.EndsWith("malhaviaria/asfalto") || l.Contains("asfalto_ruas")) ? 4 : l.EndsWith("chao_grama_cidade") ? 2 : l.Contains("preenchimento_frestas") ? 5 : 0; cache[c] = k; }
    return k; }
  static int Chao(Vector2 q, out float y) { y = 0; if (!Physics.Raycast(new Vector3(q.x, 150, q.y), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) return -1; y = h.point.y; return Tipo(h.collider); }
  static readonly Regex VEG = new Regex(@"(?i)(arvore|árvore|tree|arbust|palmeira|palm|bush|coqueiro|moita)");
  static readonly Regex RAMAL = new Regex(@"(?i)(re_ramais|ramal)");
  // alvo apagável (raiz da árvore/ramal) ou null se bloqueia
  static Transform Apagavel(Transform t, Bounds b) {
    var cm = Cam(t);
    if (RAMAL.IsMatch(cm) && b.size.x < 30 && b.size.z < 30 && !cm.Contains("CasasNovas")) { var q = t; while (q.parent && RAMAL.IsMatch(q.parent.name) && q.parent.childCount <= 20 && !q.parent.name.StartsWith("RE_")) q = q.parent; return q; }
    if (!VEG.IsMatch(cm) || b.size.x > 25 || b.size.z > 25 || cm.Contains("CasasNovas")) return null;
    var r = t; while (r.parent && VEG.IsMatch(r.parent.name) && r.parent.childCount <= 10 && r.parent.parent) r = r.parent;
    return r; }
  class Mod { public Transform t; public string nome, tipo; public Vector3 frente; public float w, dep, alt; public Vector3 cLocal; }
  class Pl { public Mod m; public Vector2 c, fwd; public float y; public string rua, estilo; public int passe; }
  struct Obb { public Vector2 c, ax, az; public float hx, hz; }
  static bool ObbObb(Obb a, Obb b) { var d = b.c - a.c; foreach (var n in new[] { a.ax, a.az, b.ax, b.az }) { float r1 = a.hx * Mathf.Abs(Vector2.Dot(a.ax, n)) + a.hz * Mathf.Abs(Vector2.Dot(a.az, n)); float r2 = b.hx * Mathf.Abs(Vector2.Dot(b.ax, n)) + b.hz * Mathf.Abs(Vector2.Dot(b.az, n)); if (Mathf.Abs(Vector2.Dot(d, n)) > r1 + r2) return false; } return true; }
  static bool ObbAabb(Obb o, Bounds b) { var bc = new Vector2(b.center.x, b.center.z); var bh = new Vector2(b.extents.x, b.extents.z); var d = bc - o.c;
    foreach (var n in new[] { Vector2.right, Vector2.up, o.ax, o.az }) { float ro = o.hx * Mathf.Abs(Vector2.Dot(o.ax, n)) + o.hz * Mathf.Abs(Vector2.Dot(o.az, n)); float rb = bh.x * Mathf.Abs(n.x) + bh.y * Mathf.Abs(n.y); if (Mathf.Abs(Vector2.Dot(d, n)) > ro + rb) return false; } return true; }
  static bool Dentro(Obb o, Vector2 p) { var d = p - o.c; return Mathf.Abs(Vector2.Dot(d, o.ax)) < o.hx && Mathf.Abs(Vector2.Dot(d, o.az)) < o.hz; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool colocar = MODO == "colocar";
    var raiz = GameObject.Find("ReeloCityBairros"); var cn = raiz.transform.Find("CasasNovas"); var cena = raiz.scene;
    if (colocar && cena.isDirty) return "ERRO: cena suja ao entrar";
    // 0) tira da física as casas da v1 (só são apagadas de verdade no modo colocar)
    Transform velho = null; var t7 = cn.Find("Quadras_T07"); int nVelho = t7 ? t7.childCount : 0;
    // ordem do coordenador: nenhuma Vila_Casa do T07 dentro da Praça do Vento
    var vilaNaPraca = t7 ? t7.Cast<Transform>().Where(t => t.name.Contains("Vila_Casa") && t.position.x > 575 && t.position.x < 990 && t.position.z > -140 && t.position.z < 180).ToList() : new List<Transform>();
    // v3b: fileira leste da avenida (Pracas_novas x 961..985, z 66..120): as 3 casas v3 (z 85/99/113) são trocadas por 4 geminadas
    var lesteVelhas = t7 ? t7.Cast<Transform>().Where(t => t.name.Contains("Praca_Casa1") && Regex.IsMatch(t.name, @"^CasaNova_T07_06(4[0-9]|5[0-3])_")).Where(t => { var b = t.GetComponent<LODGroup>().GetLODs()[0].renderers.Where(r => r).Select(r => r.bounds).Aggregate((a, c) => { a.Encapsulate(c); return a; }); return Mathf.Abs(b.center.x - 976.2f) < 1.5f && b.center.z > 80 && b.center.z < 118; }).ToList() : new List<Transform>();
    if ("@GRADE@" == "1") foreach (var t in lesteVelhas) t.gameObject.SetActive(false);
    Physics.SyncTransforms();
    try {
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var eixos = new List<(string nome, List<Vector2> pts)>();
    foreach (var e in (JArray)J["_eixos"]) eixos.Add(((string)e["nome"], ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList()));
    float DistEixo(Vector2 q, List<Vector2> pts) { float bd = float.MaxValue; for (int i = 1; i < pts.Count; i++) { var ab = pts[i] - pts[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - pts[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); bd = Mathf.Min(bd, (pts[i - 1] + ab * t - q).sqrMagnitude); } return Mathf.Sqrt(bd); }
    bool NaPraca(Vector2 c) => c.x > 575 && c.x < 990 && c.y > -140 && c.y < 180;
    Vector2 RuaMaisPerto(Vector2 q) { Vector2 best = Vector2.zero; float bd = float.MaxValue; foreach (var a in eixos) for (int i = 1; i < a.pts.Count; i++) { var ab = a.pts[i] - a.pts[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a.pts[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a.pts[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } return best; }
    // ---- modelos (casas aprovadas em CasasNovas/Quadras e /Praca)
    var todas = cn.Find("Quadras").Cast<Transform>().Concat(cn.Find("Praca").Cast<Transform>()).ToList();
    string Var(Transform t) => Regex.Replace(t.name, @"^CasaNova_[A-Za-z]+_\d+_", "");
    string TipoDe(string v) => Regex.Replace(v, @"_c\d$", "");
    var votos = new Dictionary<string, int>();
    foreach (var t in todas) { var tp = TipoDe(Var(t)); if (!(tp == "Praca_Casa1" || tp.StartsWith("Vila_Casa"))) continue;
      var r = RuaMaisPerto(new Vector2(t.position.x, t.position.z)); var dl = t.InverseTransformDirection(new Vector3(r.x - t.position.x, 0, r.y - t.position.z).normalized);
      var fl = Mathf.Abs(dl.x) > Mathf.Abs(dl.z) ? new Vector3(Mathf.Sign(dl.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(dl.z)); var k = tp + "|" + fl.x + "|" + fl.z; votos[k] = (votos.TryGetValue(k, out var v0) ? v0 : 0) + 1; }
    var frentePorTipo = new Dictionary<string, Vector3>();
    foreach (var g in votos.GroupBy(kv => kv.Key.Split('|')[0])) { var s = g.OrderByDescending(kv => kv.Value).First().Key.Split('|'); frentePorTipo[g.Key] = new Vector3(float.Parse(s[1]), 0, float.Parse(s[2])); }
    var mods = new List<Mod>();
    foreach (var grp in todas.GroupBy(Var)) { var tp = TipoDe(grp.Key); if (!frentePorTipo.ContainsKey(tp)) continue; var t = grp.First();
      var lod = t.GetComponent<LODGroup>(); var rs0 = lod ? lod.GetLODs()[0].renderers.Where(r => r).ToList() : t.GetComponentsInChildren<Renderer>().ToList();
      var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
      foreach (var r in rs0) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var b = f.sharedMesh.bounds;
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); var w_ = t.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w_); mx = Vector3.Max(mx, w_); } }
      var fl = frentePorTipo[tp]; var tam = mx - mn;
      mods.Add(new Mod { t = t, nome = grp.Key, tipo = tp, frente = fl, alt = tam.y, w = fl.x != 0 ? tam.z : tam.x, dep = fl.x != 0 ? tam.x : tam.z, cLocal = (mn + mx) / 2 }); }
    var porTipo = mods.GroupBy(m => m.tipo).ToDictionary(g => g.Key, g => g.ToList());
    var pesoVila = todas.Select(t => TipoDe(Var(t))).Where(x => x.StartsWith("Vila_Casa")).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
    // estilo do bairro por vizinhança (casas aprovadas existentes, sem a v1)
    var existentes = todas.Select(t => (p: new Vector2(t.position.x, t.position.z), pr: TipoDe(Var(t)) == "Praca_Casa1")).ToList();
    foreach (var t in cn.Cast<Transform>().Where(g => g.name.StartsWith("LajeNova")).SelectMany(g => g.Cast<Transform>())) existentes.Add((new Vector2(t.position.x, t.position.z), false));
    string Estilo(Vector2 q) { if (NaPraca(q)) return "praca"; int a = 0, b = 0; foreach (var e in existentes) if ((e.p - q).sqrMagnitude < 3600) { if (e.pr) a++; else b++; } return a > 0 && a >= b ? "praca" : "vila"; }
    // ---- obstáculos por renderer (hash 10 m)
    var hash = new Dictionary<long, List<int>>(); var obB = new List<Bounds>(); var obT = new List<Transform>(); var obV = new List<Vector3[]>(); var obDel = new List<Transform>();
    long K(int i, int j) => ((long)i << 32) ^ (uint)j;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var b = r.bounds; if (b.size.x > 60 || b.size.z > 60 || b.size.y < 0.25f) continue; if (r is ParticleSystemRenderer) continue;
      string cr = Cam(r.transform); Vector3[] vv = null;
      if (cr.Contains("RedeEletrica/RE_Fiacao") || cr.Contains("RedeEletrica/RE_Ramais") || cr.Contains("Fios_")) { var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { try { var lv = mf.sharedMesh.vertices; if (lv.Length > 0) vv = lv.Select(v => r.transform.TransformPoint(v)).ToArray(); } catch { } } }
      int id = obB.Count; obB.Add(b); obT.Add(r.transform); obV.Add(vv); obDel.Add(Apagavel(r.transform, b));
      for (int i = Mathf.FloorToInt(b.min.x / 10); i <= Mathf.FloorToInt(b.max.x / 10); i++) for (int j = Mathf.FloorToInt(b.min.z / 10); j <= Mathf.FloorToInt(b.max.z / 10); j++) { if (!hash.TryGetValue(K(i, j), out var L)) hash[K(i, j)] = L = new List<int>(); L.Add(id); } }
    var rnd = new System.Random(2110);
    var plano = new List<Pl>(); var pegadas = new List<Obb>(); var faixas = new List<Obb>(); var apagar = new HashSet<Transform>();
    var hP = new Dictionary<long, List<int>>(); var hF = new Dictionary<long, List<int>>();
    void Add(List<Obb> l, Dictionary<long, List<int>> h, Obb o) { int id = l.Count; l.Add(o); float r = o.hx + o.hz; for (int i = Mathf.FloorToInt((o.c.x - r) / 20); i <= Mathf.FloorToInt((o.c.x + r) / 20); i++) for (int j = Mathf.FloorToInt((o.c.y - r) / 20); j <= Mathf.FloorToInt((o.c.y + r) / 20); j++) { if (!h.TryGetValue(K(i, j), out var L)) h[K(i, j)] = L = new List<int>(); L.Add(id); } }
    bool Bate(List<Obb> l, Dictionary<long, List<int>> h, Obb o) { float r = o.hx + o.hz; for (int i = Mathf.FloorToInt((o.c.x - r) / 20); i <= Mathf.FloorToInt((o.c.x + r) / 20); i++) for (int j = Mathf.FloorToInt((o.c.y - r) / 20); j <= Mathf.FloorToInt((o.c.y + r) / 20); j++) if (h.TryGetValue(K(i, j), out var L)) foreach (var id in L) if (ObbObb(l[id], o)) return true; return false; }
    // raster 0,5 m do tipo de chão (só dentro das caixas dos lotes) para pré-filtro rápido
    var lotes = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => Tipo(c) == 1).ToList();
    float rx0 = lotes.Min(c => c.bounds.min.x) - 6, rz0 = lotes.Min(c => c.bounds.min.z) - 6; int RW = Mathf.CeilToInt((lotes.Max(c => c.bounds.max.x) + 6 - rx0) / 0.5f), RH = Mathf.CeilToInt((lotes.Max(c => c.bounds.max.z) + 6 - rz0) / 0.5f);
    var ras = new sbyte[RW * RH]; for (int i = 0; i < ras.Length; i++) ras[i] = -2;
    foreach (var lc in lotes) { var b = lc.bounds; for (int i = Mathf.FloorToInt((b.min.x - rx0) / 0.5f); i <= Mathf.FloorToInt((b.max.x - rx0) / 0.5f); i++) for (int j = Mathf.FloorToInt((b.min.z - rz0) / 0.5f); j <= Mathf.FloorToInt((b.max.z - rz0) / 0.5f); j++) { if (i < 0 || j < 0 || i >= RW || j >= RH || ras[j * RW + i] != -2) continue; ras[j * RW + i] = (sbyte)Chao(new Vector2(rx0 + i * 0.5f + 0.25f, rz0 + j * 0.5f + 0.25f), out _); } }
    int Rapido(Vector2 q) { int i = Mathf.FloorToInt((q.x - rx0) / 0.5f), j = Mathf.FloorToInt((q.y - rz0) / 0.5f); if (i < 0 || j < 0 || i >= RW || j >= RH) return -1; int v = ras[j * RW + i]; return v == -2 ? -1 : v; }
    var motivos = new Dictionary<string, int>(); string pre = ""; void M(string k) { k = pre + k; motivos[k] = (motivos.TryGetValue(k, out var v) ? v : 0) + 1; }
    // ---- valida uma pegada. dCal = até quanto da frente pode ficar sobre calçada (fileira 0)
    bool Valida(Obb o, float alt, float dCalFrente, Vector2 frenteDir, out float yBase, List<Transform> del) {
      yBase = 0; float yMin = float.MaxValue, yMax = float.MinValue;
      int nx = Mathf.Max(2, Mathf.CeilToInt(o.hx * 2 / 1.8f)), nz = Mathf.Max(2, Mathf.CeilToInt(o.hz * 2 / 1.8f));
      for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) {
        float u = -1 + 2f * i / nx, v = -1 + 2f * j / nz; var q = o.c + o.ax * (u * (o.hx - 0.15f)) + o.az * (v * (o.hz - 0.15f));
        int tp = Chao(q, out var y); if (tp == 1) { } else if (tp == 3 && dCalFrente > 0 && Vector2.Dot(q - o.c, frenteDir) > o.hz - dCalFrente - 0.2f) { } else { M("pegada_fora_do_lote"); return false; }
        yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y); }
      if (yMax - yMin > 0.25f) { M("desnivel"); return false; }
      yBase = yMin;
      if (Bate(pegadas, hP, o)) { M("outra_casa_planejada"); return false; }
      if (Bate(faixas, hF, o)) { M("viela_reservada"); return false; }
      var qBox = Quaternion.LookRotation(new Vector3(o.az.x, 0, o.az.y)); var centro = new Vector3(o.c.x, yMin + 0.25f + alt / 2f, o.c.y);
      foreach (var c in Physics.OverlapBox(centro, new Vector3(o.hx + 0.1f, alt / 2f, o.hz + 0.1f), qBox, ~0, QueryTriggerInteraction.Collide)) {
        if (Tipo(c) != 0 || c.bounds.size.x > 60 || c.bounds.size.z > 60) continue; if (c.isTrigger && !c.GetComponent<Renderer>()) continue;
        var ap = Apagavel(c.transform, c.bounds); if (ap != null) { del.Add(ap); continue; } M("colisor:" + Regex.Replace(c.transform.root == c.transform ? c.name : Cam(c.transform).Split('/').Skip(1).FirstOrDefault() ?? c.name, @"\d+", "#")); return false; }
      var oM = o; oM.hx += 0.1f; oM.hz += 0.1f; var bmin = o.c - Vector2.one * (o.hx + o.hz); var bmax = o.c + Vector2.one * (o.hx + o.hz); var vistos = new HashSet<int>();
      for (int ii = Mathf.FloorToInt(bmin.x / 10); ii <= Mathf.FloorToInt(bmax.x / 10); ii++) for (int jj = Mathf.FloorToInt(bmin.y / 10); jj <= Mathf.FloorToInt(bmax.y / 10); jj++)
        if (hash.TryGetValue(K(ii, jj), out var Lb)) foreach (var id in Lb) { if (!vistos.Add(id)) continue; var b = obB[id]; if (b.max.y < yMin + 0.3f || b.min.y > yMin + alt + 0.5f) continue; if (!ObbAabb(oM, b)) continue;
          if (obT[id] == null) continue; if (apagar.Contains(obDel[id] ?? obT[id])) continue;
          var vv = obV[id]; if (vv != null && !vv.Any(v => Dentro(oM, new Vector2(v.x, v.z)) && v.y > yMin && v.y < yMin + alt + 0.5f)) continue;
          if (obDel[id] != null) { del.Add(obDel[id]); continue; }
          M("renderer:" + Regex.Replace(Cam(obT[id]).Split('/').Skip(1).FirstOrDefault() ?? obT[id].name, @"\d+", "#")); return false; }
      return true; }
    Mod Escolhe(string estilo, string antes) {
      if (estilo == "praca") { var vs = porTipo["Praca_Casa1"].Where(m => m.nome != antes).ToList(); return vs[rnd.Next(vs.Count)]; }
      var tot = pesoVila.Values.Sum(); int r0 = rnd.Next(tot); string tp = pesoVila.Keys.First(); foreach (var kv in pesoVila) { if (r0 < kv.Value) { tp = kv.Key; break; } r0 -= kv.Value; }
      var l = porTipo[tp].Where(m => m.nome != antes).ToList(); return l[rnd.Next(l.Count)]; }
    // existe casa (planejada ou existente) logo atrás da faixa (para costas com costas)
    bool CostasEncostadas(Obb o, Vector2 tras) {
      var faixa = new Obb { c = o.c + tras * (o.hz + 0.6f), ax = o.ax, az = o.az, hx = o.hx * 0.6f, hz = 0.5f };
      if (Bate(pegadas, hP, faixa)) return true;
      var q = Quaternion.LookRotation(new Vector3(o.az.x, 0, o.az.y));
      return Physics.OverlapBox(new Vector3(faixa.c.x, 2.5f, faixa.c.y), new Vector3(faixa.hx, 2f, faixa.hz), q, ~0, QueryTriggerInteraction.Ignore).Any(c => Cam(c.transform).Contains("CasasNovas/") || Cam(c.transform).Contains("Predio")); }
    // ---- passes: 0 = frente para a rua; 1..6 = miolo
    if ("@GRADE@" == "1") { var mP0 = porTipo["Praca_Casa1"][0]; float gx0 = mP0.w / 2f, gz0 = mP0.dep / 2f; int okL = 0; List<Pl> tmp = null; string diag = "";
      foreach (var ini in new[] { 66.0f, 65.8f, 66.2f, 65.6f }) foreach (var gap in new[] { 0.35f, 0.3f, 0.4f, 0.25f }) { if (tmp != null) break;
        var t2 = new List<Pl>(); string ult0 = null; bool tudo = true;
        for (int i = 0; i < 4 && tudo; i++) { var c = new Vector2(984.6f - gz0, ini + gx0 + i * (mP0.w + gap)); var o = new Obb { c = c, ax = new Vector2(0, -1), az = Vector2.right, hx = gx0, hz = gz0 };
          var m = Escolhe("praca", ult0); var dl = new List<Transform>(); var antesM = new Dictionary<string, int>(motivos);
          if (!Valida(o, m.alt, 0f, Vector2.right, out var yb, dl) || dl.Count > 0) { tudo = false; diag += $"[ini{ini} gap{gap} slot{i}: " + string.Join(",", motivos.Where(kv => !antesM.TryGetValue(kv.Key, out var v) || v != kv.Value).Select(kv => kv.Key)) + (dl.Count > 0 ? " apagaria " + string.Join(",", dl.Select(x => x.name)) : "") + "]"; break; }
          t2.Add(new Pl { m = m, c = c, fwd = Vector2.right, y = yb, rua = "Avenida Perimetral (fileira leste)", estilo = "praca", passe = 8 }); ult0 = m.nome; }
        if (tudo) tmp = t2; }
      if (tmp != null) { okL = 4; foreach (var p in tmp) { plano.Add(p); Add(pegadas, hP, new Obb { c = p.c, ax = new Vector2(0, -1), az = Vector2.right, hx = gx0, hz = gz0 }); } }
      else { foreach (var t in lesteVelhas) t.gameObject.SetActive(true); Physics.SyncTransforms(); lesteVelhas.Clear(); }
      M("fileira_leste=" + okL + "/4 " + (diag.Length > 400 ? diag.Substring(0, 400) : diag)); }
    var tempo = System.Diagnostics.Stopwatch.StartNew(); M("raster=" + RW + "x" + RH);
    for (int passe = 0; passe <= 6; passe++) {
      int antesN = plano.Count;
      foreach (var a in eixos) for (int lado = -1; lado <= 1; lado += 2) {
        float pular = 0f; string ultimo = null;
        for (int i = 1; i < a.pts.Count; i++) {
          var p0 = a.pts[i - 1]; var p1 = a.pts[i]; float L = Vector2.Distance(p0, p1); if (L < 0.01f) continue;
          var tg = (p1 - p0) / L; var nr = new Vector2(-tg.y, tg.x) * lado;
          for (float s = 0; s < L; s += 1f) {
            if (pular > 0) { pular -= 1f; continue; }
            var P = p0 + tg * s;
            if (Physics.Raycast(new Vector3(P.x, 150, P.y), Vector3.down, out var hRua, 300, ~0, QueryTriggerInteraction.Ignore) && (hRua.point.y > 1.0f || Cam(hRua.collider.transform).Contains("LN_R1"))) continue;
            float dF = -1; for (float d = 1f; d <= 45f; d += 0.25f) { var q = P + nr * d; int tp = Chao(q, out var yq); if (tp == 1) { dF = d; break; } if (tp == 0 && yq > 1.0f) break; }
            if (dF < 0) continue;
            var Pf = P + nr * dF; pre = (passe == 0 && Pf.x > 960 && Pf.x < 990 && Pf.y > -60 && Pf.y < 60) ? "LESTE:" : ""; string estilo = Estilo(Pf); var m = Escolhe(estilo, ultimo);
            float gap = estilo == "praca" ? 0.5f : 0.3f; float hx = m.w / 2f, hz = m.dep / 2f;
            bool feito = false; var del = new List<Transform>();
            if (passe == 0) {
              // frente na borda do lote (até +1 m para dentro), senão avança sobre a calçada até 3 m (sobrando ≥ 5 m de calçada)
              foreach (var off in new[] { 0.15f, 0.4f, 0.7f, 1.0f, -0.5f, -1.0f, -1.5f, -2.0f, -2.5f, -3.0f }) {
                float dd = dF + off; var o = new Obb { c = P + nr * (dd + hz), ax = tg, az = -nr, hx = hx, hz = hz };
                if (off < 0) { bool calc = true; for (float k = 0.5f; k <= 5f; k += 0.5f) { int tp = Chao(P + nr * (dd - k), out _); if (tp != 3 && tp != 1) { calc = false; break; } } if (!calc) { M("calcada_curta"); continue; } }
                del.Clear(); if (!Valida(o, m.alt, off < 0 ? -off + 0.2f : 0f, -nr, out var yb, del)) continue;
                plano.Add(new Pl { m = m, c = o.c, fwd = -nr, y = yb, rua = a.nome, estilo = estilo, passe = 0 }); Add(pegadas, hP, o);
                Add(faixas, hF, new Obb { c = P + nr * (dd - 1.25f), ax = tg, az = -nr, hx = hx, hz = 1.25f }); foreach (var t in del) apagar.Add(t); feito = true; break; }
            } else {
              for (float dd = dF; dd <= dF + 50f && !feito; dd += 0.5f) {
                var o = new Obb { c = P + nr * (dd + hz), ax = tg, az = -nr, hx = hx, hz = hz };
                if (Rapido(o.c) != 1) continue; bool cantos = true; foreach (var u in new[] { -1f, 1f }) foreach (var v in new[] { -1f, 1f }) if (Rapido(o.c + tg * (u * (hx - 0.4f)) + nr * (v * (hz - 0.4f))) != 1) cantos = false; if (!cantos) continue;
                if (Bate(pegadas, hP, o)) continue;
                // B: costas para a rua, encostada nas costas de outra casa; frente para o miolo com viela de 2,5 m livre
                // A: frente para a rua com viela de 2,5 m livre na frente
                foreach (var B in new[] { true, false }) {
                  var fwd = B ? nr : -nr; var ob = o; ob.az = -fwd;
                  if (B && !CostasEncostadas(ob, -fwd)) continue;
                  var fx = new Obb { c = o.c + fwd * (hz + 1.25f), ax = tg, az = -fwd, hx = hx, hz = 1.2f };
                  bool livre = true; foreach (var u in new[] { -0.8f, 0f, 0.8f }) foreach (var v in new[] { -0.8f, 0.8f }) { var q = fx.c + fx.ax * (u * hx) + fwd * (v * 1.0f); int tp = Chao(q, out _); if (tp != 1 && tp != 3 && tp != 4) livre = false; }
                  if (!livre) { M("sem_viela"); continue; }
                  if (Bate(pegadas, hP, fx)) { M("viela_ocupada"); continue; }
                  var qf = Quaternion.LookRotation(new Vector3(fwd.x, 0, fwd.y));
                  if (Physics.OverlapBox(new Vector3(fx.c.x, 1.5f, fx.c.y), new Vector3(hx, 1.2f, 1.2f), qf, ~0, QueryTriggerInteraction.Ignore).Any(c => Tipo(c) == 0 && c.bounds.size.x < 60 && c.bounds.size.z < 60 && Apagavel(c.transform, c.bounds) == null)) { M("viela_bloqueada"); continue; }
                  { float de = DistEixo(o.c, a.pts); bool maisPerto = true; foreach (var e2 in eixos) if (e2.pts != a.pts && DistEixo(o.c, e2.pts) < de - 1f) { maisPerto = false; break; } if (!maisPerto) { M("outra_rua_mais_perto"); goto proximoDd; } }
                  del.Clear(); if (!Valida(ob, m.alt, 0f, fwd, out var yb, del)) continue;
                  plano.Add(new Pl { m = m, c = o.c, fwd = fwd, y = yb, rua = a.nome, estilo = estilo, passe = passe }); Add(pegadas, hP, ob); Add(faixas, hF, fx); foreach (var t in del) apagar.Add(t); feito = true; break; }
                proximoDd:;
              }
            }
            if (feito) { pular = m.w + gap - 1f; ultimo = m.nome; } else ultimo = null;
          }
        }
      }
      M("passe" + passe + "=" + (plano.Count - antesN));
      if (passe > 0 && plano.Count == antesN) break;
    }
    // v3: casa do miolo (passe > 0) só fica se tem frente livre (Praça 5 m, Vila 2,5 m) e se o corredor da frente leva a uma rua
    //     (calçada/asfalto) por pelo menos um dos lados, sem bater em casa/objeto no caminho. Sem acesso = sai do plano.
    int semAcesso = 0; var tirar = new List<Pl>();
    foreach (var p in plano) { if (p.passe == 0 || p.passe >= 8) continue; float hx = p.m.w / 2f, hz = p.m.dep / 2f; var ax = new Vector2(p.fwd.y, -p.fwd.x);
      float folga = p.estilo == "praca" ? 5f : 2.5f; var fr = p.c + p.fwd * hz;
      var caixa = new Obb { c = fr + p.fwd * (folga / 2f + 0.05f), ax = ax, az = p.fwd, hx = hx - 0.1f, hz = folga / 2f };
      bool ok = !plano.Any(o => o != p && ObbObb(new Obb { c = o.c, ax = new Vector2(o.fwd.y, -o.fwd.x), az = o.fwd, hx = o.m.w / 2f, hz = o.m.dep / 2f }, caixa));
      if (ok) ok = !Physics.OverlapBox(new Vector3(caixa.c.x, p.y + 1.6f, caixa.c.y), new Vector3(caixa.hx, 1.3f, caixa.hz), Quaternion.LookRotation(new Vector3(p.fwd.x, 0, p.fwd.y)), ~0, QueryTriggerInteraction.Ignore).Any(c => Tipo(c) == 0 && c.bounds.size.x < 60 && c.bounds.size.z < 60 && Apagavel(c.transform, c.bounds) == null);
      bool chega = false; var q0 = fr + p.fwd * Mathf.Min(1.25f, folga / 2f);
      if (ok) foreach (var dir in new[] { ax, -ax }) { bool bloq = false; for (float s2 = 0; s2 <= 90 && !bloq; s2 += 0.75f) { var r = q0 + dir * s2; int tp = Chao(r, out _);
            if (tp == 3 || tp == 4) { chega = true; break; } if (tp == 0 || tp == -1) bloq = true;
            foreach (var o in plano) { if (o == p) continue; if (Dentro(new Obb { c = o.c, ax = new Vector2(o.fwd.y, -o.fwd.x), az = o.fwd, hx = o.m.w / 2f, hz = o.m.dep / 2f }, r)) { bloq = true; break; } } }
          if (chega) break; }
      if (!ok || !chega) { tirar.Add(p); semAcesso++; } }
    foreach (var p in tirar) plano.Remove(p); M("tiradas_sem_acesso=" + semAcesso);
    // v3b (@GRADE@=1): busca fina na Praça do Vento — toda posição (grade de 1 m, 4 direções) em que um sobrado Praca_Casa1
    // inteiro cabe no lote com a FRENTE na borda da calçada (≤ 1,5 m), sem tocar nada; as melhores (frente mais colada na rua) primeiro.
    if ("@GRADE@" == "1") {
      var cand = new List<(float d, Vector2 c, Vector2 f)>(); var mP = porTipo["Praca_Casa1"][0]; float gx = mP.w / 2f, gz = mP.dep / 2f;
      foreach (var f in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }) { var ax = new Vector2(f.y, -f.x);
        for (float x = 576; x <= 990; x += 0.5f) for (float z = -120; z <= 180; z += 0.5f) { var c = new Vector2(x, z); if (!NaPraca(c)) continue;
          if (f == Vector2.left && x > 930 && x < 940 && z < -77 && z > -83) M("DG:ponto_" + Rapido(c)); if (Rapido(c) != 1) continue; bool ok = true; foreach (var u in new[] { -1f, 1f }) foreach (var v in new[] { -1f, 1f }) if (Rapido(c + ax * (u * (gx - 0.3f)) + f * (v * (gz - 0.3f))) != 1) ok = false; if (!ok) continue;
          bool dg = f == Vector2.left && x > 930 && x < 940 && z < -77 && z > -83; if (dg) M("DG:corners_ok");
          var fr = c + f * gz; if (Rapido(fr - f * 0.4f) != 1) { if (dg) M("DG:atras_frente_nao_lote"); continue; } float d = -1; for (float k = 0.25f; k <= 1.5f; k += 0.25f) { int tp = Rapido(fr + f * k); if (tp == 3 || tp == 4) { d = k; break; } if (tp != 1 && tp != 5) break; } if (d < 0) { if (dg) M("DG:sem_calcada_" + Rapido(fr + f * 0.25f) + "_" + Rapido(fr + f * 0.75f)); continue; }
          // a frente inteira (3 pontos na largura) encosta na calçada
          bool fl = true; foreach (var u in new[] { -0.8f, 0f, 0.8f }) { bool um = false; foreach (var kk in new[] { 0.3f, 0.8f, 1.3f, 2.0f }) { int tp = Chao(fr + ax * (u * gx) + f * (d + kk), out _); if (tp == 3 || tp == 4 || (u != 0 && tp == 2)) { um = true; break; } if (tp != 1 && tp != 5) break; } if (!um) fl = false; } if (!fl) { if (dg) M("DG:frente_nao_toda_calcada"); continue; }
          cand.Add((d, c, f)); } }
      int nG = 0; string ult = null; var del0 = new List<Transform>();
      foreach (var cd in cand.OrderBy(q => q.d).ThenBy(q => q.c.x).ThenBy(q => q.c.y)) {
        var ax = new Vector2(cd.f.y, -cd.f.x); var o = new Obb { c = cd.c, ax = ax, az = -cd.f, hx = gx, hz = gz };
        var oi = o; oi.hx += 0.25f; oi.hz += 0.25f; if (Bate(pegadas, hP, oi)) { M("G:bate_planejada"); continue; }
        var m = Escolhe("praca", ult); del0.Clear(); pre = "G:"; bool vg = Valida(o, m.alt, 0f, cd.f, out var yb, del0); pre = ""; if (!vg) continue;
        plano.Add(new Pl { m = m, c = cd.c, fwd = cd.f, y = yb, rua = "grade", estilo = "praca", passe = 9 }); Add(pegadas, hP, o); foreach (var t in del0) apagar.Add(t); ult = m.nome; nG++; }
      M("grade_praca=" + nG + "/cand" + cand.Count); }
    string Reg(Vector2 c) => (c.x > 575 && c.x < 990 && c.y > -140 && c.y < 180) ? "Praca_do_Vento" : (c.x > 575 && c.y > 200) ? "Parque_Solto" : (c.x < 185 && c.y > 185) ? "Laje_Nova" : (c.x < 185) ? "Vila" : (c.y > 180) ? "Centro" : "Arena";
    var rel = string.Join("; ", plano.GroupBy(p => Reg(p.c)).Select(g => g.Key + "=" + g.Count() + " (" + string.Join(",", g.GroupBy(p => p.m.tipo).Select(h => h.Key + "×" + h.Count())) + "; passes " + string.Join(",", g.GroupBy(p => p.passe).OrderBy(h => h.Key).Select(h => h.Key + ":" + h.Count())) + ")"));
    var arr = new JArray(plano.Select(p => new JObject { ["modelo"] = p.m.nome, ["tipo"] = p.m.tipo, ["x"] = p.c.x, ["z"] = p.c.y, ["fx"] = p.fwd.x, ["fz"] = p.fwd.y, ["w"] = p.m.w, ["dep"] = p.m.dep, ["y"] = p.y, ["rua"] = p.rua, ["regiao"] = Reg(p.c), ["passe"] = p.passe, ["estilo"] = p.estilo }));
    System.IO.File.WriteAllText(PASTA + "plano_" + MODO + ".json", arr.ToString());
    var apArr = new JArray(apagar.Where(t => t).Select(t => new JObject { ["caminho"] = Cam(t), ["x"] = t.position.x, ["y"] = t.position.y, ["z"] = t.position.z }));
    System.IO.File.WriteAllText(PASTA + "apagados_" + MODO + ".json", apArr.ToString());
    string cab = $"T07_v2_mantidas={nVelho} vila_na_praca={vilaNaPraca.Count} plano={plano.Count} apagar={apagar.Count} ({string.Join(",", apagar.Where(t => t).GroupBy(t => Regex.Replace(t.name, @"[\d_.]+$", "")).Select(g => g.Key + "×" + g.Count()).Take(12))}) t={tempo.Elapsed.TotalSeconds:F0}s :: {rel} :: recusas {string.Join(",", motivos.OrderByDescending(kv => kv.Value).Take(30).Select(kv => kv.Key + "=" + kv.Value))}";
    if (!colocar) return cab;
    // ---- colocar
    int nLesteApag = 0; foreach (var t in lesteVelhas) { if (t) { Object.DestroyImmediate(t.gameObject); nLesteApag++; } } lesteVelhas.Clear();
    int nVilaApag = 0; foreach (var t in vilaNaPraca) { Object.DestroyImmediate(t.gameObject); nVilaApag++; }
    int nAp = 0; foreach (var t in apagar) if (t) { Object.DestroyImmediate(t.gameObject); nAp++; }
    var pai = t7 ? t7 : new GameObject("Quadras_T07").transform; if (!t7) pai.SetParent(cn, false);
    int n = pai.Cast<Transform>().Select(t => { var mm = Regex.Match(t.name, @"^CasaNova_T07_(\d+)_"); return mm.Success ? int.Parse(mm.Groups[1].Value) : 0; }).DefaultIfEmpty(0).Max(); int n0 = n; float maxErrXZ = 0;
    foreach (var p in plano) {
      n++; var go = Object.Instantiate(p.m.t.gameObject, pai); go.name = "CasaNova_T07_" + n.ToString("0000") + "_" + p.m.nome;
      go.transform.rotation = Quaternion.LookRotation(new Vector3(p.fwd.x, 0, p.fwd.y)) * Quaternion.Inverse(Quaternion.LookRotation(p.m.frente));
      go.transform.position = Vector3.zero; var cw = go.transform.TransformPoint(p.m.cLocal);
      var lod = go.GetComponent<LODGroup>(); var rs0 = lod ? lod.GetLODs()[0].renderers.Where(r => r).ToArray() : go.GetComponentsInChildren<Renderer>();
      var b = rs0.Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
      go.transform.position = new Vector3(p.c.x - cw.x, p.y - 0.02f - b.min.y, p.c.y - cw.z);
      var b2 = rs0.Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
      maxErrXZ = Mathf.Max(maxErrXZ, new Vector2(b2.center.x - p.c.x, b2.center.z - p.c.y).magnitude);
    }
    Physics.SyncTransforms();
    var rsT = pai.GetComponentsInChildren<Renderer>(); long tris0 = 0; int r0n = 0;
    foreach (var lg in pai.GetComponentsInChildren<LODGroup>()) foreach (var r in lg.GetLODs()[0].renderers) { if (!r) continue; r0n++; var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) { var mm = mf.sharedMesh; for (int si = 0; si < mm.subMeshCount; si++) tris0 += (long)mm.GetIndexCount(si) / 3; } }
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"leste_trocadas={nLesteApag} vila_na_praca_apagadas={nVilaApag} colocadas {n - n0} (numeração {n0 + 1}..{n}), apagados {nAp} (árvores/ramais dentro das casas), centro máx {maxErrXZ:F2} m, renderers={rsT.Length} LOD0={r0n} tris_LOD0={tris0} colisores={pai.GetComponentsInChildren<Collider>().Length} LODGroups={pai.GetComponentsInChildren<LODGroup>().Length} salvo={salvo} !u!115={u115} :: {cab}";
    } finally { foreach (var t in lesteVelhas) if (t) t.gameObject.SetActive(true); Physics.SyncTransforms(); if (velho) { velho.gameObject.SetActive(true); Physics.SyncTransforms(); } }
  }
}
