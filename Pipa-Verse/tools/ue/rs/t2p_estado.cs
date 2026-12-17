// 18/11/2026 (T2): por que o F não solta a pipa? Mostra cada condição do Jogo.Atalhos e a pose do jogador.
using UnityEngine; using System.Reflection;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return "?"; }
  static object M(object o, string n) { var m = o.GetType().GetMethod(n, F, null, System.Type.EmptyTypes, null); try { return m != null ? m.Invoke(o, null) : "?"; } catch (System.Exception e) { return "ERRO " + e.InnerException?.Message; } }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var pj = (PipaVerse.Pipa)G(j, "pipa"); var jog = (PipaVerse.Jogador)G(j, "jogador"); var pl = G(j, "planador");
    var est = G(j, "estado"); string motivo = "?";
    try { var eq = G(est, "equip"); var mi = typeof(PipaVerse.Demo.Equip).GetMethod("PodeEmpinar", F); var ps = new object[] { eq, null }; bool ok = (bool)mi.Invoke(null, ps); motivo = ok ? "PodeEmpinar=True" : "PodeEmpinar=False: " + ps[1]; } catch (System.Exception e) { motivo = "equip? " + e.Message; }
    return $"empinando={G(j, "empinando")} pipa={pj.state} InWorld={pj.InWorld} liberada={M(j, "PipaLiberada")} planador={(pl is PipaVerse.Planador p ? p.Ativo.ToString() : "null")} chao={jog.grounded} {motivo} " +
      $"| congelado={jog.congelado} poseCena={G(jog, "PoseCenaAtiva")} clipe={jog.PoseClipe} peso={G(jog, "PosePeso")} saindo={G(jog, "cenaSaindo")} PesoCena={jog.PesoCena} | tela={G(j, "tela")} dialogo={(G(j, "dialogo") is PipaVerse.Demo.Dialogo d ? d.Ativo.ToString() : "-")} gps={G(G(j, "gps"), "open")} mouse={Cursor.lockState} emPrologo={G(j, "emPrologo")} poseAnt={G(j, "poseAnt")}";
  }
}
