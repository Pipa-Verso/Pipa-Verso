// 24/11/2026 (P03): fotos de perto e como o jogador vê, um objeto de cada TIPO consertado (e os 3 bancos das fotos do Eduardo),
// com o jogador AO LADO (não na frente do objeto), diálogo fechado e sem o cartão "Clique para jogar".
// Lista: @LISTA@ = nome@Perto_x_y|...  Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/tipos/
using UnityEngine; using System.Collections; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/tipos/";
  const string LISTA = "@LISTA@";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "fotos por tipo iniciadas";
  }
  static void Limpar(PipaVerse.Jogo jogo) {
    try { typeof(PipaVerse.Jogo).GetField("everLocked", F).SetValue(jogo, true); } catch { }
    try { var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(jogo) as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); } catch { }
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo) as PipaVerse.CameraRig;
    var rel = new System.Text.StringBuilder();
    foreach (var it in LISTA.Split('|')) {
      var a = it.Split('@'); string nome = a[0], cela = a[1];
      var p = cela.Split('_'); float x = int.Parse(p[1]) * 50f + 25f, z = int.Parse(p[2]) * 50f + 25f;
      float y0 = Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var h0, 300f, ~0, QueryTriggerInteraction.Ignore) ? h0.point.y : 2f;
      GameObject o = null;
      for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount && o == null; s++) {
        var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s); if (sc.name != cela || !sc.isLoaded) continue;
        foreach (var r in sc.GetRootGameObjects()) { var t = r.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == nome); if (t != null) { o = t.gameObject; break; } } }
      // retomada: as duas fotos deste objeto já estão no disco -> pula
      if (System.IO.File.Exists(P + $"{nome}_perto.png") && System.IO.File.Exists(P + $"{nome}_jogador.png")) { rel.AppendLine($"{nome}: já feito (retomada)"); System.IO.File.AppendAllText(P + "tipos.txt", $"{nome}: já feito (retomada)" + "\n"); continue; }
      if (o == null) { j.Teleportar(new Vector3(x, y0 + 1.2f, z));
        // espera a célula certa chegar e a Vila (células x < 5) sair da memória (o Play nasce na Vila), no máximo 45 s
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 45f) {
          bool celOk = false, vila = false;
          for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
            if (sc.name == cela && sc.isLoaded) celOk = true;
            if (sc.name.StartsWith("Perto_")) { var q = sc.name.Split('_'); if (int.TryParse(q[1], out int qx) && qx < 5) vila = true; } }
          if (celOk && !vila && Time.realtimeSinceStartup - t0 > 6f) break;
          yield return new WaitForSeconds(1f);
        }
        for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount && o == null; s++) {
          var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s); if (sc.name != cela || !sc.isLoaded) continue;
          foreach (var r in sc.GetRootGameObjects()) { var t = r.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == nome); if (t != null) { o = t.gameObject; break; } } } }
      if (o == null) { rel.AppendLine($"{nome} ({cela}): NÃO ACHADO"); continue; }
      var rd = o.GetComponentInChildren<Renderer>(); var alvo = rd != null ? rd.bounds.center : o.transform.position + Vector3.up * 0.5f;
      float alto = rd != null ? rd.bounds.size.y : 1f;
      var fr = new Vector3(o.transform.forward.x, 0, o.transform.forward.z); if (fr.sqrMagnitude < 0.01f) fr = Vector3.forward; fr.Normalize();
      var lado = Vector3.Cross(Vector3.up, fr).normalized;
      foreach (var (nomeFoto, dist, desl, alt) in new[] { ("perto", 2.6f + alto * 0.4f, 1.6f, 0.30f), ("jogador", 6f + alto * 0.6f, 2.2f, 0.10f) }) {
        var pos = new Vector3(alvo.x, 0, alvo.z) + fr * dist + lado * desl;
        float y = Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out var h, 12f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : o.transform.position.y;
        j.Teleportar(new Vector3(pos.x, y + 0.3f, pos.z)); yield return new WaitForSeconds(2.5f);
        Limpar(jogo);
        // a câmera fica atrás do jogador, deslocada para o lado oposto do objeto: o jogador não tapa o objeto
        var olho = alvo - lado * 1.2f; var d = olho - j.transform.position;
        rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = alt; rig.distancia = nomeFoto == "perto" ? 2.2f : 5.5f;
        yield return new WaitForSeconds(1.2f); Limpar(jogo); yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + $"{nome}_{nomeFoto}.png", tex.EncodeToPNG()); Object.Destroy(tex);
      }
      var cols = string.Join(",", o.GetComponents<Collider>().Where(c => c.enabled && !c.isTrigger).Select(c => c.GetType().Name));
      rel.AppendLine($"{nome} ({cela}) pos={o.transform.position} colisores próprios=[{cols}]");
      System.IO.File.AppendAllText(P + "tipos.txt", $"{nome} ({cela}) pos={o.transform.position} colisores próprios=[{cols}] {System.DateTime.Now:HH:mm:ss}" + "\n");
    }
    System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
