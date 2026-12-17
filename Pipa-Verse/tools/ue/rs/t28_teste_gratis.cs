using UnityEngine; using UnityEngine.UI; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
// 12/11/2026 (agente t28, "manobras de graça"): em Play, abre Reelo Bikes, Reelo Skate e Reelo Pipas na aba Manobras, escolhe a
// primeira básica que o jogador ainda não tem, fotografa o detalhe ("Grátis" / "Pegar grátis"), mede o rótulo dentro do botão,
// clica, confere Coins/Rubis iguais e a manobra na coleção + vaga, e fotografa a bag (aba de manobras). Estado só em memória
// (EstadoDemo.SemGravar). Saída: tools/agentes_12-11/t28_manobras_gratis/fotos + teste.txt (pronto.txt no fim).
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static void S(object o, string n, object v) => o.GetType().GetField(n, F).SetValue(o, v);
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (jogo == null || j == null) return "sem Jogo/Jogador";
    string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t28_manobras_gratis/fotos/"; System.IO.Directory.CreateDirectory(D);
    string P = D + "../pronto.txt"; if (System.IO.File.Exists(P)) System.IO.File.Delete(P);
    var rel = new StringBuilder();
    IEnumerator Foto(string nome) {
      yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
      System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    }
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Rot() {
      yield return Esperar(1f);
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
      var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
      var est = (PipaVerse.Demo.EstadoDemo)G(inv, "estado");
      rel.AppendLine($"ManobrasGratis.Gratis={PipaVerse.Demo.ManobrasGratis.Gratis}  SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}");
      var lojas = new[] { ("bicicletaria", "OfertasBike", "bike"), ("skate", "OfertasSkate", "skate"), ("pipas", "OfertasManobrasPipa", "pipa") };
      foreach (var (loja, ofertas, modo) in lojas) {
        inv.Abrir(loja); yield return Esperar(0.4f);
        S(inv, "aba", "manobras"); M(inv, "Redesenhar"); yield return Esperar(0.6f);
        var lista = (List<PipaVerse.Demo.Catalogo.Item>)M(inv, ofertas);
        PipaVerse.Demo.Catalogo.Item alvo = null; int gratis = 0, total = 0;
        foreach (var it in lista) {
          if (it.uid == null) continue;
          var m = modo == "bike" ? PipaVerse.Demo.Bike.De(it.uid) : modo == "skate" ? PipaVerse.Demo.SkateLoja.De(it.uid) : PipaVerse.Demo.PipaManobras.De(it.uid);
          if (m == null || m.categoria == "gratuita") continue;
          total++;
          bool r; int p = modo == "bike" ? PipaVerse.Demo.Bike.Preco(est.bike, m, out r) : modo == "skate" ? PipaVerse.Demo.SkateLoja.Preco(est.skate, m, out r) : PipaVerse.Demo.PipaManobras.Preco(est.pipaManobras, m, out r);
          bool rO; int pO = modo == "bike" ? PipaVerse.Demo.Bike.PrecoOriginal(est.bike, m, out rO) : modo == "skate" ? PipaVerse.Demo.SkateLoja.PrecoOriginal(est.skate, m, out rO) : PipaVerse.Demo.PipaManobras.PrecoOriginal(est.pipaManobras, m, out rO);
          if (p == 0 && !r) gratis++; else rel.AppendLine($"  NAO GRATIS: {m.id} {p} rubis={r}");
          rel.AppendLine($"  {modo} {m.id,-22} {m.categoria,-9} preço agora {p}{(r ? " Rubis" : " RC")} | original {pO}{(rO ? " Rubis" : " RC")} | cartão.preco={it.preco} rubis={it.precoRubis}");
          bool tem = modo == "bike" ? PipaVerse.Demo.Bike.Tem(est.bike, m.id) : modo == "skate" ? PipaVerse.Demo.SkateLoja.Tem(est.skate, m.id) : PipaVerse.Demo.PipaManobras.Tem(est.pipaManobras, m.id);
          if (alvo == null && !tem && m.categoria == "basica") alvo = it;
        }
        rel.AppendLine($"{loja}: {gratis}/{total} manobras compráveis custando 0");
        if (alvo == null) { rel.AppendLine($"{loja}: nenhuma básica fora da coleção"); inv.Fechar(); continue; }
        M(inv, "Selecionar", alvo); yield return Esperar(0.6f);
        var acaoT = (Text)G(inv, "acaoTexto"); var estT = (Text)G(inv, "estadoSel"); var acao = (Button)G(inv, "acao");
        float larg = ((RectTransform)acao.transform).rect.width;
        int c0 = est.reeloCoins, r0 = est.reeloRubis;
        rel.AppendLine($"{loja} ANTES: {alvo.uid} estado='{estT.text}' botão='{acaoT.text}' ativo={acao.interactable} rótulo {acaoT.preferredWidth:0} px / botão {larg:0} px fonte {acaoT.fontSize} -> {(acaoT.preferredWidth <= larg - 20 ? "CABE" : "ESTOURA")}  Coins={c0} Rubis={r0}");
        yield return Foto($"t28_{modo}_1_antes");
        M(inv, "Acao"); yield return Esperar(0.8f);
        var mE = modo == "bike" ? (IList<string>)est.bike.equipadas : modo == "skate" ? est.skate.equipadas : est.pipaManobras.equipadas;
        var mC = modo == "bike" ? (IList<string>)est.bike.colecao : modo == "skate" ? est.skate.colecao : est.pipaManobras.colecao;
        rel.AppendLine($"{loja} DEPOIS: msg='{((Text)G(inv, "mensagem")).text}' Coins={est.reeloCoins} Rubis={est.reeloRubis} -> {(est.reeloCoins == c0 && est.reeloRubis == r0 ? "IGUAIS" : "MUDOU!")}  coleção tem={mC.Contains(alvo.uid)} vaga={mE.IndexOf(alvo.uid)} equipadas=[{string.Join(",", mE)}]");
        // depois do clique a lista é redesenhada: re-seleciona para fotografar o detalhe já "na coleção"/"Equipada"
        foreach (var it in (List<PipaVerse.Demo.Catalogo.Item>)M(inv, ofertas)) if (it.uid == alvo.uid) { M(inv, "Selecionar", it); break; }
        yield return Esperar(0.5f);
        rel.AppendLine($"{loja} DEPOIS detalhe: estado='{estT.text}' botão='{acaoT.text}'");
        yield return Foto($"t28_{modo}_2_depois");
        inv.Fechar(); yield return Esperar(0.4f);
        inv.AbrirManobras(modo); yield return Esperar(0.8f);
        yield return Foto($"t28_{modo}_3_bag");
        inv.Fechar(); yield return Esperar(0.4f);
      }
      System.IO.File.WriteAllText(D + "../teste.txt", rel.ToString());
      System.IO.File.WriteAllText(P, "ok");
    }
    j.StartCoroutine(Rot()); return "teste t28 iniciado";
  }
}
