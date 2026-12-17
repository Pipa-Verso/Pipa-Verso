// 12/11/2026 O12I (casas pesadas -> casas da Vila). SÓ LÊ a cena (não grava nada).
// Para cada casa em ReeloCityBairros/CasasNovas/* cujas malhas vêm de Praca_Casa1.glb / LOD_T30 / CasaFavela_*.glb (e, como referência,
// Vila_Casa1/2/3): posição, giro, escala, tamanho local (largura x fundo x altura), bairro, frente (eixo do modelo que aponta para a rua
// mais próxima, por voto do tipo), triângulos LOD0, colisores, e o que está em volta (colisores de outros objetos a até 2 m da pegada,
// escadas de agarrar/escalar dos .json, portas candidatas do LugaresCidade dentro da casa).
// Saída: tools/agentes_2026-11-12/o12i/levantamento.json + resumo no retorno.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using Newtonsoft.Json.Linq; using System.Text.RegularExpressions;
public static class Script {
  const string OUT = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12i/";
  static string Cam(Transform t) { string s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
  static string Reg(float x, float z) => (x > 575 && x < 990 && z > -140 && z < 180) ? "Praca_do_Vento" : (x > 575 && z > 200) ? "Parque_Solto" : (x < 185 && z > 185) ? "Laje_Nova" : (x < 185) ? "Vila" : (z > 180) ? "Centro" : "Arena";
  static int Tris(Mesh m) { int t = 0; for (int i = 0; i < m.subMeshCount; i++) t += (int)m.GetIndexCount(i) / 3; return t; }
  static readonly Dictionary<Mesh, string> pathCache = new Dictionary<Mesh, string>();
  static string PathOf(Mesh m) { if (!m) return ""; if (!pathCache.TryGetValue(m, out var p)) pathCache[m] = p = AssetDatabase.GetAssetPath(m); return p; }
  static string Modelo(Transform u) {
    var ps = u.GetComponentsInChildren<MeshFilter>(true).Select(f => PathOf(f.sharedMesh)).Where(p => p != "").Distinct().ToList();
    foreach (var k in new[] { "CasaFavela_A", "CasaFavela_B", "CasaFavela_C", "CasaFavela_D", "Praca_Casa1", "Praca_Casa2", "Vila_Casa1", "Vila_Casa2", "Vila_Casa3" })
      if (ps.Any(p => System.IO.Path.GetFileNameWithoutExtension(p).StartsWith(k))) return k;
    if (ps.Any(p => p.Contains("LOD_T30")) && u.name.Contains("Praca_Casa1")) return "Praca_Casa1";
    return ps.Count > 0 ? "outro:" + System.IO.Path.GetFileName(ps[0]) : "sem_malha"; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play (rodar com o editor parado)";
    System.IO.Directory.CreateDirectory(OUT);
    var raiz = GameObject.Find("ReeloCityBairros"); var cn = raiz.transform.Find("CasasNovas");
    var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
    var eixos = new List<List<Vector2>>(); foreach (var e in (JArray)J["_eixos"]) eixos.Add(((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList());
    Vector2 RuaMaisPerto(Vector2 q, out float dist) { Vector2 best = Vector2.zero; float bd = float.MaxValue; foreach (var a in eixos) for (int i = 1; i < a.Count; i++) { var ab = a[i] - a[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } dist = Mathf.Sqrt(bd); return best; }
    // escadas
    var escadas = new List<(string id, Vector2 p, float y)>();
    var R = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/";
    foreach (var e in (JArray)JObject.Parse(System.IO.File.ReadAllText(R + "escadas_mao.json"))["escadas"]) escadas.Add(("mao_" + e["id"], new Vector2((float)e["px"], (float)e["pz"]), (float)e["chao"]));
    foreach (var e in (JArray)JObject.Parse(System.IO.File.ReadAllText(R + "escadas_novas.json"))["escadas"]) escadas.Add(("nova_" + e["id"], new Vector2((float)e["ox"], (float)e["oz"]), (float)e["baseY"]));
    // unidades
    var unid = new List<(Transform u, string grupo, string mod)>();
    foreach (Transform g in cn) foreach (Transform u in g) unid.Add((u, g.name, Modelo(u)));
    // frente local por tipo (voto: eixo local que aponta para a rua mais próxima)
    var votos = new Dictionary<string, Dictionary<string, int>>();
    foreach (var (u, g, m) in unid) { var r = RuaMaisPerto(new Vector2(u.position.x, u.position.z), out _); var dl = u.InverseTransformDirection(new Vector3(r.x - u.position.x, 0, r.y - u.position.z).normalized);
      var k = Mathf.Abs(dl.x) > Mathf.Abs(dl.z) ? (dl.x > 0 ? "+x" : "-x") : (dl.z > 0 ? "+z" : "-z");
      if (!votos.ContainsKey(m)) votos[m] = new Dictionary<string, int>(); votos[m][k] = (votos[m].TryGetValue(k, out var v) ? v : 0) + 1; }
    var frenteTipo = votos.ToDictionary(kv => kv.Key, kv => kv.Value.OrderByDescending(x => x.Value).First().Key);
    Vector3 Eixo(string k) => k == "+x" ? Vector3.right : k == "-x" ? Vector3.left : k == "+z" ? Vector3.forward : Vector3.back;
    var arr = new JArray(); var resumo = new Dictionary<string, int>(); var depsTot = new Dictionary<string, int>();
    var dentroUnid = new HashSet<Transform>();
    foreach (var (u, g, m) in unid) {
      bool alvo = m.StartsWith("Praca_Casa1") || m.StartsWith("CasaFavela") || m.StartsWith("Vila_Casa") || m.StartsWith("Praca_Casa2");
      var key = g + "|" + m; resumo[key] = (resumo.TryGetValue(key, out var c0) ? c0 : 0) + 1;
      if (!alvo) continue;
      var lg = u.GetComponentInChildren<LODGroup>(); var L = lg ? lg.GetLODs() : null;
      var rs0 = L != null ? L[0].renderers.Where(r => r).ToArray() : u.GetComponentsInChildren<Renderer>();
      Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity; int tri0 = 0; Bounds wb = default; bool fst = true;
      foreach (var r in rs0) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; tri0 += Tris(f.sharedMesh); var b = f.sharedMesh.bounds;
        if (fst) { wb = r.bounds; fst = false; } else wb.Encapsulate(r.bounds);
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); var w = u.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); } }
      if (fst) continue;
      var fk = frenteTipo[m]; var fl = Eixo(fk); var tam = Vector3.Scale(mx - mn, u.lossyScale);
      float larg = fl.x != 0 ? tam.z : tam.x, fundo = fl.x != 0 ? tam.x : tam.z;
      var fw = u.TransformDirection(fl); fw.y = 0; fw.Normalize();
      var cLoc = (mn + mx) / 2; var cW = u.TransformPoint(cLoc);
      // linha da fachada: ponto do centro + frente * meio fundo
      var fach = new Vector2(cW.x, cW.z) + new Vector2(fw.x, fw.z) * (fundo / 2);
      RuaMaisPerto(fach, out var dRua);
      // chão sob a pegada (5 raios, ignorando a própria casa)
      var cols = new HashSet<Collider>(u.GetComponentsInChildren<Collider>(true));
      var lat = Vector3.Cross(Vector3.up, fw); var pisos = new List<float>(); string chaoNomes = "";
      foreach (var (a, b2) in new[] { (0f, 0f), (-0.4f, -0.4f), (0.4f, -0.4f), (-0.4f, 0.4f), (0.4f, 0.4f) }) {
        var q = cW + lat * (a * larg) + fw * (b2 * fundo); var hits = Physics.RaycastAll(new Vector3(q.x, wb.max.y + 5, q.z), Vector3.down, wb.size.y + 30, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
        var h0 = hits.FirstOrDefault(h => !cols.Contains(h.collider) && h.point.y < wb.min.y + 1.5f);
        if (h0.collider) { pisos.Add(h0.point.y); if (chaoNomes.Length < 120) chaoNomes += Regex.Replace(h0.collider.name, @"\d+", "#") + ","; } }
      // vizinhança: colisores de outros objetos a até 2 m da pegada
      var deps = new Dictionary<string, int>();
      var q0 = Quaternion.LookRotation(fw);
      foreach (var c in Physics.OverlapBox(new Vector3(cW.x, wb.min.y + tam.y / 2 + 0.3f, cW.z), new Vector3(larg / 2 + 2f, tam.y / 2 + 1f, fundo / 2 + 2f), q0, ~0, QueryTriggerInteraction.Collide)) {
        if (cols.Contains(c)) continue; if (c.bounds.size.x > 60 || c.bounds.size.z > 60) continue; var cm = Cam(c.transform);
        string cat = Regex.IsMatch(cm, "(?i)escada|ladder|degrau") ? "escada" : Regex.IsMatch(cm, "(?i)poste|fio|ramal|RE_|energia") ? "rede_eletrica" : Regex.IsMatch(cm, "(?i)porta") ? "porta" : Regex.IsMatch(cm, "(?i)laje|telhado|cobertura") ? "laje_telhado" : Regex.IsMatch(cm, "(?i)FrentesPedra|frente_pedra") ? "frente_pedra" : Regex.IsMatch(cm, "(?i)interior") ? "interior" : Regex.IsMatch(cm, "(?i)missao|marcador|ponto|spawn|gatilho|trigger") ? "missao/gatilho" : Regex.IsMatch(cm, "(?i)arvore|árvore|tree|arbust|palm|planta") ? "vegetacao" : cm.Contains("CasasNovas/") ? "outra_casa_nova" : Regex.IsMatch(cm, "(?i)calcada|asfalto|malhaviaria|lote|chao|grama|terreno|quarteirao") ? "chao/lote" : "outro:" + Regex.Replace(cm.Split('/').Skip(1).FirstOrDefault() ?? c.name, @"\d+", "#");
        deps[cat] = (deps.TryGetValue(cat, out var v) ? v : 0) + 1; }
      foreach (var kv in deps) if (kv.Key != "chao/lote") depsTot[m + ":" + kv.Key] = (depsTot.TryGetValue(m + ":" + kv.Key, out var v2) ? v2 : 0) + 1;
      var esc = escadas.Where(e => Vector2.Distance(e.p, new Vector2(cW.x, cW.z)) < Mathf.Max(larg, fundo) / 2 + 3f).Select(e => e.id).ToList();
      int portas = u.GetComponentsInChildren<Transform>(true).Count(t => { var n = t.name.ToLowerInvariant(); return (n.Contains("_porta") || n.EndsWith("porta")) && !n.Contains("sacada") && !n.Contains("loja_porta"); });
      var o = new JObject { ["nome"] = u.name, ["grupo"] = g, ["modelo"] = m, ["ativo"] = u.gameObject.activeInHierarchy, ["bairro"] = Reg(cW.x, cW.z),
        ["pos"] = new JArray(u.position.x, u.position.y, u.position.z), ["rotY"] = u.eulerAngles.y, ["escala"] = new JArray(u.lossyScale.x, u.lossyScale.y, u.lossyScale.z),
        ["centro"] = new JArray(cW.x, wb.min.y, cW.z), ["largura"] = larg, ["fundo"] = fundo, ["altura"] = tam.y, ["frente_local"] = fk, ["frente"] = new JArray(fw.x, fw.z),
        ["fachada"] = new JArray(fach.x, fach.y), ["dist_fachada_eixo_rua"] = dRua, ["base_y"] = wb.min.y,
        ["chao_min"] = pisos.Count > 0 ? pisos.Min() : float.NaN, ["chao_max"] = pisos.Count > 0 ? pisos.Max() : float.NaN, ["chao"] = chaoNomes,
        ["tri_lod0"] = tri0, ["lods"] = L != null ? L.Length : 0, ["colisores"] = cols.Count, ["portas_nome"] = portas,
        ["escadas_perto"] = new JArray(esc), ["vizinhos"] = JObject.FromObject(deps) };
      arr.Add(o); }
    System.IO.File.WriteAllText(OUT + "levantamento.json", arr.ToString());
    var sb = new StringBuilder();
    sb.Append("frente_por_tipo: " + string.Join(", ", frenteTipo.Select(kv => kv.Key + "=" + kv.Value + "(" + string.Join("/", votos[kv.Key].Select(x => x.Key + ":" + x.Value)) + ")")));
    sb.Append("\nunidades: " + string.Join(", ", resumo.OrderBy(kv => kv.Key).Select(kv => kv.Key + "×" + kv.Value)));
    sb.Append("\nvizinhos (casas com): " + string.Join(", ", depsTot.OrderBy(kv => kv.Key).Select(kv => kv.Key + "=" + kv.Value)));
    sb.Append("\ngravado " + arr.Count + " casas em levantamento.json");
    return sb.ToString(); } }
