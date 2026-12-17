// 11/11/2026 (agente 3-perseguicao): teste EM PLAY da perseguição da pipa e dos cães (para o COORDENADOR rodar, com a trava e o save
// copiado — regras de tools/AGENTES_REGRAS_20-10.md). Roda numa corrotina no Jogo e escreve em tools/perseguicao/teste_play.txt
// (ler com: cat "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/teste_play.txt"); prints em tools/perseguicao/fotos/.
//   A) morador: corta a pipa do jogador a 4 m de altura perto de moradores → quem corre, quem pega (mão × pipa no instante da pega),
//      folga pipa × corpo enquanto ele foge (malha da pipa × ossos do tronco/pernas), rota/ícone no GPS, briga (socos do jogador) até
//      ele cair, "E resgatar a pipa" (o E é o mesmo callback do Interativo), pipa de volta (Guardada).
//   B) cão: o mesmo com só o cão (sem moradores): abocanha, foge, GPS "Cachorro (sua pipa)", o jogador encosta → solta → E.
//   C) bike: o jogador monta numa bike, um cão de rua é posto 6 m à frente/ao lado do caminho, o jogador pedala reto; mede se o cão
//      começou a correr, a menor distância cão × jogador e a distância do início em que desistiu (alvo 50 m).
//   D) a pé correndo: chance forçada a 1 só para o teste; mede início e desistência.
// Nada é gravado no save pelo teste (a pipa volta à mão; os números mexidos voltam no fim). Não usa câmera própria nem RenderTexture.
using System.Collections; using System.IO; using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/teste_play.txt";
  const string FOTOS = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/fotos/";
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static void Log(string s) { File.AppendAllText(ARQ, $"[{Time.time,7:F1}] {s}\n"); }
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(FOTOS + n + ".png"); Log("  foto " + FOTOS + n + ".png"); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (GameObject.Find("teste_perseguicao_rodando") != null) return "já está rodando";
    new GameObject("teste_perseguicao_rodando");
    Directory.CreateDirectory(FOTOS); File.WriteAllText(ARQ, "início " + System.DateTime.Now + "\n");
    var j = Object.FindFirstObjectByType<Jogo>(); j.StartCoroutine(Tudo(j));
    return "teste começou: cat tools/perseguicao/teste_play.txt";
  }
  static Vector3 Nav(Vector3 p, float r = 6f) => NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas) ? h.position : new Vector3(float.NaN, 0, 0);
  static bool Ok(Vector3 p) => !float.IsNaN(p.x);
  static float XZ(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }


  // 11/11 (pipa-verse-db): o save do Eduardo está no começo do jogo (Prólogo) → o teste entra no mundo livre como o teste das pipas
  static object Campo(object o, string n) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var pr = t.GetProperty(n, F); if (pr != null) return pr.GetValue(o); t = t.BaseType; } return "?"; }
  static void PorCampo(object o, string n, object v) { var t = o.GetType(); while (t != null) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } t = t.BaseType; } }
  static IEnumerator Preparar(Jogo j) {
    Log($"antes: tela={Campo(j, "tela")} emPrologo={Campo(j, "emPrologo")} EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao} EmCena={PipaVerse.Historia.MotorHistoria.EmCena} fase={(Campo(j, "missao") is PipaVerse.Demo.Missao mm ? mm.fase.ToString() : "null")} livre={j.MundoLivrePerseguicao} caes={j.MundoLivreParaCaes}");
    PorCampo(j, "emPrologo", false);
    var mis = Campo(j, "missao") as PipaVerse.Demo.Missao;
    if (mis != null && mis.fase != PipaVerse.Demo.Missao.Fase.Livre) mis.IniciarLivre();
    yield return new WaitForSeconds(25f);
    Log($"depois: tela={Campo(j, "tela")} emPrologo={Campo(j, "emPrologo")} EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao} EmCena={PipaVerse.Historia.MotorHistoria.EmCena} fase={(mis != null ? mis.fase.ToString() : "null")} livre={j.MundoLivrePerseguicao} caes={j.MundoLivreParaCaes}");
    int[] mot = new int[9]; var todos = Object.FindObjectsByType<Morador>(FindObjectsSortMode.None);
    foreach (var m in todos) {
      if (!m.isActiveAndEnabled) { mot[0]++; continue; } if (m.Parado) { mot[1]++; continue; } if (m.NoBanco) { mot[2]++; continue; }
      if (m.rotaPropria) { mot[3]++; continue; } if (m.props.Count > 0) { mot[4]++; continue; }
      if (m.GetComponent<CharacterController>() == null) { mot[5]++; continue; }
      var a = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); if (a == null || !a.Pronto) { mot[6]++; continue; }
      if (a.AnimatorVisivel == null || a.AnimatorVisivel.avatar == null || !a.AnimatorVisivel.avatar.isHuman) { mot[7]++; continue; }
      if (CorredorPipa.PodeCorrer(m)) mot[8]++;
    }
    Log($"moradores {todos.Length}: inativo {mot[0]} parado {mot[1]} banco {mot[2]} rotaPropria {mot[3]} props {mot[4]} semCC {mot[5]} avatarNaoPronto {mot[6]} semHumanoide {mot[7]} APTOS {mot[8]}");
  }
  static bool fechando;
  static IEnumerator FecharDialogos(Jogo j) {
    fechando = true;
    while (fechando) {
      var dlg = Campo(j, "dialogo") as PipaVerse.Demo.Dialogo; if (dlg != null && dlg.Ativo) dlg.Cancelar();
      PipaVerse.Historia.MotorHistoria.EmCena = false;
      yield return null;
    }
  }
  static IEnumerator Tudo(Jogo j) {
    var A = AjustesPerseguicao.Atual;
    var copia = JsonUtility.ToJson(A);
    yield return Preparar(j);
    Log($"mundo livre: {j.MundoLivrePerseguicao} | cães: {Object.FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None).Length} | moradores: {Object.FindObjectsByType<Morador>(FindObjectsSortMode.None).Length}");
    A.ladrao.desisteDist = 9999f; A.ladrao.maxComPipaSegundos = 9999f;   // o teste nunca manda a pipa para a loja
    if ("@ARG@" != "cd") { yield return TesteMorador(j, A);
    yield return TesteCao(j, A); }
    j.StartCoroutine(FecharDialogos(j)); yield return new WaitForSeconds(0.5f);
    Log($"  (C/D) livre={j.MundoLivrePerseguicao} caes={j.MundoLivreParaCaes}");
    yield return TesteBike(j, A);
    yield return TesteAPe(j, A);
    fechando = false;
    JsonUtility.FromJsonOverwrite(copia, A);
    Log("FIM " + System.DateTime.Now);
    var m = GameObject.Find("teste_perseguicao_rodando"); if (m != null) Object.Destroy(m);
  }

  // ------------------------------------------------------------------ medida: malha da pipa × corpo
  static float FolgaCorpo(Pipa k, Animator an) {
    var m = PerseguicaoPipas.Malha(k); if (m == null || an == null) return -1f;
    HumanBodyBones[,] seg = { { HumanBodyBones.Hips, HumanBodyBones.Chest }, { HumanBodyBones.Chest, HumanBodyBones.Neck }, { HumanBodyBones.Neck, HumanBodyBones.Head },
      { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg }, { HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg },
      { HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot }, { HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot } };
    float[] raio = { 0.15f, 0.14f, 0.10f, 0.08f, 0.08f, 0.06f, 0.06f };
    float menor = 99f;
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) {
      var me = mf.sharedMesh; if (me == null || !me.isReadable) continue;
      var v = me.vertices; int passo = Mathf.Max(1, v.Length / 400);
      for (int i = 0; i < v.Length; i += passo) {
        var p = mf.transform.TransformPoint(v[i]);
        for (int s = 0; s < raio.Length; s++) {
          var a = an.GetBoneTransform(seg[s, 0]); var b = an.GetBoneTransform(seg[s, 1]); if (a == null || b == null) continue;
          var ab = b.position - a.position; float t = Mathf.Clamp01(Vector3.Dot(p - a.position, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
          menor = Mathf.Min(menor, Vector3.Distance(p, a.position + ab * t) - raio[s]);
        }
      }
    }
    return menor;
  }
  static float BaseAcimaDoChao(Pipa k) {
    var m = PerseguicaoPipas.Malha(k); if (m == null) return -1f; float y = 1e9f;
    foreach (var r in m.GetComponentsInChildren<Renderer>()) y = Mathf.Min(y, r.bounds.min.y);
    var c = m.position; return Physics.Raycast(c + Vector3.up * 1f, Vector3.down, out var h, 8f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? y - h.point.y : -1f;
  }

  static void CortarPipaEm(Jogo j, Vector3 p, float altura) {
    var pipa = j.PipaDoJogador; var jog = j.JogadorAtual;
    if (pipa.state != EstadoPipa.Guardada) pipa.Sumir();
    pipa.Lancar(jog.PosicaoMao());
    pipa.position = p + Vector3.up * altura; pipa.velocity = Vector3.zero; pipa.lineLength = Vector3.Distance(pipa.position, jog.PosicaoMao());
    pipa.Cortar();
    Log($"  pipa do jogador cortada a {altura} m sobre {p:F1}");
  }

  // ------------------------------------------------------------------ A) morador
  static IEnumerator TesteMorador(Jogo j, AjustesPerseguicao A) {
    Log("== A) MORADOR pega a pipa do jogador e briga");
    var jog = j.JogadorAtual; var pipa = j.PipaDoJogador; var ger = PerseguicaoPipas.Instancia;
    A.caoPipa.chanceJogador = 0f; A.ladrao.chanceCorrer = 1f;
    // ponto com ≥ 2 moradores aptos a até 25 m
    Morador base_ = null; int melhorN = 0;
    var todos = Object.FindObjectsByType<Morador>(FindObjectsSortMode.None);
    foreach (var m in todos) {
      if (!CorredorPipa.PodeCorrer(m)) continue; int n = 0;
      foreach (var o in todos) if (CorredorPipa.PodeCorrer(o) && XZ(o.transform.position, m.transform.position) < 25f) n++;
      if (n > melhorN) { melhorN = n; base_ = m; }
    }
    if (base_ == null) { Log("  nenhum morador apto (avatar Genies pronto, pedestre, mãos livres) — pulei"); yield break; }
    var alvo = Nav(base_.transform.position + base_.transform.forward * 6f); if (!Ok(alvo)) alvo = base_.transform.position;
    var lugar = Nav(alvo + Vector3.right * 22f, 8f); if (!Ok(lugar)) lugar = Nav(alvo + Vector3.forward * 22f, 8f);
    jog.Teleportar(lugar); yield return new WaitForSeconds(1.5f);
    Log($"  {melhorN} morador(es) aptos perto de {alvo:F1}; jogador a {XZ(jog.Posicao, alvo):F1} m");
    int rec0 = PerseguicaoPipas.Recrutados;
    CortarPipaEm(j, alvo, 4f);
    float t0 = Time.time;
    while (ger.FaseAtual == PerseguicaoPipas.Fase.Nenhuma && Time.time - t0 < 6f) yield return null;
    Log($"  recrutados: {PerseguicaoPipas.Recrutados - rec0} | fase {ger.FaseAtual} | {PerseguicaoPipas.UltimoEvento}");
    foreach (var c in ger.Corredores) Log($"    corre: {c.Nome} a {XZ(c.transform.position, alvo):F1} m");
    t0 = Time.time;
    float tLog = 0f;
    while (ger.FaseAtual != PerseguicaoPipas.Fase.NaMao && ger.FaseAtual != PerseguicaoPipas.Fase.Nenhuma && Time.time - t0 < 40f) {
      yield return null;
      if (Time.time >= tLog) { tLog = Time.time + 2f;
        string lin = $"    t={Time.time - t0:F0}s pipa {pipa.state} {pipa.position:F1}";
        foreach (var c in ger.Corredores) if (c != null) { var cc = c.GetComponent<CharacterController>(); var nv = c.GetComponent<NavegacaoNpc>();
          lin += $" | {c.Nome} {c.FaseAtual} {c.transform.position:F1} d={XZ(c.transform.position, pipa.position):F1} dy={c.transform.position.y - pipa.position.y:F1} cc={(cc != null && cc.enabled)} nav={(nv != null && nv.Ativa)}"; }
        Log(lin); }
    }
    Log($"  pouso: {pipa.state} | fase {ger.FaseAtual} em {Time.time - t0:F1} s | {PerseguicaoPipas.UltimoEvento}");
    if (ger.FaseAtual != PerseguicaoPipas.Fase.NaMao || ger.Ladrao == null) { Log("  NINGUÉM PEGOU — fim do A"); yield break; }
    var lad = ger.Ladrao; var an = lad.GetComponent<PipaVerse.Avatares.AvatarJogador>()?.AnimatorVisivel;
    yield return null;
    var mao = lad.MaoDireita; var malha = PerseguicaoPipas.Malha(pipa);
    Log($"  pegou: {lad.Nome}; outros corredores ativos: {ger.Corredores.Count - 1}; mão × pipa {(mao != null && malha != null ? Vector3.Distance(mao.position, malha.position) : -1):F2} m (centro)");
    Foto("A1_ladrao_com_pipa");
    float folgaMin = 99f, chaoMin = 99f; bool gps = false;
    var g = j.GpsAtual;
    for (float t = 0f; t < 6f; t += 0.25f) {
      yield return new WaitForSeconds(0.25f);
      if (ger.FaseAtual != PerseguicaoPipas.Fase.NaMao) break;
      folgaMin = Mathf.Min(folgaMin, FolgaCorpo(pipa, an)); chaoMin = Mathf.Min(chaoMin, BaseAcimaDoChao(pipa));
      if (g != null && g.RotuloDoAlvo.Contains("sua pipa")) gps = true;
    }
    Log($"  fugindo: fase do corpo {lad.FaseAtual}; folga MÍNIMA pipa × corpo {folgaMin * 1000f:F0} mm (≥ 0 = não entra); pipa × chão {chaoMin * 1000f:F0} mm; GPS seguindo: {gps} ({g?.RotuloDoAlvo})");
    // briga: o jogador alcança e bate até ele cair
    var golpes = jog.GetComponent<Golpes>(); int socos = 0; t0 = Time.time;
    while (ger.FaseAtual != PerseguicaoPipas.Fase.Liberada && Time.time - t0 < 30f) {
      var d = lad.transform.position - jog.Posicao; d.y = 0f;
      if (d.magnitude > 1.6f) { var p = Nav(lad.transform.position - lad.transform.forward * 1.1f, 1.5f); if (Ok(p)) jog.Teleportar(p); d = lad.transform.position - jog.Posicao; d.y = 0f; }
      if (d.sqrMagnitude > 1e-3f) jog.Virar(Tri.YawDe(d));
      if (golpes != null && golpes.Bater()) socos++;
      if (ger.FaseAtual == PerseguicaoPipas.Fase.LargadaBriga && socos == 1) { yield return null; Foto("A2_largou_para_brigar"); Log($"  largou para brigar: pipa × chão {BaseAcimaDoChao(pipa) * 1000f:F0} mm; F alcança? {(pipa.position - jog.Posicao).magnitude < 3f}"); }
      yield return new WaitForSeconds(0.45f);
    }
    Log($"  briga: {socos} golpes em {Time.time - t0:F1} s | caiu: {ger.FaseAtual == PerseguicaoPipas.Fase.Liberada} | largadas {PerseguicaoPipas.Largadas} caídas {PerseguicaoPipas.Caidas} | {PerseguicaoPipas.UltimoEvento}");
    if (ger.FaseAtual != PerseguicaoPipas.Fase.Liberada || ger.Resgate == null) { Log("  não caiu / sem 'E resgatar' — fim do A"); yield break; }
    var r = ger.Resgate; var pr = Nav(r.transform.position, 2f); if (Ok(pr)) jog.Teleportar(pr + (jog.Posicao - pr).normalized * 1.2f);
    yield return new WaitForSeconds(0.6f);
    Foto("A3_e_resgatar");
    Log($"  aviso: 'E  {r.rotulo}' a {Vector3.Distance(r.transform.position, jog.Posicao):F1} m (alcance {r.alcance}); pipa × chão {BaseAcimaDoChao(pipa) * 1000f:F0} mm");
    r.aoInteragir?.Invoke();
    yield return new WaitForSeconds(0.3f);
    Log($"  E: pipa {pipa.state} (Guardada = voltou para o jogador) | resgates {PerseguicaoPipas.Resgates} | fase {ger.FaseAtual} | GPS {g?.RotuloDoAlvo}");
    yield return new WaitForSeconds(8f);
    Log($"  {lad.Nome} voltou ao que fazia: {!lad.Ativo} (rotaPropria {lad.Morador.rotaPropria})");
  }

  // ------------------------------------------------------------------ B) cão
  static IEnumerator TesteCao(Jogo j, AjustesPerseguicao A) {
    Log("== B) CÃO pega a pipa do jogador; o jogador encosta e ele solta");
    var jog = j.JogadorAtual; var pipa = j.PipaDoJogador; var ger = PerseguicaoPipas.Instancia;
    A.caoPipa.chanceJogador = 1f; A.ladrao.corredoresMin = A.ladrao.corredoresMax = 0;
    CaoDeRua cao = null; float md = 1e9f;
    foreach (var c in Object.FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None)) { if (!CaoAtras.Pode(c)) continue; float d = XZ(c.transform.position, jog.Posicao); if (d < md) { md = d; cao = c; } }
    if (cao == null) { Log("  nenhum cão livre — pulei"); yield break; }
    var alvo = Nav(cao.transform.position + cao.transform.right * 10f); if (!Ok(alvo)) alvo = cao.transform.position;
    var lugar = Nav(alvo - cao.transform.right * 25f, 8f); if (Ok(lugar)) jog.Teleportar(lugar);
    yield return new WaitForSeconds(1.5f);
    int pc0 = PerseguicaoPipas.PegouCao;
    CortarPipaEm(j, alvo, 4f);
    float t0 = Time.time;
    while (ger.FaseAtual != PerseguicaoPipas.Fase.NaBoca && Time.time - t0 < 30f) yield return null;
    Log($"  fase {ger.FaseAtual} em {Time.time - t0:F1} s | abocanhou: {PerseguicaoPipas.PegouCao - pc0} | {PerseguicaoPipas.UltimoEvento}");
    if (ger.CaoComPipa == null) yield break;
    var ca = ger.CaoComPipa; var g = j.GpsAtual; yield return new WaitForSeconds(0.5f);
    Foto("B1_cao_com_pipa");
    float chaoMin = 99f; bool gps = false; float fugiu = 0f; var p0 = ca.transform.position;
    for (float t = 0f; t < 5f; t += 0.25f) {
      yield return new WaitForSeconds(0.25f); if (ger.FaseAtual != PerseguicaoPipas.Fase.NaBoca) break;
      chaoMin = Mathf.Min(chaoMin, BaseAcimaDoChao(pipa)); if (g != null && g.RotuloDoAlvo.Contains("Cachorro")) gps = true; fugiu = XZ(ca.transform.position, p0);
    }
    Log($"  fugiu {fugiu:F1} m em 5 s; pipa × chão mín {chaoMin * 1000f:F0} mm; boca {(ca.Boca != null ? ca.Boca.name : "-")}; GPS: {gps} ({g?.RotuloDoAlvo})");
    // o jogador alcança (encosta)
    t0 = Time.time;
    while (ger.FaseAtual == PerseguicaoPipas.Fase.NaBoca && Time.time - t0 < 10f) {
      var p = Nav(ca.transform.position - ca.transform.forward * 1.5f, 1.5f); if (Ok(p)) jog.Teleportar(p);
      yield return new WaitForSeconds(0.3f);
    }
    Log($"  encostou: fase {ger.FaseAtual} | {PerseguicaoPipas.UltimoEvento} | cão {ca.ModoAtual}");
    if (ger.Resgate == null) yield break;
    yield return new WaitForSeconds(0.4f); Foto("B2_cao_soltou");
    Log($"  pipa no chão × chão {BaseAcimaDoChao(pipa) * 1000f:F0} mm; aviso 'E  {ger.Resgate.rotulo}'");
    ger.Resgate.aoInteragir?.Invoke(); yield return new WaitForSeconds(0.3f);
    Log($"  E: pipa {pipa.state} | GPS {g?.RotuloDoAlvo} | cão {ca.ModoAtual}");
    A.ladrao.corredoresMin = 1; A.ladrao.corredoresMax = 3;
  }

  // ------------------------------------------------------------------ C) bike passando por cão
  static CaoDeRua caoBike;
  static IEnumerator TesteBike(Jogo j, AjustesPerseguicao A) {
    Log("== C) BIKE passando perto de um cão (sempre persegue, desiste a ~50 m do início)");
    var jog = j.JogadorAtual;
    var ped = jog.GetComponent<Pedalar>();
    Bicicleta b = null; float melhor = float.MaxValue;
    foreach (var x in Bicicleta.Todos) { if (x == null || x.Montada) continue; float d = Vector3.Distance(x.transform.position, jog.Posicao); if (d < melhor) { melhor = d; b = x; } }
    if (b == null || ped == null) { Log("  sem bike/Pedalar — pulei"); yield break; }
    var p = Nav(b.transform.position - b.transform.right * 1.0f, 1.5f); if (!Ok(p)) { Log("  sem chão ao lado da bike"); yield break; }
    jog.Teleportar(p); yield return new WaitForSeconds(0.8f);
    if (!ped.AlternarMontar(true)) { Log("  não montou"); yield break; }
    float t0 = Time.time; while (!(ped.Ativo && Time.time - t0 > 2.5f) && Time.time - t0 < 8f) yield return null;
    if (!ped.Ativo) { Log("  não ficou montado"); yield break; }
    var fr = Tri.Frente(jog.facing);
    bool livre = !NavMesh.Raycast(Nav(jog.Posicao, 2f), Nav(jog.Posicao + fr * 70f, 6f), out _, NavMesh.AllAreas);
    CaoDeRua cao = null; float md = 1e9f;
    foreach (var c in Object.FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None)) { if (!CaoAtras.Pode(c)) continue; float d = XZ(c.transform.position, jog.Posicao); if (d < md) { md = d; cao = c; } }
    if (cao == null) { Log("  nenhum cão livre"); yield break; }
    var pc = Nav(jog.Posicao + fr * 14f + Vector3.Cross(Vector3.up, fr) * 2.5f, 3f);
    if (!Ok(pc)) { Log("  sem lugar para o cão"); yield break; }
    caoBike = cao;
    cao.GetComponent<NavMeshAgent>().Warp(pc);   // só a montagem do teste: o cão espera na beira do caminho
    Log($"  bike montada; rua reta 70 m livre: {livre}; cão {cao.name} posto a {XZ(pc, jog.Posicao):F1} m à frente/lado");
    int n0 = CaesAtrasDoJogador.Perseguicoes, d0 = CaesAtrasDoJogador.Desistencias;
    Pedalar.FrenteTeste = 1f; Pedalar.LadoTeste = 0f; Pedalar.CorrerTeste = true;
    float menor = 99f, vMax = 0f, vJogMax = 0f; CaoAtras ca = null; t0 = Time.time; bool foto = false;
    var ger = Object.FindFirstObjectByType<CaesAtrasDoJogador>();
    float distIniMax = 0f, menorQualquer = 99f;
    while (Time.time - t0 < 32f) {
      yield return null;
      if (ger != null) vJogMax = Mathf.Max(vJogMax, ger.VelocidadeJogador); menorQualquer = Mathf.Min(menorQualquer, XZ(cao.transform.position, jog.Posicao));
      if (ca == null) ca = cao.GetComponent<CaoAtras>();
      if (ca != null && ca.ModoAtual == CaoAtras.Modo.PerseguirJogador) distIniMax = Mathf.Max(distIniMax, ca.DistDoInicio);
      if (ca != null && ca.ModoAtual == CaoAtras.Modo.PerseguirJogador) {
        menor = Mathf.Min(menor, XZ(cao.transform.position, jog.Posicao)); vMax = Mathf.Max(vMax, ca.Agente.velocity.magnitude); if (ger != null) vJogMax = Mathf.Max(vJogMax, ger.VelocidadeJogador);
        if (!foto && ca.DistDoInicio > 12f) { foto = true; Foto("C1_cao_atras_da_bike"); }
      }
      if (CaesAtrasDoJogador.Desistencias > d0) break;
    }
    Pedalar.FrenteTeste = null; Pedalar.LadoTeste = null; Pedalar.CorrerTeste = null;
    Log($"  bike: de bike={j.JogadorDeBike}; cão passou a {menorQualquer:F1} m do jogador; Pode={CaoAtras.Pode(cao)}");
    Log($"  cão: maior distância do início enquanto perseguia {distIniMax:F1} m; desistências {CaesAtrasDoJogador.Desistencias - d0}");
    Log($"  perseguiu: {CaesAtrasDoJogador.Perseguicoes - n0} (modo {CaesAtrasDoJogador.UltimoModo}); jogador máx {vJogMax:F1} m/s; cão até {vMax:F1} m/s; menor distância cão × jogador {menor:F2} m (mín. {A.caoJogador.distMin}); desistiu a {CaesAtrasDoJogador.UltimaDistancia:F1} m do início (alvo {A.caoJogador.distanciaMax})");
    yield return new WaitForSeconds(4f);
    Log($"  cão voltando/voltou: {(ca != null ? ca.ModoAtual.ToString() : "-")}");
    if (ped.Ativo) ped.AlternarMontar(true);
    yield return new WaitForSeconds(2f);
  }

  // ------------------------------------------------------------------ D) a pé correndo
  static IEnumerator TesteAPe(Jogo j, AjustesPerseguicao A) {
    Log("== D) A PÉ correndo perto de um cão (chance forçada a 1 só no teste)");
    var jog = j.JogadorAtual; A.caoJogador.chanceAPe = 1f; A.caoJogador.esperaCao = 0f;
    CaoDeRua cao = null; float md = 1e9f;
    foreach (var c in Object.FindObjectsByType<CaoDeRua>(FindObjectsSortMode.None)) { if (!CaoAtras.Pode(c) || c == caoBike) continue; float d = XZ(c.transform.position, jog.Posicao); if (d < md) { md = d; cao = c; } }
    if (cao == null) { Log("  nenhum cão livre"); yield break; }
    var fr = Tri.Frente(jog.facing);
    var pc = Nav(jog.Posicao + fr * 12f + Vector3.Cross(Vector3.up, fr) * 2.5f, 3f); if (!Ok(pc)) { Log("  sem lugar"); yield break; }
    cao.GetComponent<NavMeshAgent>().Warp(pc);
    int n0 = CaesAtrasDoJogador.Perseguicoes, d0 = CaesAtrasDoJogador.Desistencias;
    yield return new WaitForSeconds(2f);
    Log($"  de bike: {j.JogadorDeBike} skate: {j.JogadorDeSkate}; congelado={jog.congelado}; cão {cao.name} a {XZ(pc, jog.Posicao):F1} m");
    jog.congelado = false;
    Jogo.DirTeste = fr; Jogo.CorrerTeste = true;
    float t0 = Time.time, menor = 99f, vApeMax = 0f;
    while (Time.time - t0 < 22f && CaesAtrasDoJogador.Desistencias == d0) {
      yield return null; var ca = cao.GetComponent<CaoAtras>();
      if (ca != null && ca.ModoAtual == CaoAtras.Modo.PerseguirJogador) menor = Mathf.Min(menor, XZ(cao.transform.position, jog.Posicao));
      var gD = Object.FindFirstObjectByType<CaesAtrasDoJogador>(); if (gD != null) vApeMax = Mathf.Max(vApeMax, gD.VelocidadeJogador);
    }
    Log($"  vel máx a pé {vApeMax:F1} m/s");
    Jogo.DirTeste = null; Jogo.CorrerTeste = false;
    var gerAP = Object.FindFirstObjectByType<CaesAtrasDoJogador>();
    Log($"  vel jogador fim {(gerAP != null ? gerAP.VelocidadeJogador : 0):F1} m/s");
    Log($"  perseguiu: {CaesAtrasDoJogador.Perseguicoes - n0} ({CaesAtrasDoJogador.UltimoModo}); menor distância {menor:F2} m; desistiu a {CaesAtrasDoJogador.UltimaDistancia:F1} m do início");
  }
}
