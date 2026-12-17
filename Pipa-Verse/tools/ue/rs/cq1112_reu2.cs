// CQ: vai ao lugar do interativo "jogar o réu" (onde o E aparece), olha para a pipa e aperta o E (aoInteragir); fotos das fases
using System.Collections; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-11/cq_reu.txt";
  const string FOT = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedido-2026-12-11/cq/";
  static readonly BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static void Log(string s) { File.AppendAllText(ARQ, s + "\n"); }
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; File.AppendAllText(ARQ, "reu2 " + System.DateTime.Now + "\n");
    var j = Object.FindFirstObjectByType<Jogo>(); typeof(Jogo).GetField("revisaoFotos", F).SetValue(j, true); j.StartCoroutine(Tudo(j)); return "começou"; }
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(FOT + n + ".png"); Log("foto " + n); }
  static IEnumerator Tudo(Jogo j) {
    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);
    var estado = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j);
    var inter = Interativo.Todos.FirstOrDefault(i => i != null && i.name.StartsWith("interativo_resgatar_pipa_"));
    if (inter == null) { Log("sem interativo"); yield break; }
    var pos = inter.transform.position; jog.Teleportar(pos); yield return new WaitForSeconds(1.5f);
    var it = Equip.NoPoste(estado.equip).FirstOrDefault(); var no = new Vector3(it.noX, it.noY, it.noZ);
    var rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j); var pe = jog.Posicao; float dx = no.x - pe.x, dz = no.z - pe.z;
    rig.yaw = Mathf.Atan2(dx, -dz); rig.pitch = 0.35f; rig.GetType().GetField("distancia", F)?.SetValue(rig, 5f);
    yield return new WaitForSeconds(1f);
    Log($"interativo '{inter.rotulo}' em {pos:F1}; nó {no:F1}; horiz {new Vector2(dx, dz).magnitude:F1} m; jogador a {Vector3.Distance(jog.Posicao, pos):F1} m");
    Foto("item04_cq_prompt"); yield return new WaitForSeconds(0.3f);
    int a0 = Jogo.ReuArremessos; inter.aoInteragir?.Invoke(); yield return null;
    Log($"réu jogado: {Jogo.ReuArremessos > a0}");
    var f = j.ReuAtual?.Fisica; float t0 = Time.time; bool fG = false, fV = false, fP = false; string fases = ""; var fase = FaseReu.Nenhuma;
    while (f != null && j.ReuEmAndamento && Time.time - t0 < 40f) {
      if (f.Fase != fase) { fase = f.Fase; fases += $"{fase}@{Time.time - t0:F2} "; }
      if (!fG && f.Fase == FaseReu.Girar && f.TempoNaFase > 0.8f) { fG = true; Foto("item04_cq_1_girando"); }
      if (!fV && f.Fase == FaseReu.Voo && f.TempoNaFase > 0.25f) { fV = true; Foto("item04_cq_2_pedra_no_ar"); }
      if (!fP && f.Fase == FaseReu.Puxar && f.TempoNaFase > 0.5f) { fP = true; Foto("item04_cq_3_puxando"); }
      yield return null; }
    yield return new WaitForSeconds(1f);
    Log($"resultado: {Jogo.ReuUltimo}; fases {fases}; no poste {Equip.NoPoste(estado.equip).Count()}; local do item {it.local}");
    Foto("item04_cq_4_fim"); Log("FIM2");
  }
}
