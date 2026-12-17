// 25/11/2026 (JOGADOR-BIO): teleporta o JOGADOR DA CENA (Jogador.Atual — o p04_censo "tp" usa FindFirstObjectByType e no Play das 20:27 o jogador
// continuou em (4,0; 0,2; 56,5)). perto Empinador = "x y z" (teleporta), "onde" (só diz onde está) ou "perto <nome>" (a 8 m do NPC com esse nome).
using UnityEngine; using System.Globalization;
public static class Script { const string ARG = "perto Empinador";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem Jogador.Atual";
    var a = ARG.Split(' '); var ci = CultureInfo.InvariantCulture;
    if (a[0] == "perto" || a[0] == "longe") { float afasta = a[0] == "longe" ? 50f : 8f; string nome = ARG.Substring(6); PipaVerse.Personagem alvo = null; float melhor = float.MaxValue;
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) { if (p == null || p == j.personagem || !p.name.Contains(nome)) continue; float d = (p.transform.position - j.transform.position).sqrMagnitude; if (d < melhor) { melhor = d; alvo = p; } }
      if (alvo == null) return "não achei " + nome;
      var dir = j.transform.position - alvo.transform.position; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward; dir.Normalize();
      j.Teleportar(alvo.transform.position + dir * afasta + Vector3.up * 0.3f);
      return "jogador em " + j.transform.position.ToString("F1") + " a " + Vector3.Distance(j.transform.position, alvo.transform.position).ToString("F1") + " m de " + alvo.name; }
    if (a.Length >= 3) j.Teleportar(new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci)));
    return "jogador em " + j.transform.position.ToString("F1");
  }
}
