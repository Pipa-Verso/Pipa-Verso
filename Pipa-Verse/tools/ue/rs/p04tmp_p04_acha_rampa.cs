// 26/11/2026 (P04 SOLA DO APOIO, prova da v6c): acha uma RAMPA de verdade perto do jogador e manda o empinador mais perto dela ATRAVESSÁ-LA.
// "60 1.2" = "<raio m> <velocidade m/s>". Rampa = chão (ChaoMundo.Mascara) com 5 a 20 % de inclinação medidos em 0,4 m, plano (os dois lados do
// ponto com a mesma inclinação, sem degrau), andável (NavMesh a menos de 0,3 m). Entre as achadas, a mais perto de um empinador com
// PersonagemMovel fora de assento. Manda esse empinador (PersonagemMovel.Ir, o caminho do jogo) para 3 m além do centro da rampa, na reta
// que passa por ela. Só no Play de teste; não grava nada. Devolve "RAMPA em (x, y, z) inclinação N %; mandei <nome> (a D m) atravessar".
using UnityEngine; using UnityEngine.AI; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "60 1.2";
  static bool Chao(float x, float z, float yTopo, out float y) { y = 0f; if (!Physics.Raycast(new Vector3(x, yTopo, z), Vector3.down, out var h, 40f, PipaVerse.ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)) return false; if (h.normal.y < 0.9f) return false; y = h.point.y; return true; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var ci = CultureInfo.InvariantCulture; var a = ARG.Split(' '); float raio = float.Parse(a[0], ci), vel = a.Length > 1 ? float.Parse(a[1], ci) : 1.2f;
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador"; var pj = j.transform.position;
    var fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
    var emp = new List<PipaVerse.Demo.PersonagemMovel>();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.PersonagemMovel>(FindObjectsSortMode.None)) {
      if (m == null || !m.isActiveAndEnabled || !m.name.Contains("Empinador") || m.personagem == null) continue;
      string real = "-"; try { real = fReal.GetValue(m.personagem) as string ?? "-"; } catch { } if (real.Contains("sent") || real.Contains("cadeira") || real.Contains("levantar") || real.Contains("escada")) continue;
      if ((m.transform.position - pj).sqrMagnitude < raio * raio) emp.Add(m); }
    if (emp.Count == 0) return "RAMPA: nenhum empinador com PersonagemMovel a até " + raio.ToString("F0", ci) + " m";
    const float B = 0.4f; float melhorD = float.MaxValue; Vector3 centro = default, grad = default; float incl = 0f; PipaVerse.Demo.PersonagemMovel quem = null; int rampas = 0;
    for (float x = pj.x - raio; x <= pj.x + raio; x += 1.5f) for (float z = pj.z - raio; z <= pj.z + raio; z += 1.5f) {
      float topo = pj.y + 12f; if (!Chao(x, z, topo, out var y0) || Mathf.Abs(y0 - pj.y) > 8f) continue;
      if (!Chao(x + B, z, topo, out var yx1) || !Chao(x - B, z, topo, out var yx0) || !Chao(x, z + B, topo, out var yz1) || !Chao(x, z - B, topo, out var yz0)) continue;
      var g = new Vector3((yx1 - yx0) / (2f * B), 0f, (yz1 - yz0) / (2f * B)); float s = g.magnitude; if (s < 0.05f || s > 0.20f) continue;
      if (Mathf.Abs((yx1 - y0) - (y0 - yx0)) > 0.006f || Mathf.Abs((yz1 - y0) - (y0 - yz0)) > 0.006f) continue;   // plano dos dois lados: rampa, não degrau
      var c = new Vector3(x, y0, z); if (!NavMesh.SamplePosition(c, out var nh, 0.3f, NavMesh.AllAreas)) continue; rampas++;
      foreach (var m in emp) { float d = (m.transform.position - c).sqrMagnitude; if (d > 4f && d < melhorD) { melhorD = d; centro = c; grad = g; incl = s; quem = m; } } }
    if (quem == null) return "RAMPA: nenhuma rampa de 5-20 % andável a até " + raio.ToString("F0", ci) + " m (" + emp.Count + " empinadores)";
    var dir = centro - quem.transform.position; dir.y = 0f; dir.Normalize(); var destino = centro + dir * 3f;
    if (NavMesh.SamplePosition(destino, out var hd, 2f, NavMesh.AllAreas)) destino = hd.position;
    quem.Ir(destino, vel);
    return string.Format(ci, "RAMPA em ({0:F1}, {1:F2}, {2:F1}) inclinação {3:F0} % ({4} pontos de rampa no raio); mandei {5} (a {6:F1} m, {7}) atravessar a {8:F1} m/s até ({9:F1}, {10:F1})",
      centro.x, centro.y, centro.z, incl * 100f, rampas, quem.name, Mathf.Sqrt(melhorD), quem.Andando ? "partiu" : "NÃO partiu", vel, destino.x, destino.z);
  }
}
