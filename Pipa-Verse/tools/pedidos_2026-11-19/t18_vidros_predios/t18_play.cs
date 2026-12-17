// T18 (19/11/2026, vidros dos prédios tremendo): comandos no Play. @ARG@:
//   ir X Z                    -> leva o jogador ao ponto (Jogo.ConferirPor), segura os setores
//   hora H                    -> CicloDiaNoite.DefinirHora
//   alvo NOME                 -> centro e normal média do vidro (Vidro_vitrine) do renderizador cujo caminho contém NOME
//   vista DIST LADO NOME      -> câmera a DIST m da vitrine NOME, LADO m para o lado, 1,7 m acima do chão, olhando a vitrine
//   set px py pz ax ay az     -> câmera fixa
//   anda DIST0 DIST1 S NOME   -> câmera andando de DIST0 a DIST1 em S segundos (de frente para a vitrine NOME)
//   rajada NOME N             -> N quadros SEGUIDOS em production/qa/evidence/pedidos_2026-11-19/t18_NOME_###.png
//   esconder TXT 0|1          -> forceRenderingOff nos renderizadores cujo caminho contém TXT (só para diagnóstico)
//   info                      -> camera near/far, profundidade, setores
//   fim                       -> câmera volta ao jogador
using UnityEngine; using UnityEngine.Rendering; using System.Globalization; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script {
  const string CHAVE = "t18_cam_cb", CHAVE_R = "t18_rajada";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-19/";
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  static bool Vitrine(string nome, out Vector3 c, out Vector3 n) {
    c = n = Vector3.zero;
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
      if (!Cam(mr.transform).Contains(nome)) continue;
      var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var m = mf.sharedMesh;
      var V = m.vertices; var M = mr.transform.localToWorldMatrix; Vector3 sc = Vector3.zero, sn = Vector3.zero; float sa = 0;
      for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) {
        if (!mr.sharedMaterials[s] || !mr.sharedMaterials[s].name.ToLower().Contains("vidro")) continue;
        var T = m.GetTriangles(s);
        for (int i = 0; i + 2 < T.Length; i += 3) { var a = M.MultiplyPoint3x4(V[T[i]]); var b = M.MultiplyPoint3x4(V[T[i + 1]]); var cc = M.MultiplyPoint3x4(V[T[i + 2]]);
          var cr = Vector3.Cross(b - a, cc - a); float ar = cr.magnitude * 0.5f; if (ar < 1e-4f || Mathf.Abs(cr.normalized.y) > 0.3f) continue; sc += (a + b + cc) / 3f * ar; sn += cr.normalized * ar; sa += ar; }
      }
      if (sa > 0) { c = sc / sa; n = sn.normalized; return true; }
    }
    return false;
  }
  static void Callback(System.Action<ScriptableRenderContext, Camera> cb) {
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (velho != null) RenderPipelineManager.beginCameraRendering -= velho;
    System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(jg, cb != null);
    foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = cb == null;
    if (cb != null) RenderPipelineManager.beginCameraRendering += cb;
  }
  static float Chao(Vector3 p) { return Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0f; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(' '); float F(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
    if (a[0] == "hora") { PipaVerse.CicloDiaNoite.DefinirHora(F(1)); return "hora=" + PipaVerse.CicloDiaNoite.Hora.ToString("0.0"); }
    if (a[0] == "info") { var c = Camera.main; return $"near={c.nearClipPlane} far={c.farClipPlane} reversedZ={SystemInfo.usesReversedZBuffer} api={SystemInfo.graphicsDeviceType} aa={c.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()?.antialiasing} pos={c.transform.position} hora={PipaVerse.CicloDiaNoite.Hora:0.0}"; }
    if (a[0] == "fim") { Callback(null); return "câmera devolvida"; }
    if (a[0] == "vidros") { var sb = new System.Text.StringBuilder();
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!Cam(mr.transform).Contains(a[1])) continue; var mf = mr.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var V = m.vertices; var M = mr.transform.localToWorldMatrix;
        var g = new Dictionary<string, (Vector3 c, float a)>(); var bx = new Dictionary<string, Bounds>();
        for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) { if (!mr.sharedMaterials[s] || !mr.sharedMaterials[s].name.ToLower().Contains("vidro")) continue; var T = m.GetTriangles(s);
          for (int i = 0; i + 2 < T.Length; i += 3) { var p0 = M.MultiplyPoint3x4(V[T[i]]); var p1 = M.MultiplyPoint3x4(V[T[i + 1]]); var p2 = M.MultiplyPoint3x4(V[T[i + 2]]); var cr = Vector3.Cross(p1 - p0, p2 - p0); float ar = cr.magnitude / 2; if (ar < 1e-4f) continue; var nn = cr.normalized;
            var k = Mathf.RoundToInt(nn.x * 10) + "," + Mathf.RoundToInt(nn.z * 10); var o = g.TryGetValue(k, out var q) ? q : (Vector3.zero, 0f); g[k] = (o.Item1 + (p0 + p1 + p2) / 3f * ar, o.Item2 + ar);
            if (!bx.ContainsKey(k)) bx[k] = new Bounds(p0, Vector3.zero); var bb = bx[k]; bb.Encapsulate(p0); bb.Encapsulate(p1); bb.Encapsulate(p2); bx[k] = bb; } }
        foreach (var kv in g) { var c0 = kv.Value.c / kv.Value.a; var bb = bx[kv.Key]; sb.Append($"{Cam(mr.transform)} n={kv.Key} c={c0.x:F1},{c0.y:F1},{c0.z:F1} area={kv.Value.a:F1} min={bb.min.x:F2} {bb.min.y:F2} {bb.min.z:F2} max={bb.max.x:F2} {bb.max.y:F2} {bb.max.z:F2}; "); } }
      return sb.ToString(); }
    if (a[0] == "acha") { // acha CX CY CZ NX NZ D : ponto na rua a ~D m, com visada livre até o centro
      var c = new Vector3(F(1), F(2), F(3)); var nh = new Vector3(F(4), 0, F(5)).normalized; float D = F(6); string melhor = "nenhum"; float mb = 1e9f;
      for (int ang = -60; ang <= 60; ang += 5) for (float d = D * 0.6f; d <= D * 1.4f; d += 2f) {
        var dir = Quaternion.Euler(0, ang, 0) * nh; var p = c + dir * d; p.y = 40f;
        if (!Physics.Raycast(p, Vector3.down, out var h, 60f, ~0, QueryTriggerInteraction.Ignore) || h.point.y > 0.6f) continue;
        var olho = h.point + Vector3.up * 1.7f; var alvo = c + nh * 0.3f;
        if (Physics.Linecast(olho, alvo, ~0, QueryTriggerInteraction.Ignore)) continue;
        float custo = Mathf.Abs(d - D) + Mathf.Abs(ang) * 0.3f; if (custo < mb) { mb = custo; melhor = $"{olho.x:F1} {olho.y:F2} {olho.z:F1} ({h.collider.name}, {d:F0} m, {ang}°)"; } }
      return melhor; }
    if (a[0] == "alvo") { return Vitrine(a[1], out var c, out var n) ? $"centro={c.x:F2},{c.y:F2},{c.z:F2} normal={n.x:F3},{n.y:F3},{n.z:F3}" : "sem " + a[1]; }
    if (a[0] == "so") { int k = 0; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (r is ParticleSystemRenderer) continue; bool fica = a[1] == "-" || Cam(r.transform).Contains(a[1]) || r.gameObject.layer == 5; if (r.forceRenderingOff != !fica && !(a[1] == "-" && r.gameObject.name.EndsWith("_medio"))) { } if (!fica) { r.forceRenderingOff = true; k++; } } return k + " escondidos"; }
    if (a[0] == "forcalod") { int k = 0; foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (Cam(g.transform).Contains(a[1])) { g.ForceLOD(int.Parse(a[2])); k++; } return k + " LODGroups ForceLOD " + a[2]; }
    if (a[0] == "caixa") { var b = new Bounds(); bool t = false; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (Cam(r.transform).Contains(a[1])) { if (t) b.Encapsulate(r.bounds); else { b = r.bounds; t = true; } } var lg = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).FirstOrDefault(g => Cam(g.transform).Contains(a[1])); string l = lg ? string.Join("/", lg.GetLODs().Select(x => x.screenRelativeTransitionHeight.ToString("F3"))) + " size=" + lg.size : "sem LODGroup"; return t ? $"centro={b.center} tam={b.size} lods={l}" : "sem"; }
    if (a[0] == "lods") { var sb = new System.Text.StringBuilder(); foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (Cam(g.transform).Contains(a[1])) sb.Append(Cam(g.transform) + " size=" + g.size.ToString("F1") + " lods=" + string.Join("/", g.GetLODs().Select(x => x.screenRelativeTransitionHeight.ToString("F3") + ":" + string.Join("+", x.renderers.Where(r => r).Select(r => r.name)))) + "; "); return sb.ToString(); }
    if (a[0] == "malhas") { var sb = new System.Text.StringBuilder(); foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (Cam(mf.transform).Contains(a[1]) && mf.sharedMesh) sb.Append(mf.name + "=" + mf.sharedMesh.name + "@" + UnityEditor.AssetDatabase.GetAssetPath(mf.sharedMesh) + " sub=" + mf.sharedMesh.subMeshCount + " v=" + mf.sharedMesh.vertexCount + "; "); return sb.ToString(); }
    if (a[0] == "parede") { // parede VIDRO PAREDE 1|0 : recria SÓ PARA O TESTE (em memória) a parede de antes, 1 cm atrás do vidro
      foreach (var o in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if (o.name == "T18_parede_antes") Object.Destroy(o.gameObject);
      if (a[3] == "0") return "parede de antes tirada";
      Material mp = null; foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (Cam(mr.transform).Contains(a[2])) { mp = mr.sharedMaterials[0]; break; }
      var vs = new List<Vector3>(); var ns = new List<Vector3>();
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!Cam(mr.transform).Contains(a[1])) continue; var m = mr.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = mr.transform.localToWorldMatrix;
        for (int s2 = 0; s2 < m.subMeshCount && s2 < mr.sharedMaterials.Length; s2++) { if (!mr.sharedMaterials[s2] || !mr.sharedMaterials[s2].name.StartsWith("Vidro")) continue; var T = m.GetTriangles(s2);
          for (int i = 0; i + 2 < T.Length; i += 3) { var p0 = M.MultiplyPoint3x4(V[T[i]]); var p1 = M.MultiplyPoint3x4(V[T[i + 1]]); var p2 = M.MultiplyPoint3x4(V[T[i + 2]]); var nn = Vector3.Cross(p1 - p0, p2 - p0).normalized; if (Mathf.Abs(nn.y) > 0.3f) continue;
            foreach (var q in new[] { p0, p1, p2 }) { vs.Add(q - nn * 0.01f); ns.Add(nn); } } } }
      var mesh = new Mesh(); mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetTriangles(Enumerable.Range(0, vs.Count).ToArray(), 0); mesh.RecalculateBounds();
      var go = new GameObject("T18_parede_antes"); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mp;
      return $"parede de antes recriada: {vs.Count / 3} triângulos, material {(mp ? mp.name : "nenhum")}"; }
    if (a[0] == "colide") { // colide PREDIO : empurra a cápsula do jogador (a mesma do a pé, skate e bike) contra cada vitrine
      var jj = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jj.cc; var volta = jj.transform.position; var sb = new System.Text.StringBuilder(); int testes = 0, passou = 0;
      var tris = new List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n)>();
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!Cam(mr.transform).Contains(a[1] + "/Terreo")) continue; var m = mr.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = mr.transform.localToWorldMatrix;
        for (int s2 = 0; s2 < m.subMeshCount && s2 < mr.sharedMaterials.Length; s2++) { if (!mr.sharedMaterials[s2] || !mr.sharedMaterials[s2].name.StartsWith("Vidro_vitrine")) continue; var T = m.GetTriangles(s2);
          for (int i = 0; i + 2 < T.Length; i += 3) { var p0 = M.MultiplyPoint3x4(V[T[i]]); var p1 = M.MultiplyPoint3x4(V[T[i + 1]]); var p2 = M.MultiplyPoint3x4(V[T[i + 2]]); var nn = Vector3.Cross(p1 - p0, p2 - p0); if (nn.magnitude < 1e-4f) continue; nn.Normalize(); if (Mathf.Abs(nn.y) > 0.3f) continue; tris.Add((p0, p1, p2, nn)); } } }
      if (a[1] == "CONTROLE") tris.Add((new Vector3(F(2), F(3), F(4)), new Vector3(F(2), F(3) + 1, F(4)), new Vector3(F(2), F(3), F(4)), new Vector3(F(5), 0, F(6)).normalized));
      if (tris.Count == 0) return "sem vitrine carregada de " + a[1];
      // amostras: centro de cada triângulo de vidro com área útil, 1 por metro
      var pts = new List<(Vector3 p, Vector3 n)>(); var usados = new List<Vector3>();
      foreach (var t in tris) { var c = a[1] == "CONTROLE" ? t.a : (t.a + t.b + t.c) / 3f; c.y = Mathf.Min(t.a.y, Mathf.Min(t.b.y, t.c.y)); if (usados.Any(u => (u - c).sqrMagnitude < 0.8f * 0.8f)) continue; usados.Add(c); pts.Add((c, t.n)); }
      // pontos dentro de uma loja montada na frente (Reelo Bikes/Skate no Q15): ali o vidro antigo fica dentro da loja, não conta
      var lojas = new List<Bounds>(); foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var cm = Cam(r.transform); int ix = cm.IndexOf("PF_loja_"); if (ix < 0) continue; var raizL = r.transform; while (raizL.parent && !raizL.name.StartsWith("PF_loja_")) raizL = raizL.parent; var bl = new Bounds(); bool tl = false; foreach (var rr in raizL.GetComponentsInChildren<Renderer>()) { if (tl) bl.Encapsulate(rr.bounds); else { bl = rr.bounds; tl = true; } } if (tl && !lojas.Contains(bl)) lojas.Add(bl); }
      int foraLoja = pts.Count; pts = pts.Where(q => !lojas.Any(b => q.p.x > b.min.x && q.p.x < b.max.x && q.p.z > b.min.z - 0.05f && q.p.z < b.max.z + 0.05f)).ToList(); foraLoja -= pts.Count;
      sb.Append($"[{foraLoja} pontos dentro de loja montada ignorados] ");
      var vel = new[] { ("a_pe", 5.2f), ("skate", 9f), ("bike", 13f) }; float dt = 1f / 60f;
      foreach (var (c0, n0) in pts) foreach (var (modo, v) in vel) foreach (int ang in new[] { 0, 35, -35 }) {
        var nh = new Vector3(n0.x, 0, n0.z).normalized; var dir = Quaternion.Euler(0, ang, 0) * -nh;
        float yc = Physics.Raycast(c0 + nh * 1.5f + Vector3.up * 3f, Vector3.down, out var hh, 6f, ~0, QueryTriggerInteraction.Ignore) ? hh.point.y : c0.y - 0.6f;
        var ini = c0 - dir * 1.6f; ini.y = yc + 0.08f;
        cc.enabled = false; jj.transform.position = ini; cc.enabled = true; Physics.SyncTransforms();
        // atravessou = cruzou o plano do vidro DENTRO da área de vidro (não conta escorregar pela fachada e passar da quina do prédio)
        var uu = new Vector3(-nh.z, 0, nh.x); float d = Vector3.Dot(jj.transform.position - c0, nh); bool cruzou = false; float uCruz = 0;
        for (int k = 0; k < 90 && !cruzou; k++) { cc.Move(dir * v * dt + Vector3.down * 0.02f); float d2 = Vector3.Dot(jj.transform.position - c0, nh);
          if (d > 0f && d2 < -0.02f) { float uq = Vector3.Dot(jj.transform.position, uu);
            bool naArea = a[1] == "CONTROLE" ? Mathf.Abs(uq - Vector3.Dot(c0, uu)) < 2f : tris.Any(t => Vector3.Dot(t.n, n0) > 0.99f && uq > Mathf.Min(Vector3.Dot(t.a, uu), Mathf.Min(Vector3.Dot(t.b, uu), Vector3.Dot(t.c, uu))) - 0.4f && uq < Mathf.Max(Vector3.Dot(t.a, uu), Mathf.Max(Vector3.Dot(t.b, uu), Vector3.Dot(t.c, uu))) + 0.4f);
            if (naArea) { cruzou = true; uCruz = uq; } }
          d = d2; }
        testes++;
        if (cruzou) { passou++; sb.Append($"ATRAVESSOU {modo} {ang}° em ({c0.x:F1},{c0.z:F1}) u={uCruz:F2}; "); }
      }
      cc.enabled = false; jj.transform.position = volta; cc.enabled = true; Physics.SyncTransforms();
      return $"{a[1]}: {pts.Count} pontos de vitrine x 3 velocidades x 3 ângulos = {testes} empurrões, atravessou {passou}; raio={cc.radius:F2} altura={cc.height:F2}; " + sb;
    }
    if (a[0] == "paineis") { // paineis PREDIO : retângulos contínuos de vidro (para os colisores), gravados em paineis_PREDIO.txt
      var lst = new List<(Vector3 n, float d, float u0, float u1, float y0, float y1)>();
      foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!Cam(mr.transform).Contains(a[1] + "/Terreo")) continue; var m = mr.GetComponent<MeshFilter>().sharedMesh; var V = m.vertices; var M = mr.transform.localToWorldMatrix;
        for (int s2 = 0; s2 < m.subMeshCount && s2 < mr.sharedMaterials.Length; s2++) { if (!mr.sharedMaterials[s2] || !mr.sharedMaterials[s2].name.StartsWith("Vidro_vitrine")) continue; var T = m.GetTriangles(s2);
          for (int i = 0; i + 2 < T.Length; i += 3) { var p0 = M.MultiplyPoint3x4(V[T[i]]); var p1 = M.MultiplyPoint3x4(V[T[i + 1]]); var p2 = M.MultiplyPoint3x4(V[T[i + 2]]); var nn = Vector3.Cross(p1 - p0, p2 - p0); if (nn.magnitude < 1e-4f) continue; nn.Normalize(); if (Mathf.Abs(nn.y) > 0.3f) continue;
            nn = new Vector3(Mathf.Round(nn.x * 1000) / 1000, 0, Mathf.Round(nn.z * 1000) / 1000).normalized; var u = new Vector3(-nn.z, 0, nn.x);
            float a0 = Mathf.Min(Vector3.Dot(u, p0), Mathf.Min(Vector3.Dot(u, p1), Vector3.Dot(u, p2))), a1 = Mathf.Max(Vector3.Dot(u, p0), Mathf.Max(Vector3.Dot(u, p1), Vector3.Dot(u, p2)));
            lst.Add((nn, Vector3.Dot(nn, p0), a0, a1, Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y)), Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y)))); } } }
      // junta retângulos do mesmo plano que se tocam (folga 5 cm)
      bool mudou = true; while (mudou) { mudou = false;
        for (int i = 0; i < lst.Count && !mudou; i++) for (int k = i + 1; k < lst.Count && !mudou; k++) { var A = lst[i]; var B = lst[k];
          if (Vector3.Dot(A.n, B.n) < 0.999f || Mathf.Abs(A.d - B.d) > 0.01f) continue;
          if (A.u0 > B.u1 + 0.05f || B.u0 > A.u1 + 0.05f || A.y0 > B.y1 + 0.05f || B.y0 > A.y1 + 0.05f) continue;
          lst[i] = (A.n, A.d, Mathf.Min(A.u0, B.u0), Mathf.Max(A.u1, B.u1), Mathf.Min(A.y0, B.y0), Mathf.Max(A.y1, B.y1)); lst.RemoveAt(k); mudou = true; } }
      var sb = new System.Text.StringBuilder(); var ci = CultureInfo.InvariantCulture;
      foreach (var r in lst) { var u = new Vector3(-r.n.z, 0, r.n.x); var c = r.n * r.d + u * ((r.u0 + r.u1) / 2); c.y = (r.y0 + r.y1) / 2;
        sb.Append(string.Format(ci, "new Painel(\"{0}\", {1:F3}f, {2:F3}f, {3:F3}f, {4:F4}f, {5:F4}f, {6:F3}f, {7:F3}f),\n", a[1], c.x, c.y, c.z, r.n.x, r.n.z, r.u1 - r.u0, r.y1 - r.y0)); }
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-19/t18_vidros_predios/paineis_" + a[1] + ".txt", sb.ToString());
      return a[1] + ": " + lst.Count + " painéis"; }
    if (a[0] == "entra") { // entra LOJA : leva o jogador 2,5 m na frente da porta (centro da frente da loja) e anda para dentro 4 m; mede onde parou
      Transform lj = null; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var t = r.transform; while (t && t.name != a[1]) t = t.parent; if (t) { lj = t; break; } }
      if (!lj) return "sem " + a[1];
      var bl = new Bounds(); bool tl = false; foreach (var rr in lj.GetComponentsInChildren<Renderer>()) { if (tl) bl.Encapsulate(rr.bounds); else { bl = rr.bounds; tl = true; } }
      var jj = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jj.cc;
      float xf = bl.max.x; var ini = new Vector3(xf + 2.5f, 0, bl.center.z); ini.y = Physics.Raycast(ini + Vector3.up * 3, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y + 0.08f : 0.2f;
      if (a.Length > 2 && a[2] == "por") { cc.enabled = false; jj.transform.position = ini; cc.enabled = true; Physics.SyncTransforms(); return "jogador na porta " + ini; }
      var antes = jj.transform.position; for (int k = 0; k < 120; k++) cc.Move(Vector3.left * 2.0f / 60f + Vector3.down * 0.02f);
      var fim = jj.transform.position; return $"{a[1]}: frente x={xf:F2}, saiu de x={antes.x:F2} e parou em x={fim.x:F2} (z={fim.z:F2}); andou {antes.x - fim.x:F2} m; {(fim.x < xf - 1.0f ? "ENTROU" : "BARRADO")}";
    }
    if (a[0] == "t18on") { int k = 0; foreach (var b in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (b.transform.parent && b.transform.parent.name == "T18_colisor_vitrine") { b.enabled = a[1] == "1"; k++; } Physics.SyncTransforms(); return k + " caixas T18 enabled=" + (a[1] == "1"); }
    if (a[0] == "t18col") { var bcs = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(b => b.transform.parent && b.transform.parent.name == "T18_colisor_vitrine").ToList();
      var cenas = string.Join(",", Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name).Where(n => n.StartsWith("Perto_7") || n.StartsWith("Perto_6_5") || n == "ReeloCity"));
      return $"caixas T18: {bcs.Count} em {string.Join(",", bcs.Select(b => b.transform.parent.parent.name).Distinct())}; cenas: {cenas}"; }
    if (a[0] == "esconder") { int k = 0; bool off = a[2] == "1"; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (Cam(r.transform).Contains(a[1])) { r.forceRenderingOff = off; k++; } return $"{k} renderizadores forceRenderingOff={off}"; }
    if (a[0] == "trilha") { // trilha x0 y0 z0 x1 y1 z1 S  ax ay az  N NOME  cx0 cy0 cz0 cx1 cy1 cz1 (caixa do vidro no mundo)
      var p0 = new Vector3(F(1), F(2), F(3)); var p1 = new Vector3(F(4), F(5), F(6)); float S = F(7); var alvo = new Vector3(F(8), F(9), F(10)); int N = int.Parse(a[11]); string nome = a[12];
      var b0 = new Vector3(F(13), F(14), F(15)); var b1 = new Vector3(F(16), F(17), F(18));
      float t0 = Time.unscaledTime; int[] k = { 0 }; var log = new System.Text.StringBuilder(); string arqLog = PASTA + "t18_" + nome + "_retangulos.txt";
      Callback((ctx, cam) => { if (cam != Camera.main) return; float u = Mathf.Clamp01((Time.unscaledTime - t0) / S);
        var p = Vector3.Lerp(p0, p1, u); cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(alvo - p));
        if (k[0] < N) { float xm = 1e9f, xM = -1e9f, ym = 1e9f, yM = -1e9f;
          for (int q = 0; q < 8; q++) { var w = new Vector3((q & 1) == 0 ? b0.x : b1.x, (q & 2) == 0 ? b0.y : b1.y, (q & 4) == 0 ? b0.z : b1.z); var sp = cam.WorldToScreenPoint(w); xm = Mathf.Min(xm, sp.x); xM = Mathf.Max(xM, sp.x); ym = Mathf.Min(ym, sp.y); yM = Mathf.Max(yM, sp.y); }
          ScreenCapture.CaptureScreenshot(PASTA + "t18_" + nome + "_" + k[0].ToString("000") + ".png");
          log.Append($"{k[0]} {xm:F0} {xM:F0} {cam.pixelHeight - yM:F0} {cam.pixelHeight - ym:F0} {cam.pixelWidth} {cam.pixelHeight} dist={Vector3.Distance(p, alvo):F1}\n"); k[0]++;
          if (k[0] == N) System.IO.File.WriteAllText(arqLog, log.ToString()); } });
      return "trilha " + nome; }
    if (a[0] == "rajada") {
      int n = int.Parse(a[2]); string nome = a[1]; int[] i = { 0 };
      UnityEngine.Events.UnityAction cb = null; cb = () => { if (i[0] >= n) { Application.onBeforeRender -= cb; return; } ScreenCapture.CaptureScreenshot(PASTA + "t18_" + nome + "_" + i[0].ToString("000") + ".png"); i[0]++; };
      Application.onBeforeRender += cb; return "rajada " + nome + " x" + n;
    }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    if (a[0] == "ir") {
      var r = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(j, new object[] { new Vector3(F(1), float.NaN, F(2)) });
      return "jogador em " + r;
    }
    if (a[0] == "set") { var pos = new Vector3(F(1), F(2), F(3)); var rot = Quaternion.LookRotation(new Vector3(F(4), F(5), F(6)) - pos); float fov = a.Length > 7 ? F(7) : -1f; Callback((ctx, cam) => { if (cam == Camera.main) { cam.transform.SetPositionAndRotation(pos, rot); if (fov > 0) cam.fieldOfView = fov; } }); return "vista fixa " + pos; }
    if (a[0] == "vista" || a[0] == "anda") {
      string nome = a[0] == "vista" ? a[3] : a[4];
      if (!Vitrine(nome, out var c, out var n)) return "sem " + nome;
      var nh = new Vector3(n.x, 0, n.z).normalized; var lado = Vector3.Cross(Vector3.up, nh);
      if (a[0] == "vista") {
        var p = c + nh * F(1) + lado * F(2); p.y = Chao(p) + 1.7f; var rot = Quaternion.LookRotation(c - p);
        Callback((ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(p, rot); });
        return $"vista a {F(1)} m de {nome}: cam={p} alvo={c}";
      }
      float d0 = F(1), d1 = F(2), S = F(3); float t0 = Time.unscaledTime; float y0 = Chao(c + nh * d0) + 1.7f;
      Callback((ctx, cam) => { if (cam != Camera.main) return; float u = Mathf.Clamp01((Time.unscaledTime - t0) / S);
        var p = c + nh * Mathf.Lerp(d0, d1, u) + lado * 6f; p.y = y0; cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(c - p)); });
      return $"andando de {d0} a {d1} m em {S}s";
    }
    return "comando?";
  }
}
