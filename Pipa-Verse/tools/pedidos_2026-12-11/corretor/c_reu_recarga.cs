// Pedido 11/12 item 4 (CQ: "nenhum caminho resgata a pipa sem o réu, nem depois de carregar o save ou voltar do quarto"), em Play sem
// gravar: a pipa enrosca num cabo de verdade; depois simula a recarga (a pendurada some, o Jogo esquece, RecriarResgatesPoste como no
// JogoDemo) — com o nó salvo e como save antigo (sem o nó). Confere que ela volta PENDURADA no fio, que o único "E" é "jogar o réu na
// pipa" e joga o réu até tirar. Log em corretor/reu_recarga.txt
using System.Collections; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/corretor/reu_recarga.txt";
  const string FOT = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-11/";
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static void Log(string s) { File.AppendAllText(ARQ, s + "\n"); }
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; File.WriteAllText(ARQ, "início " + System.DateTime.Now + "\n");
    var j = Object.FindFirstObjectByType<Jogo>(); typeof(Jogo).GetField("revisaoFotos", F).SetValue(j, true); j.StartCoroutine(Tudo(j)); return "começou"; }
  static Vector3 Nav(Vector3 p, float r) => NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas) ? h.position : new Vector3(float.NaN, 0, 0);
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(FOT + n + ".png"); Log("foto " + n); }
  static void Olhar(Jogo j, Jogador jog, Vector3 alvo, float dist) { var rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
    var pe = jog.Posicao; float dx = alvo.x - pe.x, dz = alvo.z - pe.z; rig.yaw = Mathf.Atan2(dx, -dz);
    rig.pitch = Mathf.Atan2(alvo.y - (pe.y + 1.62f), Mathf.Sqrt(dx * dx + dz * dz)) * 0.95f; rig.GetType().GetField("distancia", F)?.SetValue(rig, dist); }
  static IEnumerator Tudo(Jogo j) {
    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);
    var pipa = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(j);
    var estado = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j);
    var gps = (PipaVerse.UI.GpsMapa)typeof(Jogo).GetField("gps", F).GetValue(j);
    var it = Equip.PipaEquipada(estado.equip); if (it == null) { Log("sem pipa"); yield break; } it.rasgada = false;
    var tf = typeof(ObstaculosPipa).GetField("trechos", BindingFlags.Static | BindingFlags.NonPublic); var arr = (System.Array)tf.GetValue(null);
    if (arr == null) { Log("sem trechos"); yield break; }
    var tt = arr.GetType().GetElementType(); var fa = tt.GetField("a"); var fb = tt.GetField("b"); var fp = tt.GetField("poste");
    Vector3 W = default, H = default; bool achou = false; float melhor = float.MaxValue;
    foreach (var o in arr) { if ((bool)fp.GetValue(o)) continue; var A = (Vector3)fa.GetValue(o); var B = (Vector3)fb.GetValue(o);
      var c = (A + B) * 0.5f; var ex = (B - A).normalized; float d = Vector3.Distance(c, jog.Posicao); if (d > melhor || d > 400f || Mathf.Abs(ex.y) > 0.7f) continue;
      var perp = Vector3.Cross(Vector3.up, ex).normalized; var h = Nav(new Vector3(c.x, 0f, c.z) + perp * 12f, 3f); if (float.IsNaN(h.x)) continue;
      var olho = h + Vector3.up * 1.62f; var dv = c - olho; if (Physics.Raycast(olho, dv.normalized, dv.magnitude - 0.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
      melhor = d; W = c; H = h; achou = true; }
    if (!achou) { Log("sem cabo"); yield break; }
    jog.Teleportar(H); yield return new WaitForSeconds(1f);
    typeof(Jogo).GetMethod("AplicarPipaEquipada", F).Invoke(j, null);
    var mao = H + Vector3.up * 1.3f; var c0 = new ControlesPipa();
    Vector3 K1 = mao + (W + Vector3.up * 2.5f - mao) * 2.2f, K2 = mao + (W - Vector3.up * 2.5f - mao) * 2.2f;
    pipa.Lancar(mao); pipa.position = K1; pipa.lineLength = Vector3.Distance(mao, K1);
    for (float t = 0f; t < 1.2f && pipa.Active; t += Time.fixedDeltaTime) { var K = Vector3.Lerp(K1, K2, t / 1.2f); pipa.position = K; pipa.velocity = Vector3.zero; pipa.lineLength = Vector3.Distance(mao, K); pipa.Update(Time.fixedDeltaTime, mao, c0); yield return new WaitForFixedUpdate(); }
    var presa = pipa.UltimaEnroscada; yield return new WaitForSeconds(2.5f);
    var noPoste = Equip.NoPoste(estado.equip).FirstOrDefault();
    Log($"cabo {W:F1}; enroscou={(presa != null && presa.Enroscada)}; no poste={Equip.NoPoste(estado.equip).Count()}; nó salvo=({noPoste?.noX:F1},{noPoste?.noY:F1},{noPoste?.noZ:F1})");
    if (noPoste == null || presa == null) { Log("não enroscou"); yield break; }
    var pend = (System.Collections.Generic.Dictionary<string, Pipa>)typeof(Jogo).GetField("penduradas", F).GetValue(j);
    var remover = typeof(Jogo).GetMethod("RemoverResgatePoste", F);
    for (int volta = 0; volta < 2; volta++)
    {
      // "carregou o save": a pendurada não existe mais e o Jogo não sabe dela; volta 1 = save antigo, sem o nó
      foreach (var p in PipasEnroscadas.Todas.Where(p => !p.donoNpc).ToList()) p.Resgatar();
      pend.Clear(); remover.Invoke(j, new object[] { noPoste.uid, false });
      if (volta == 1) { noPoste.noX = noPoste.noY = noPoste.noZ = 0f; }
      yield return new WaitForSeconds(0.5f);
      Log($"[volta {volta}{(volta == 1 ? " save antigo" : "")}] depois de apagar: penduradas do jogador={PipasEnroscadas.Todas.Count(p => !p.donoNpc && p.Enroscada)}, interativos de resgate={Interativo.Todos.Count(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_"))}");
      j.RecriarResgatesPoste(); yield return new WaitForSeconds(2.5f);
      var nova = PipasEnroscadas.Todas.FirstOrDefault(p => !p.donoNpc && p.Enroscada);
      var inters = Interativo.Todos.Where(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_")).ToList();
      Log($"[volta {volta}] pendurada de novo={(nova != null)} nó={nova?.PontoPreso} | interativos: {string.Join(", ", inters.Select(i => i.rotulo))}");
      if (nova == null) { Log("FALHA: não voltou pendurada"); yield break; }
      if (volta == 0) { Olhar(j, jog, nova.position, 7f); yield return new WaitForSeconds(1.2f); Foto("item04_depois_recarga_pendurada"); yield return new WaitForSeconds(0.5f); }
    }
    var inter = Interativo.Todos.FirstOrDefault(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_"));
    var lug = Nav(inter.transform.position, 2f); jog.Teleportar(float.IsNaN(lug.x) ? inter.transform.position : lug); yield return new WaitForSeconds(1.5f);
    var alvo = PipasEnroscadas.Todas.First(p => !p.donoNpc && p.Enroscada);
    Olhar(j, jog, alvo.position, 5f); yield return new WaitForSeconds(0.8f); Foto("item04_depois_recarga_prompt"); yield return new WaitForSeconds(0.3f);
    for (int tent = 1; tent <= 4 && Equip.NoPoste(estado.equip).Any(); tent++)
    {
      int arr0 = Jogo.ReuArremessos; inter.aoInteragir?.Invoke(); yield return null;
      Log($"tentativa {tent}: réu jogado={Jogo.ReuArremessos > arr0}");
      float t0 = Time.time; bool fV = false; var f = j.ReuAtual?.Fisica;
      while (j.ReuEmAndamento && Time.time - t0 < 30f) { if (!fV && f != null && f.Fase == FaseReu.Voo && f.TempoNaFase > 0.25f) { fV = true; if (tent == 1) Foto("item04_depois_recarga_reu_no_ar"); } yield return null; }
      Log($"tentativa {tent}: {Jogo.ReuUltimo}; ainda no poste={Equip.NoPoste(estado.equip).Count()}");
      yield return new WaitForSeconds(1.5f);
      inter = Interativo.Todos.FirstOrDefault(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_")); if (inter == null) break;
    }
    var it2 = Equip.De(estado.equip, noPoste.uid);
    Log($"FIM: pipa {it2?.nome} local={it2?.local} rasgada={it2?.rasgada}; interativos de resgate={Interativo.Todos.Count(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_"))}");
    yield return new WaitForSeconds(0.5f); Foto("item04_depois_recarga_fim");
  }
}
