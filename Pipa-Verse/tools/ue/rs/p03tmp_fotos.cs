// 25/11/2026 (P03, fechamento do pedido 3): fotos no PLAY de bancos consertados, de PERTO (3 m), FRENTE e LADO, em primeira pessoa
// (a câmera é o olho do jogador: o corpo dele não tapa o banco), com o diálogo fechado e sem o cartão "Clique para jogar".
// Para cada banco (Banco_025@Perto_13_1 = nome@Perto_x_y|...):
//   1. espera a célula carregar e a Vila sair da memória (até 150 s) — senão ABORTA o banco com o motivo;
//   2. confere o banco: colisor próprio sólido ligado, "_colisor" do núcleo desligado (o conserto) — anota;
//   3. para frente e lado: põe o jogador a 3 m, mira o centro do banco; confere que o alvo está NO QUADRO (viewport 0,1–0,9) e que um
//      raio do olho ao centro do banco acerta PRIMEIRO o próprio banco (nada na frente: lixeira, poste, árvore). Se não, desloca 0,8 m
//      para os lados e tenta de novo (até 4 vezes); sem vista limpa, grava a foto e anota "ALVO TAPADO por X";
//   4. grava a foto e uma linha em fotos_banco.txt NA HORA (retomada: banco com as 2 fotos e linha "OK" já gravadas é pulado).
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/fechamento/<nome>_{frente,lado}.png + fotos_banco.txt + pronto.txt
using UnityEngine; using System.Collections; using System.Reflection; using System.Linq; using UnityEngine.SceneManagement;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/fechamento/";
  const string LISTA = "Banco_025@Perto_13_1";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "fotos de fechamento iniciadas";
  }
  static void Grava(string s) => System.IO.File.AppendAllText(P + "fotos_banco.txt", $"{System.DateTime.Now:dd/MM HH:mm:ss} {s}" + "\n");
  static void Limpar(PipaVerse.Jogo jogo) {
    try { typeof(PipaVerse.Jogo).GetField("everLocked", F).SetValue(jogo, true); } catch { }
    try { var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(jogo) as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar(); } catch { }
  }
  static GameObject Achar(string cela, string nome) {
    for (int s = 0; s < SceneManager.sceneCount; s++) { var sc = SceneManager.GetSceneAt(s); if (sc.name != cela || !sc.isLoaded) continue;
      foreach (var r in sc.GetRootGameObjects()) { var t = r.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == nome); if (t != null) return t.gameObject; } }
    return null;
  }
  static bool VilaCarregada() {
    for (int s = 0; s < SceneManager.sceneCount; s++) { var n = SceneManager.GetSceneAt(s).name;
      if (n.StartsWith("Perto_")) { var q = n.Split('_'); if (q.Length > 2 && int.TryParse(q[1], out int x) && x < 5) return true; } }
    return false;
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo) as PipaVerse.CameraRig;
    var feito = System.IO.File.Exists(P + "fotos_banco.txt") ? System.IO.File.ReadAllText(P + "fotos_banco.txt") : "";
    bool fp0 = rig.primeiraPessoa;
    // 25/11 11:44: as 2 fotos do Banco_025 saíram por cima da tela "Carregando Reelo City": espera a tela sumir (até 150 s)
    { var tc = jogo.GetComponent("TelaCarregando"); var pa = tc != null ? tc.GetType().GetProperty("Aberta") : null; float tw = Time.realtimeSinceStartup;
      while (pa != null && (bool)pa.GetValue(tc) && Time.realtimeSinceStartup - tw < 150f) yield return new WaitForSeconds(1f);
      if (pa != null && (bool)pa.GetValue(tc)) { Grava("ABORTADO: a tela de carregamento não sumiu em 150 s"); System.IO.File.WriteAllText(P + "pronto.txt", "ok"); yield break; }
      yield return new WaitForSeconds(2f); }
    foreach (var it in LISTA.Split('|')) {
      var a = it.Split('@'); string nome = a[0], cela = a[1];
      if (feito.Contains($" {nome} OK") && System.IO.File.Exists(P + $"{nome}_frente.png") && System.IO.File.Exists(P + $"{nome}_lado.png")) { Grava($"{nome}: já feito (retomada)"); continue; }
      var p = cela.Split('_'); float x = int.Parse(p[1]) * 50f + 25f, z = int.Parse(p[2]) * 50f + 25f;
      float y0 = Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var h0, 300f, ~0, QueryTriggerInteraction.Ignore) ? h0.point.y : 2f;
      var o = Achar(cela, nome);
      if (o == null) {
        j.Teleportar(new Vector3(x, y0 + 1.2f, z));
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 150f) { o = Achar(cela, nome); if (o != null && Time.realtimeSinceStartup - t0 > 8f) break;
          // sem chão carregado o jogador cai e o jogo o devolve à Vila (foi o que abortou o Banco_027 em 25/11 11:03): re-põe no ponto
          if (o == null) j.Teleportar(new Vector3(x, Mathf.Max(y0, 1f) + 1.2f, z));
          yield return new WaitForSeconds(1f); }
      }
      if (o == null) { Grava($"{nome} ABORTADO: a célula {cela} não carregou em 150 s"); continue; }
      if (VilaCarregada()) Grava($"{nome}: aviso — ainda há célula da Vila carregada depois de 150 s");
      // conferência do conserto
      var cols = o.GetComponents<Collider>().Where(c => c.enabled && !c.isTrigger).ToArray();
      var fant = Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                 .Where(m => m.name == nome + "_colisor").OrderBy(m => (m.transform.position - o.transform.position).sqrMagnitude).FirstOrDefault();
      bool fantLig = fant != null && fant.GetComponents<Collider>().Any(c => c.enabled);
      bool tudoOk0 = true; string conf = $"colisor próprio=[{string.Join(",", cols.Select(c => c.GetType().Name))}] núcleo={(fant == null ? "sem _colisor" : fantLig ? "LIGADO (duplicado!)" : "desligado")}";
      var rd = o.GetComponent<Renderer>() ?? o.GetComponentInChildren<Renderer>(); var ce = rd.bounds.center;
      var mfb = o.GetComponent<MeshFilter>() ?? o.GetComponentInChildren<MeshFilter>(); var lb = mfb != null && mfb.sharedMesh != null ? mfb.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
      var eixoComprido = (lb.extents.x >= lb.extents.z ? mfb.transform.right : mfb.transform.forward);   // comprimento do banco
      var fr = Vector3.Cross(Vector3.up, new Vector3(eixoComprido.x, 0, eixoComprido.z).normalized).normalized; if (fr.sqrMagnitude < 0.01f) fr = Vector3.forward;
      // LOD médio: a cópia "_medio" (cena Medio_*) tem que estar com forceRenderingOff enquanto a célula Perto está carregada
      var med = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name == nome + "_medio").ToArray();
      string lod = med.Length == 0 ? "sem _medio" : string.Join(",", med.Select(r => r.enabled && !r.forceRenderingOff ? "_medio VISÍVEL (BANCO EM DOBRO!)" : "_medio desligado (forceRenderingOff)"));
      conf += " lod=" + lod; if (lod.Contains("DOBRO")) tudoOk0 = false;
      var la = Vector3.Cross(Vector3.up, fr).normalized;
      bool tudoOk = tudoOk0 && cols.Length > 0 && !fantLig; string notas = "";
      rig.primeiraPessoa = true;
      var rb = o.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x1, x2) => { x1.Encapsulate(x2); return x1; });
      // obstáculos MEDIDOS na malha: os renderers a ≤ 8 m sem colisor (copas, folhas, arbustos) ganham um MeshCollider TEMPORÁRIO só de medida,
      // numa camada própria (Ignore Raycast não serve: usamos a 31), apagado no fim deste banco. Nada é gravado; o jogo não usa a camada 31.
      // (O teste anterior pela caixa da árvore não servia: o Banco_025 fica DENTRO da caixa da Arvore_191, toda vista dava "tapado".)
      var temp = new System.Collections.Generic.List<GameObject>();
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        if (!r.enabled || r.forceRenderingOff || r.transform.IsChildOf(o.transform) || r.name.StartsWith(nome)) continue;
        var b = r.bounds; if (b.SqrDistance(ce) > 64f || b.size.y < 0.25f || b.size.x > 30f || b.size.z > 30f) continue;
        if (r.GetComponent<Collider>() != null) continue;
        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
        var g = new GameObject("p03_medida_" + r.name) { layer = 31 }; g.transform.SetParent(r.transform, false);
        try { g.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; } catch { }
        temp.Add(g);
      }
      Physics.SyncTransforms();
      // amostras do banco: centro + 8 cantos a 80 %
      var amostras = new System.Collections.Generic.List<Vector3> { rb.center };
      for (int a1 = -1; a1 <= 1; a1 += 2) for (int a2 = -1; a2 <= 1; a2 += 2) for (int a3 = -1; a3 <= 1; a3 += 2)
        amostras.Add(rb.center + Vector3.Scale(rb.extents * 0.8f, new Vector3(a1, a2, a3)));
      System.Func<Vector3, (int n, string quem)> Tapado = olho => { int n = 0; string quem = "";
        foreach (var am in amostras) { var d = am - olho; float dist = d.magnitude; var ray = new Ray(olho, d / dist);
          // ida e volta: a folha é um cartão de face única; o raio de volta (do banco para o olho) pega a face que o de ida não vê
          bool bl = false;
          if (Physics.Raycast(ray, out var h1, dist - 0.05f, ~0, QueryTriggerInteraction.Ignore) && !h1.collider.transform.IsChildOf(o.transform) && !h1.collider.name.StartsWith(nome)
              && !(h1.collider.transform.parent != null && h1.collider.transform.parent.IsChildOf(o.transform))) { bl = true; quem = h1.collider.name.Replace("p03_medida_", ""); }
          if (!bl && Physics.Raycast(new Ray(am, -d / dist), out var h2, dist - 0.15f, 1 << 31, QueryTriggerInteraction.Ignore)) { bl = true; quem = h2.collider.name.Replace("p03_medida_", ""); }
          if (bl) n++; }
        return (n, quem); };
      foreach (var (vista, dirs) in new[] { ("frente", new[] { fr, -fr }), ("lado", new[] { la, -la }) }) {
        Vector3 melhor = Vector3.zero, olhoM = Vector3.zero; int nM = 99; string quemM = ""; float yM = 0;
        foreach (var dv in dirs) foreach (float dist in new[] { 3f, 3.5f, 2.5f, 4f, 4.5f }) foreach (float desl in new[] { 0f, 0.8f, -0.8f, 1.6f, -1.6f }) {
          var lat = Vector3.Cross(Vector3.up, dv).normalized;
          var pos = new Vector3(ce.x, 0, ce.z) + dv * dist + lat * desl;
          if (!Physics.Raycast(pos + Vector3.up * 4f, Vector3.down, out var hh, 10f, ~0, QueryTriggerInteraction.Ignore)) continue;
          if (hh.point.y > rb.min.y + 0.5f || hh.point.y < rb.min.y - 0.6f) continue;   // em cima de muro/canteiro ou num buraco
          var olho = hh.point + Vector3.up * 1.62f; var (n, quem) = Tapado(olho);
          if (n < nM) { nM = n; quemM = quem; melhor = hh.point; olhoM = olho; }
          if (n == 0) break; }
        if (nM == 99) { notas += $" | {vista}: SEM LUGAR para o jogador a 2,5–3,5 m"; tudoOk = false; continue; }
        j.Teleportar(melhor + Vector3.up * 0.05f); yield return new WaitForSeconds(1.2f); Limpar(jogo);
        var dd = ce - (j.transform.position + Vector3.up * 1.62f);
        rig.yaw = Mathf.Atan2(dd.x, -dd.z); rig.pitch = Mathf.Atan2(dd.y, new Vector2(dd.x, dd.z).magnitude);
        yield return new WaitForSeconds(0.8f); Limpar(jogo); yield return new WaitForEndOfFrame();
        var cam = Camera.main; var vp = cam.WorldToViewportPoint(ce);
        bool noQuadro = vp.z > 0 && vp.x > 0.1f && vp.x < 0.9f && vp.y > 0.1f && vp.y < 0.9f;
        var (nR, quemR) = Tapado(cam.transform.position);
        var tex = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + $"{nome}_{vista}.png", tex.EncodeToPNG()); Object.Destroy(tex);
        float area = 0; { var mn = new Vector2(9, 9); var mx = new Vector2(-9, -9);
          foreach (var am in amostras) { var v = cam.WorldToViewportPoint(am); if (v.z <= 0) continue; mn = Vector2.Min(mn, v); mx = Vector2.Max(mx, v); }
          area = Mathf.Max(0, Mathf.Min(mx.x, 1) - Mathf.Max(mn.x, 0)) * Mathf.Max(0, Mathf.Min(mx.y, 1) - Mathf.Max(mn.y, 0)); }
        bool ok = noQuadro && nR == 0 && area >= 0.03f;
        notas += $" | {vista}: {(ok ? "vista limpa" : "COM AVISO")} no quadro={noQuadro} (vp {vp.x:0.00};{vp.y:0.00}) raios tapados={nR}/9{(nR > 0 ? " por " + quemR : "")} área={area * 100:0}% do quadro dist={Vector3.Distance(cam.transform.position, ce):0.0} m";
        tudoOk &= ok;
      }
      foreach (var g in temp) if (g != null) Object.Destroy(g);
      rig.primeiraPessoa = fp0;
      Grava($"{nome} {(tudoOk ? "OK" : "COM AVISO")} ({cela}) {conf}{notas}");
    }
    rig.primeiraPessoa = fp0;
    System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
