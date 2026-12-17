// item 4/18 em Play (sem gravar): a pipa do jogador enrosca num cabo de verdade (como tools/ue/rs/_db_teste_reu_play.cs); fotos do
// marcador no minimapa e no mapa grande; jogador no pé do poste: "E jogar o réu na pipa" -> aciona o interativo (o mesmo do E) e fotografa.
// Log em corretor/reu_play.txt
using System.Collections; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.AI; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/corretor/reu_play.txt";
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

    var presa = PipasEnroscadas.Todas.FirstOrDefault(p => p != null && p.Enroscada && p.owner == pipa.owner);
    if (presa == null) { Log("sem pipa enroscada"); yield break; }
    // 4: no pé do poste
    var inter0 = Interativo.Todos.FirstOrDefault(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_"));
    if (inter0 == null) { Log("sem interativo"); yield break; }
    jog.Teleportar(inter0.transform.position); yield return new WaitForSeconds(1.5f);
    Olhar(j, jog, presa.position, 5f); yield return new WaitForSeconds(0.6f);
    var inter = Interativo.Todos.FirstOrDefault(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_"));
    Log($"interativo: {(inter != null ? inter.rotulo + " a " + Vector3.Distance(inter.transform.position, jog.Posicao).ToString("F1") + " m" : "NENHUM")}");
    Foto("item04_depois_prompt"); yield return new WaitForSeconds(0.3f);
    int arr0 = Jogo.ReuArremessos; inter?.aoInteragir?.Invoke(); yield return null;
    Log($"réu jogado: {Jogo.ReuArremessos > arr0}; em andamento {j.ReuEmAndamento}");
    var f = j.ReuAtual?.Fisica; float t0 = Time.time; bool fG = false, fV = false, fP = false; string fases = ""; var fase = FaseReu.Nenhuma;
    while (f != null && j.ReuEmAndamento && Time.time - t0 < 30f) {
      if (f.Fase != fase) { fase = f.Fase; fases += $"{fase}@{Time.time - t0:F2} "; }
      if (!fG && f.Fase == FaseReu.Girar && f.TempoNaFase > 0.8f) { fG = true; Foto("item04_depois_1_girando"); }
      if (!fV && f.Fase == FaseReu.Voo && f.TempoNaFase > 0.25f) { fV = true; Foto("item04_depois_2_pedra_no_ar"); }
      if (!fP && f.Fase == FaseReu.Puxar && f.TempoNaFase > 0.5f) { fP = true; Foto("item04_depois_3_puxando"); }
      yield return null; }
    Log($"resultado: {Jogo.ReuUltimo}; fases {fases}; pipa ainda no fio {presa.Enroscada}; no poste {Equip.NoPoste(estado.equip).Count()}; marcador some? (RemoverResgatePoste)");
    yield return new WaitForSeconds(1f); Foto("item04_depois_4_fim");
    Log("FIM");
  }
}
