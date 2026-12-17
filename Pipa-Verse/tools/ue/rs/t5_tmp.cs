using UnityEngine; using UnityEngine.UI; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Text;
// 18/11/2026 (T5): prova no Play das abas da Reelo Pipas (e das outras lojas), da pipa básica grátis e dos carretéis novos na mão.
// ARG: entrar:<loja> · abas · gratis · carreteis · voar · sair · estado. Fotos em production/qa/evidence/pedidos_2026-11-18/t5/.
// Teste em memória: EstadoDemo.SemGravar = true (o save do Eduardo não é gravado); carteira posta em 450 RC como no vídeo.
public static class Script {
  const string ARG = "zoom:4";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static object M(object o, string n, params object[] a) { for (var t = o.GetType(); t != null; t = t.BaseType) { var m = t.GetMethod(n, F); if (m != null) return m.Invoke(o, a); } return null; }
  const string D = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t5/";
  static IEnumerator Foto(string nome) {
    yield return null; yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes(D + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
  }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
  static void Log(string s) { System.IO.File.AppendAllText(D + "relatorio_play.txt", System.DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    System.IO.Directory.CreateDirectory(D);
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var inv = (PipaVerse.Demo.Inventario)G(jogo, "inventario");
    var est = (PipaVerse.Demo.EstadoDemo)G(jogo, "estado");
    var eq = est.equip;
    string a = ARG, arg2 = "";
    int k = a.IndexOf(':'); if (k > 0) { arg2 = a.Substring(k + 1); a = a.Substring(0, k); }
    switch (a) {
      case "estado": {
        var p = PipaVerse.Demo.Equip.PipaEquipada(eq); var c = PipaVerse.Demo.Equip.CarretelEquipado(eq);
        return $"coins={est.reeloCoins} rubis={est.reeloRubis} pipa={(p == null ? "nenhuma" : p.nome + "/" + p.origem + "/" + p.local + "/nv" + p.nivel)} carretel={(c == null ? "nenhum" : c.nome)} " +
               $"interior={G(jogo, "interiorAtual")} cena={G(jogo, "cenaLoja")} aberto={inv.Aberto} aba={G(inv, "aba")} itens={eq.itens.Count}";
      }
      case "entrar": {
        est.introConcluida = true;
        if (G(jogo, "interiorAtual") as string != arg2) { M(jogo, "EntrarInterior", arg2); return "entrando em " + arg2 + " (chame de novo para abrir o painel)"; }
        est.reeloCoins = 450; est.reeloRubis = 300;
        M(jogo, "AbrirLoja", arg2); return $"painel {arg2} aberto, cena={G(jogo, "cenaLoja")} modoCena={G(inv, "modoCena")}";
      }
      case "limpar": {
        var dlg = G(jogo, "dialogo") as PipaVerse.Demo.Dialogo; bool tinha = dlg != null && dlg.Ativo; if (tinha) dlg.Cancelar();
        var cam = Camera.main; var jp = j.transform.position;
        return $"dialogo={tinha} cam={(cam ? cam.transform.position.ToString("F1") : "null")} jogador={jp:F1} dist={(cam ? Vector3.Distance(cam.transform.position, jp) : -1):F1} rig={G(jogo, "rig")} camCenaPronta={G(jogo, "camCenaPronta")}";
      }
      case "avatar": {
        var av = G(jogo, "avatarJogador"); var cam = Camera.main;
        var sb = new StringBuilder($"pronto={M(av, "get_Pronto")} raiz={M(av, "get_Raiz")} ");
        var raiz = M(av, "get_Raiz") as Transform;
        if (raiz) { int n = 0, on = 0; foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { n++; if (r.enabled && r.gameObject.activeInHierarchy) on++; } sb.Append($"renderers={n} ligados={on} pos={raiz.position:F2} layer={raiz.gameObject.layer} "); }
        if (cam) sb.Append($"camFwd={cam.transform.forward:F2} paraJog={(j.transform.position - cam.transform.position).normalized:F2} mask={cam.cullingMask}");
        return sb.ToString();
      }
      case "zoom": {   // arg2 = nível do carretel: seleciona na aba Carretéis e grava a tela em 4x (para o recorte das mãos)
        IEnumerator R() {
          ((Button)((IList)G(inv, "botoesAbaPipas"))[2]).onClick.Invoke(); yield return Esperar(1.0f);
          foreach (PipaVerse.Demo.Catalogo.Item it in (IList)M(inv, "Itens")) if (it.oferta == "comprar" && it.nivel.ToString() == arg2) M(inv, "Selecionar", it);
          yield return Esperar(2.0f); yield return new WaitForEndOfFrame();
          var tx = ScreenCapture.CaptureScreenshotAsTexture(4); System.IO.File.WriteAllBytes(D + "zoom4x_nivel" + arg2 + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
          Log("zoom " + arg2 + " pronto");
        }
        j.StartCoroutine(R()); return "zoom " + arg2;
      }
      case "voar": {   // arg2 = nível: carretel com linha + pipa do mesmo nível equipados, solta a pipa e fotografa (4x)
        int n = int.Parse(arg2);
        eq.maiorNivel = 10;
        eq.pipa = ""; var c = PipaVerse.Demo.Equip.CriarCarretelComLinha(eq, n, "teste_t5"); PipaVerse.Demo.Equip.EquiparCarretel(eq, c, out var m1);
        var p = PipaVerse.Demo.Equip.CriarPipa(eq, n, "teste_t5"); PipaVerse.Demo.Equip.EquiparPipa(eq, p, out var m2);
        M(jogo, "AplicarPipaEquipada");
        var car = j.personagem != null ? j.personagem.carretel : null;
        IEnumerator R() {
          var pipa = (PipaVerse.Pipa)G(jogo, "pipa");
          for (int t = 0; t < 4; t++) {
            if (pipa.state != PipaVerse.EstadoPipa.Voando) { pipa.Guardar(); S(jogo, "empinando", false); yield return Esperar(0.5f); pipa.Lancar(j.PosicaoMao()); S(jogo, "empinando", true); }
            for (int k = 0; k < 3 && pipa.state == PipaVerse.EstadoPipa.Voando; k++) { PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(0.4f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.0f); }
            if (pipa.state == PipaVerse.EstadoPipa.Voando) break;
          }
          yield return Esperar(2f);
          var sb = new StringBuilder();
          if (car != null) foreach (var r in car.GetComponentsInChildren<Renderer>()) { }
          var man = car != null ? (Transform)G(car, "manivela") : null; var cas = car != null ? (Transform)G(car, "caseiro") : null;
          Log($"voar {n}: pipa={pipa.state} carretel={PipaVerse.Demo.Equip.CarretelEquipado(eq)?.nome} manivelaAtiva={(man ? man.gameObject.activeInHierarchy : false)} caseiro={(cas ? cas.name + " ativo=" + cas.gameObject.activeInHierarchy : "nenhum")} raio={G(car, "RaioTambor")} pos={(man ? man.position.ToString("F2") : "")}");
          var rig = (PipaVerse.CameraRig)G(jogo, "rig");
          for (int q = 0; q < 5; q++) { var dl = G(jogo, "dialogo") as PipaVerse.Demo.Dialogo; if (dl != null && dl.Ativo) dl.Cancelar(); yield return Esperar(0.2f); }
          if (man) { var fr = (j.transform.forward + j.transform.right * 0.35f + Vector3.up * 0.25f).normalized; rig.retrato = (man.position, fr, 0.75f); }
          for (int q = 0; q < 8; q++) { var dl = G(jogo, "dialogo") as PipaVerse.Demo.Dialogo; if (dl != null && dl.Ativo) dl.Cancelar(); if (man) rig.retrato = (man.position, (j.transform.forward - j.transform.right * 0.25f + Vector3.up * 0.1f).normalized, 1.3f); yield return null; } yield return new WaitForEndOfFrame();
          var tx = ScreenCapture.CaptureScreenshotAsTexture(2); System.IO.File.WriteAllBytes(D + "voar_nivel" + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
          rig.retrato = null;
          Log("voar " + n + " pronto");
        }
        j.StartCoroutine(R()); return $"voar {n}: {m1} {m2}";
      }
      case "reabrir": { inv.Fechar(); M(jogo, "AbrirLoja", arg2); return $"reaberto {arg2} cena={G(jogo, "cenaLoja")}"; }
      case "foto": { IEnumerator R() { yield return Foto(arg2); } j.StartCoroutine(R()); return "foto " + arg2; }
      case "sair": { if (inv.Aberto) inv.Fechar(); M(jogo, "SairInterior"); return "saiu"; }
      case "abas": {
        string loja = (string)G(inv, "modoLoja");
        string[] abas = loja == "pipas" ? (string[])G(inv, "AbasPipas") : loja == "roupas" ? (string[])G(inv, "AbasRoupas") : (string[])G(inv, "Abas");
        var botoes = (IList)G(inv, loja == "pipas" ? "botoesAbaPipas" : loja == "roupas" ? "botoesAbaRoupas" : "botoesAba");
        IEnumerator Rot() {
          for (int i = 0; i < abas.Length; i++) {
            ((Button)botoes[i]).onClick.Invoke(); yield return Esperar(1.6f);
            var rolar = (ScrollRect)G(inv, "rolar"); Canvas.ForceUpdateCanvases();
            float hc = rolar.content.rect.height, hv = rolar.viewport != null ? rolar.viewport.rect.height : ((RectTransform)rolar.transform).rect.height;
            int pag = Mathf.Clamp(Mathf.CeilToInt(hc / Mathf.Max(1f, hv * 0.9f)), 1, 6);
            var itens = (IList)M(inv, "Itens"); var nomes = new StringBuilder();
            foreach (PipaVerse.Demo.Catalogo.Item it in itens) nomes.Append(it.nome).Append(" [").Append((string)M(inv, "Etiqueta", it, false, false)).Append("]; ");
            Log($"{loja} aba {abas[i]}: {itens.Count} itens, {pag} pág. → {nomes}");
            for (int p = 0; p < pag; p++) {
              rolar.verticalNormalizedPosition = pag == 1 ? 1f : 1f - (float)p / (pag - 1);
              yield return Esperar(0.6f); yield return Foto($"{loja}_{i + 1}_{abas[i]}_{p + 1}");
            }
          }
          Log(loja + " abas: pronto");
        }
        j.StartCoroutine(Rot()); return "fotos das abas de " + loja + " iniciadas";
      }
      case "gratis": {
        IEnumerator Rot() {
          // perde a pipa (como a não recolhida em 5 min): vai para a loja; o jogador fica sem pipa na bag
          var p0 = PipaVerse.Demo.Equip.PipaEquipada(eq);
          if (p0 != null) PipaVerse.Demo.Equip.MandarParaLoja(eq, p0);
          Log($"sem pipa: SemPipaParaSoltar={PipaVerse.Demo.Equip.SemPipaParaSoltar(eq)} equipada={(PipaVerse.Demo.Equip.PipaEquipada(eq)?.nome ?? "nenhuma")} coins={est.reeloCoins}");
          ((Button)((IList)G(inv, "botoesAbaPipas"))[0]).onClick.Invoke(); yield return Esperar(1.5f);
          var itens = (IList)M(inv, "Itens"); PipaVerse.Demo.Catalogo.Item gr = null;
          foreach (PipaVerse.Demo.Catalogo.Item it in itens) if (it.oferta == "gratis") gr = it;
          M(inv, "Selecionar", gr); yield return Esperar(2.0f); yield return Foto("gratis_1_antes");
          var botao = (Button)G(inv, "acao"); Log($"botão: '{botao.GetComponentInChildren<Text>().text}' ativo={botao.interactable}");
          botao.onClick.Invoke(); yield return Esperar(1.5f);
          var p = PipaVerse.Demo.Equip.PipaEquipada(eq);
          Log($"depois: equipada={(p == null ? "nenhuma" : p.nome + " nv" + p.nivel + " origem=" + p.origem + " desmontavel=" + PipaVerse.Demo.Equip.Desmontavel(p))} coins={est.reeloCoins} " +
              $"podeEmpinar={PipaVerse.Demo.Equip.PodeEmpinar(eq, out var mot)} ({mot}) msg='{((Text)G(inv, "mensagem")).text}'");
          yield return Foto("gratis_2_depois");
          // 2ª vez: já tem pipa → botão desligado
          M(inv, "Selecionar", gr); yield return Esperar(0.8f);
          Log($"2ª vez: '{botao.GetComponentInChildren<Text>().text}' ativo={botao.interactable}");
          yield return Foto("gratis_3_ja_tem");
          Log("gratis: pronto");
        }
        j.StartCoroutine(Rot()); return "teste da pipa grátis iniciado";
      }
      case "carreteis": {
        IEnumerator Rot() {
          ((Button)((IList)G(inv, "botoesAbaPipas"))[2]).onClick.Invoke(); yield return Esperar(1.5f);
          var itens = (IList)M(inv, "Itens");
          foreach (PipaVerse.Demo.Catalogo.Item it in itens) {
            if (it.oferta != "comprar") continue;
            M(inv, "Selecionar", it); yield return Esperar(2.2f);
            var obj = G(jogo, "objetoNaMao") as GameObject;
            var sb = new StringBuilder();
            if (obj != null) foreach (var r in obj.GetComponentsInChildren<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) sb.Append(r.name).Append(' ');
            Log($"na mão: {it.nome} → objeto={(obj != null ? obj.name : "null")} visíveis: {sb}");
            yield return Foto($"carretel_mao_nivel{it.nivel}");
          }
          Log("carreteis: pronto");
        }
        j.StartCoroutine(Rot()); return "fotos dos carretéis na mão iniciadas";
      }
    }
    return "ARG desconhecido: " + ARG;
  }
}
