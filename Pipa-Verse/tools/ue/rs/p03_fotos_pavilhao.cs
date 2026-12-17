// 25/11/2026 (P03, linha P03_PAVILHAO): fotos no PLAY do pavilhão depois do conserto das 398 paredes fantasmas (Preenchimento_frestas,
// submalha 21 Pavilhao_laje, triângulos com desnível > 0,3 m). De PERTO (3 m), FRENTE e LADO, em 1ª pessoa, diálogo/cartão fechados.
// Para cada ponto (@PONTOS@ = ("c19_6", 19, 6, new Vector3(...)), ...):
//   1. espera a célula Perto_cx_cz carregar e a Vila sair (até 150 s) — senão ABORTA o ponto com o motivo;
//   2. MEDE no Play a malha que foi carregada: nos pisos de frestas da célula (MeshFilter com 38 submalhas), quantos triângulos altos
//      ainda há na submalha 21. Se > 0, o Play carregou a malha antiga: anota "MALHA ANTIGA" (a foto não prova o conserto);
//   3. frente (do prédio mais perto para o ponto, a parede ficava entre o jogador e a fachada) e lado (perpendicular): jogador a 3 m,
//      mira o ponto; confere viewport 0,1–0,9 e que o raio do olho não bate em nada antes do ponto (nada na frente). Senão anda 0,8/1,6 m;
//   4. grava foto e linha em pavilhao.txt NA HORA (retomada: ponto com "OK" e as 2 fotos é pulado).
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/pavilhao/<ponto>_{frente,lado}.png + pavilhao.txt + pronto.txt
using UnityEngine; using System.Collections; using System.Reflection; using System.Linq; using UnityEngine.SceneManagement;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/pavilhao/";
  static readonly (string n, int cx, int cz, Vector3 p)[] PONTOS = { @PONTOS@ };
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "fotos do pavilhão iniciadas";
  }
  static void Grava(string s) => System.IO.File.AppendAllText(P + "pavilhao.txt", $"{System.DateTime.Now:dd/MM HH:mm:ss} {s}" + "\n");
  static void Limpar(PipaVerse.Jogo jogo) {
    try { typeof(PipaVerse.Jogo).GetField("everLocked", F).SetValue(jogo, true); } catch { }
    try { var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(jogo) as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); } catch { }
  }
  static Scene Cela(string n) { for (int s = 0; s < SceneManager.sceneCount; s++) { var sc = SceneManager.GetSceneAt(s); if (sc.name == n && sc.isLoaded) return sc; } return default; }
  static bool VilaCarregada() {
    for (int s = 0; s < SceneManager.sceneCount; s++) { var n = SceneManager.GetSceneAt(s).name;
      if (n.StartsWith("Perto_")) { var q = n.Split('_'); if (q.Length > 2 && int.TryParse(q[1], out int x) && x < 5) return true; } }
    return false;
  }
  // triângulos altos (> 0,3 m) da submalha 21 nos pisos de frestas da célula; -1 = não deu para ler
  static int AltosNaCelula(Scene sc, out int pisos) {
    int n = 0; pisos = 0;
    foreach (var r in sc.GetRootGameObjects()) foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true)) {
      var m = mf.sharedMesh; if (m == null || m.subMeshCount != 38) continue; pisos++;
      try { var v = m.vertices; var t = m.GetTriangles(21);
        for (int k = 0; k < t.Length; k += 3) { float a = v[t[k]].y, b = v[t[k + 1]].y, c = v[t[k + 2]].y; if (Mathf.Max(a, b, c) - Mathf.Min(a, b, c) > 0.3f) n++; } }
      catch { return -1; }
    }
    return n;
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo) as PipaVerse.CameraRig;
    var feito = System.IO.File.Exists(P + "pavilhao.txt") ? System.IO.File.ReadAllText(P + "pavilhao.txt") : "";
    bool fp0 = rig.primeiraPessoa;
    // 25/11 11:44: as 2 fotos do Banco_025 saíram por cima da tela "Carregando Reelo City": espera a tela sumir (até 150 s)
    { var tc = jogo.GetComponent("TelaCarregando"); var pa = tc != null ? tc.GetType().GetProperty("Aberta") : null; float tw = Time.realtimeSinceStartup;
      while (pa != null && (bool)pa.GetValue(tc) && Time.realtimeSinceStartup - tw < 150f) yield return new WaitForSeconds(1f);
      if (pa != null && (bool)pa.GetValue(tc)) { Grava("ABORTADO: a tela de carregamento não sumiu em 150 s"); System.IO.File.WriteAllText(P + "pronto.txt", "ok"); yield break; }
      yield return new WaitForSeconds(2f); }
    foreach (var pt in PONTOS) {
      if (feito.Contains($" {pt.n} OK") && System.IO.File.Exists(P + $"{pt.n}_frente.png") && System.IO.File.Exists(P + $"{pt.n}_lado.png")) { Grava($"{pt.n}: já feito (retomada)"); continue; }
      string cela = $"Perto_{pt.cx}_{pt.cz}";
      if (!Cela(cela).IsValid()) {
        j.Teleportar(pt.p + Vector3.up * 1.5f + Vector3.forward * 4f);
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 150f) { if (Cela(cela).IsValid() && Time.realtimeSinceStartup - t0 > 8f) break;
          // sem chão carregado o jogador cai e o jogo o devolve à Vila: fica re-posto no ponto até a célula chegar
          if (!Cela(cela).IsValid()) j.Teleportar(pt.p + Vector3.up * 1.5f + Vector3.forward * 4f);
          yield return new WaitForSeconds(1f); }
      }
      var sc = Cela(cela);
      if (!sc.IsValid()) { Grava($"{pt.n} ABORTADO: a célula {cela} não carregou em 150 s"); continue; }
      int altos = AltosNaCelula(sc, out int pisos);
      string med = altos < 0 ? "malha não legível no Play" : altos == 0 ? $"0 triângulos altos na sub 21 ({pisos} pisos de frestas na célula): malha CONSERTADA carregada" : $"MALHA ANTIGA: {altos} triângulos altos na sub 21 ({pisos} pisos)";
      if (pisos == 0) med = "nenhum piso de frestas na célula (nada a medir)";
      // frente: do prédio mais perto para o ponto
      var dir = Vector3.forward;
      var rs = sc.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>()).Where(r => r.name.StartsWith("Predio") || r.name.StartsWith("LP_")).ToArray();
      if (rs.Length > 0) { var mp = rs.OrderBy(r => (r.bounds.ClosestPoint(pt.p) - pt.p).sqrMagnitude).First(); var d0 = pt.p - mp.bounds.center; d0.y = 0; if (d0.sqrMagnitude > 0.01f) dir = d0.normalized; }
      var la = Vector3.Cross(Vector3.up, dir).normalized;
      bool tudoOk = altos == 0 && pisos > 0; string notas = "";
      rig.primeiraPessoa = true;
      foreach (var (vista, dv) in new[] { ("frente", dir), ("lado", la) }) {
        string res = ""; bool ok = false;
        foreach (float desl in new[] { 0f, 0.8f, -0.8f, 1.6f, -1.6f }) {
          var lat = Vector3.Cross(Vector3.up, dv).normalized;
          var pos = new Vector3(pt.p.x, 0, pt.p.z) + dv * 3f + lat * desl;
          float yy = Physics.Raycast(pos + Vector3.up * 4f, Vector3.down, out var hh, 10f, ~0, QueryTriggerInteraction.Ignore) ? hh.point.y : pt.p.y;
          j.Teleportar(new Vector3(pos.x, yy + 0.05f, pos.z)); yield return new WaitForSeconds(1.2f);
          Limpar(jogo);
          var olho = j.transform.position + Vector3.up * 1.62f; var d = pt.p - olho;
          rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude);
          yield return new WaitForSeconds(0.8f); Limpar(jogo); yield return new WaitForEndOfFrame();
          var cam = Camera.main; var vp = cam.WorldToViewportPoint(pt.p);
          bool noQuadro = vp.z > 0 && vp.x > 0.1f && vp.x < 0.9f && vp.y > 0.1f && vp.y < 0.9f;
          bool bateu = Physics.Raycast(cam.transform.position, (pt.p - cam.transform.position).normalized, out var hr, 12f, ~0, QueryTriggerInteraction.Ignore);
          float dp = Vector3.Distance(cam.transform.position, pt.p);
          // nada na frente: o raio não bate em nada antes de chegar ao ponto (folga de 0,3 m) ou bate a ≤ 0,6 m dele
          bool limpo = !bateu || hr.distance >= dp - 0.3f || Vector3.Distance(hr.point, pt.p) <= 0.6f;
          res = $"no quadro={noQuadro} (vp {vp.x:0.00};{vp.y:0.00}) 1º no raio={(bateu ? hr.collider.name + $" a {hr.distance:0.00} m" : "nada")}, ponto a {dp:0.00} m, deslocamento={desl:0.0} m";
          if (noQuadro && limpo) { ok = true; break; }
        }
        var tex = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + $"{pt.n}_{vista}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        notas += $" | {vista}: {(ok ? "vista limpa" : "ALVO TAPADO/FORA")} {res}"; tudoOk &= ok;
      }
      rig.primeiraPessoa = fp0;
      Grava($"{pt.n} {(tudoOk ? "OK" : "COM AVISO")} ({cela}) {med}{notas}");
    }
    rig.primeiraPessoa = fp0;
    System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
