using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text;
// 17/10/2026 (manobras): em Play, prints para o Eduardo aprovar — botões em cima do minimapa (pipa, bike, skate), as 14 manobras
// de pipa (4 quadros cada), o seletor do "+" e a aba Manobras da Reelo Pipas. Mexe no estado SÓ em memória (o save é copiado
// antes e devolvido depois pelo coordenador). Entrada na cidade: rodas_entrar.cs. Grava em tools/ue/fotos_manobras.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string D = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_manobras/"; System.IO.Directory.CreateDirectory(D);
    foreach (var f in System.IO.Directory.GetFiles(D)) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    IEnumerator Foto(string nome) {
      yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(2f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var estado = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado");
      // vagas de exemplo (só em memória)
      estado.pipaManobras ??= new PipaVerse.Demo.EstadoPipaManobras();
      estado.pipaManobras.colecao = PipaVerse.Demo.PipaManobras.Catalogo.Select(m => m.id).ToList();
      estado.pipaManobras.equipadas = new List<string> { "desbicar", "cabecada", "oito", "rasante" };
      foreach (var id in new[] { "hop_360", "x_up", "backflip" }) if (!estado.bike.colecao.Contains(id)) estado.bike.colecao.Add(id);
      estado.bike.equipadas = new List<string> { "wheelie", "hop_360", "x_up", "backflip" };
      var pipa = (PipaVerse.Pipa)G(jogo, "pipa"); var mp = (PipaVerse.ManobraPipa)G(jogo, "manobraPipa");
      // ---------------- pipa: na Praça do Vento, solta e dá linha
      Vector3 praca = (Vector3)G(jogo, "praca");
      j.Teleportar(praca + Vector3.up * 0.3f); yield return Esperar(1.5f);
      IEnumerator Soltar() {
        pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f);
        pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true);
        // como um jogador: dá linha em toques e deixa a pipa subir até ~40 m de linha
        for (int k = 0; k < 30 && pipa.lineLength < 38f && pipa.state == PipaVerse.EstadoPipa.Voando; k++) {
          PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.5f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.5f);
        }
        yield return Esperar(4f);
      }
      yield return Soltar();
      rel.AppendLine($"pipa: estado {pipa.state} linha {pipa.lineLength:F1} m altura {pipa.AlturaAcimaDaMao():F1} m");
      yield return Foto("01_pipa_botoes");
      var vagas = estado.pipaManobras.equipadas;
      foreach (var m in PipaVerse.Demo.PipaManobras.Catalogo) {
        if (pipa.state != PipaVerse.EstadoPipa.Voando) { rel.AppendLine($"   (pipa {pipa.state}: relancei)"); yield return Soltar(); }
        int v = vagas.IndexOf(m.id); if (v < 0) { vagas[3] = m.id; v = 3; yield return null; }
        float h0 = pipa.AlturaAcimaDaMao(); var p0 = pipa.position;
        M(jogo, "FazerManobra", v);
        int k = 0; float tMax = 12f, t = 0f, hMin = h0;
        while (mp.Ativa && t < tMax) {
          hMin = Mathf.Min(hMin, pipa.AlturaAcimaDaMao());
          if (k < 4 && mp.Progresso >= (k + 0.5f) / 4f) { yield return Foto($"10_{m.id}_{k + 1}"); k++; }
          t += Time.deltaTime; yield return null;
        }
        while (k < 4) { yield return Foto($"10_{m.id}_{k + 1}"); k++; }
        rel.AppendLine($"{m.nome}: {t:F1} s, altura {h0:F1} → mín {hMin:F1} → {pipa.AlturaAcimaDaMao():F1} m, andou {(pipa.position - p0).magnitude:F1} m, estado {pipa.state}");
        yield return Esperar(1.5f);
      }
      vagas[3] = "rasante";
      // seletor do "+"
      M(jogo, "EscolherManobra", 1); yield return Esperar(0.5f); yield return Foto("20_pipa_seletor");
      M(jogo, "FecharEscolhaManobra"); yield return Esperar(0.3f);
      pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(1f);
      // ---------------- bike
      var pedalar = (PipaVerse.Pedalar)G(jogo, "pedalar");
      var bike = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).OrderBy(b => (b.transform.position - j.transform.position).sqrMagnitude).First();
      j.Teleportar(bike.transform.position - bike.transform.right * 0.6f + Vector3.up * 0.2f); yield return Esperar(1f);
      rel.AppendLine("montou bike: " + pedalar.AlternarMontar(true)); yield return Esperar(4f);
      yield return Foto("30_bike_botoes");
      PipaVerse.Pedalar.FrenteTeste = 1f; yield return Esperar(2.5f);
      PipaVerse.Pedalar.EmpinarTeste = true; yield return Esperar(1.2f); yield return Foto("31_bike_empinar");
      PipaVerse.Pedalar.EmpinarTeste = null; PipaVerse.Pedalar.FrenteTeste = null; yield return Esperar(1.5f);
      M(jogo, "EscolherManobra", 2); yield return Esperar(0.5f); yield return Foto("32_bike_seletor");
      M(jogo, "FecharEscolhaManobra"); pedalar.Desmontar(); yield return Esperar(1f);
      // ---------------- skate
      var skate = (PipaVerse.Skate)G(jogo, "skate");
      var sk = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None).OrderBy(b => (b.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (sk != null) {
        j.Teleportar(sk.transform.position + Vector3.up * 0.2f); yield return Esperar(1f);
        rel.AppendLine("subiu skate: " + skate.AlternarMontar(true)); yield return Esperar(3f);
        yield return Foto("40_skate_botoes"); skate.Desmontar(); yield return Esperar(1f);
      }
      // ---------------- loja de pipas, aba Manobras
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      inv.Abrir("pipas"); yield return Esperar(0.5f); yield return Foto("50_loja_pipas");
      S(inv, "aba", "manobras"); M(inv, "Redesenhar"); yield return Esperar(0.8f); yield return Foto("51_loja_manobras");
      inv.Fechar();
      System.IO.File.WriteAllText(D + "relatorio.txt", rel.ToString());
      System.IO.File.WriteAllText(D + "pronto.txt", "ok");
    }
    j.StartCoroutine(Rot()); return "fotos das manobras iniciadas";
  }
}
