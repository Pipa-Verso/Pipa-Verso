// 12/11/2026 O12I — troca as casas COMPLEXAS da Praça (Praca_Casa1, 105 mil tri + LOD_T30) por casas da Vila (Vila_Casa1/2/3, 0,8–1,5 mil tri).
// Decisão do Eduardo (12/11): casas da Vila no lugar das pesadas; as casas de TIJOLO À VISTA feitas por nós (CasaFavela_A/B/C/D) FICAM.
// listar = listar | teste | todas
//   listar: só planeja (nada gravado na cena) -> tools/agentes_2026-11-12/o12i/plano_<modo>.json
//   teste : troca só as casas cujos nomes estão em o12i/teste_nomes.txt; as antigas vão para CasasNovas/O12I_antigas_teste (DESLIGADAS, voltam se reprovar)
//   todas : troca todas as Praca_Casa1 restantes; as antigas saem da cena (cópia da cena feita antes, fora deste script). Os .glb ficam.
// Regras: mesmo terreno da antiga (a casa nova fica DENTRO da pegada da antiga), mesma frente e mesma linha de fachada; 1 ou 2 casas da Vila
// lado a lado conforme a largura; escala só uniforme 1,00–1,15; chão por raio (3x3 por casa, recusa calçada/asfalto e desnível > 0,30 m);
// OverlapBox contra o resto da cena; nunca a mesma variante (modelo+cor) a menos de 12 m de outra igual já colocada.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq; using System.Text.RegularExpressions;
public static class Script {
  const string MODO = "listar";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12i/";
  const float ESC_MAX = 1.15f, GAP = 0.4f, FOLGA = 0.25f;
  static string Cam(Transform t) { string s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
  static int Tris(Mesh m) { int t = 0; for (int i = 0; i < m.subMeshCount; i++) t += (int)m.GetIndexCount(i) / 3; return t; }
  static readonly Dictionary<Mesh, string> pc = new Dictionary<Mesh, string>();
  static string PathOf(Mesh m) { if (!m) return ""; if (!pc.TryGetValue(m, out var p)) pc[m] = p = AssetDatabase.GetAssetPath(m); return p; }
  static bool EhPraca1(Transform u) => u.name.Contains("Praca_Casa1") || u.GetComponentsInChildren<MeshFilter>(true).Any(f => System.IO.Path.GetFileNameWithoutExtension(PathOf(f.sharedMesh)).StartsWith("Praca_Casa1"));
  static string Var(Transform t) => Regex.Replace(t.name, @"^CasaNova_[A-Za-z]+_\d+_", "");
  static string TipoDe(string v) => Regex.Replace(v, @"_c\d+$", "");
  class Mod { public Transform t; public string nome, tipo; public Vector3 frente, cLocal; public float w, dep, alt, ymin; public int tri; }
  class Velha { public Transform u; public Vector2 c, fw; public float W, D, y; public int tri; }
  class Nova { public Mod m; public float s; public Vector2 c, fw; public float y; public string velha; public float recuo; public bool calcada; }
  struct Obb { public Vector2 c, ax, az; public float hx, hz; }
  static bool ObbObb(Obb a, Obb b) { var d = b.c - a.c; foreach (var n in new[] { a.ax, a.az, b.ax, b.az }) { float r1 = a.hx * Mathf.Abs(Vector2.Dot(a.ax, n)) + a.hz * Mathf.Abs(Vector2.Dot(a.az, n)); float r2 = b.hx * Mathf.Abs(Vector2.Dot(b.ax, n)) + b.hz * Mathf.Abs(Vector2.Dot(b.az, n)); if (Mathf.Abs(Vector2.Dot(d, n)) > r1 + r2) return false; } return true; }
  static Renderer[] R0(Transform t) { var lg = t.GetComponentInChildren<LODGroup>(); return lg ? lg.GetLODs()[0].renderers.Where(r => r).ToArray() : t.GetComponentsInChildren<Renderer>(); }
  static void Local(Transform t, out Vector3 mn, out Vector3 mx, out int tri) {
    mn = Vector3.positiveInfinity; mx = Vector3.negativeInfinity; tri = 0;
    foreach (var r in R0(t)) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; tri += Tris(f.sharedMesh); var b = f.sharedMesh.bounds;
      for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); var w = t.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); } } }
  // tipo do chão: 1 lote/quarteirão/grama, 3 calçada, 4 asfalto, 0 outro
  static int Tipo(Collider c) { var l = Cam(c.transform).ToLowerInvariant();
    return l.Contains("calcada") || l.Contains("calçada") ? 3 : l.Contains("asfalto") ? 4 : (l.Contains("lote") || l.Contains("pracas_novas") || l.Contains("quarteirao") || l.Contains("grama") || l.Contains("chao") || l.Contains("terreno")) ? 1 : l.Contains("malhaviaria") ? 4 : 0; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = MODO == "teste" || MODO == "todas";
    var raiz = GameObject.Find("ReeloCityBairros"); var cn = raiz.transform.Find("CasasNovas"); var cena = raiz.scene;
    if (aplicar && cena.isDirty) return "ERRO: cena suja ao entrar (outro agente com mudança não salva?)";
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var eixos = new List<List<Vector2>>(); foreach (var e in (JArray)J["_eixos"]) eixos.Add(((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList());
    Vector2 Rua(Vector2 q) { Vector2 best = Vector2.zero; float bd = float.MaxValue; foreach (var a in eixos) for (int i = 1; i < a.Count; i++) { var ab = a[i] - a[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } return best; }
    // ---- frente local por tipo (voto, igual ao T07)
    var todas = cn.Cast<Transform>().Where(g => g.name != "O12I_antigas_teste").SelectMany(g => g.Cast<Transform>()).ToList();
    var votos = new Dictionary<string, Dictionary<Vector3, int>>();
    foreach (var t in todas) { string tp = EhPraca1(t) ? "Praca_Casa1" : TipoDe(Var(t)); if (!(tp == "Praca_Casa1" || tp.StartsWith("Vila_Casa"))) continue;
      var r = Rua(new Vector2(t.position.x, t.position.z)); var dl = t.InverseTransformDirection(new Vector3(r.x - t.position.x, 0, r.y - t.position.z).normalized);
      var fl = Mathf.Abs(dl.x) > Mathf.Abs(dl.z) ? new Vector3(Mathf.Sign(dl.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(dl.z));
      if (!votos.ContainsKey(tp)) votos[tp] = new Dictionary<Vector3, int>(); votos[tp][fl] = (votos[tp].TryGetValue(fl, out var v) ? v : 0) + 1; }
    var frente = votos.ToDictionary(kv => kv.Key, kv => kv.Value.OrderByDescending(x => x.Value).First().Key);
    // ---- modelos da Vila (uma unidade de cada variante de cor), só de Quadras/Praca
    var mods = new List<Mod>();
    foreach (var grp in todas.Where(t => t.parent.name == "Quadras" || t.parent.name == "Praca").Where(t => TipoDe(Var(t)).StartsWith("Vila_Casa")).GroupBy(Var)) {
      var t = grp.First(); var tp = TipoDe(grp.Key); Local(t, out var mn, out var mx, out var tri); var fl = frente[tp]; var tam = mx - mn;
      mods.Add(new Mod { t = t, nome = grp.Key, tipo = tp, frente = fl, alt = tam.y, ymin = mn.y, w = fl.x != 0 ? tam.z : tam.x, dep = fl.x != 0 ? tam.x : tam.z, cLocal = (mn + mx) / 2, tri = tri }); }
    if (mods.Count == 0) return "ERRO: nenhum modelo da Vila achado em Quadras/Praca";
    var porTipo = mods.GroupBy(m => m.tipo).ToDictionary(g => g.Key, g => g.ToList());
    // ---- casas a trocar
    HashSet<string> filtro = null;
    if (MODO == "teste") filtro = new HashSet<string>(System.IO.File.ReadAllLines(PASTA + "teste_nomes.txt").Select(s => s.Trim()).Where(s => s != ""));
    var velhas = new List<Velha>();
    foreach (var u in todas) { if (!EhPraca1(u)) continue; if (filtro != null && !filtro.Contains(u.name)) continue;
      Local(u, out var mn, out var mx, out var tri); var fl = frente["Praca_Casa1"]; var tam = Vector3.Scale(mx - mn, u.lossyScale);
      var fw3 = u.TransformDirection(fl); fw3.y = 0; fw3.Normalize(); var cw = u.TransformPoint((mn + mx) / 2);
      velhas.Add(new Velha { u = u, c = new Vector2(cw.x, cw.z), fw = new Vector2(fw3.x, fw3.z), W = fl.x != 0 ? tam.z : tam.x, D = fl.x != 0 ? tam.x : tam.z, y = u.TransformPoint(mn).y, tri = tri }); }
    if (filtro != null && velhas.Count != filtro.Count) return $"ERRO: teste_nomes.txt tem {filtro.Count} nomes e achei {velhas.Count}";
    // tira as velhas da física durante o plano (voltam no finally se for só listar)
    var estado = velhas.ToDictionary(v => v.u, v => v.u.gameObject.activeSelf);
    foreach (var v in velhas) v.u.gameObject.SetActive(false); Physics.SyncTransforms();
    var plano = new List<Nova>(); var recusas = new List<JObject>(); var motivos = new Dictionary<string, int>();
    void M(string k) => motivos[k] = (motivos.TryGetValue(k, out var x) ? x : 0) + 1;
    var colocadas = new List<(Vector2 c, string var)>(); var pegadas = new List<Obb>();
    var rnd = new System.Random(1211);
    try {
      // conjuntos (esquerda -> direita olhando da rua); a ordem de tentativa gira para variar a rua
      var conjuntos = new List<string[]> { new[] { "Vila_Casa1", "Vila_Casa2" }, new[] { "Vila_Casa3" }, new[] { "Vila_Casa2", "Vila_Casa1" } };
      var reserva = new List<string[]> { new[] { "Vila_Casa3" }, new[] { "Vila_Casa1" }, new[] { "Vila_Casa2" } }; // só se nenhum dos de cima couber
      int idx = 0;
      foreach (var v in velhas.OrderBy(v => v.c.x).ThenBy(v => v.c.y)) {
        var lat = new Vector2(v.fw.y, -v.fw.x); // direita de quem olha a casa da rua = -(esquerda da casa)
        var fach = v.c + v.fw * (v.D / 2f);
        bool feito = false; string ult = "";
        for (int k = 0; k < conjuntos.Count + reserva.Count && !feito; k++) {
          var cj = k < conjuntos.Count ? conjuntos[(idx + k) % conjuntos.Count] : reserva[k - conjuntos.Count]; if (!cj.All(porTipo.ContainsKey)) continue;
          // escolhe variantes (cor) sem repetir vizinho igual a < 12 m
          var esc = new List<Mod>();
          foreach (var tp in cj) { var l = porTipo[tp].OrderBy(_ => rnd.Next()).ToList();
            var m = l.FirstOrDefault(mm => !esc.Any(e => e.nome == mm.nome) && !colocadas.Any(c => c.var == mm.nome && (c.c - v.c).magnitude < 12f)) ?? l[0]; esc.Add(m); }
          float soma = esc.Sum(m => m.w) + GAP * (esc.Count - 1);
          float s = Mathf.Clamp((v.W - 2 * FOLGA) / soma, 0f, ESC_MAX);
          if (s < 1f) { M("nao_cabe_largura:" + string.Join("+", cj)); ult = "largura"; continue; }
          if (esc.Any(m => m.dep * s > v.D - FOLGA)) { s = Mathf.Min(s, (v.D - FOLGA) / esc.Max(m => m.dep)); if (s < 1f) { M("nao_cabe_fundo"); ult = "fundo"; continue; } }
          s = Mathf.Max(1f, Mathf.Floor(s * 100f) / 100f);
          // posições: grupo centrado na largura da antiga; fachada na mesma linha (recuo 0) ou recuada até caber no lote sem calçada;
          // por último, recuo 0 aceitando calçada SÓ onde a casa antiga já estava (casas do T07 que avançavam sobre a calçada)
          float profMax = esc.Max(m => m.dep * s); var recuos = new List<(float r, bool calc)>();
          for (float r = 0f; r <= v.D - profMax - 0.05f; r += 0.5f) recuos.Add((r, false)); recuos.Add((0f, true));
          List<Nova> tent = null; bool ok = false;
          foreach (var (rec, calc) in recuos) {
          float x0 = -(esc.Sum(m => m.w * s) + GAP * (esc.Count - 1)) / 2f; tent = new List<Nova>(); ok = true; bool sobreCalc = false;
          foreach (var m in esc) {
            float cx = x0 + m.w * s / 2f; x0 += m.w * s + GAP;
            var c = fach + lat * cx - v.fw * (m.dep * s / 2f + 0.05f + rec);
            // chão 3x3
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = -1; i <= 1 && ok; i++) for (int j = -1; j <= 1 && ok; j++) {
              var q = c + lat * (i * (m.w * s / 2f - 0.2f)) + v.fw * (j * (m.dep * s / 2f - 0.2f));
              if (!Physics.Raycast(new Vector3(q.x, v.y + 40f, q.y), Vector3.down, out var h, 80f, ~0, QueryTriggerInteraction.Ignore)) { ok = false; M("sem_chao"); ult = "sem_chao"; break; }
              int tp = Tipo(h.collider);
              if (tp == 4) { ok = false; M("chao_asfalto"); ult = "asfalto:" + h.collider.name; break; }
              if (tp == 3) { if (!calc) { ok = false; ult = "calcada"; break; } sobreCalc = true; }
              if (tp == 0 && h.point.y > v.y + 0.9f) { ok = false; M("bate_em:" + Regex.Replace(h.collider.name, @"\d+", "#")); ult = "objeto:" + Cam(h.collider.transform); break; }
              yMin = Mathf.Min(yMin, h.point.y); yMax = Mathf.Max(yMax, h.point.y); }
            if (!ok) break;
            if (yMax - yMin > 0.30f) { ok = false; M("desnivel"); ult = $"desnivel {yMax - yMin:F2}"; break; }
            // nada no volume da casa (fora chão e casas antigas tiradas) e nenhuma nova planejada sobreposta
            var q0 = Quaternion.LookRotation(new Vector3(v.fw.x, 0, v.fw.y));
            var bate = Physics.OverlapBox(new Vector3(c.x, yMin + 0.35f + m.alt * s / 2f, c.y), new Vector3(m.w * s / 2f, m.alt * s / 2f, m.dep * s / 2f), q0, ~0, QueryTriggerInteraction.Ignore)
              .Where(cl => Tipo(cl) == 0 && cl.bounds.size.x < 80 && cl.bounds.size.z < 80).ToList();
            if (bate.Count > 0) { ok = false; var n0 = Cam(bate[0].transform); M("volume:" + Regex.Replace(n0.Split('/').Skip(1).FirstOrDefault() ?? n0, @"\d+", "#")); ult = "volume:" + n0; break; }
            var ob = new Obb { c = c, ax = lat, az = v.fw, hx = m.w * s / 2f + 0.05f, hz = m.dep * s / 2f + 0.05f };
            if (pegadas.Any(pg => ObbObb(pg, ob))) { ok = false; M("outra_nova"); ult = "outra_nova"; break; }
            tent.Add(new Nova { m = m, s = s, c = c, fw = v.fw, y = yMin, velha = v.u.name, recuo = rec, calcada = sobreCalc }); }
          if (ok) break; }
          if (!ok) continue;
          foreach (var n in tent) pegadas.Add(new Obb { c = n.c, ax = new Vector2(n.fw.y, -n.fw.x), az = n.fw, hx = n.m.w * n.s / 2f, hz = n.m.dep * n.s / 2f });
          plano.AddRange(tent); foreach (var n in tent) colocadas.Add((n.c, n.m.nome)); feito = true; idx++;
        }
        if (!feito) recusas.Add(new JObject { ["casa"] = v.u.name, ["x"] = v.c.x, ["z"] = v.c.y, ["W"] = v.W, ["D"] = v.D, ["motivo"] = ult });
      }
    } finally { if (!aplicar) { foreach (var kv in estado) kv.Key.gameObject.SetActive(kv.Value); Physics.SyncTransforms(); } }
    int triAntes = velhas.Sum(v => v.tri), triDepois = plano.Sum(n => n.m.tri);
    var trocadas = new HashSet<string>(plano.Select(n => n.velha));
    var arr = new JArray(plano.Select(n => new JObject { ["velha"] = n.velha, ["modelo"] = n.m.nome, ["escala"] = n.s, ["x"] = n.c.x, ["z"] = n.c.y, ["y"] = n.y, ["fx"] = n.fw.x, ["fz"] = n.fw.y, ["w"] = n.m.w * n.s, ["dep"] = n.m.dep * n.s, ["alt"] = n.m.alt * n.s, ["tri_lod0"] = n.m.tri, ["recuo"] = n.recuo, ["sobre_calcada"] = n.calcada }));
    System.IO.File.WriteAllText(PASTA + "plano_" + MODO + ".json", new JObject { ["novas"] = arr, ["recusas"] = new JArray(recusas), ["modelos"] = new JArray(mods.Select(m => new JObject { ["nome"] = m.nome, ["w"] = m.w, ["dep"] = m.dep, ["alt"] = m.alt, ["tri"] = m.tri, ["frente"] = m.frente.ToString() })) }.ToString());
    string cab = $"modo={MODO} velhas={velhas.Count} trocadas={trocadas.Count} novas={plano.Count} recusadas={recusas.Count} recuadas={plano.Count(n => n.recuo > 0)} sobre_calcada={plano.Count(n => n.calcada)} tri_LOD0 antes={triAntes} depois={triDepois} escalas {(plano.Count > 0 ? plano.Min(n => n.s).ToString("F2") + "–" + plano.Max(n => n.s).ToString("F2") : "-")} " +
      $"conjuntos: {string.Join(",", plano.GroupBy(n => n.velha).GroupBy(g => string.Join("+", g.Select(n => n.m.tipo))).Select(g => g.Key + "×" + g.Count()))} :: modelos {string.Join(",", mods.Select(m => $"{m.nome}({m.w:F1}x{m.dep:F1}x{m.alt:F1},{m.tri})"))} :: frentes {string.Join(",", frente.Select(kv => kv.Key + "=" + kv.Value))} :: motivos {string.Join(",", motivos.OrderByDescending(kv => kv.Value).Take(20).Select(kv => kv.Key + "=" + kv.Value))}";
    if (!aplicar) return cab;
    // ---- aplicar
    var pai = cn.Find("Vila_O12I"); if (!pai) { pai = new GameObject("Vila_O12I").transform; pai.SetParent(cn, false); }
    int n0i = pai.childCount; int k2 = 0;
    foreach (var p in plano) {
      k2++; var go = Object.Instantiate(p.m.t.gameObject, pai); go.name = "CasaNova_VilaPraca_" + (n0i + k2).ToString("0000") + "_" + p.m.nome;
      go.transform.localScale = p.m.t.localScale * p.s;
      go.transform.rotation = Quaternion.LookRotation(new Vector3(p.fw.x, 0, p.fw.y)) * Quaternion.Inverse(Quaternion.LookRotation(p.m.frente));
      go.transform.position = Vector3.zero; var cw = go.transform.TransformPoint(p.m.cLocal);
      var b = R0(go.transform).Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
      go.transform.position = new Vector3(p.c.x - cw.x, p.y - 0.02f - b.min.y, p.c.y - cw.z);
    }
    // antigas: teste -> desligadas em O12I_antigas_teste; todas -> saem da cena
    int nTir = 0;
    if (MODO == "teste") { var ant = cn.Find("O12I_antigas_teste"); if (!ant) { ant = new GameObject("O12I_antigas_teste").transform; ant.SetParent(cn, false); ant.gameObject.SetActive(false); }
      foreach (var v in velhas) { if (!trocadas.Contains(v.u.name)) { v.u.gameObject.SetActive(estado[v.u]); continue; } var nome = v.u.parent.name; v.u.SetParent(ant, true); v.u.gameObject.SetActive(estado[v.u]); v.u.name = v.u.name + "__de_" + nome; nTir++; } }
    else { foreach (var v in velhas) { if (!trocadas.Contains(v.u.name)) { v.u.gameObject.SetActive(estado[v.u]); continue; } Object.DestroyImmediate(v.u.gameObject); nTir++; } }
    Physics.SyncTransforms();
    EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
    int u115 = Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
    return $"colocadas {plano.Count}, antigas tiradas {nTir}, salvo={salvo} !u!115={u115} :: {cab}";
  } }
