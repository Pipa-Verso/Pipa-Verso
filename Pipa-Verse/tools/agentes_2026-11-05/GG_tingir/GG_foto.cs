// 05/11/2026 agente GG (tingir-sem-cpu): fotos em Play do MESMO lugar com as roupas refeitas pelo caminho antigo (Compress da Unity
// em ladrilhos) e pelo novo (jobs Burst). Câmera do próprio jogo (ScreenCapture), sem câmera temporária. ARG (GG_rodar.sh troca @ARG@):
//  perto        — leva o jogador para 2,6 m do NPC tingido mais perto (de frente para ele) e conta quantos avatares estão tingidos
//  antigo / job — escolhe o caminho e manda refazer TODAS as roupas tingidas (cache esvaziado, peças marcadas para refazer)
//  foto_<nome>  — ScreenCapture em production/qa/evidence/tingir-job-2026-11-05/<nome>.png
using UnityEngine; using System.Reflection; using System.Collections; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/tingir-job-2026-11-05/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var tT = typeof(PipaVerse.Avatares.TingirRoupas);
    var bf = BindingFlags.NonPublic | BindingFlags.Static; var bi = BindingFlags.NonPublic | BindingFlags.Instance;
    var todos = Object.FindObjectsByType<PipaVerse.Avatares.TingirRoupas>(FindObjectsSortMode.None).Where(t => t.isActiveAndEnabled).ToArray();
    var j = PipaVerse.Jogador.Atual;
    if (ARG == "perto") {
      var npcs = todos.Where(t => !t.doJogador && ((IDictionary)tT.GetField("pecas", bi).GetValue(t)).Count > 0)
                      .OrderBy(t => (t.transform.position - j.transform.position).sqrMagnitude).ToArray();
      if (npcs.Length == 0) return $"nenhum NPC tingido ({todos.Length} avatares ativos)";
      var n = npcs[0].transform;
      var alvo = n.position + n.forward * 2.6f;
      j.Teleportar(alvo + Vector3.up * 0.05f);
      var d = n.position - alvo; j.Virar(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
      return $"jogador em {alvo:F1} olhando {n.name} ({npcs.Length} NPCs tingidos ativos, mais perto a {(n.position - alvo).magnitude:F1} m)";
    }
    if (ARG == "antigo" || ARG == "job") {
      tT.GetField("provaCaminhoAntigo", bf).SetValue(null, ARG == "antigo");
      ((IDictionary)tT.GetField("cache", bf).GetValue(null)).Clear();
      ((IDictionary)tT.GetField("cacheNormal", bf).GetValue(null)).Clear();
      int pecas = 0;
      foreach (var t in todos) {
        foreach (var p in ((IDictionary)tT.GetField("pecas", bi).GetValue(t)).Values) {
          var tp = p.GetType(); tp.GetField("feita").SetValue(p, null); tp.GetField("fazendo").SetValue(p, null); pecas++; }
        tT.GetField("proxima", bi).SetValue(t, 0f);
      }
      return $"caminho {(ARG == "antigo" ? "ANTIGO (Compress)" : "JOB (Burst)")}: {pecas} peças de {todos.Length} avatares mandadas refazer";
    }
    if (ARG.StartsWith("foto_")) {
      var a = EVID + ARG.Substring(5) + ".png";
      ScreenCapture.CaptureScreenshot(a);
      var c = Camera.main.transform;
      return a + " câmera " + c.position.ToString("F2") + " " + c.eulerAngles.ToString("F1") + " jogador " + j.transform.position.ToString("F2");
    }
    return "ARG?";
  }
}
