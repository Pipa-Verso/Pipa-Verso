// t35 BASE 4 v2 (rodada 4, 13/11 09:xx) — fora do Play, com a trava. "Tem essa cerca aí mas tá faltando coisa embaixo dela."
// A rodada 3 (mover a balaustrada) foi recusada pela própria simulação. Caminho: COMPLETAR A BASE sob a cerca.
// v1 recusada aqui no Unity às 08:33 (rodada4/antes_v1/base4_simular.txt): fresta 651 mm (o fundo ligava degrau da Escada_Laje a piso) e
// 1 toque em LN_R1_Q-2_5 (calçada da rua do R1, 18 cm acima do Patamar). v2 (gerar_base.py, chão lido do disco nos MESMOS colisores):
//  - B: a base sem a pegada da escada (+3 mm), cortada pelo contorno da calçada: pedaços "C" (fundo = calçada 12,40…12,45, grade de 25 cm,
//    borda a cada 5 cm) e "P" (fundo = Patamar 12,25). Cada vértice traz o chão REAL e o ponto onde foi medido (1 cm para dentro do pedaço);
//    aqui o chão é medido DE NOVO nesse ponto e tem de bater (±3 mm), senão não aplica.
//  - M (3 pedaços): mureta de 15,25 a 15,50 sob os 3 trechos da balaustrada sem pé (x −78,8…−76,8, −74,0…−72,6, −71,6…−69,1).
// Conferências antes de gravar: laje e cerca iguais às do disco; chão de cada vértice (bate com o arquivo; material pelo LOD0 quando o colisor
// não tem Renderer — a v1 não via o asfalto dos tiles LN_R1_Q*: "-@LN_R1_Q-2_5"); nenhum chão de asfalto/meio-fio nem na grade de 10 cm;
// interpenetração com colisores (OverlapBox 4 cm a cada 10 cm, coluna do chão MAIS ALTO sob a caixa +3 cm até o topo −2 cm, só caixas
// inteiras dentro do pedaço; NENHUM colisor isento além da laje e da cerca); vértices de malhas dentro do volume; faces para fora; fresta
// pé×chão ≤ 10 mm e afundamento ≤ 15 mm (5 mm de propósito) nas faces de fora; e a MESMA medida da prova com o volume novo como colisor.
// Material: o da laje (topo = submalha 0, lado = submalha 1). Objeto Bairro_LajeNova/T35_Base_Cerca + MeshCollider, malha em
// Assets/PipaVerse/Cenario/ReeloCity/Recortes/T35/T35_Base_Cerca.asset. Reaplicável (apaga o T35_Base_Cerca anterior).
// ARG: simular | aplicar. Saída t35_cerca/rodada4/base4_<ARG>.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using System.Text;
public static class Script {
  const string ARG = "simular";
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/rodada4/";
  const string PASTA_MALHA = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T35";
  const float TOPO = 15.25f;
  class Peca { public string tipo, apoio = "?"; public float ytopo; public List<Vector2> v = new List<Vector2>(); public List<Vector3> med = new List<Vector3>(); public List<int[]> t = new List<int[]>(); public List<int[]> a = new List<int[]>(); public float[] chao; public List<Vector2[]> borda; }
  static List<Peca> Ler() {
    var res = new List<Peca>(); Peca p = null; var I = System.Globalization.CultureInfo.InvariantCulture;
    foreach (var l in File.ReadAllLines(D + "base4.txt")) { if (l.StartsWith("#") || l.Trim().Length == 0) continue; var c = l.Split(' ');
      if (c[0] == "P") { p = new Peca { tipo = c[2], ytopo = float.Parse(c[3], I) }; if (c.Length > 7) p.apoio = c[7]; res.Add(p); }
      else if (c[0] == "v") { p.v.Add(new Vector2(float.Parse(c[1], I), float.Parse(c[2], I)));
        p.med.Add(c.Length >= 6 ? new Vector3(float.Parse(c[3], I), float.Parse(c[4], I), float.Parse(c[5], I)) : new Vector3(float.NaN, float.Parse(c[1], I), float.Parse(c[2], I))); }
      else if (c[0] == "t") p.t.Add(new[] { int.Parse(c[1]), int.Parse(c[2]), int.Parse(c[3]) });
      else if (c[0] == "a") p.a.Add(new[] { int.Parse(c[1]), int.Parse(c[2]) }); }
    foreach (var q in res) {   // contorno do pedaço = arestas de triângulo usadas uma vez só
      var cnt = new Dictionary<(int, int), int>();
      foreach (var t in q.t) for (int k = 0; k < 3; k++) { int i0 = t[k], i1 = t[(k + 1) % 3]; var key = i0 < i1 ? (i0, i1) : (i1, i0); cnt[key] = cnt.TryGetValue(key, out var n) ? n + 1 : 1; }
      q.borda = cnt.Where(kv => kv.Value == 1).Select(kv => new[] { q.v[kv.Key.Item1], q.v[kv.Key.Item2] }).ToList(); }
    return res;
  }
  static bool Dentro(Peca p, float x, float z) {   // ponto no polígono (pelos triângulos do topo)
    foreach (var t in p.t) { Vector2 a = p.v[t[0]], b = p.v[t[1]], c = p.v[t[2]], q = new Vector2(x, z);
      float d1 = (q.x - b.x) * (a.y - b.y) - (a.x - b.x) * (q.y - b.y), d2 = (q.x - c.x) * (b.y - c.y) - (b.x - c.x) * (q.y - c.y), d3 = (q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y);
      bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; if (!(neg && pos)) return true; }
    return false;
  }
  static float DistBorda(Peca p, Vector2 q) { float m = 1e9f; foreach (var e in p.borda) { var ab = e[1] - e[0]; float t = Mathf.Clamp01(Vector2.Dot(q - e[0], ab) / Mathf.Max(ab.sqrMagnitude, 1e-12f)); m = Mathf.Min(m, (e[0] + ab * t - q).magnitude); } return m; }
  static Collider colLaje, colCerca;
  static bool Chao(float x, float z, out RaycastHit hit) {   // primeiro toque abaixo de 15,2 que não é a laje nem a cerca
    foreach (var h in Physics.RaycastAll(new Vector3(x, 15.2f, z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (h.collider == colLaje || h.collider == colCerca) continue; hit = h; return true; }
    hit = default; return false;
  }
  static float ChaoMax(float x, float z, float r) {   // chão mais alto no ponto e a ±r (tira a ambiguidade de um ponto exatamente na borda de uma malha)
    float y = float.NaN; foreach (var o in new[] { Vector2.zero, new Vector2(r, 0), new Vector2(-r, 0), new Vector2(0, r), new Vector2(0, -r) })
      if (Chao(x + o.x, z + o.y, out var h) && (float.IsNaN(y) || h.point.y > y)) y = h.point.y;
    return y;
  }
  static string Material(RaycastHit h) {   // material da face acertada; colisor sem Renderer (tiles LN_R1_Q*: render nos filhos _LOD0) → LOD0
    var col = h.collider; int sub = 0; var mc = col as MeshCollider;
    if (mc && mc.sharedMesh && h.triangleIndex >= 0) { var m = mc.sharedMesh; int ti = h.triangleIndex * 3;
      for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (ti >= d.indexStart && ti < d.indexStart + d.indexCount) { sub = s; break; } } }
    Renderer r = col.GetComponent<Renderer>();
    if (!r) { var lg = col.GetComponentInParent<LODGroup>(); if (lg) { var lods = lg.GetLODs(); if (lods.Length > 0 && lods[0].renderers.Length > 0) r = lods[0].renderers[0]; } }
    if (!r) r = col.GetComponentsInChildren<Renderer>(true).OrderBy(x => x.name.EndsWith("_LOD0") ? 0 : 1).FirstOrDefault();
    var mats = r ? r.sharedMaterials : null; var mt = mats != null && mats.Length > 0 ? mats[Mathf.Min(sub, mats.Length - 1)] : null;
    return (mt ? mt.name : "-") + "@" + col.name;
  }
  static bool Rua(string nm) { var k = nm.ToLowerInvariant(); return k.Contains("asfalto") || k.Contains("meio_fio") || k.Contains("faixa_amarela"); }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
    var log = new StringBuilder(); GameObject tmp = null;
    try {
      var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova"); var laje = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Laje_Principal_Base");
      var cerca = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos");
      if (!ln || !laje || !cerca) return "ERRO: Bairro_LajeNova/Laje_Principal_Base/Guarda_corpos não achados";
      foreach (Transform velho in ln.transform.Cast<Transform>().Where(t => t.name == "T35_Base_Cerca").ToList()) Object.DestroyImmediate(velho.gameObject);
      Physics.SyncTransforms();
      var lb = laje.GetComponent<Renderer>().bounds; var cm = cerca.GetComponent<MeshFilter>().sharedMesh;
      bool igual = Mathf.Abs(lb.min.x + 109.45f) < 0.03f && Mathf.Abs(lb.max.x + 50.2f) < 0.03f && Mathf.Abs(lb.min.z - 369.85f) < 0.03f && Mathf.Abs(lb.max.z - 395.3f) < 0.03f && Mathf.Abs(lb.max.y - TOPO) < 0.02f && cm.vertexCount == 88965;
      log.AppendLine($"{ARG} (v2): laje {lb.min:F2}..{lb.max:F2}, cerca {cm.vertexCount} vértices -> {(igual ? "IGUAIS ao disco da simulação" : "DIFERENTES — a base4.txt não vale, NÃO aplicar")}");
      if (!igual) { File.WriteAllText(D + "base4_" + ARG + ".txt", log.ToString()); return log.ToString(); }
      colLaje = laje.GetComponent<Collider>(); colCerca = cerca.GetComponent<Collider>();
      var pecas = Ler(); int semChao = 0, diverge = 0; var pisos = new Dictionary<string, int>(); float maxAlt = 0, maxDif = 0; var ondeDiv = new List<string>();
      var chaoCols = new HashSet<Collider>();
      // chão sob cada vértice das peças B: o do arquivo (medido fora do Unity), conferido com o raio aqui no MESMO ponto (1 cm para dentro do pedaço)
      foreach (var p in pecas) { p.chao = new float[p.v.Count];
        for (int i = 0; i < p.v.Count; i++) { if (p.tipo == "M") { p.chao[i] = TOPO; continue; }
          var md = p.med[i];
          if (!Chao(md.y, md.z, out var best)) { semChao++; p.chao[i] = 11.75f; continue; }
          chaoCols.Add(best.collider);
          float yarq = float.IsNaN(md.x) ? best.point.y : md.x, dif = Mathf.Abs(best.point.y - yarq); maxDif = Mathf.Max(maxDif, dif);
          if (dif > 0.003f) { diverge++; if (ondeDiv.Count < 10) ondeDiv.Add($"({md.y:F3};{md.z:F3}) arquivo {yarq:F3} raio {best.point.y:F3} {best.collider.name}"); }
          p.chao[i] = yarq - 0.005f; maxAlt = Mathf.Max(maxAlt, TOPO - p.chao[i]);
          var nm = Material(best); pisos[nm] = pisos.TryGetValue(nm, out var c0) ? c0 + 1 : 1; } }
      bool asf = pisos.Keys.Any(Rua);
      log.AppendLine($"chão sob a base (vértices): sem chão {semChao}, altura máx {maxAlt:F2} m, pisos: {string.Join(", ", pisos.Select(k => k.Key + "=" + k.Value))}{(asf ? " — TEM ASFALTO/MEIO-FIO (base na rua): NÃO aplicar" : "")}");
      log.AppendLine($"chão do arquivo × raio aqui: maior diferença {maxDif * 1000:F1} mm, divergentes (> 3 mm) {diverge} {string.Join(" ", ondeDiv)}");
      // grade de 10 cm: piso sob a base inteira (asfalto?) e interpenetração com colisores
      var batidos = new Dictionary<string, int>(); var ondeBat = new List<string>(); int amostras = 0, ruaArea = 0; var pisosArea = new Dictionary<string, int>();
      foreach (var p in pecas) { float x0 = p.v.Min(v => v.x), x1 = p.v.Max(v => v.x), z0 = p.v.Min(v => v.y), z1 = p.v.Max(v => v.y);
        for (float x = x0 + 0.05f; x < x1; x += 0.1f) for (float z = z0 + 0.05f; z < z1; z += 0.1f) { if (!Dentro(p, x, z)) continue;
          if (p.tipo == "B" && Chao(x, z, out var hc)) { var nm = Material(hc); pisosArea[nm] = pisosArea.TryGetValue(nm, out var c1) ? c1 + 1 : 1; if (Rua(nm)) ruaArea++; }
          if (DistBorda(p, new Vector2(x, z)) < 0.025f) continue;   // caixa de 4 cm inteira dentro do pedaço (a borda só encosta)
          amostras++;
          float yb;
          if (p.tipo == "M") yb = TOPO + 0.02f;
          else { yb = -1e9f; bool algum = false;
            foreach (var o in new[] { Vector2.zero, new Vector2(0.02f, 0.02f), new Vector2(-0.02f, 0.02f), new Vector2(0.02f, -0.02f), new Vector2(-0.02f, -0.02f) })
              if (Chao(x + o.x, z + o.y, out var hq)) { yb = Mathf.Max(yb, hq.point.y); algum = true; }
            if (!algum) continue; yb += 0.03f; }
          float yt = p.ytopo - 0.02f; if (yt <= yb) continue;
          foreach (var c in Physics.OverlapBox(new Vector3(x, (yb + yt) / 2, z), new Vector3(0.02f, (yt - yb) / 2, 0.02f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
            if (c == colLaje || (c == colCerca && p.tipo == "B")) continue;
            batidos[c.name] = batidos.TryGetValue(c.name, out var q) ? q + 1 : 1; if (ondeBat.Count < 10) ondeBat.Add($"{c.name}({x:F2};{z:F2};{yb:F2}..{yt:F2})"); } } }
      asf |= ruaArea > 0;
      log.AppendLine($"piso sob a base (grade de 10 cm): {string.Join(", ", pisosArea.Select(k => k.Key + "=" + k.Value))}; sobre asfalto/meio-fio {ruaArea}");
      log.AppendLine($"interpenetração (colisores, {amostras} caixas de 4 cm, nenhum chão isento): {batidos.Values.Sum()} {string.Join(", ", batidos.Select(k => k.Key + "=" + k.Value))} {string.Join(" ", ondeBat)}");
      // malhas: vértices de outros objetos dentro do volume novo
      var caixa = new Bounds(); bool cx = false;
      foreach (var p in pecas) foreach (var v in p.v) { var w = new Vector3(v.x, 13.5f, v.y); if (!cx) { caixa = new Bounds(w, Vector3.zero); cx = true; } else caixa.Encapsulate(w); }
      caixa.Expand(new Vector3(0.1f, 8f, 0.1f)); int vdentro = 0; var quem = new Dictionary<string, int>();
      foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !mf.sharedMesh || !r.bounds.Intersects(caixa)) continue;
        if (mf.gameObject == laje) continue; var col = mf.GetComponent<Collider>(); if (col && chaoCols.Contains(col)) continue;
        var V = mf.sharedMesh.vertices; var t = mf.transform; bool eCerca = mf.gameObject == cerca;
        foreach (var lv in V) { var w = t.TransformPoint(lv); if (!caixa.Contains(w)) continue;
          foreach (var p in pecas) { if (!Dentro(p, w.x, w.z)) continue;
            float yb = p.tipo == "M" ? TOPO + 0.005f : 11f, yt = p.ytopo - (eCerca ? 0.06f : 0.005f);   // o pé da cerca fica 5 cm no topo, como na laje inteira
            if (w.y > yb && w.y < yt) { if (p.tipo == "B" && !eCerca) { float ym = ChaoMax(w.x, w.z, 0.002f); if (float.IsNaN(ym) || w.y < ym + 0.01f) break; }   // vértice do próprio chão (ex.: quina da calçada, que fica EXATAMENTE na borda do colisor): não conta
              vdentro++; quem[mf.name] = quem.TryGetValue(mf.name, out var q2) ? q2 + 1 : 1; break; } } } }
      log.AppendLine($"interpenetração (vértices de malhas dentro do volume novo): {vdentro} {string.Join(", ", quem.Select(k => k.Key + "=" + k.Value))}");
      // malha
      var lajeMf = laje.GetComponent<MeshFilter>().sharedMesh; var lajeR = laje.GetComponent<MeshRenderer>();
      var LV = lajeMf.vertices.Select(v => laje.transform.TransformPoint(v)).ToArray(); var LU = lajeMf.uv;
      float su = 1f, sv = 1f; Vector3 uvTopo = new Vector3(1, 1, 0);
      if (LU != null && LU.Length == LV.Length) {
        var top = Enumerable.Range(0, LV.Length).Where(i => Mathf.Abs(LV[i].y - TOPO) < 0.01f).ToList();
        if (top.Count >= 3) { float mx = top.Average(i => LV[i].x), mz = top.Average(i => LV[i].z), mu = top.Average(i => LU[i].x), mvv = top.Average(i => LU[i].y);
          float sxx = top.Sum(i => (LV[i].x - mx) * (LV[i].x - mx)), szz = top.Sum(i => (LV[i].z - mz) * (LV[i].z - mz));
          float a = sxx > 0 ? top.Sum(i => (LV[i].x - mx) * (LU[i].x - mu)) / sxx : 1, b = szz > 0 ? top.Sum(i => (LV[i].z - mz) * (LU[i].y - mvv)) / szz : 1;
          uvTopo = new Vector3(a, b, 0); su = Mathf.Abs(a); sv = Mathf.Abs(b); } }
      var V2 = new List<Vector3>(); var UV = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>(); var lados = new List<(int, Vector3)>();
      foreach (var p in pecas) {
        int o = V2.Count;
        for (int i = 0; i < p.v.Count; i++) { V2.Add(new Vector3(p.v[i].x, p.ytopo, p.v[i].y)); UV.Add(new Vector2(p.v[i].x * uvTopo.x, p.v[i].y * uvTopo.y)); }
        foreach (var t in p.t) T0.AddRange(new[] { o + t[0], o + t[1], o + t[2] });
        int ob = V2.Count;   // fundo (segue o chão; fecha o colisor; não aparece)
        for (int i = 0; i < p.v.Count; i++) { V2.Add(new Vector3(p.v[i].x, p.chao[i], p.v[i].y)); UV.Add(new Vector2(p.v[i].x * uvTopo.x, p.v[i].y * uvTopo.y)); }
        foreach (var t in p.t) T1.AddRange(new[] { ob + t[0], ob + t[2], ob + t[1] });
        foreach (var a in p.a) { Vector2 p1 = p.v[a[0]], p2 = p.v[a[1]]; float len = (p2 - p1).magnitude; int s0 = V2.Count;
          V2.Add(new Vector3(p1.x, p.ytopo, p1.y)); V2.Add(new Vector3(p1.x, p.chao[a[0]], p1.y)); V2.Add(new Vector3(p2.x, p.chao[a[1]], p2.y)); V2.Add(new Vector3(p2.x, p.ytopo, p2.y));
          float u0 = (p1.x + p1.y) * su; UV.Add(new Vector2(u0, p.ytopo * sv)); UV.Add(new Vector2(u0, p.chao[a[0]] * sv)); UV.Add(new Vector2(u0 + len * su, p.chao[a[1]] * sv)); UV.Add(new Vector2(u0 + len * su, p.ytopo * sv));
          T1.AddRange(new[] { s0, s0 + 2, s0 + 1, s0, s0 + 3, s0 + 2 }); lados.Add((s0, new Vector3(p2.y - p1.y, 0, -(p2.x - p1.x)))); } }
      var mesh = new Mesh { name = "T35_Base_Cerca" }; if (V2.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      mesh.SetVertices(V2); mesh.SetUVs(0, UV); mesh.subMeshCount = 2; mesh.SetTriangles(T0, 0); mesh.SetTriangles(T1, 1);
      mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
      int avesso = 0; foreach (var lq in lados) { var n = Vector3.Cross(V2[lq.Item1 + 2] - V2[lq.Item1], V2[lq.Item1 + 1] - V2[lq.Item1]); if (Vector3.Dot(n, lq.Item2) <= 0) avesso++; }
      // fresta embaixo: chão a cada 10 cm ao longo de cada face de fora × fundo interpolado (pontas 2 cm para dentro da aresta)
      float fresta = 0, afund = 0; string ondeF = "";
      foreach (var p in pecas) { if (p.tipo != "B") continue; foreach (var a in p.a) { Vector2 p1 = p.v[a[0]], p2 = p.v[a[1]]; float L12 = (p2 - p1).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(L12 / 0.1f)); float e = Mathf.Min(0.02f / Mathf.Max(L12, 1e-6f), 0.25f);
          for (int i = 0; i <= n; i++) { float tt = e + (1 - 2 * e) * i / n; var q = Vector2.Lerp(p1, p2, tt); float fundo = Mathf.Lerp(p.chao[a[0]], p.chao[a[1]], tt);
            if (!Chao(q.x, q.y, out var hf)) continue;
            if (fundo - hf.point.y > fresta) { fresta = fundo - hf.point.y; ondeF = $"({q.x:F2};{q.y:F2}) {hf.collider.name}"; }
            afund = Mathf.Max(afund, hf.point.y - fundo); } } }
      log.AppendLine($"faces de lado viradas para dentro: {avesso}; maior fresta entre o pé da base e o chão: {fresta * 1000:F0} mm {ondeF}; maior afundamento {afund * 1000:F0} mm (5 de propósito)");
      log.AppendLine($"malha: {V2.Count} vértices, topo {T0.Count / 3} tri, lado+fundo {T1.Count / 3} tri, caixa {mesh.bounds.min:F2}..{mesh.bounds.max:F2}");
      // MESMA medida da prova, com o volume novo como colisor (objeto temporário)
      tmp = new GameObject("T35_Base_Cerca"); tmp.transform.SetParent(ln.transform, true); tmp.transform.position = Vector3.zero; tmp.transform.rotation = Quaternion.identity;
      tmp.AddComponent<MeshFilter>().sharedMesh = mesh; var mrr = tmp.AddComponent<MeshRenderer>(); var mats = lajeR.sharedMaterials; mrr.sharedMaterials = new[] { mats[0], mats.Length > 1 ? mats[1] : mats[0] };
      var mcol = tmp.AddComponent<MeshCollider>(); mcol.sharedMesh = mesh; Physics.SyncTransforms();
      var W = cm.vertices.Select(v => cerca.transform.TransformPoint(v)).ToArray(); var cel = new Dictionary<(int, int), Vector3>();
      foreach (var w in W) { if (w.x < -110 || w.x > -49.5f || w.z < 368 || w.z > 396 || w.y < 14.9f) continue; var k = (Mathf.FloorToInt(w.x / 0.25f), Mathf.FloorToInt(w.z / 0.25f)); if (!cel.TryGetValue(k, out var o2) || w.y < o2.y) cel[k] = w; }
      int nb = 0, vao = 0; float mxv = 0; var ondev = new List<string>();
      foreach (var kv in cel) { float ml = 1e9f; for (int a = -2; a <= 2; a++) for (int c = -2; c <= 2; c++) if (cel.TryGetValue((kv.Key.Item1 + a, kv.Key.Item2 + c), out var q3)) ml = Mathf.Min(ml, q3.y);
        var pp = kv.Value; if (pp.y > ml + 0.01f) continue; nb++;
        var hs = Physics.RaycastAll(pp + Vector3.up * 0.3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider != colCerca).OrderBy(h => h.distance).ToArray();
        float gap = hs.Length > 0 ? hs[0].distance - 0.3f : 30f; if (gap > 0.05f) { vao++; mxv = Mathf.Max(mxv, gap); if (ondev.Count < 20) ondev.Add($"({pp.x:F2};{pp.y:F2};{pp.z:F2})"); } }
      log.AppendLine($"PROVA SIMULADA: base da cerca {nb} pontos, sem apoio {vao} (maior {mxv:F2} m) {string.Join(" ", ondev)}");
      bool ok = vao == 0 && batidos.Count == 0 && vdentro == 0 && semChao == 0 && diverge == 0 && !asf && maxAlt < 4.5f && avesso == 0 && fresta <= 0.01f && afund <= 0.015f;
      log.AppendLine(ok ? "CRITÉRIO OK" : "CRITÉRIO NÃO ATENDIDO — não aplicar");
      if (ARG == "aplicar" && ok) {
        if (!AssetDatabase.IsValidFolder(PASTA_MALHA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/Recortes", "T35");
        var arq = PASTA_MALHA + "/T35_Base_Cerca.asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(mesh, arq);
        tmp.layer = laje.layer; GameObjectUtility.SetStaticEditorFlags(tmp, GameObjectUtility.GetStaticEditorFlags(laje));
        mrr.shadowCastingMode = lajeR.shadowCastingMode; mrr.receiveShadows = lajeR.receiveShadows;
        tmp = null;   // fica na cena
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
        int u115 = 0; using (var sr = new StreamReader(Path.GetFullPath(cena.path))) { string l; while ((l = sr.ReadLine()) != null) if (l.StartsWith("--- !u!115 ")) u115++; }
        log.AppendLine($"APLICADO: {arq} + Bairro_LajeNova/T35_Base_Cerca (MeshCollider), cena salva={salvo}, blocos !u!115={u115}");
      } else if (ARG == "aplicar") log.AppendLine("NÃO APLICADO");
    } catch (System.Exception e) { log.AppendLine("EXCEÇÃO " + e); }
    finally { if (tmp) Object.DestroyImmediate(tmp); if (abri) EditorSceneManager.CloseScene(cena, true); }
    File.WriteAllText(D + "base4_" + ARG + ".txt", log.ToString());
    return log.ToString().Replace("\n", " | ");
  }
}
