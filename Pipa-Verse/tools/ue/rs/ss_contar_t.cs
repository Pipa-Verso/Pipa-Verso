// 06/11/2026 agente SS (Play): contagens dos sistemas do cenário. ARG = rótulo; "setorT_on"/"setorT_off" ligam/desligam o Setor_T fingido.
using UnityEngine; using System.Linq;
public static class Script { const string ARG = "B_pacote_setorT_carregado";
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    if (ARG == "setorT_on" || ARG == "setorT_off") { PipaVerse.Mundo.StreamingSetores.TesteSetor("Setor_T", ARG == "setorT_on"); return "Setor_T " + ARG; }
    if (ARG.StartsWith("hora ")) { PipaVerse.CicloDiaNoite.DefinirHora(float.Parse(ARG.Substring(5), System.Globalization.CultureInfo.InvariantCulture)); return "hora " + ARG; }
    var lc = PipaVerse.LugaresCidade.Instancia; string lug = "sem lugares";
    if (lc != null) lug = $"lugares pronto={lc.Pronto} total {lc.lugares.Count}: " + string.Join(", ", lc.lugares.GroupBy(l => l.tipo).Select(g => $"{g.Key} {g.Count()} ({g.Sum(l => l.cap)} vagas)"));
    var caes = Object.FindObjectsByType<PipaVerse.CaoDeRua>(FindObjectsSortMode.None).Length;
    var pts = PipaVerse.AnimaisCidade.pontosRua.Count;
    var j = PipaVerse.Jogador.Atual;
    var s = $"[{ARG}] {PipaVerse.CicloDiaNoite.ContagemLampadas} | {lug} | cães {caes}, pontos de rua {pts} | CAM-04 atravessáveis {PipaVerse.GTA4.ColisaoCamera.Quantos} | poças ativas {PipaVerse.GTA4.ChuvaPocas.Ativas} | pacote={(PipaVerse.Mundo.DadosSetoresCidade.Atual != null)} | hora {PipaVerse.CicloDiaNoite.Hora:F1} | jogador {(j != null ? j.Posicao.ToString() : "-")}";
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/SS_scripts/contagens.txt", s + "\n");
    return s; } }
