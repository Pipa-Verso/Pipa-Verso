using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
// P07: diagnóstico — o NPC mais perto que está puxando a pipa do fio: clipe, ocupado, pose calculada (clipe/peso), Perto, a cada 0,5 s por 14 s.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { var t = o.GetType(); var f = t.GetField(n, F); return f != null ? f.GetValue(o) : t.GetProperty(n, F)?.GetValue(o); }
  static object alvo; static double t0, ult; static StringBuilder sb = new StringBuilder();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = G(J, "missao"); var praca = (System.Collections.IList)G(mis, "praca_");
    alvo = null; foreach (var e in praca) if (((PipaVerse.Rival)G(e, "bot")).Desenroscando) { alvo = e; break; }
    if (alvo == null) return "ninguém desenroscando";
    var p = (PipaVerse.Personagem)G(alvo, "p");
    sb.Clear(); sb.AppendLine($"{G(alvo, "nome")}: Tem(recolher)={p.Tem("recolher")} Tem(frustrado)={p.Tem("frustrado")} Tem(puxar_linha)={p.Tem("puxar_linha")}");
    t0 = EditorApplication.timeSinceStartup; ult = 0; EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return sb.ToString();
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double t = EditorApplication.timeSinceStartup - t0; if (t - ult < 0.5) return; ult = t;
    var b = (PipaVerse.Rival)G(alvo, "bot"); var p = (PipaVerse.Personagem)G(alvo, "p"); var go = (GameObject)G(alvo, "go");
    var ecj = go.GetComponent<PipaVerse.EmpinarComoJogador>();
    var perto = ecj != null ? typeof(PipaVerse.EmpinarComoJogador).GetMethod("Perto", F).Invoke(ecj, null) : null;
    var raiz = ecj != null ? typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ecj, null) : null;
    var pn = b.PipaNoFio; sb.AppendLine($"{t:F1}s desT={G(b, "desenroscoT")} puxadaEm={(pn != null ? pn.PuxadaEm : -1):F1} agora={Time.time:F1} parada={G(alvo, "parada")} descarregada={b.kite.Descarregada} distVista={G(alvo, "distVista")} correndo={G(alvo, "correndo")} chuva={G(alvo, "chuva")} des={b.Desenroscando} pux={b.PuxandoDoFio} anim={p.Animacao} ocupado={p.Ocupado} poseClipe={G(ecj, "clipe")} peso={G(ecj, "peso"):0.00} perto={perto} raiz={(raiz != null)} andando={b.andando} kite={b.kite.state}");
    if (t > 14) { System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/diag_anim.txt", sb.ToString()); EditorApplication.update -= Passo; }
  }
}
