// P06 (25/11/2026): conferência do começo da regressão (rodar em Play, depois de entrar na cidade). ARG = "ir" ou "conferir".
//  ir       → teleporta o jogador para a Arena (430,-115), olhando o semáforo 10 (370,-130), e prende o streaming ali por 900 s.
//  conferir → SETOR=ok se a cena Perto_ da célula do jogador (50 m) e as 8 vizinhas estão carregadas; TRAFEGO=sim se o TrafegoCidade
//             existe, está ligado e já montou; CARROS=n carros do trânsito ligados a até 300 m; JOGADOR=sim; perto=<cenas Perto_ carregadas>.
using UnityEngine; using UnityEngine.SceneManagement; using System.Collections.Generic; using System.Reflection;
public static class Script {
  static readonly object dono = new object();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jog = PipaVerse.Jogador.Atual; if (jog == null) return "JOGADOR=nao";
    var modo = "@ARG@";
    var alvo = new Vector3(430f, 0f, -115f);
    if (modo == "ir") {
      float y = 0f; bool tem = false;
      foreach (var h in Physics.RaycastAll(new Vector3(alvo.x, 400f, alvo.z), Vector3.down, 800f, PipaVerse.ChaoMundo.Mascara, QueryTriggerInteraction.Ignore))
        if (!tem || h.point.y > y) { y = h.point.y; tem = true; }
      jog.Teleportar(new Vector3(alvo.x, (tem ? y : 0f) + 0.05f, alvo.z));
      PipaVerse.Mundo.StreamingSetores.Fixar(dono, alvo, 120f, 900f);
      return $"ir: teleportado para ({alvo.x},{alvo.z}) chao={(tem ? y.ToString("F2") : "sem colisor ainda")}";
    }
    var p = jog.transform.position; int cx = Mathf.FloorToInt(p.x / 50f), cz = Mathf.FloorToInt(p.z / 50f);
    var carregadas = new HashSet<string>(); var lista = new List<string>();
    for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded && s.name.StartsWith("Perto_")) { carregadas.Add(s.name); lista.Add(s.name.Substring(6)); } }
    int faltam = 0;
    for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) if (!carregadas.Contains($"Perto_{cx + dx}_{cz + dz}")) faltam++;
    var tr = PipaVerse.TrafegoCidade.Instancia;
    bool trafego = tr != null && tr.isActiveAndEnabled && !PipaVerse.TrafegoCidade.Montando && tr.Motoristas.Count > 0;
    int carros = 0;
    if (tr != null) foreach (var m in tr.Motoristas) if (m != null && m.isActiveAndEnabled && (m.pos - p).sqrMagnitude < 300f * 300f) carros++;
    // 9 células podem não existir todas (borda do mapa): exige a do jogador + pelo menos 6 das 8 vizinhas
    bool setor = carregadas.Contains($"Perto_{cx}_{cz}") && faltam <= 2;
    return $"JOGADOR=sim SETOR={(setor ? "ok" : "nao")} celula={cx}_{cz} faltam={faltam} TRAFEGO={(trafego ? "sim" : "nao")} CARROS={carros} total={(tr != null ? tr.Motoristas.Count : 0)} perto={string.Join(",", lista)}";
  }
}
