// T6 pedido 12/12b — prova DENTRO de um Play já aberto (cidade carregada, SemGravar). ARG = "modo|id|foto":
//  loja|<skinId>|<foto>    abre a Reelo Pipas (aba pipas), seleciona o cartão da skin, foto 2 s depois (ícones prontos)
//  comprar|<skinId>|-      compra pelo botão real (acao.onClick) e mede saldo antes/depois
//  bag|<skinId>|<foto>     fecha a loja, abre a bag, seleciona o cartão da coleção da skin, foto 2 s depois
//  empinar|<skinId>|-      na bag, "Empinar esta" pelo botão real; fecha a bag
//  voar|<skinId>|<foto>    lança a pipa e dá linha (SoltarTeste/PilotoTeste); foto "perto" a 1,2 s e "<foto>" a ~14 s; mede a vela
// Fotos em production/qa/evidence/pedido-2026-12-12b/t6/. Resultado do voo em t6_pipas/voo.txt. Sem câmera temporária.
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARG = "@ARG@";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-12b/t6/";
  const string VOO = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t6_pipas/voo.txt";
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Set(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);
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
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    var a = ARG.Split('|'); string modo = a[0], id = a.Length > 1 ? a[1] : "", foto = a.Length > 2 ? a[2] : "";
    var j = Object.FindFirstObjectByType<Jogo>(); var est = (EstadoDemo)Get(j, "estado");
    var inv = Object.FindFirstObjectByType<Inventario>(FindObjectsInactive.Include);
    var sk = Catalogo.De(id);
    switch (modo) {
      case "loja": {
        // (introConcluida saiu do EstadoDemo com a T7: a loja abre direto)
        if (!inv.Aberto || (string)Get(inv, "modoLoja") != "pipas") { if (inv.Aberto) inv.Fechar(); Call(j, "AbrirLoja", "pipas"); }
        Set(inv, "aba", "pipas"); Call(inv, "Redesenhar");
        var l = Itens(inv); int i = l.FindIndex(x => x.id == id);
        if (i < 0) return "ERRO: cartão não está na loja: " + id;
        Call(inv, "Selecionar", l[i]);
        Depois(2f, () => Foto(foto));
        string viz = string.Join(" ; ", l.Skip(System.Math.Max(0, i - 1)).Take(3).Select(x => x.nome + " " + x.preco));
        return $"loja: '{l[i].nome}' preço={l[i].preco} posição {i + 1}/{l.Count} (vizinhos: {viz}) estado='{((UnityEngine.UI.Text)Get(inv, "estadoSel")).text}' botão='{Txt(Get(inv, "acao"))}' ativo={((UnityEngine.UI.Button)Get(inv, "acao")).interactable} | foto {foto}";
      }
      case "comprar": {
        int c0 = est.reeloCoins; bool tinha = est.equip.skins.Contains(id);
        var pe = Equip.PipaEquipada(est.equip); int nivel0 = pe != null ? pe.nivel : -1;
        ((UnityEngine.UI.Button)Get(inv, "acao")).onClick.Invoke();
        pe = Equip.PipaEquipada(est.equip);
        return $"comprar {id}: tinha={tinha} coins {c0} -> {est.reeloCoins} (pago {c0 - est.reeloCoins}, preço {sk?.preco}) | na coleção={est.equip.skins.Contains(id)} | skin da equipada='{pe?.skin}' nível {nivel0}->{pe?.nivel} | msg='{((UnityEngine.UI.Text)Get(inv, "mensagem")).text}'";
      }
      case "bag": {
        if (inv.Aberto) inv.Fechar();
        inv.Abrir(); Set(inv, "aba", "itens"); Call(inv, "Redesenhar");
        var l = Itens(inv);
        var p40 = l.Where(x => (x.modeloRef ?? "").Contains("-P40_")).Select(x => x.nome).ToArray();
        var c = l.FirstOrDefault(x => x.id == "pp_bag_" + id);
        var pe = Equip.PipaEquipada(est.equip);
        if (c != null) Call(inv, "Selecionar", c);
        Depois(2f, () => Foto(foto));
        return $"bag: equipada skin='{pe?.skin}' ({Catalogo.De(pe?.skin ?? "")?.nome}) | cartões P40 na bag ({p40.Length}): {string.Join(", ", p40)} | selecionado={(c != null ? c.nome : "(é a equipada / não está)")} botão='{Txt(Get(inv, "acao"))}' | foto {foto}";
      }
      case "empinar": {
        var l = Itens(inv); var c = l.FirstOrDefault(x => x.id == "pp_bag_" + id);
        if (c == null) return "ERRO: sem cartão pp_bag_" + id;
        Call(inv, "Selecionar", c); ((UnityEngine.UI.Button)Get(inv, "acao")).onClick.Invoke();
        var pe = Equip.PipaEquipada(est.equip); string m = ((UnityEngine.UI.Text)Get(inv, "mensagem")).text;
        inv.Fechar();
        return $"empinar {id}: skin da equipada='{pe?.skin}' msg='{m}'";
      }
      case "icones": {   // ícone de UI das 15 (VitrinePrevia: RenderTexture por item) — formato e tamanho (sem compressão = ARGB32)
        var rts = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(r => r.name.StartsWith("icone_") && r.name.Contains("pipa_p40_")).OrderBy(r => r.name).ToArray();
        int sem = rts.Count(r => r.format == RenderTextureFormat.ARGB32 && !GraphicsFormatUtilityComp(r));
        return $"ícones P40: {rts.Length} | sem compressão (ARGB32): {sem} | " + string.Join(" ; ", rts.Select(r => $"{r.name} {r.width}x{r.height} {r.graphicsFormat} mips={r.useMipMap}"));
      }
      case "cor": {   // id = lista separada por vírgula. Cor média (pixels da pipa, alfa>0,5) do ícone já pronto (RT da vitrine) × do PNG dela.
        var sbc = new System.Text.StringBuilder();
        foreach (var sid in id.Split(',')) {
          var s2 = Catalogo.De(sid); var inf = PipasModelos.De(s2?.modeloRef ?? "");
          var rt = Resources.FindObjectsOfTypeAll<RenderTexture>().FirstOrDefault(r => r.name == "icone_" + sid);
          if (rt == null || inf == null) { sbc.Append($"{sid}: sem ícone/sem info ; "); continue; }
          var prev = RenderTexture.active; RenderTexture.active = rt;
          var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = prev;
          var ci = Media(t.GetPixels(), out int ni); Object.Destroy(t);
          string png = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/PipasModelos/" + inf.modelo + ".png";
          var tp = new Texture2D(2, 2); tp.LoadImage(System.IO.File.ReadAllBytes(png)); var cp = Media(tp.GetPixels(), out int np); Object.Destroy(tp);
          Color.RGBToHSV(ci, out _, out float si, out float vi); Color.RGBToHSV(cp, out _, out float sp, out float vp);
          sbc.Append($"{sid}: ícone #{ColorUtility.ToHtmlStringRGB(ci)} S={si:0.00} V={vi:0.00} | PNG #{ColorUtility.ToHtmlStringRGB(cp)} S={sp:0.00} V={vp:0.00} | razão S={si / sp:0.00} V={vi / vp:0.00} ; ");
        }
        return sbc.ToString();
      }
      case "salvar": {   // E4 (save de TESTE): grava o estado atual (as 15 compradas, uma aplicada)
        EstadoDemo.SemGravar = false; UnityEditor.SessionState.EraseString("PV_SemGravarAte"); est.Salvar(); EstadoDemo.SemGravar = true;
        var pe = Equip.PipaEquipada(est.equip);
        return $"salvo (teste): skins P40={est.equip.skins.Count(x => x.StartsWith("pipa_p40_"))} equipada skin='{pe?.skin}'";
      }
      case "conferir": {   // E4 depois de sair e voltar
        var pe = Equip.PipaEquipada(est.equip); var p = (Pipa)Get(j, "pipa");
        return $"após recarregar: skins P40={est.equip.skins.Count(x => x.StartsWith("pipa_p40_"))} ({string.Join(",", est.equip.skins.Where(x => x.StartsWith("pipa_p40_")))}) | equipada skin='{pe?.skin}' | pipa ModeloAtual={p.ModeloAtual}";
      }
      case "skin": {   // 2ª rodada (voo): a compra e o "Empinar esta" já foram provados pelos botões na 1ª; aqui só veste a equipada (SemGravar)
        var pe = Equip.PipaEquipada(est.equip); if (!est.equip.skins.Contains(id)) est.equip.skins.Add(id);
        pe.skin = id; pe.material = sk.material; Call(j, "AplicarPipaEquipada");
        var p = (Pipa)Get(j, "pipa"); return $"skin {id}: ModeloAtual={p.ModeloAtual}";
      }
      case "irpipas": {   // rua da Reelo Pipas (porta de fora) e, só no teste (SemGravar), a pipa equipada sem o rasgo para poder voar
        var jog0 = Object.FindFirstObjectByType<Jogador>(); var pos = (Vector3)Get(j, "lojaPipas");
        var pe = Equip.PipaEquipada(est.equip); bool rasg = pe != null && pe.rasgada; if (pe != null) pe.rasgada = false;
        jog0.Teleportar(pos); Call(j, "AplicarPipaEquipada");
        return $"jogador na Reelo Pipas {pos} | rasgada antes={rasg} (teste: desfeito só nesta sessão SemGravar)";
      }
      case "voar": {
        var p = (Pipa)Get(j, "pipa"); var jog = Object.FindFirstObjectByType<Jogador>();
        var rig = (CameraRig)Get(j, "rig"); if (rig != null) rig.primeiraPessoa = false;
        if (p.state != EstadoPipa.Guardada) p.Guardar();
        p.Lancar(jog.PosicaoMao()); Set(j, "empinando", true);
        Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; Jogo.SoltarTeste = true;
        Depois(1.2f, () => { Foto(foto + "_perto"); Depois(8f, () => {
          Foto(foto); Jogo.SoltarTeste = null;
          var km = (Transform)Get(p, "kiteMesh"); var r = km != null ? km.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(x => x.GetComponent<MeshFilter>() != null) : null;
          string med = "sem renderer";
          if (r != null) {
            var b = r.GetComponent<MeshFilter>().sharedMesh.bounds.size; var s = r.transform.localScale;
            var info = PipasModelos.De(sk?.modeloRef ?? "");
            float proj = b.x * s.x / (b.y * s.y), plana = info != null ? info.largura / info.altura : 0f;
            var mt = r.sharedMaterial != null ? r.sharedMaterial.mainTexture : null;
            med = $"vela '{r.name}' tex='{(mt != null ? mt.name : "null")}' projetada={proj:0.0000} plana(catálogo)={plana:0.0000} razão={proj / plana:0.0000} (lote 2 = 0,9845) " +
                  $"escala nó={s.ToString("F4")} tail={p.tail} brilho={(km.GetComponentInParent<BrilhoSedaLote2>() != null || km.GetComponentInChildren<BrilhoSedaLote2>(true) != null)} " +
                  $"estado={p.state} linha={p.lineLength:0} alt={p.position.y - jog.transform.position.y:0.0} dist={Vector3.Distance(p.position, Camera.main.transform.position):0}";
          }
          System.IO.File.AppendAllText(VOO, $"{id} ({sk?.nome}) | ModeloAtual={p.ModeloAtual} | {med}\n");
        }); });
        return $"voo {id}: lançado; fotos em 1,2 s e 14 s; medida em voo.txt";
      }
    }
    return "modo desconhecido: " + modo;
  }
}
