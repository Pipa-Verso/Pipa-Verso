// 06/11/2026 agente SS (modo de edição, só leitura da cena): DadosSetoresCidade.Coleta como o pipeline faz, grava o pacote JSON
// do teste. Lâmpadas a menos de 60 m do jogador recebem setor "Setor_T" (finge que o poste foi para uma cena de setor).
// ARG "ligar" = põe o SessionState PV_DadosSetoresTeste (o Play seguinte usa o pacote); "desligar" = apaga.
using UnityEngine; using UnityEditor;
public static class Script { const string ARG = "desligar";
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/SS_scripts/pacote_teste.json";
  public static string Run() {
    if (ARG == "desligar") { SessionState.EraseString("PV_DadosSetoresTeste"); return "teste desligado"; }
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var t0 = System.Diagnostics.Stopwatch.StartNew();
    var c = PipaVerse.Mundo.DadosSetoresCidade.Coleta.De(cena);
    var j = GameObject.Find("Jogador"); var p = j != null ? j.transform.position : Vector3.zero;
    int marcadas = 0; var ls = c.pacote.lampadas;
    for (int i = 0; i < ls.Length; i++) { var d = ls[i].p - p; d.y = 0; if (d.magnitude < 60f) { ls[i].setor = "Setor_T"; marcadas++; } }
    System.IO.File.WriteAllText(ARQ, JsonUtility.ToJson(c.pacote));
    if (ARG == "ligar") SessionState.SetString("PV_DadosSetoresTeste", ARQ);
    return $"coleta {t0.ElapsedMilliseconds} ms: {c.Lampadas} lâmpadas ({marcadas} em Setor_T perto de {p}), {c.Lugares} candidatos de lugar, {c.Pisos} pisos, {c.pacote.raizes.Length} raízes; teste={SessionState.GetString("PV_DadosSetoresTeste", "")}";
  } }
