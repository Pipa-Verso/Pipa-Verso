// T12 (21/10/2026) — prova NO PLAY da porta do Hall (só o COORDENADOR roda; agentes não entram em Play). ARG:
//  fora X        — jogador na calçada do alpendre (x=X, z=99,6) virado para a porta
//  e             — exatamente o que o E faz (Jogo.DemoDepoisDaEntrada com interact=true)
//  andar_norte / andar_sul — segura a direção por 3 s (Jogo.DirTeste) e grava o resultado em t12_andar.txt
//  estado        — prompt do HUD, posição, NoHall, dentroDoHall, sala da CameraInterior, Digo
//  digo_longe    — Digo a ~25 m (praça) + missão 1.4 simulada (seguirDigoDestino = hall_reservado) e jogador na porta
//  sem_missao    — seguirDigoDestino = null
//  dentro_direto / fora_direto — teleporta sem E (save carregado lá dentro / cutscene): a câmera de interior tem de seguir
using UnityEngine; using UnityEditor; using System.Reflection; using UnityEngine.AI;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
  static Vector3 p0; static double fim;
  static void Virar(PipaVerse.Jogo j, PipaVerse.Jogador jog, Vector3 frente) {
    jog.Virar(PipaVerse.Tri.YawDe(frente)); var rig = G(j, "rig"); rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(frente.x, -frente.z)); rig.GetType().GetField("pitch", F).SetValue(rig, 0.1f); }
  static Vector3 Chao(float x, float z) => Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore) ? h.point + Vector3.up * 0.03f : new Vector3(x, 0.33f, z);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador");
    var noHall = typeof(PipaVerse.Jogo).GetMethod("NoHall", F);
    var missao = G(j, "missao"); var digo = missao != null ? (PipaVerse.Demo.PersonagemMovel)G(missao, "digo") : null;
    if (ARG.StartsWith("fora ")) { float x = float.Parse(ARG.Substring(5), System.Globalization.CultureInfo.InvariantCulture); jog.Teleportar(Chao(x, 99.6f)); Virar(j, jog, Vector3.forward); return "jogador na porta x=" + x; }
    if (ARG == "e") { var ent = G(j, "entrada"); var acoes = G(ent, "acoes"); acoes.GetType().GetField("interact").SetValue(acoes, true);
      typeof(PipaVerse.Jogo).GetMethod("DemoDepoisDaEntrada", F).Invoke(j, null); acoes.GetType().GetField("interact").SetValue(acoes, false); return "E acionado"; }
    if (ARG == "andar_norte" || ARG == "andar_sul") { p0 = jog.transform.position; PipaVerse.Jogo.DirTeste = ARG == "andar_norte" ? Vector3.forward : Vector3.back;
      fim = EditorApplication.timeSinceStartup + 3; EditorApplication.update -= Fim; EditorApplication.update += Fim; return "andando 3 s " + ARG; }
    if (ARG == "digo_longe") {
      if (digo == null) return "sem Digo na missão";
      digo.gameObject.SetActive(true);
      var alvoD = NavMesh.SamplePosition(new Vector3(770f, 0.3f, 76f), out var hd, 6f, NavMesh.AllAreas) ? hd.position : new Vector3(770f, 0.3f, 76f);
      if (digo.agente != null && digo.agente.isOnNavMesh) digo.agente.Warp(alvoD); else digo.transform.position = alvoD;
      var res = NavMesh.SamplePosition(new Vector3(780.4f, 0.3f, 120.6f), out var hr, 6f, NavMesh.AllAreas) ? hr.position : new Vector3(780.4f, 0.3f, 120.6f);
      typeof(PipaVerse.Jogo).GetField("seguirDigoDestino", F).SetValue(j, (Vector3?)res);
      jog.Teleportar(Chao(770f, 99.6f)); Virar(j, jog, Vector3.forward);
      return $"Digo em {digo.transform.position} ({Vector3.Distance(digo.transform.position, jog.Posicao):F1} m do jogador), missão -> {res}"; }
    if (ARG == "sem_missao") { typeof(PipaVerse.Jogo).GetField("seguirDigoDestino", F).SetValue(j, null); return "seguirDigoDestino = null"; }
    if (ARG == "dentro_direto") { jog.Teleportar(Chao(770f, 110f)); Virar(j, jog, Vector3.back); return "jogador dentro sem E"; }
    if (ARG == "fora_direto") { jog.Teleportar(Chao(770f, 92f)); Virar(j, jog, Vector3.forward); return "jogador fora sem E"; }
    var hud = G(j, "hud"); var ptxt = hud != null ? (G(hud, "promptTxt") as UnityEngine.UI.Text) : null;
    var ci = typeof(PipaVerse.CameraInterior).GetProperty("SalaAtual", F).GetValue(null) as Transform;
    string sd = digo != null ? $"digo={digo.transform.position} digoNoHall={noHall.Invoke(null, new object[]{ digo.transform.position })} navmesh={(digo.agente != null && digo.agente.isOnNavMesh)}" : "digo=null";
    return $"prompt='{(ptxt != null && ptxt.gameObject.activeInHierarchy ? ptxt.text : "")}' pos={jog.Posicao} NoHall={noHall.Invoke(null, new object[]{ jog.Posicao })} dentroDoHall={G(j, "dentroDoHall")} salaCamera={(ci != null ? ci.name : "nenhuma")} transicao={G(j, "emTransicao")} {sd}";
  }
  static void Fim() { if (Application.isPlaying && EditorApplication.timeSinceStartup < fim) return; EditorApplication.update -= Fim; PipaVerse.Jogo.DirTeste = null;
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T12_hall_porta/play/t12_andar.txt", $"de {p0} para {jog.transform.position}: andou {Vector3.Distance(p0, jog.transform.position):F2} m (z final {jog.transform.position.z:F2}; porta em z 101,51..101,69)"); }
}
