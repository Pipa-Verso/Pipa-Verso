// 03/12/2026 (ep. 6): SÓ NO PLAY (sem gravar). Mede, para cada hora do dia (7–17 h), o ângulo entre a luz do sol e a direção do
// vento (a pipa voa a favor do vento, de frente para quem empina). A face da vela vista pela câmera atrás do jogador fica clara quando
// o sol está ATRÁS do jogador (luz indo no sentido do vento). Escolhe a hora com mais luz na face e a aplica (CicloDiaNoite.DefinirHora).
using System.Reflection; using System.Text; using UnityEngine;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var vt = (PipaVerse.Vento)typeof(PipaVerse.Jogo).GetField("vento", F).GetValue(j);
    var dv = vt.DirecaoBase(); dv.y = 0f; dv.Normalize();
    float h0 = PipaVerse.CicloDiaNoite.Hora, melhorH = h0, melhor = -2f; var sb = new StringBuilder($"hora antes {h0:0.0}; ");
    for (float h = 7f; h <= 16.5f; h += 0.5f) {
      PipaVerse.CicloDiaNoite.DefinirHora(h);
      var sol = RenderSettings.sun; if (sol == null) return "sem sol";
      var luz = sol.transform.forward; var lh = new Vector3(luz.x, 0f, luz.z).normalized;
      float face = Vector3.Dot(lh, dv) * Mathf.Clamp01(-luz.y + 0.2f);   // luz a favor do vento e o sol alto o bastante
      sb.Append($"{h:0.0}:{face:0.00} ");
      if (face > melhor) { melhor = face; melhorH = h; }
    }
    PipaVerse.CicloDiaNoite.DefinirHora(melhorH);
    return sb + $"| escolhida {melhorH:0.0} h ({melhor:0.00})";
  }
}
