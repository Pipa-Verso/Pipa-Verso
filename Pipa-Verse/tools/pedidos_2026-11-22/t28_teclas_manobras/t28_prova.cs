// 22/11/2026 T28 — PROVA das teclas de manobra Q E R T (Eduardo: "vai ser Q, E, R, T", vídeo "Teclas de manobras").
// Rodar com o Play aberto e a cidade carregada (db_entrar_cidade + db_modo_livre): bash tools/rs.sh <este> 30.
// O roteiro roda ~70 s numa corrotina do Jogador e escreve tools/pedidos_2026-11-22/t28_teclas_manobras/prova.txt;
// fotos em production/qa/evidence/pedidos_2026-11-22/t28_teclas_manobras/.
// As teclas são apertadas DE VERDADE no Input System (InputState.Change no teclado, antes de cada update dinâmico): o jogo lê
// pelo caminho normal (Entrada → JogoManobras → Pedalar/Skate/ManobraPipa). Estado só em memória (EstadoDemo.SemGravar).
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t28_teclas_manobras/";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t28_teclas_manobras/";
  static readonly HashSet<Key> seg = new HashSet<Key>();
  static StringBuilder log; static int ok, falha;
  static InputSettings.EditorInputBehaviorInPlayMode antesEd; static InputSettings.BackgroundBehavior antesBg;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static void S(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  static void Item(bool passou, string txt) { if (passou) ok++; else falha++; log.AppendLine((passou ? "OK     " : "FALHA  ") + txt); }
  static void Antes() { if (InputState.currentUpdateType != InputUpdateType.Dynamic) return; var kb = Keyboard.current; if (kb == null) return; InputState.Change(kb, new KeyboardState(seg.ToArray()), InputUpdateType.Dynamic); }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg == null) return "sem Jogo";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
    PipaVerse.Demo.EstadoDemo.SemGravar = true; Application.runInBackground = true;
    System.IO.Directory.CreateDirectory(FOTOS);
    log = new StringBuilder(); ok = 0; falha = 0; seg.Clear();
    antesEd = InputSystem.settings.editorInputBehaviorInPlayMode; antesBg = InputSystem.settings.backgroundBehavior;
    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    InputSystem.onBeforeUpdate -= Antes; InputSystem.onBeforeUpdate += Antes;
    j.StartCoroutine(Rodar(jg, j)); j.StartCoroutine(SemDialogoSempre(jg));
    return "prova T28 começou (~70 s): " + PASTA + "prova.txt";
  }

  static void Fim() {
    seg.Clear(); InputSystem.onBeforeUpdate -= Antes;
    try { var kb = Keyboard.current; if (kb != null) InputState.Change(kb, new KeyboardState()); } catch { }
    InputSystem.settings.editorInputBehaviorInPlayMode = antesEd; InputSystem.settings.backgroundBehavior = antesBg;
    PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Skate.FrenteTeste = null; PipaVerse.Jogo.SoltarTeste = null;
    log.AppendLine($"\nRESULTADO: {ok} OK, {falha} FALHA  ({System.DateTime.Now:dd/MM HH:mm:ss})");
    System.IO.File.WriteAllText(PASTA + "prova.txt", log.ToString());
  }

  static IEnumerator Q(int n) { for (int i = 0; i < n; i++) yield return null; }
  static IEnumerator Esperar(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
  /// <summary>Aperta e solta (3 quadros apertada). segurar &gt; 0 = segura esse tempo.</summary>
  static IEnumerator Tecla(Key k, float segurar = 0f) {
    seg.Add(k); if (segurar > 0f) yield return Esperar(segurar); else yield return Q(3);
    seg.Remove(k); yield return Q(2);
  }
  static IEnumerator Foto(string nome) {
    yield return null; yield return new WaitForEndOfFrame();
    var tx = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes(FOTOS + nome + ".png", tx.EncodeToPNG());
    // recorte do canto do minimapa (direita embaixo) em 2x, para ler as letras dos círculos
    int w = tx.width, h = tx.height, cw = Mathf.Min(w, 560), ch = Mathf.Min(h, 460);
    var px = tx.GetPixels(w - cw, 0, cw, ch); var rc = new Texture2D(cw, ch, TextureFormat.RGBA32, false); rc.SetPixels(px); rc.Apply();
    System.IO.File.WriteAllBytes(FOTOS + nome + "_recorte.png", rc.EncodeToPNG());
    Object.Destroy(tx); Object.Destroy(rc);
    log.AppendLine($"  foto {nome}.png (+ _recorte)");
  }
  static string Letras(object barra) { var l = G(barra, "letras") as UnityEngine.UI.Text[]; return l == null ? "?" : string.Join(" ", l.Select(x => x != null ? x.text : "-")); }
  static bool BarraVisivel(object barra) { var mb = barra as MonoBehaviour; if (mb == null) return false; var l = G(barra, "letras") as UnityEngine.UI.Text[]; return l != null && l[0] != null && l[0].gameObject.activeInHierarchy; }

  static Vector3 Reta(PipaVerse.Jogador J, out Vector3 dir, out float livreMax) {
    var p0 = J.Posicao; Vector3 p = p0, melhor = Vector3.forward; float melhorLivre = 0f;
    for (float r = 0f; r <= 120f && melhorLivre < 30f; r += 6f)
      for (int a = 0; a < (r == 0f ? 1 : 24) && melhorLivre < 30f; a++) {
        var c0 = p0 + Quaternion.Euler(0, a * 15f, 0) * Vector3.forward * r;
        if (!Physics.Raycast(c0 + Vector3.up * 3f, Vector3.down, out var gh, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
        var pc = gh.point + Vector3.up * 0.05f;
        if (r > 0f && Physics.CheckCapsule(pc + Vector3.up * 0.45f, pc + Vector3.up * 1.6f, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
        for (int k = 0; k < 16; k++) {
          var d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; float livre = 45f;
          if (Physics.CapsuleCast(pc + d * 0.8f + Vector3.up * 0.45f, pc + d * 0.8f + Vector3.up * 1.6f, 0.4f, d, out var h, 45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) livre = h.distance;
          for (float s2 = 2f; s2 < livre; s2 += 2f) {
            var q = pc + d * s2 + Vector3.up * 1.5f;
            if (!Physics.Raycast(q, Vector3.down, out var c, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(c.point.y - pc.y) > 0.12f) { livre = s2 - 2f; break; } }
          if (livre > melhorLivre) { melhorLivre = livre; melhor = d; p = pc; } } }
    dir = melhor; livreMax = melhorLivre; return p;
  }

  static bool rodando; public static int dialogosFechados;
  static IEnumerator SemDialogoSempre(PipaVerse.Jogo jg) {
    rodando = true; dialogosFechados = 0;
    while (rodando) { var d = G(jg, "dialogo") as PipaVerse.Demo.Dialogo; if (d != null && d.Ativo) { d.Cancelar(); dialogosFechados++; } PipaVerse.Historia.MotorHistoria.EmCena = false; yield return null; }
  }
  static IEnumerator Rodar(PipaVerse.Jogo jg, PipaVerse.Jogador J) {
    var etapa = "início";
    var run = Etapas(jg, J, s => etapa = s);
    while (true) {
      object cur; bool tem;
      try { tem = run.MoveNext(); cur = tem ? run.Current : null; }
      catch (System.Exception e) { log.AppendLine($"ERRO na etapa {etapa}: {e}"); falha++; break; }
      if (!tem) break;
      yield return cur;
    }
    rodando = false; log.AppendLine($"(diálogos da missão fechados pelo teste: {dialogosFechados})"); Fim();
  }

  static IEnumerator Etapas(PipaVerse.Jogo jg, PipaVerse.Jogador J, System.Action<string> E) {
    log.AppendLine($"T28 prova das teclas de manobra {System.DateTime.Now:dd/MM/yyyy HH:mm:ss}");
    log.AppendLine($"Entrada.TECLAS_MANOBRAS = {PipaVerse.Entrada.LetrasVagas()} | inventário = {PipaVerse.Entrada.NomeTeclaInventario}");
    Item(PipaVerse.Entrada.LetrasVagas() == "Q E R T", "as 4 vagas são Q E R T, nesta ordem");
    var est = (PipaVerse.Demo.EstadoDemo)G(jg, "estado");
    var ped = J.GetComponent<PipaVerse.Pedalar>(); var sk = J.GetComponent<PipaVerse.Skate>();
    var pipa = (PipaVerse.Pipa)G(jg, "pipa"); var mp = (PipaVerse.ManobraPipa)G(jg, "manobraPipa");
    var dlg = G(jg, "dialogo") as PipaVerse.Demo.Dialogo;
    void SemDialogo() { if (dlg != null && dlg.Ativo) dlg.Cancelar(); PipaVerse.Historia.MotorHistoria.EmCena = false; }
    SemDialogo();
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (hud) hud.EsconderInicio = true;
    // vagas de teste (só em memória): bike 3 de uma vez + 1 de laço; skate 3 do ar + 1 do chão; pipa 4 roteiros curtos
    string[] vBike = { "hop_180", "endo", "one_hander", "manual" }, vSk = { "kickflip", "pop_shove_it", "heelflip", "manual" }, vPi = { "dar_tapa", "bracada", "retao", "cabecada" };
    var bikeEq0 = est.bike.equipadas.ToList(); var skEq0 = est.skate?.equipadas?.ToList();
    est.bike.equipadas = vBike.ToList(); foreach (var id in vBike) if (!est.bike.colecao.Contains(id)) est.bike.colecao.Add(id);
    PipaVerse.Demo.SkateLoja.Normalizar(est.skate); est.skate.equipadas = vSk.ToList(); foreach (var id in vSk) if (!est.skate.colecao.Contains(id)) est.skate.colecao.Add(id);
    est.pipaManobras ??= new PipaVerse.Demo.EstadoPipaManobras(); PipaVerse.Demo.PipaManobras.Normalizar(est.pipaManobras);
    est.pipaManobras.equipadas = vPi.ToList(); foreach (var id in vPi) if (!est.pipaManobras.colecao.Contains(id)) est.pipaManobras.colecao.Add(id);
    Key[] novas = { Key.Q, Key.E, Key.R, Key.T }, velhas = { Key.J, Key.I, Key.K, Key.L };

    // ================================================================ BIKE
    E("bike"); log.AppendLine("\n== BIKE ==");
    var p = Reta(J, out var dir, out var livre); log.AppendLine($"reta: {p:F1} → {dir:F2}, {livre:0} m livres");
    if (pipa.Active) { pipa.Guardar(); yield return Q(2); }
    var bike = PipaVerse.Bicicleta.Todos.Where(b => !b.Montada).OrderBy(b => (b.transform.position - J.Posicao).sqrMagnitude).FirstOrDefault();
    if (bike == null) { Item(false, "nenhuma bike no mundo"); yield break; }
    float yaw = PipaVerse.Tri.YawDe(dir);
    bike.Estacionar(p + dir * 0.6f + Vector3.up * 0.05f, yaw); J.Teleportar(p - dir * 0.2f + Vector3.Cross(Vector3.up, dir) * 0.5f); J.facing = yaw;
    yield return Esperar(0.6f);
    // subir: E a pé (não é vaga) — prova que o E continua montando
    yield return Tecla(Key.E); yield return Esperar(2.2f);
    Item(ped.Ativo, $"a pé, E perto da bike: montou (pedalar.Ativo={ped.Ativo})");
    if (!ped.Ativo) { ped.AlternarMontar(true); yield return Esperar(2.2f); }
    var barra = G(jg, "barraManobras");
    yield return Esperar(0.3f);
    Item(BarraVisivel(barra) && Letras(barra) == "Q E R T", $"HUD da bike: círculos visíveis={BarraVisivel(barra)}, letras = {Letras(barra)}");
    yield return Foto("t28_hud_bike");
    var ini = J.transform.position; float yaw0 = (float)G(ped, "yaw");
    for (int i = 0; i < 4; i++) {
      SemDialogo();
      ped.GetType().GetMethod("MoverJogador", F).Invoke(ped, new object[] { ini }); S(ped, "yaw", yaw0); S(ped, "v", 0f);
      PipaVerse.Pedalar.FrenteTeste = 1f; yield return Esperar(1.3f);
      var c = PipaVerse.ManobraBmx.De(PipaVerse.ManobraBmx.IdClipe(vBike[i]));
      string viu = null; float v0 = (float)G(ped, "v");
      seg.Add(novas[i]);
      for (float t = 0; t < (c.laco ? 0.9f : 0.5f); t += Time.unscaledDeltaTime) { yield return null; if (viu == null && ped.ManobraAtual != null) viu = ped.ManobraAtual; }
      seg.Remove(novas[i]); PipaVerse.Pedalar.FrenteTeste = 0f;
      Item(viu == PipaVerse.ManobraBmx.IdClipe(vBike[i]) && ped.Ativo, $"bike: tecla {novas[i]} (vaga {i + 1}{(c.laco ? ", segurada" : "")}) → manobra {viu ?? "nenhuma"} (esperado {vBike[i]}), v={v0:0.0} m/s, continua na bike={ped.Ativo}");
      if (i == 0) yield return Foto("t28_bike_Q_" + vBike[i]);
      for (float t = 0; t < 3.5f && ped.ManobraAtual != null; t += Time.unscaledDeltaTime) yield return null;
      yield return Esperar(0.3f);
    }
    // teclas antigas: nada
    for (int i = 0; i < 4; i++) {
      ped.GetType().GetMethod("MoverJogador", F).Invoke(ped, new object[] { ini }); S(ped, "yaw", yaw0); S(ped, "v", 0f);
      PipaVerse.Pedalar.FrenteTeste = 1f; yield return Esperar(1.0f);
      string viu = null; seg.Add(velhas[i]);
      for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { yield return null; if (viu == null && ped.ManobraAtual != null) viu = ped.ManobraAtual; }
      seg.Remove(velhas[i]); PipaVerse.Pedalar.FrenteTeste = 0f;
      Item(viu == null && ped.Ativo, $"bike: tecla antiga {velhas[i]} → {viu ?? "nada"} (esperado nada), continua na bike={ped.Ativo}");
      yield return Esperar(0.2f);
    }
    // F desce (o E não desce mais)
    var estPipa0 = pipa.state;
    yield return Esperar(0.5f); log.AppendLine($"  antes do F: diálogo={dlg?.Ativo} bag={G(G(jg, "inventario"), "Aberto")} animando={ped.Animando} manobra={ped.ManobraAtual}"); yield return Tecla(Key.F); yield return Esperar(2.5f);
    Item(!ped.Ativo && pipa.state == estPipa0, $"bike: F → desceu (pedalar.Ativo={ped.Ativo}); pipa continua {pipa.state} (não soltou)");
    if (ped.Ativo) { ped.AlternarMontar(false); yield return Esperar(2.5f); }
    // a pé: R e T não fazem nada
    var pos0 = J.Posicao; string emote0 = J.emote;
    yield return Tecla(Key.R); yield return Tecla(Key.T); yield return Esperar(0.5f);
    Item(!ped.Ativo && !sk.Ativo && pipa.state == estPipa0 && (J.Posicao - pos0).magnitude < 0.2f && J.emote == emote0, $"a pé: R e T sem efeito (andou {(J.Posicao - pos0).magnitude:0.00} m, pipa {pipa.state}, emote {J.emote ?? "-"})");

    // ================================================================ SKATE
    E("skate"); log.AppendLine("\n== SKATE ==");
    var meu = (PipaVerse.Skateboard)G(jg, "meuSkate");
    if (meu == null) { Item(false, "sem o skate do jogador"); }
    else {
      p = Reta(J, out dir, out livre); yaw = PipaVerse.Tri.YawDe(dir); log.AppendLine($"reta: {p:F1} → {dir:F2}, {livre:0} m livres");
      // a bike sai do caminho
      bike.Estacionar(p - dir * 3f + Vector3.Cross(Vector3.up, dir) * 2.5f + Vector3.up * 0.05f, yaw);
      J.Teleportar(p); J.facing = yaw; meu.Estacionar(p + dir * 0.7f + Vector3.up * 0.05f, yaw);
      var rig = G(jg, "rig"); S(rig, "yaw", Mathf.Atan2(dir.x, -dir.z)); S(rig, "pitch", 0.12f);
      yield return Esperar(0.6f);
      yield return Tecla(Key.E); yield return Esperar(1.5f);
      Item(sk.Ativo, $"a pé, E perto do skate: subiu (skate.Ativo={sk.Ativo})");
      if (!sk.Ativo) { sk.AlternarMontar(true); yield return Esperar(1.5f); }
      yield return Esperar(0.3f);
      Item(BarraVisivel(barra) && Letras(barra) == "Q E R T", $"HUD do skate: círculos visíveis={BarraVisivel(barra)}, letras = {Letras(barra)}");
      yield return Foto("t28_hud_skate");
      var orig = PipaVerse.Skate.ManobraNaVaga; var pedidos = new List<string>();
      PipaVerse.Skate.ManobraNaVaga = i => { var r = orig != null ? orig(i) : null; pedidos.Add($"{i}:{r}"); return r; };
      try { } finally { }
      var pSk = p; 
      for (int i = 0; i < 4; i++) {
        SemDialogo(); pedidos.Clear();
        if (!sk.Ativo) { log.AppendLine($"  (skate: estava fora do skate antes da vaga {i + 1}, em {J.Posicao:F1}; remontando)"); }
        if (sk.Ativo) sk.Desmontar(); yield return Q(2);
        J.Teleportar(pSk); J.facing = yaw; meu.Estacionar(pSk + dir * 0.7f + Vector3.up * 0.05f, yaw); yield return Q(3);
        sk.AlternarMontar(true); yield return Esperar(1.2f);
        PipaVerse.Skate.FrenteTeste = 1f; yield return Esperar(0.6f); PipaVerse.Skate.FrenteTeste = 0f; yield return Esperar(0.15f);
        string anim0 = G(sk, "anim")?.ToString(); bool manobrou = false; string animVista = null;
        seg.Add(novas[i]); yield return Q(3); seg.Remove(novas[i]);
        for (float t = 0; t < 0.7f; t += Time.unscaledDeltaTime) { yield return null; if (sk.EmManobra && !manobrou) { manobrou = true; animVista = G(sk, "anim")?.ToString(); } }
        string esperado = $"{i}:{vSk[i]}";
        Item(pedidos.Contains(esperado) && manobrou && sk.Ativo, $"skate: tecla {novas[i]} → Skate.vaga pediu [{string.Join(",", pedidos)}] (esperado {esperado}); entrou em manobra={manobrou} ({animVista}); continua no skate={sk.Ativo}");
        if (i == 0) yield return Foto("t28_skate_Q_" + vSk[i]);
        for (float t = 0; t < 2.5f && sk.EmManobra; t += Time.unscaledDeltaTime) yield return null;
        if (vSk[i] == "manual") { yield return Tecla(novas[i]); }   // sai do manual (a mesma tecla)
        yield return Esperar(0.4f);
      }
      pedidos.Clear();
      if (sk.Ativo) sk.Desmontar(); yield return Q(2);
      J.Teleportar(pSk); J.facing = yaw; meu.Estacionar(pSk + dir * 0.7f + Vector3.up * 0.05f, yaw); yield return Q(3);
      sk.AlternarMontar(true); yield return Esperar(1.2f);
      foreach (var k in velhas) { yield return Tecla(k); yield return Esperar(0.25f); }
      Item(pedidos.Count == 0 && sk.Ativo, $"skate: teclas antigas J I K L → nenhum pedido de vaga [{string.Join(",", pedidos)}]; continua no skate={sk.Ativo}");
      PipaVerse.Skate.ManobraNaVaga = orig;
      yield return Esperar(0.6f);
      yield return Tecla(Key.F); yield return Esperar(1.8f);
      Item(!sk.Ativo && pipa.state == estPipa0, $"skate: F → desceu (skate.Ativo={sk.Ativo}); pipa continua {pipa.state}");
      if (sk.Ativo) { sk.Desmontar(); yield return Esperar(1f); }
    }

    // ================================================================ PIPA
    E("pipa"); log.AppendLine("\n== PIPA ==");
    SemDialogo();
    var fEmp = typeof(PipaVerse.Jogo).GetField("empinando", F);
    for (int tent = 0; tent < 3; tent++) {
      if (pipa.state != PipaVerse.EstadoPipa.Guardada) { pipa.Guardar(); fEmp.SetValue(jg, false); yield return Q(3); }
      J.Teleportar(p); yield return Q(3);
      // solta pelo F de verdade (1 quadro: segurar o F recolhe), sem dar linha (linha frouxa derrubava a pipa: Caida)
      // (no editor o F simulado chegava 2x e a pipa voltava recolhida: solta pelo mesmo Lancar do F, sem dar linha)
      pipa.Lancar(J.PosicaoMao()); fEmp.SetValue(jg, true); yield return Esperar(3f);
      log.AppendLine($"  tentativa {tent + 1}: pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura {pipa.AlturaAcimaDaMao():0.0} m");
      if (pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() > 2f) break;
    }
    log.AppendLine($"pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura sobre a mão {pipa.AlturaAcimaDaMao():0.0} m");
    Item(BarraVisivel(barra) && Letras(barra) == "Q E R T", $"HUD empinando: círculos visíveis={BarraVisivel(barra)}, letras = {Letras(barra)}");
    yield return Foto("t28_hud_pipa");
    for (int i = 0; i < 4; i++) {
      SemDialogo(); if (mp.Ativa) mp.Parar();
      string viu = null; seg.Add(novas[i]); yield return Q(3); seg.Remove(novas[i]);
      for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { yield return null; if (viu == null && mp.Ativa) viu = mp.Atual; }
      Item(viu == vPi[i] && pipa.state == PipaVerse.EstadoPipa.Voando, $"pipa: tecla {novas[i]} → manobra {viu ?? "nenhuma"} (esperado {vPi[i]}); pipa {pipa.state}");
      if (i == 0) { yield return Esperar(0.4f); yield return Foto("t28_pipa_Q_" + vPi[i]); }
      yield return Esperar(0.4f); if (mp.Ativa) mp.Parar(); yield return Esperar(0.3f);
    }
    { string viu = null;
      foreach (var k in velhas) { seg.Add(k); yield return Q(3); seg.Remove(k); for (int q = 0; q < 6; q++) { yield return null; if (viu == null && mp.Ativa) viu = mp.Atual; } }
      Item(viu == null, $"pipa: teclas antigas J I K L → {viu ?? "nada"} (esperado nada)"); if (mp.Ativa) mp.Parar(); }
    // "E  ação" na tela ganha do E da vaga: um ponto de interação de teste a 1 m
    bool interagiu = false;
    var it = PipaVerse.Demo.Interativos.Criar("t28_teste", J.Posicao + J.transform.forward * 1f, "teste T28", 2.6f, () => interagiu = true);
    yield return Q(3);
    { string viu = null; seg.Add(Key.E); yield return Q(3); seg.Remove(Key.E);
      for (int q = 0; q < 10; q++) { yield return null; if (viu == null && mp.Ativa) viu = mp.Atual; }
      Item(interagiu && viu == null, $"pipa + ponto de interação perto: E fez a ação={interagiu}, manobra={viu ?? "nenhuma"} (esperado: ação sim, manobra não)"); }
    Object.Destroy(it.gameObject); yield return Q(3);
    { string viu = null; seg.Add(Key.E); yield return Q(3); seg.Remove(Key.E);
      for (int q = 0; q < 10; q++) { yield return null; if (viu == null && mp.Ativa) viu = mp.Atual; }
      Item(viu == vPi[1], $"pipa sem ponto de interação: E → manobra {viu ?? "nenhuma"} (esperado {vPi[1]})"); if (mp.Ativa) mp.Parar(); }
    // Q perto de morador empinando: o "Q falar" fica só a pé
    Item(PipaVerse.EsporteTeclas.Manobras, $"empinando: EsporteTeclas.Manobras={PipaVerse.EsporteTeclas.Manobras} (VidaNpc não lê o Q falar)");
    pipa.Guardar(); fEmp.SetValue(jg, false); yield return Esperar(0.5f);
    Item(!PipaVerse.EsporteTeclas.Manobras, $"a pé de novo: EsporteTeclas.Manobras={PipaVerse.EsporteTeclas.Manobras} (o Q falar volta)");
    est.bike.equipadas = bikeEq0; if (skEq0 != null) est.skate.equipadas = skEq0;
  }
}
