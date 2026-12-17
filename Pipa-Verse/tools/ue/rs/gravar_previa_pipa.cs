using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text;
// 18/10/2026: grava, em Play, o caminho de cada uma das 14 manobras de pipa para a PRÉVIA DA LOJA (PreviaManobra): a 30 q/s, a
// pipa em relação à mão da linha no referencial do jogador (x direita, y cima, z frente), a rotação da malha, a mão da linha
// (maoLinhaVista) e o toque na linha (Jogo.PuxadaLinha); 0,5 s antes e 0,8 s depois da manobra. Mesma soltura das fotos aprovadas.
// Saída: tools/manobras/unity/Resources/ManobrasPipa/previa_<id>.json (+ relatorio.txt, pronto.txt em tools/ue/fotos_previa_pipa).
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  static string F3(float v) => v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string OUT = "D:/Pipa Verse/Pipa-Verse/tools/manobras/unity/Resources/ManobrasPipa/";
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_previa_pipa/";
    System.IO.Directory.CreateDirectory(OUT); System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var estado = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado");
      estado.pipaManobras ??= new PipaVerse.Demo.EstadoPipaManobras();
      estado.pipaManobras.colecao = PipaVerse.Demo.PipaManobras.Catalogo.Select(m => m.id).ToList();
      estado.pipaManobras.equipadas = new List<string> { "desbicar", "cabecada", "oito", "rasante" };
      var pipa = (PipaVerse.Pipa)G(jogo, "pipa"); var mp = (PipaVerse.ManobraPipa)G(jogo, "manobraPipa");
      var malha = (Transform)pipa.GetType().GetField("kiteMesh", F).GetValue(pipa);
      Vector3 praca = (Vector3)G(jogo, "praca");
      j.Teleportar(praca + Vector3.up * 0.3f); yield return Esperar(1.5f);
      IEnumerator Soltar() {
        pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f);
        pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); yield return Esperar(2f);
        for (int k = 0; k < 30 && pipa.lineLength < 38f && pipa.state == PipaVerse.EstadoPipa.Voando; k++) {
          PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.5f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.5f);
        }
        yield return Esperar(4f);
        malha = (Transform)pipa.GetType().GetField("kiteMesh", F).GetValue(pipa);
      }
      yield return Soltar();
      var vagas = estado.pipaManobras.equipadas;
      foreach (var m in PipaVerse.Demo.PipaManobras.Catalogo) {
        if (pipa.state != PipaVerse.EstadoPipa.Voando || pipa.lineLength < 30f) { rel.AppendLine($"   (pipa {pipa.state}: relancei)"); yield return Soltar(); }
        vagas[3] = m.id; yield return null;
        var pos = new List<Vector3>(); var rot = new List<Quaternion>(); var mao = new List<float>(); var pux = new List<float>();
        float acum = 0f; int fase = 0; float tDepois = 0f, tTotal = 0f; bool iniciou = false;
        while (tTotal < 20f) {
          float dt = Time.deltaTime; tTotal += dt; acum += dt;
          while (acum >= 1f / 30f) {
            acum -= 1f / 30f;
            var rj = Quaternion.Inverse(j.transform.rotation);
            pos.Add(rj * (pipa.position - j.PosicaoMao())); rot.Add(rj * malha.rotation);
            mao.Add((float)G(jogo, "maoLinhaVista")); pux.Add(PipaVerse.Jogo.PuxadaLinha);
          }
          if (fase == 0 && pos.Count >= 15) { M(jogo, "FazerManobra", 3); fase = 1; }
          else if (fase == 1) { if (mp.Ativa) iniciou = true; if (iniciou && !mp.Ativa) fase = 2; }
          else if (fase == 2) { tDepois += dt; if (tDepois >= 0.8f) break; }
          yield return null;
        }
        var sb = new StringBuilder();
        sb.Append("{\"id\":\"").Append(m.id).Append("\",\"quadros\":").Append(pos.Count).Append(",\"pos\":[");
        sb.Append(string.Join(",", pos.Select(p => F3(p.x) + "," + F3(p.y) + "," + F3(p.z)))).Append("],\"rot\":[");
        sb.Append(string.Join(",", rot.Select(r => F3(r.x) + "," + F3(r.y) + "," + F3(r.z) + "," + F3(r.w)))).Append("],\"mao\":[");
        sb.Append(string.Join(",", mao.Select(F3))).Append("],\"puxada\":[").Append(string.Join(",", pux.Select(F3))).Append("]}");
        System.IO.File.WriteAllText(OUT + "previa_" + m.id + ".json", sb.ToString());
        rel.AppendLine($"{m.nome}: {pos.Count} quadros ({pos.Count / 30f:0.0} s), iniciou {iniciou}, distância {pos[0].magnitude:0.0} m, estado {pipa.state}");
        yield return Esperar(1.5f);
      }
      pipa.Guardar(); S(jogo, "empinando", false);
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "gravação das prévias da pipa iniciada";
  }
}
