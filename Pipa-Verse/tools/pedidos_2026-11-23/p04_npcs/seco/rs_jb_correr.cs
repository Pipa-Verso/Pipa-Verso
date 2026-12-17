// 26/11/2026 (ANDAR_NPCS): põe UM NPC para andar ou correr, para a medida do deslize e as fotos nunca saírem vazias. Só no Play de teste; não grava nada.
// x = "<velocidade m/s> <distância m> <parte do nome>"  (ex.: "5 25 Empinador" corre; "0.9 10 Empinador" anda)
// Escolhe o NPC mais perto do jogador (até 40 m) cujo nome contém o texto, com PersonagemMovel e clipe real que não seja de sentar/cadeira, e chama
// PersonagemMovel.Ir (o mesmo caminho do jogo: o Ir acha o ponto no NavMesh). Destino de LADO para a câmera do jogo (direita; se o agente não partir,
// esquerda; depois para a frente). Devolve "indo: <nome> | ..." ou o motivo de não ter ido.
using UnityEngine; using UnityEditor; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "x";
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 3); if (a.Length < 3) return "uso: <vel> <dist> <nome>";
    var ci = CultureInfo.InvariantCulture; float vel = float.Parse(a[0], ci), dist = float.Parse(a[1], ci); string filtro = a[2]; int ordem = 1;
    int its = filtro.LastIndexOf(" ts="); if (its > 0) { Time.timeScale = Mathf.Clamp(float.Parse(filtro.Substring(its + 4), ci), 0.1f, 1f); filtro = filtro.Substring(0, its); }
    int ih = filtro.LastIndexOf(" #"); if (ih > 0 && int.TryParse(filtro.Substring(ih + 2), out var k0)) { ordem = Mathf.Max(1, k0); filtro = filtro.Substring(0, ih); }
    var cand = new System.Collections.Generic.List<(float d, PipaVerse.Demo.PersonagemMovel m)>();
    var j = PipaVerse.Jogador.Atual; var cam = Camera.main; if (j == null || cam == null) return "sem Jogador/câmera";
    PipaVerse.Demo.PersonagemMovel alvo = null; float melhor = 40f * 40f;
    foreach (var m in Object.FindObjectsByType<PipaVerse.Demo.PersonagemMovel>(FindObjectsSortMode.None)) {
      if (m == null || !m.isActiveAndEnabled || !m.name.Contains(filtro) || m.personagem == null) continue;
      string real = "-"; try { real = fReal.GetValue(m.personagem) as string ?? "-"; } catch { }
      if (real.Contains("sent") || real.Contains("cadeira") || real.Contains("levantar")) continue;
      float d = (m.transform.position - j.transform.position).sqrMagnitude; if (d < 40f * 40f) cand.Add((d, m)); }
    cand.Sort((x, y) => x.d.CompareTo(y.d)); if (cand.Count >= ordem) { alvo = cand[ordem - 1].m; melhor = cand[ordem - 1].d; }
    if (alvo == null) return "ninguém com \"" + filtro + "\" a até 40 m do jogador (com PersonagemMovel e fora de assento)";
    var lado = cam.transform.right; lado.y = 0f; lado.Normalize(); var frente = cam.transform.forward; frente.y = 0f; frente.Normalize();
    var p0 = alvo.transform.position; string tentou = "";
    foreach (var dir in new[] { lado, -lado, frente, -frente }) {
      alvo.Ir(p0 + dir * dist, vel);
      tentou += (tentou == "" ? "" : ", ") + (dir == lado ? "direita" : dir == -lado ? "esquerda" : dir == frente ? "frente" : "trás");
      if (alvo.Andando) return $"indo: {alvo.name} | a {Mathf.Sqrt(melhor):F1} m do jogador, {vel:F1} m/s por {dist:F0} m para a {tentou.Substring(tentou.LastIndexOf(' ') + 1)} da câmera"; }
    return "não partiu: " + alvo.name + " (tentei " + tentou + ")";
  }
}
