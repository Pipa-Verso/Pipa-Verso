// T6 pedido 12/12b â€” prova DENTRO de um Play jÃ¡ aberto (cidade carregada, SemGravar). ARG = "modo|id|foto":
//  loja|<skinId>|<foto>    abre a Reelo Pipas (aba pipas), seleciona o cartÃ£o da skin, foto 2 s depois (Ã­cones prontos)
//  comprar|<skinId>|-      compra pelo botÃ£o real (acao.onClick) e mede saldo antes/depois
//  bag|<skinId>|<foto>     fecha a loja, abre a bag, seleciona o cartÃ£o da coleÃ§Ã£o da skin, foto 2 s depois
//  empinar|<skinId>|-      na bag, "Empinar esta" pelo botÃ£o real; fecha a bag
//  voar|<skinId>|<foto>    lanÃ§a a pipa e dÃ¡ linha (SoltarTeste/PilotoTeste); foto "perto" a 1,2 s e "<foto>" a ~14 s; mede a vela
// Fotos em production/qa/evidence/pedido-2026-12-12b/t6/. Resultado do voo em t6_pipas/voo.txt. Sem cÃ¢mera temporÃ¡ria.
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARG = "voar|pipa_p40_charuto_03|voo_charuto_03";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-12b/t6/";
  const string VOO = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t6_pipas/voo.txt";
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Set(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
  static bool Seguro(Jogo j) {
    if (!Application.isPlaying || j == null || !j.gameObject.activeInHierarchy) return false;
    var ativa = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var prop = j.GetType().GetProperty("NoQuarto", F);
    return ativa.IsValid() && ativa.name == "ReeloCity" && j.gameObject.scene == ativa && prop != null && !(bool)prop.GetValue(j);
  }
  static string Bloqueado(Jogo j) {
    string cena = j != null ? j.gameObject.scene.name : "<Jogo ausente>";
    var prop = j != null ? j.GetType().GetProperty("NoQuarto", F) : null;
    string quarto = prop != null ? prop.GetValue(j).ToString() : "indisponÃ­vel";
    return $"ABORTADO: aÃ§Ã£o permitida somente em Play, com Jogo ativo em ReeloCity e NoQuarto=false (cena='{cena}', NoQuarto={quarto})";
  }
  static void LimparControlesTeste() { Jogo.SoltarTeste = null; Jogo.PilotoTeste = false; Jogo.AlvoPilotoTeste = null; }
  static EditorApplication.CallbackFunction cb; static float t0;
  static void Depois(float s, System.Action f) {
    if (cb != null) EditorApplication.update -= cb; t0 = Time.realtimeSinceStartup;
    cb = () => { if (Time.realtimeSinceStartup - t0 >= s) { EditorApplication.update -= cb; cb = null; f(); } }; EditorApplication.update += cb; }
  static void Foto(string n) { System.IO.Directory.CreateDirectory(EVID); ScreenCapture.CaptureScreenshot(EVID + n + ".png"); }
  static System.Collections.Generic.List<Catalogo.Item> Itens(Inventario inv) => (System.Collections.Generic.List<Catalogo.Item>)Call(inv, "Itens");
  static string Txt(object comp) { var t = comp as Component; var tx = t != null ? t.GetComponentInChildren<UnityEngine.UI.Text>(true) : null; return tx != null ? tx.text : "?"; }

  static Color Media(Color[] px, out int n) { Color s = Color.clear; n = 0; foreach (var c in px) if (c.a > 0.5f) { s += c; n++; } if (n > 0) s /= n; s.a = 1; return s; }
  static bool GraphicsFormatUtilityComp(RenderTexture r) => UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(r.graphicsFormat);
  public static string Run() {
    var a = ARG.Split('|'); string modo = a[0], id = a.Length > 1 ? a[1] : "", foto = a.Length > 2 ? a[2] : "";
    var j = Object.FindFirstObjectByType<Jogo>();
    if (!Seguro(j)) return Bloqueado(j);
    EstadoDemo.SemGravar = true;
    var est = (EstadoDemo)Get(j, "estado");
    var inv = Object.FindFirstObjectByType<Inventario>(FindObjectsInactive.Include);
    var sk = Catalogo.De(id);
    switch (modo) {
      case "loja": {
        // (introConcluida saiu do EstadoDemo com a T7: a loja abre direto)
        if (!Seguro(j)) return Bloqueado(j);
        if (!inv.Aberto || (string)Get(inv, "modoLoja") != "pipas") { if (inv.Aberto) { if (!Seguro(j)) return Bloqueado(j); inv.Fechar(); } if (!Seguro(j)) return Bloqueado(j); Call(j, "AbrirLoja", "pipas"); }
        if (!Seguro(j)) return Bloqueado(j); Set(inv, "aba", "pipas"); if (!Seguro(j)) return Bloqueado(j); Call(inv, "Redesenhar");
        var l = Itens(inv); int i = l.FindIndex(x => x.id == id);
        if (i < 0) return "ERRO: cartÃ£o nÃ£o estÃ¡ na loja: " + id;
        if (!Seguro(j)) return Bloqueado(j); Call(inv, "Selecionar", l[i]);
        Depois(2f, () => { if (Seguro(j)) Foto(foto); });
        string viz = string.Join(" ; ", l.Skip(System.Math.Max(0, i - 1)).Take(3).Select(x => x.nome + " " + x.preco));
        return $"loja: '{l[i].nome}' preÃ§o={l[i].preco} posiÃ§Ã£o {i + 1}/{l.Count} (vizinhos: {viz}) estado='{((UnityEngine.UI.Text)Get(inv, "estadoSel")).text}' botÃ£o='{Txt(Get(inv, "acao"))}' ativo={((UnityEngine.UI.Button)Get(inv, "acao")).interactable} | foto {foto}";
      }
      case "comprar": {
        if (!Seguro(j)) return Bloqueado(j);
        int c0 = est.reeloCoins; bool tinha = est.equip.skins.Contains(id);
        var pe = Equip.PipaEquipada(est.equip); int nivel0 = pe != null ? pe.nivel : -1;
        if (!Seguro(j)) return Bloqueado(j); ((UnityEngine.UI.Button)Get(inv, "acao")).onClick.Invoke();
        pe = Equip.PipaEquipada(est.equip);
        return $"comprar {id}: tinha={tinha} coins {c0} -> {est.reeloCoins} (pago {c0 - est.reeloCoins}, preÃ§o {sk?.preco}) | na coleÃ§Ã£o={est.equip.skins.Contains(id)} | skin da equipada='{pe?.skin}' nÃ­vel {nivel0}->{pe?.nivel} | msg='{((UnityEngine.UI.Text)Get(inv, "mensagem")).text}'";
      }
      case "bag": {
        if (!Seguro(j)) return Bloqueado(j);
        if (inv.Aberto) { if (!Seguro(j)) return Bloqueado(j); inv.Fechar(); }
        if (!Seguro(j)) return Bloqueado(j); inv.Abrir(); if (!Seguro(j)) return Bloqueado(j); Set(inv, "aba", "itens"); if (!Seguro(j)) return Bloqueado(j); Call(inv, "Redesenhar");
        var l = Itens(inv);
        var p40 = l.Where(x => (x.modeloRef ?? "").Contains("-P40_")).Select(x => x.nome).ToArray();
        var c = l.FirstOrDefault(x => x.id == "pp_bag_" + id);
        var pe = Equip.PipaEquipada(est.equip);
        if (c != null) { if (!Seguro(j)) return Bloqueado(j); Call(inv, "Selecionar", c); }
        Depois(2f, () => { if (Seguro(j)) Foto(foto); });
        return $"bag: equipada skin='{pe?.skin}' ({Catalogo.De(pe?.skin ?? "")?.nome}) | cartÃµes P40 na bag ({p40.Length}): {string.Join(", ", p40)} | selecionado={(c != null ? c.nome : "(Ã© a equipada / nÃ£o estÃ¡)")} botÃ£o='{Txt(Get(inv, "acao"))}' | foto {foto}";
      }
      case "empinar": {
        if (!Seguro(j)) return Bloqueado(j);
        var l = Itens(inv); var c = l.FirstOrDefault(x => x.id == "pp_bag_" + id);
        if (c == null) return "ERRO: sem cartÃ£o pp_bag_" + id;
        if (!Seguro(j)) return Bloqueado(j); Call(inv, "Selecionar", c); if (!Seguro(j)) return Bloqueado(j); ((UnityEngine.UI.Button)Get(inv, "acao")).onClick.Invoke();
        var pe = Equip.PipaEquipada(est.equip); string m = ((UnityEngine.UI.Text)Get(inv, "mensagem")).text;
        if (!Seguro(j)) return Bloqueado(j); inv.Fechar();
        return $"empinar {id}: skin da equipada='{pe?.skin}' msg='{m}'";
      }
      case "icones": {   // Ã­cone de UI das 15 (VitrinePrevia: RenderTexture por item) â€” formato e tamanho (sem compressÃ£o = ARGB32)
        var rts = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(r => r.name.StartsWith("icone_") && r.name.Contains("pipa_p40_")).OrderBy(r => r.name).ToArray();
        int sem = rts.Count(r => r.format == RenderTextureFormat.ARGB32 && !GraphicsFormatUtilityComp(r));
        return $"Ã­cones P40: {rts.Length} | sem compressÃ£o (ARGB32): {sem} | " + string.Join(" ; ", rts.Select(r => $"{r.name} {r.width}x{r.height} {r.graphicsFormat} mips={r.useMipMap}"));
      }
      case "cor": {   // id = lista separada por vÃ­rgula. Cor mÃ©dia (pixels da pipa, alfa>0,5) do Ã­cone jÃ¡ pronto (RT da vitrine) Ã— do PNG dela.
        var sbc = new System.Text.StringBuilder();
        foreach (var sid in id.Split(',')) {
          var s2 = Catalogo.De(sid); var inf = PipasModelos.De(s2?.modeloRef ?? "");
          var rt = Resources.FindObjectsOfTypeAll<RenderTexture>().FirstOrDefault(r => r.name == "icone_" + sid);
          if (rt == null || inf == null) { sbc.Append($"{sid}: sem Ã­cone/sem info ; "); continue; }
          var prev = RenderTexture.active; RenderTexture.active = rt;
          var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = prev;
          var ci = Media(t.GetPixels(), out int ni); Object.Destroy(t);
          string png = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/" + inf.modelo + ".png";
          var tp = new Texture2D(2, 2); tp.LoadImage(System.IO.File.ReadAllBytes(png)); var cp = Media(tp.GetPixels(), out int np); Object.Destroy(tp);
          Color.RGBToHSV(ci, out _, out float si, out float vi); Color.RGBToHSV(cp, out _, out float sp, out float vp);
          sbc.Append($"{sid}: Ã­cone #{ColorUtility.ToHtmlStringRGB(ci)} S={si:0.00} V={vi:0.00} | PNG #{ColorUtility.ToHtmlStringRGB(cp)} S={sp:0.00} V={vp:0.00} | razÃ£o S={si / sp:0.00} V={vi / vp:0.00} ; ");
        }
        return sbc.ToString();
      }
      case "salvar": {   // E4 (save de TESTE): grava o estado atual (as 15 compradas, uma aplicada)
        if (!Seguro(j)) return Bloqueado(j);
        EstadoDemo.SemGravar = false; Debug.LogWarning("T6 E4: SemGravar=false temporariamente para persistir o save de teste; execuÃ§Ã£o restrita a Play em ReeloCity. SerÃ¡ reativado ao sair do modo salvar.");
        try { if (!Seguro(j)) return Bloqueado(j); UnityEditor.SessionState.EraseString("PV_SemGravarAte"); if (!Seguro(j)) return Bloqueado(j); est.Salvar(); }
        finally { EstadoDemo.SemGravar = true; }
        var pe = Equip.PipaEquipada(est.equip);
        return $"E4 salvo em ReeloCity; SemGravar foi desligado temporariamente somente durante Salvar e reativado ao sair. skins P40={est.equip.skins.Count(x => x.StartsWith("pipa_p40_"))} equipada skin='{pe?.skin}'";
      }
      case "conferir": {   // E4 depois de sair e voltar
        var pe = Equip.PipaEquipada(est.equip); var p = (Pipa)Get(j, "pipa");
        return $"apÃ³s recarregar: skins P40={est.equip.skins.Count(x => x.StartsWith("pipa_p40_"))} ({string.Join(",", est.equip.skins.Where(x => x.StartsWith("pipa_p40_")))}) | equipada skin='{pe?.skin}' | pipa ModeloAtual={p.ModeloAtual}";
      }
      case "skin": {   // 2Âª rodada (voo): a compra e o "Empinar esta" jÃ¡ foram provados pelos botÃµes na 1Âª; aqui sÃ³ veste a equipada (SemGravar)
        if (!Seguro(j)) return Bloqueado(j);
        var pe = Equip.PipaEquipada(est.equip); if (!est.equip.skins.Contains(id)) { if (!Seguro(j)) return Bloqueado(j); est.equip.skins.Add(id); }
        if (!Seguro(j)) return Bloqueado(j); pe.skin = id; if (!Seguro(j)) return Bloqueado(j); pe.material = sk.material; if (!Seguro(j)) return Bloqueado(j); Call(j, "AplicarPipaEquipada");
        var p = (Pipa)Get(j, "pipa"); return $"skin {id}: ModeloAtual={p.ModeloAtual}";
      }
      case "irpipas": {   // rua da Reelo Pipas (porta de fora) e, sÃ³ no teste (SemGravar), a pipa equipada sem o rasgo para poder voar
        if (!Seguro(j)) return Bloqueado(j);
        var jog0 = Object.FindFirstObjectByType<Jogador>(); var pos = (Vector3)Get(j, "lojaPipas");
        var pe = Equip.PipaEquipada(est.equip); bool rasg = pe != null && pe.rasgada; if (pe != null) { if (!Seguro(j)) return Bloqueado(j); pe.rasgada = false; }
        if (!Seguro(j)) return Bloqueado(j); jog0.Teleportar(pos); if (!Seguro(j)) return Bloqueado(j); Call(j, "AplicarPipaEquipada");
        return $"jogador na Reelo Pipas {pos} | rasgada antes={rasg} (teste: desfeito sÃ³ nesta sessÃ£o SemGravar)";
      }
      case "voar": {
        if (!Seguro(j)) return Bloqueado(j);
        var p = (Pipa)Get(j, "pipa"); var jog = Object.FindFirstObjectByType<Jogador>();
        var rig = (CameraRig)Get(j, "rig"); if (rig != null) { if (!Seguro(j)) return Bloqueado(j); rig.primeiraPessoa = false; }
        if (p.state != EstadoPipa.Guardada) { if (!Seguro(j)) return Bloqueado(j); p.Guardar(); }
        if (!Seguro(j)) return Bloqueado(j); p.Lancar(jog.PosicaoMao()); if (!Seguro(j)) return Bloqueado(j); Set(j, "empinando", true);
        if (!Seguro(j)) return Bloqueado(j); Jogo.PilotoTeste = true; if (!Seguro(j)) return Bloqueado(j); Jogo.AlvoPilotoTeste = null; if (!Seguro(j)) return Bloqueado(j); Jogo.SoltarTeste = true;
        Depois(1.2f, () => { if (!Seguro(j)) { LimparControlesTeste(); return; } Foto(foto + "_perto"); Depois(8f, () => {
          if (!Seguro(j)) { LimparControlesTeste(); return; } Foto(foto); if (!Seguro(j)) { LimparControlesTeste(); return; } Jogo.SoltarTeste = null;
          var km = (Transform)Get(p, "kiteMesh"); var r = km != null ? km.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(x => x.GetComponent<MeshFilter>() != null) : null;
          string med = "sem renderer";
          if (r != null) {
            var b = r.GetComponent<MeshFilter>().sharedMesh.bounds.size; var s = r.transform.localScale;
            var info = PipasModelos.De(sk?.modeloRef ?? "");
            float proj = b.x * s.x / (b.y * s.y), plana = info != null ? info.largura / info.altura : 0f;
            var mt = r.sharedMaterial != null ? r.sharedMaterial.mainTexture : null;
            med = $"vela '{r.name}' tex='{(mt != null ? mt.name : "null")}' projetada={proj:0.0000} plana(catÃ¡logo)={plana:0.0000} razÃ£o={proj / plana:0.0000} (lote 2 = 0,9845) " +
                  $"escala nÃ³={s.ToString("F4")} tail={p.tail} brilho={(km.GetComponentInParent<BrilhoSedaLote2>() != null || km.GetComponentInChildren<BrilhoSedaLote2>(true) != null)} " +
                  $"estado={p.state} linha={p.lineLength:0} alt={p.position.y - jog.transform.position.y:0.0} dist={Vector3.Distance(p.position, Camera.main.transform.position):0}";
          }
          if (!Seguro(j)) { LimparControlesTeste(); return; } System.IO.File.AppendAllText(VOO, $"{id} ({sk?.nome}) | ModeloAtual={p.ModeloAtual} | {med}\n"); LimparControlesTeste();
        }); });
        return $"voo {id}: lanÃ§ado; fotos em 1,2 s e 14 s; medida em voo.txt";
      }
    }
    return "modo desconhecido: " + modo;
  }
}

