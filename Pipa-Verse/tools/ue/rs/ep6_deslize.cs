// 03/12/2026 (Eduardo: "ainda tem um monte de NPC deslizando no chão em vez de andar"): SÓ NO PLAY, só leitura. Durante 3 s mede a
// velocidade no chão de todo Personagem ativo a até 80 m da câmera e o clipe que ele está tocando (Personagem.Animacao/ClipeReal).
// Desliza = anda > 0,3 m/s com um clipe que não é de locomoção (andar/correr/caminh/run/walk/trote/pedal). Grava a lista em
// tools/episodios/ep06_cena4/deslize.txt e devolve o resumo por componente e clipe.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine;
public static class Script {
  public static string resumo = "medindo";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (resumo != "medindo" && resumo.StartsWith("pronto")) return resumo;
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Medir()); return "medindo 3 s (rode de novo para ler)";
  }
  static bool Locomocao(string a) { if (string.IsNullOrEmpty(a)) return false; a = a.ToLowerInvariant();
    return a.Contains("andar") || a.Contains("corr") || a.Contains("caminh") || a.Contains("run") || a.Contains("walk") || a.Contains("trote") || a.Contains("pedal") || a.Contains("nadar"); }
  static IEnumerator Medir() {
    resumo = "medindo";
    var cam = Camera.main; var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.isActiveAndEnabled && (p.transform.position - cam.transform.position).magnitude < 80f).ToList();
    var ini = ps.ToDictionary(p => p, p => p.transform.position);
    var amostras = ps.ToDictionary(p => p, p => new List<string>());
    for (int q = 0; q < 6; q++) { yield return new WaitForSeconds(0.5f); foreach (var p in ps) if (p != null) amostras[p].Add(p.ClipeReal ?? p.Animacao ?? "-"); }
    var sb = new StringBuilder(); int n = 0; var porTipo = new Dictionary<string, int>();
    foreach (var p in ps) {
      if (p == null) continue;
      var d = p.transform.position - ini[p]; d.y = 0f; float v = d.magnitude / 3f;
      var clipes = amostras[p]; int sem = clipes.Count(c => !Locomocao(c));
      if (v > 0.3f && sem >= 3) {
        n++; var comps = string.Join(",", p.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name).Where(x => x != "Personagem").Take(6));
        string chave = (p.GetComponent<PipaVerse.EmpinarComoJogador>() != null ? "Empinador" : comps.Split(',')[0]) + " | " + clipes.GroupBy(c => c).OrderByDescending(g => g.Count()).First().Key;
        porTipo[chave] = porTipo.TryGetValue(chave, out var c0) ? c0 + 1 : 1;
        sb.AppendLine($"{p.name} v={v:0.00} m/s clipes=[{string.Join(" ", clipes)}] comps={comps}");
      }
    }
    resumo = $"pronto: {ps.Count} personagens perto; DESLIZANDO {n}: " + string.Join("; ", porTipo.Select(kv => $"{kv.Key} ×{kv.Value}"));
    // 04/12/2026: o arquivo traz SEMPRE o resumo e a lista de todos os medidos (vazio = medição falhou, nunca "zero")
    var todos = new StringBuilder();
    foreach (var p in ps) { if (p == null) continue; var d = p.transform.position - ini[p]; d.y = 0f; todos.AppendLine($"  {p.name} v={d.magnitude / 3f:0.00} m/s clipes=[{string.Join(" ", amostras[p])}]"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/deslize.txt",
      System.DateTime.Now.ToString("dd/MM HH:mm:ss") + " q" + Time.frameCount + " " + resumo + System.Environment.NewLine
      + "DESLIZANDO (v>0,3 m/s com clipe sem locomocao em >=3 de 6 amostras):" + System.Environment.NewLine + sb
      + "TODOS OS MEDIDOS:" + System.Environment.NewLine + todos);
  }
}
