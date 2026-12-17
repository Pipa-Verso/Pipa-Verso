// 29/10 T30 — SÓ LEITURA no Play: 20 s de trânsito (todos e os a até 150 m do jogador). Grava t07/transito_c3_print40.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using PipaVerse;
public static class Script { static double fim; static int q; static double vS, vP, nS, nP, parS, parP; static PipaVerse.Motorista[] ms; static int[] c0;
  static int[] Cont() => new[] { TrafegoCidade.Contornos, TrafegoCidade.CiclosDesfeitos, TrafegoCidade.Reciclagens, TrafegoCidade.ReciclagensTravados, Motorista.AtropelamentosPasso, Motorista.ParadasPorGente, TrafegoCidade.Buzinas, TrafegoCidade.CaixaSegurou };
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; ms = Object.FindObjectsByType<Motorista>(FindObjectsSortMode.None); q = 0; vS = vP = nS = nP = parS = parP = 0; c0 = Cont(); fim = EditorApplication.timeSinceStartup + 20; EditorApplication.update -= P; EditorApplication.update += P; return "medindo transito " + ms.Length; }
  static int ult = -1;
  static void P() { if (!Application.isPlaying) { EditorApplication.update -= P; return; } if (Time.frameCount == ult) return; ult = Time.frameCount; q++;
    var j = Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    foreach (var m in ms) { if (m == null || !m.isActiveAndEnabled) continue; vS += m.v; nS++; if (m.v < 0.3f) parS++; if ((m.pos - pj).sqrMagnitude < 150f * 150f) { vP += m.v; nP++; if (m.v < 0.3f) parP++; } }
    if (EditorApplication.timeSinceStartup < fim) return; EditorApplication.update -= P;
    var at = ms.Where(m => m != null && m.isActiveAndEnabled).ToArray(); var c1 = Cont(); var nomes = new[] { "contornos", "ciclos", "reciclagens", "recicl_travados", "atropel_passo", "paradas_gente", "buzinas", "caixa_segurou" };
    var mot = string.Join(" ", at.GroupBy(m => m.MotivoParada).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count(m => m.v < 0.3f)));
    var txt = $"c3_print40: {q} quadros, {at.Length} carros | todos: v média {vS / System.Math.Max(1.0, nS) * 3.6:F1} km/h, parados {100 * parS / System.Math.Max(1.0, nS):F0}% | até 150 m: {nP / System.Math.Max(1.0, q):F0} carros, v média {vP / System.Math.Max(1.0, nP) * 3.6:F1} km/h, parados {100 * parP / System.Math.Max(1.0, nP):F0}% | parado>15s agora: {at.Count(m => m.Parado > 15f)}, travados: {at.Count(m => m.Travado)} | motivo (só parados): {mot} | em 20 s: " + string.Join(" ", nomes.Select((n, i) => n + "=" + (c1[i] - c0[i])));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/t07/transito_c3_print40.txt", txt); } }
