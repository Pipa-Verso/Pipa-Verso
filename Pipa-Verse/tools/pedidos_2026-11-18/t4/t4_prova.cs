using UnityEngine; using UnityEngine.UI; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
// T4 (18/11/2026): prova no Play — save antigo limpo, catálogo sem pipa sem modelo, fotos da Reelo Pipas (todas as abas, rolando
// do topo ao fim) e da bag (todas as abas), com a contagem de cartões sem ícone. Nada é comprado; SemGravar ligado.
// Saída: production/qa/evidence/pedidos_2026-11-18/t4_* e tools/pedidos_2026-11-18/t4/prova.txt (pronto.txt no fim).
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static object M(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    string D = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/"; System.IO.Directory.CreateDirectory(D);
    string T = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18/t4/";
    if (System.IO.File.Exists(T + "pronto.txt")) System.IO.File.Delete(T + "pronto.txt");
    foreach (var f in System.IO.Directory.GetFiles(D, "t4_*.png")) System.IO.File.Delete(f);
    var rel = new StringBuilder();
    var est = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado");
    // 1) save carregado
    var pe = PipaVerse.Demo.Equip.PipaEquipada(est.equip);
    var tr = new List<string>(); foreach (var x in est.transacoes) if (x.StartsWith("t4_")) tr.Add(x);
    rel.AppendLine($"SAVE: coins={est.reeloCoins} rubis={est.reeloRubis} skins=[{string.Join(",", est.equip.skins)}] itens=[{string.Join(",", est.itens)}] pipaModelo={est.pipaModelo}");
    rel.AppendLine($"SAVE: pipa equipada skin='{pe?.skin}' material={pe?.material} | transações t4: [{string.Join(",", tr)}] | aviso pendente='{PipaVerse.Demo.EstadoDemo.AvisoPipasRemovidas}'");
    // 2) catálogo
    int semModelo = 0, removidasNoCat = 0, modelos = 0, prefabFalta = 0;
    foreach (var it in PipaVerse.Demo.Catalogo.Itens) {
      if (it.tipo != "skin") continue;
      if (PipaVerse.Demo.Catalogo.SkinsRemovidas.ContainsKey(it.id)) { removidasNoCat++; rel.AppendLine("  REMOVIDA AINDA NO CATÁLOGO: " + it.id); }
      if (string.IsNullOrEmpty(it.modeloRef)) { if (it.preco > 0) { semModelo++; rel.AppendLine($"  SKIN SEM MODELO À VENDA: {it.id} {it.nome}"); } continue; }
      modelos++;
      if (Resources.Load<GameObject>("PipasModelos/" + it.modeloRef) == null) { prefabFalta++; rel.AppendLine("  SEM PREFAB: " + it.modeloRef); }
    }
    var padrao = Resources.Load<GameObject>("PipaRealista/" + PipaVerse.PipaRealista.PADRAO.Replace("quadrada_fina", "Pipa_quadrada_fina_LOD0"));
    rel.AppendLine($"CATÁLOGO: skins pipa-modelo={modelos} (prefab faltando={prefabFalta}), skins sem modelo à venda={semModelo}, ids removidos no catálogo={removidasNoCat}, pipa padrão (quadrada fina) carregou={(padrao != null)}");
    var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
    IEnumerator Foto(string nome) { yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx); }
    IEnumerator Pagina(string loja, string nomeBase) {
      var rolar = (ScrollRect)G(inv, "rolar"); Canvas.ForceUpdateCanvases();
      var itens = (IList)M(inv, "Itens");
      // espera os ícones (gerados aos poucos pela VitrinePrevia)
      for (float t = 0; t < 12f; t += 0.5f) { yield return Esperar(0.5f); if (!(bool)G(G(inv, "vitrine"), "gerando")) break; }
      yield return Esperar(0.5f);
      var linhas = (IList)G(inv, "linhas"); int sem = 0; var nomesSem = new List<string>(); var nomes = new List<string>();
      foreach (var o in linhas) {
        var go = (GameObject)o; if (go == null) continue;
        var ico = go.GetComponentInChildren<RawImage>(true); var txt = go.transform.Find("n")?.GetComponent<Text>();
        string nm = txt != null ? txt.text : go.name; nomes.Add(nm);
        if (ico == null || ico.texture == null || ico.color.a < 0.5f) { sem++; nomesSem.Add(nm); }
      }
      rel.AppendLine($"{nomeBase}: {itens.Count} cartões, sem ícone={sem}{(sem > 0 ? " [" + string.Join(" | ", nomesSem) + "]" : "")}");
      rel.AppendLine("    " + string.Join(" | ", nomes));
      foreach (var nm in nomes) if (nm.Contains("Skin Céu") || nm.Contains("Skin Fogo") || nm.Contains("Skin Sol") || nm.Contains("Skin Verde") || nm.Contains("Pipa de plástico") || nm.Contains("Pipa de tecido")) rel.AppendLine("    !!! ainda aparece: " + nm);
      float hc = rolar.content.rect.height, hv = rolar.viewport != null ? rolar.viewport.rect.height : ((RectTransform)rolar.transform).rect.height;
      int paginas = Mathf.Max(1, Mathf.CeilToInt(hc / Mathf.Max(1f, hv * 0.9f)));
      for (int p = 0; p < paginas; p++) {
        rolar.verticalNormalizedPosition = paginas == 1 ? 1f : 1f - (float)p / (paginas - 1);
        yield return Esperar(0.4f); yield return Foto($"{nomeBase}_{p + 1}");
      }
    }
    IEnumerator Rot() {
      yield return Esperar(1f);
      if (inv.Aberto) inv.Fechar();
      inv.modoCena = false;
      // Reelo Pipas: todas as abas que existirem (a TAREFA 5 pode ter criado outras)
      inv.Abrir("pipas"); yield return Esperar(0.5f);
      rel.AppendLine("mensagem ao abrir a loja: " + ((Text)G(inv, "mensagem")).text);
      var abasPipas = (string[])typeof(PipaVerse.Demo.Inventario).GetField("AbasPipas", F)?.GetValue(null) ?? new[] { "loja", "manobras" };
      foreach (var a in abasPipas) { S(inv, "aba", a); M(inv, "Redesenhar"); yield return Pagina("pipas", "t4_loja_pipas_" + a); }
      inv.Fechar(); yield return Esperar(0.5f);
      // bag: todas as abas
      inv.Abrir(null); yield return Esperar(0.5f);
      var abasBag = (string[])typeof(PipaVerse.Demo.Inventario).GetField("AbasBag", F)?.GetValue(null) ?? new[] { "itens" };
      foreach (var a in abasBag) { S(inv, "aba", a); M(inv, "Redesenhar"); yield return Pagina(null, "t4_bag_" + a); }
      inv.Fechar(); yield return Esperar(0.3f);
      System.IO.File.WriteAllText(T + "prova.txt", rel.ToString());
      System.IO.File.WriteAllText(T + "pronto.txt", "ok");
    }
    jogo.StartCoroutine(Rot());
    return "prova iniciada\n" + rel;
  }
}
