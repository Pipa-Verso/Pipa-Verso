// t35 BASE 4 (rodada 4, 13/11) — fora do Play, com a trava. "Tem essa cerca aí mas tá faltando coisa embaixo dela."
// A rodada 3 (mover a balaustrada) foi recusada pela própria simulação. Caminho novo: COMPLETAR A BASE sob a cerca.
// A forma foi calculada FORA do Unity (t35_cerca/rodada4/gerar_base.py, lendo as malhas do disco) e está em rodada4/base4.txt:
//  - B (9 pedaços, 20,5 m²): o muro/laje estendido até debaixo da balaustrada onde ela passa da borda (até 1,25 m na frente sul), recortado
//    EXATAMENTE no contorno do topo da laje (área em comum 0), topo em 15,25 (= topo da laje), lado de fora descendo até o chão medido aqui;
//  - M (3 pedaços, 0,91 m²): mureta de 15,25 a 15,50 sob os 3 trechos da balaustrada que ficaram sem pé (x −78,8…−76,8, −74,0…−72,6,
//    −71,6…−69,1: o recorte de 12/11 cortou a mureta de baixo e o resto da cerca começa em 15,50).
//  Simulação fora do Unity: prova 116 → 0 pontos sem apoio; 4803 vértices do pé da cerca, 0 sem apoio; 0 vértice da cerca dentro da mureta.
// Aqui no Unity, antes de gravar: confere que a laje e a cerca são as mesmas do disco; mede o chão sob cada vértice; testa interpenetração
// (colisores: OverlapBox em grade de 10 cm; malhas sem colisor: vértices de outros objetos dentro do volume novo); faz a MESMA medida da prova
// com o volume novo como colisor. aplicar só grava com: vão 0, objetos dentro 0, vértices dentro 0, chão achado em todos, nenhum chão "asfalto".
// Material: o da laje (topo = submalha 0, lado = submalha 1), UV no mesmo passo da laje. Objeto Bairro_LajeNova/T35_Base_Cerca + MeshCollider,
// malha em Assets/PipaVerse/Cenario/ReeloCity/Recortes/T35/T35_Base_Cerca.asset. Reaplicável (apaga o T35_Base_Cerca anterior).
// ARG: simular | aplicar. Saída t35_cerca/rodada4/base4_<ARG>.txt.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO; using System.Text;
public static class Script {
  const string ARG = "simular";
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/rodada4/";
  const string PASTA_MALHA = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T35";
  const float TOPO = 15.25f;
  class Peca { public string tipo; public float ytopo; public List<Vector2> v = new List<Vector2>(); public List<int[]> t = new List<int[]>(); public List<int[]> a = new List<int[]>(); public float[] chao; }
  static List<Peca> Ler() {
    var res = new List<Peca>(); Peca p = null; var I = System.Globalization.CultureInfo.InvariantCulture;
    foreach (var l in File.ReadAllLines(D + "base4.txt")) { if (l.StartsWith("#") || l.Trim().Length == 0) continue; var c = l.Split(' ');
      if (c[0] == "P") { p = new Peca { tipo = c[2], ytopo = float.Parse(c[3], I) }; res.Add(p); }
      else if (c[0] == "v") p.v.Add(new Vector2(float.Parse(c[1], I), float.Parse(c[2], I)));
      else if (c[0] == "t") p.t.Add(new[] { int.Parse(c[1]), int.Parse(c[2]), int.Parse(c[3]) });
      else if (c[0] == "a") p.a.Add(new[] { int.Parse(c[1]), int.Parse(c[2]) }); }
    return res;
  }
  static bool Dentro(Peca p, float x, float z) {   // ponto no polígono (pelos triângulos do topo)
    foreach (var t in p.t) { Vector2 a = p.v[t[0]], b = p.v[t[1]], c = p.v[t[2]], q = new Vector2(x, z);
      float d1 = (q.x - b.x) * (a.y - b.y) - (a.x - b.x) * (q.y - b.y), d2 = (q.x - c.x) * (b.y - c.y) - (b.x - c.x) * (q.y - c.y), d3 = (q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y);
      bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; if (!(neg && pos)) return true; }
    return false;
  }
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
      log.AppendLine($"{ARG}: laje {lb.min:F2}..{lb.max:F2}, cerca {cm.vertexCount} vértices -> {(igual ? "IGUAIS ao disco da simulação" : "DIFERENTES — a base4.txt não vale, NÃO aplicar")}");
      if (!igual) { File.WriteAllText(D + "base4_" + ARG + ".txt", log.ToString()); return log.ToString(); }
      var colLaje = laje.GetComponent<Collider>(); var colCerca = cerca.GetComponent<Collider>();
      var pecas = Ler(); int semChao = 0; var pisos = new Dictionary<string, int>(); float maxAlt = 0;
      // chão sob cada vértice das peças B (primeiro toque abaixo de 15,2 que não é a laje nem a cerca)
      foreach (var p in pecas) { p.chao = new float[p.v.Count];
        for (int i = 0; i < p.v.Count; i++) { if (p.tipo == "M") { p.chao[i] = TOPO; continue; }
          RaycastHit best = default; bool achou = false;
          foreach (var h in Physics.RaycastAll(new Vector3(p.v[i].x, 15.2f, p.v[i].y), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (h.collider == colLaje || h.collider == colCerca) continue; best = h; achou = true; break; }
          if (!achou) { semChao++; p.chao[i] = 11.75f; continue; }
          p.chao[i] = best.point.y - 0.005f; maxAlt = Mathf.Max(maxAlt, TOPO - p.chao[i]);
          var mr = best.collider.GetComponent<Renderer>(); var nm = (mr && mr.sharedMaterial ? mr.sharedMaterial.name : "-") + "@" + best.collider.name; pisos[nm] = pisos.TryGetValue(nm, out var c0) ? c0 + 1 : 1; } }
      bool asf = pisos.Keys.Any(k => k.ToLowerInvariant().Contains("asfalto"));
      log.AppendLine($"chão sob a base: sem chão {semChao}, altura máx {maxAlt:F2} m, pisos: {string.Join(", ", pisos.Select(k => k.Key + "=" + k.Value))}{(asf ? " — TEM ASFALTO (base na rua): NÃO aplicar" : "")}");
      // interpenetração com colisores: grade de 10 cm dentro de cada peça
      var batidos = new Dictionary<string, int>(); int amostras = 0;
      var chaoCols = new HashSet<Collider>();
      foreach (var p in pecas) { float x0 = p.v.Min(v => v.x), x1 = p.v.Max(v => v.x), z0 = p.v.Min(v => v.y), z1 = p.v.Max(v => v.y);
        for (float x = x0 + 0.05f; x < x1; x += 0.1f) for (float z = z0 + 0.05f; z < z1; z += 0.1f) { if (!Dentro(p, x, z)) continue; amostras++;
          float yb; if (p.tipo == "M") yb = TOPO + 0.02f; else { if (!Physics.Raycast(new Vector3(x, 15.2f, z), Vector3.down, out var hg, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var hs = Physics.RaycastAll(new Vector3(x, 15.2f, z), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider != colLaje && h.collider != colCerca).OrderBy(h => h.distance).ToArray();
            if (hs.Length == 0) continue; chaoCols.Add(hs[0].collider); yb = hs[0].point.y + 0.03f; }
          float yt = p.ytopo - 0.02f; if (yt <= yb) continue;
          foreach (var c in Physics.OverlapBox(new Vector3(x, (yb + yt) / 2, z), new Vector3(0.04f, (yt - yb) / 2, 0.04f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
            if (c == colLaje || (c == colCerca && p.tipo == "B")) continue; if (chaoCols.Contains(c) && p.tipo == "B") continue;
            batidos[c.name] = batidos.TryGetValue(c.name, out var q) ? q + 1 : 1; } } }
      log.AppendLine($"interpenetração (colisores, {amostras} amostras de 10 cm): {batidos.Values.Sum()} {string.Join(", ", batidos.Select(k => k.Key + "=" + k.Value))}");
      // malhas sem colisor: vértices de outros objetos dentro do volume novo
      var caixa = new Bounds(); bool cx = false;
      foreach (var p in pecas) foreach (var v in p.v) { var w = new Vector3(v.x, 13.5f, v.y); if (!cx) { caixa = new Bounds(w, Vector3.zero); cx = true; } else caixa.Encapsulate(w); }
      caixa.Expand(new Vector3(0.1f, 8f, 0.1f)); int vdentro = 0; var quem = new Dictionary<string, int>();
      foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !mf.sharedMesh || !r.bounds.Intersects(caixa)) continue;
        if (mf.gameObject == laje) continue; var col = mf.GetComponent<Collider>(); if (col && chaoCols.Contains(col)) continue;
        var V = mf.sharedMesh.vertices; var t = mf.transform; bool eCerca = mf.gameObject == cerca;
        foreach (var lv in V) { var w = t.TransformPoint(lv); if (!caixa.Contains(w)) continue;
          foreach (var p in pecas) { if (!Dentro(p, w.x, w.z)) continue;
            float yb = p.tipo == "M" ? TOPO + 0.005f : 11f, yt = p.ytopo - (eCerca ? 0.06f : 0.005f);   // o pé da cerca fica 5 cm no topo, como na laje inteira
            if (w.y > yb && w.y < yt) { if (p.tipo == "B" && !eCerca) { if (!Physics.Raycast(new Vector3(w.x, 15.2f, w.z), Vector3.down, out var hg2, 8f, ~0, QueryTriggerInteraction.Ignore) || w.y < hg2.point.y + 0.01f) break; }
              vdentro++; quem[mf.name] = quem.TryGetValue(mf.name, out var q2) ? q2 + 1 : 1; break; } } } }
      log.AppendLine($"interpenetração (vértices de malhas dentro do volume novo): {vdentro} {string.Join(", ", quem.Select(k => k.Key + "=" + k.Value))}");
      // malha
      var lajeMf = laje.GetComponent<MeshFilter>().sharedMesh; var lajeR = laje.GetComponent<MeshRenderer>();
      var LV = lajeMf.vertices.Select(v => laje.transform.TransformPoint(v)).ToArray(); var LU = lajeMf.uv;
      // passo de UV da laje: topo (u,v ~ x,z) e parede (horizontal, y) — mínimos quadrados simples nos vértices
      float su = 1f, sv = 1f; Vector3 uvTopo = new Vector3(1, 1, 0);
      if (LU != null && LU.Length == LV.Length) {
        var top = Enumerable.Range(0, LV.Length).Where(i => Mathf.Abs(LV[i].y - TOPO) < 0.01f).ToList();
        if (top.Count >= 3) { float mx = top.Average(i => LV[i].x), mz = top.Average(i => LV[i].z), mu = top.Average(i => LU[i].x), mvv = top.Average(i => LU[i].y);
          float sxx = top.Sum(i => (LV[i].x - mx) * (LV[i].x - mx)), szz = top.Sum(i => (LV[i].z - mz) * (LV[i].z - mz));
          float a = sxx > 0 ? top.Sum(i => (LV[i].x - mx) * (LU[i].x - mu)) / sxx : 1, b = szz > 0 ? top.Sum(i => (LV[i].z - mz) * (LU[i].y - mvv)) / szz : 1;
          uvTopo = new Vector3(a, b, 0); su = Mathf.Abs(a); sv = Mathf.Abs(b); } }
      var V2 = new List<Vector3>(); var UV = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>(); var lados = new List<(int, Vector3)>();
      foreach (var p in pecas) {
        int o = V2.Count; float yb0 = p.tipo == "M" ? TOPO : 0;
        for (int i = 0; i < p.v.Count; i++) { V2.Add(new Vector3(p.v[i].x, p.ytopo, p.v[i].y)); UV.Add(new Vector2(p.v[i].x * uvTopo.x, p.v[i].y * uvTopo.y)); }
        foreach (var t in p.t) T0.AddRange(new[] { o + t[0], o + t[1], o + t[2] });
        int ob = V2.Count;   // fundo (só para fechar o colisor; não aparece)
        for (int i = 0; i < p.v.Count; i++) { V2.Add(new Vector3(p.v[i].x, p.chao[i], p.v[i].y)); UV.Add(new Vector2(p.v[i].x * uvTopo.x, p.v[i].y * uvTopo.y)); }
        foreach (var t in p.t) T1.AddRange(new[] { ob + t[0], ob + t[2], ob + t[1] });
        foreach (var a in p.a) { Vector2 p1 = p.v[a[0]], p2 = p.v[a[1]]; float len = (p2 - p1).magnitude; int s0 = V2.Count;
          // aresta CCW vista de cima = de fora, a face olha para fora: (p1 topo, p1 chão, p2 chão, p2 topo)
          V2.Add(new Vector3(p1.x, p.ytopo, p1.y)); V2.Add(new Vector3(p1.x, p.chao[a[0]], p1.y)); V2.Add(new Vector3(p2.x, p.chao[a[1]], p2.y)); V2.Add(new Vector3(p2.x, p.ytopo, p2.y));
          float u0 = (p1.x + p1.y) * su; UV.Add(new Vector2(u0, p.ytopo * sv)); UV.Add(new Vector2(u0, p.chao[a[0]] * sv)); UV.Add(new Vector2(u0 + len * su, p.chao[a[1]] * sv)); UV.Add(new Vector2(u0 + len * su, p.ytopo * sv));
          T1.AddRange(new[] { s0, s0 + 2, s0 + 1, s0, s0 + 3, s0 + 2 }); lados.Add((s0, new Vector3(p2.y - p1.y, 0, -(p2.x - p1.x)))); } }   // horário visto de fora = face para fora
      var mesh = new Mesh { name = "T35_Base_Cerca" }; mesh.SetVertices(V2); mesh.SetUVs(0, UV); mesh.subMeshCount = 2; mesh.SetTriangles(T0, 0); mesh.SetTriangles(T1, 1);
      mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
      // faces de lado para fora: normal da face (como o Unity calcula, Cross(b−a, c−a)) × lado de fora esperado (direita de p1→p2, anel CCW)
      int avesso = 0; foreach (var lq in lados) { var n = Vector3.Cross(V2[lq.Item1 + 2] - V2[lq.Item1], V2[lq.Item1 + 1] - V2[lq.Item1]); if (Vector3.Dot(n, lq.Item2) <= 0) avesso++; }
      // fresta embaixo: chão medido a cada 10 cm ao longo de cada aresta de fora × fundo interpolado
      float fresta = 0; foreach (var p in pecas) { if (p.tipo != "B") continue; foreach (var a in p.a) { Vector2 p1 = p.v[a[0]], p2 = p.v[a[1]]; int n = Mathf.Max(1, Mathf.CeilToInt((p2 - p1).magnitude / 0.1f));
          for (int i = 0; i <= n; i++) { var q = Vector2.Lerp(p1, p2, i / (float)n); float fundo = Mathf.Lerp(p.chao[a[0]], p.chao[a[1]], i / (float)n);
            var hs = Physics.RaycastAll(new Vector3(q.x, 15.2f, q.y), Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider != colLaje && h.collider != colCerca).OrderBy(h => h.distance).ToArray();
            if (hs.Length > 0) fresta = Mathf.Max(fresta, fundo - hs[0].point.y); } } }
      log.AppendLine($"faces de lado viradas para dentro: {avesso}; maior fresta entre o pé da base e o chão: {fresta * 1000:F0} mm");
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
      bool ok = vao == 0 && batidos.Count == 0 && vdentro == 0 && semChao == 0 && !asf && maxAlt < 4.5f && avesso == 0 && fresta <= 0.01f;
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
