// 23/11/2026 (P03, conferência dos 174): passa por TODAS as células com objeto de rua cujo colisor ficou no núcleo
// ("<nome>_colisor") e confere objeto a objeto, pelo nome:
//   PROPRIO  = o objeto tem colisor sólido próprio e o "_colisor" do núcleo está desligado (o conserto);
//   NUCLEO   = o objeto não ganhou física (ficha sem "tomba"): sem colisor próprio, o do núcleo ligado — 1 sólido só, como antes;
//   DUPLICADO= os dois ligados (o defeito); SEM = nenhum colisor; NAO_ACHADO = a célula carregou e o objeto não estava lá.
// Uma foto de perto por objeto, como o jogador vê (câmera do jogo atrás do jogador). Lista: Poste_rua_008.001@Perto_17_4|Poste_rua_009.001@Perto_17_4|Poste_rua_019.001@Perto_17_9|Poste_rua_018.001@Perto_17_9|Poste_rua_027@Perto_18_-1|Poste_rua_054@Perto_18_-1|Poste_rua_026@Perto_18_-1|Poste_rua_055@Perto_18_0|Poste_rua_056@Perto_18_0|Poste_rua_028@Perto_18_0|Poste_rua_057@Perto_18_1|Poste_rua_029@Perto_18_1 (nome@Perto_x_y|...).
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/todos/ (todos.txt, todos.tsv, fotos, pronto.txt)
using UnityEngine; using System.Collections; using System.Text; using System.Collections.Generic; using System.Linq; using System.Reflection;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/todos/";
  const string LISTA = "Poste_rua_008.001@Perto_17_4|Poste_rua_009.001@Perto_17_4|Poste_rua_019.001@Perto_17_9|Poste_rua_018.001@Perto_17_9|Poste_rua_027@Perto_18_-1|Poste_rua_054@Perto_18_-1|Poste_rua_026@Perto_18_-1|Poste_rua_055@Perto_18_0|Poste_rua_056@Perto_18_0|Poste_rua_028@Perto_18_0|Poste_rua_057@Perto_18_1|Poste_rua_029@Perto_18_1";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "conferência dos 174 iniciada";
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(jogo) as PipaVerse.CameraRig;
    var tipo = System.Type.GetType("PipaVerse.GTA4.ColisorDoSetorNoObjeto, Assembly-CSharp");
    var itens = LISTA.Split('|').Select(s => s.Split('@')).Select(a => (nome: a[0], cela: a[1])).ToList();
    var res = new Dictionary<string, string>(); var tsv = new StringBuilder("nome\tcelula\testado\tcolisor_proprio\tnucleo_ligado\tobjeto_de_rua\tfoto\n");
    var porCela = itens.GroupBy(i => i.cela).OrderBy(g => g.Key).ToList();
    int nCela = 0;
    foreach (var g in porCela) {
      nCela++;
      var p = g.Key.Split('_'); int cx = int.Parse(p[1]), cz = int.Parse(p[2]);
      float x = cx * 50f + 25f, z = cz * 50f + 25f;
      float y = Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var h0, 300f, ~0, QueryTriggerInteraction.Ignore) ? h0.point.y : 2f;
      j.Teleportar(new Vector3(x, y + 1.2f, z));
      // espera a cena perto desta célula chegar (no máximo 30 s)
      float t0 = Time.realtimeSinceStartup;
      while (Time.realtimeSinceStartup - t0 < 30f) {
        bool tem = false;
        for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s); if (sc.name == g.Key && sc.isLoaded) { tem = true; break; } }
        if (tem && Time.realtimeSinceStartup - t0 > 4f) break;
        yield return new WaitForSeconds(1f);
      }
      yield return new WaitForSeconds(1.5f);   // Start dos objetos (instalação)
      // fantasmas do núcleo e objetos da célula, por nome
      var fant = new Dictionary<string, List<Collider>>();
      foreach (var m in Object.FindObjectsByType<PipaVerse.Mundo.ColisorSetor>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (!m.name.EndsWith("_colisor") || m.gameObject.scene.name.StartsWith("Perto_")) continue; var n = m.name.Substring(0, m.name.Length - 8);
        if (!fant.TryGetValue(n, out var l)) fant[n] = l = new List<Collider>(); l.AddRange(m.GetComponents<Collider>());
      }
      UnityEngine.SceneManagement.Scene cena = default;
      for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s); if (sc.name == g.Key) cena = sc; }
      var naCena = new Dictionary<string, List<GameObject>>();
      if (cena.IsValid() && cena.isLoaded)
        foreach (var r in cena.GetRootGameObjects()) foreach (var tr in r.GetComponentsInChildren<Transform>(true)) {
          if (!naCena.TryGetValue(tr.name, out var l)) naCena[tr.name] = l = new List<GameObject>(); l.Add(tr.gameObject); }
      foreach (var it in g) {
        string estado; bool prop = false, nucLig = false, odr = false; string foto = "";
        if (!cena.IsValid() || !cena.isLoaded) estado = "CELULA_NAO_CARREGOU";
        else if (!naCena.TryGetValue(it.nome, out var gos)) estado = "NAO_ACHADO";
        else {
          // o objeto certo: o que tem um "_colisor" do núcleo no mesmo lugar
          GameObject o = null; Collider f = null;
          fant.TryGetValue(it.nome, out var fs);
          foreach (var go in gos) { var ff = fs?.FirstOrDefault(c => c != null && (c.transform.position - go.transform.position).sqrMagnitude < 0.0025f); if (ff != null) { o = go; f = ff; break; } }
          if (o == null) { o = gos[0]; }
          prop = o.GetComponents<Collider>().Any(c => c.enabled && !c.isTrigger);
          nucLig = f != null && f.enabled && f.gameObject.activeInHierarchy;
          odr = o.GetComponent<PipaVerse.GTA4.ObjetoDeRua>() != null;
          if (f == null) estado = prop ? "PROPRIO_SEM_NUCLEO" : "SEM_COLISOR";
          else if (prop && !nucLig) estado = "PROPRIO";
          else if (!prop && nucLig && !odr) estado = "NUCLEO";
          else if (prop && nucLig) estado = "DUPLICADO";
          else estado = "SEM_COLISOR";
          // foto de perto como o jogador vê
          if (o.activeInHierarchy) {
            var bt = o.transform; var r0 = o.GetComponentInChildren<Renderer>(); var alvo = r0 != null ? r0.bounds.center : bt.position + Vector3.up * 0.6f;
            var fr = new Vector3(bt.forward.x, 0, bt.forward.z); if (fr.sqrMagnitude < 0.01f) fr = Vector3.forward; fr.Normalize();
            var pos = new Vector3(alvo.x, bt.position.y, alvo.z) + fr * 3.2f;
            float yy = Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var hh, 8f, ~0, QueryTriggerInteraction.Ignore) ? hh.point.y : bt.position.y;
            j.Teleportar(new Vector3(pos.x, yy + 0.3f, pos.z)); yield return new WaitForSeconds(1.2f);
            var d = alvo - j.transform.position; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = Mathf.Clamp(0.2f + (alvo.y - j.transform.position.y) * 0.05f, 0.1f, 0.45f); rig.distancia = 3.2f;
            yield return new WaitForSeconds(0.8f); yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture(); foto = $"{g.Key}_{it.nome}.png"; System.IO.File.WriteAllBytes(P + foto, t.EncodeToPNG()); Object.Destroy(t);
          }
        }
        res[it.nome + "@" + it.cela] = estado;
        tsv.Append($"{it.nome}\t{it.cela}\t{estado}\t{prop}\t{nucLig}\t{odr}\t{foto}\n");
      }
      System.IO.File.WriteAllText(P + "todos.tsv", tsv.ToString());
      System.IO.File.WriteAllText(P + "andamento.txt", $"{nCela}/{porCela.Count} células, {res.Count}/{itens.Count} objetos");
    }
    var sb = new StringBuilder($"P03 conferência dos {itens.Count} objetos de rua com colisor no núcleo — {System.DateTime.Now:dd/MM HH:mm:ss}, {porCela.Count} células\n");
    foreach (var e in res.Values.GroupBy(v => v).OrderByDescending(x => x.Count())) sb.AppendLine($"  {e.Key}: {e.Count()}");
    foreach (var kv in res.Where(k => k.Value != "PROPRIO" && k.Value != "NUCLEO")) sb.AppendLine($"  ATENÇÃO {kv.Key}: {kv.Value}");
    sb.AppendLine($"ColisorDoSetorNoObjeto.Assumidos = {(tipo != null ? tipo.GetProperty("Assumidos").GetValue(null) : "-")}");
    System.IO.File.WriteAllText(P + "todos.txt", sb.ToString()); System.IO.File.WriteAllText(P + "todos.tsv", tsv.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
