// 26/11/2026 (P04 SOLA DO APOIO): manda UM NPC andar até um ponto (PersonagemMovel.Ir, o caminho do jogo), para a medida em escada/rampa.
// "1.2 -8 -18 Empinador_Biel" = "<velocidade m/s> <x> <z> <parte do nome>". Escolhe, entre os NPCs com PersonagemMovel fora de assento cujo nome contém o
// texto, o mais PERTO do ponto (mas a mais de 2 m dele). O y do destino vem do NavMesh mais perto. Só no Play de teste; não grava nada.
// Também liga/desliga a chave do degrau se vier " degrau=0|1" no fim (PesNoChaoNpc.LevantarNoDegrau, se existir no jogo).
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Linq; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "1.2 -8 -18 Empinador_Biel";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var ci = CultureInfo.InvariantCulture; string arg = ARG, chave = "";
    int ic = arg.LastIndexOf(" degrau="); if (ic > 0) { var f = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("LevantarNoDegrau", BindingFlags.Public | BindingFlags.Static);
      bool liga = arg.Substring(ic + 8).Trim() == "1"; if (f != null) { f.SetValue(null, liga); chave = " | LevantarNoDegrau = " + liga; } else chave = " | (o jogo não tem a chave LevantarNoDegrau)"; arg = arg.Substring(0, ic); }
    var a = arg.Split(new[] { ' ' }, 4); if (a.Length < 4) return "uso: <vel> <x> <z> <nome> [degrau=0|1]";
    float vel = float.Parse(a[0], ci), x = float.Parse(a[1], ci), z = float.Parse(a[2], ci); string filtro = a[3];
    var fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
    PipaVerse.Demo.PersonagemMovel quem = null; float md = float.MaxValue;
    foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.PersonagemMovel>(FindObjectsSortMode.None)) {
      if (m == null || !m.isActiveAndEnabled || !m.name.Contains(filtro) || m.personagem == null) continue;
      string real = "-"; try { real = fReal.GetValue(m.personagem) as string ?? "-"; } catch { } if (real.Contains("sent") || real.Contains("cadeira") || real.Contains("levantar")) continue;
      float d = new Vector2(m.transform.position.x - x, m.transform.position.z - z).magnitude; if (d > 2f && d < md) { md = d; quem = m; } }
    if (quem == null) return "ninguém com \"" + filtro + "\" e PersonagemMovel fora de assento" + chave;
    Vector3 destino = new Vector3(x, quem.transform.position.y, z); float melhorY = float.MaxValue; bool achou = false;
    for (float y = -2f; y <= 12f; y += 1.5f) if (NavMesh.SamplePosition(new Vector3(x, y, z), out var h, 1.2f, NavMesh.AllAreas)) { float dxz = new Vector2(h.position.x - x, h.position.z - z).magnitude; if (dxz < melhorY) { melhorY = dxz; destino = h.position; achou = true; } }
    quem.Ir(destino, vel);
    return string.Format(ci, "indo: {0} | de ({1:F1}, {2:F1}, {3:F1}) para ({4:F1}, {5:F1}, {6:F1}), {7:F1} m no plano, {8:F1} m/s, {9}{10}{11}", quem.name, quem.transform.position.x, quem.transform.position.y, quem.transform.position.z,
      destino.x, destino.y, destino.z, md, vel, quem.Andando ? "partiu" : "NÃO partiu", achou ? "" : " (destino fora do NavMesh)", chave);
  }
}
