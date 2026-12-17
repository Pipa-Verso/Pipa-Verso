// 04/11/2026 agente B: "Continuar" (Jogo.ContinuarExplorando) com cada etapa cronometrada; a missão: GarantirPracaViva e
// GarantirBairrosEmpinando separados, depois IniciarLivre (o resto). Grava em medidas/inicio_medido_@ARG@.txt
using UnityEngine; using System.Reflection; using System.Diagnostics; using System.Text;
public static class Script {
  const string ARG = "@ARG@";
  public static string Run() {
    var bf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var tJ = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"); var j = Object.FindFirstObjectByType(tJ);
    var tM = System.Type.GetType("PipaVerse.Demo.Missao, Assembly-CSharp");
    var sb = new StringBuilder(); var sw = new Stopwatch();
    var est = tJ.GetField("estado", bf).GetValue(j); est.GetType().GetField("introConcluida").SetValue(est, true);
    void T(string nome, System.Action a) { sw.Restart(); a(); sb.AppendLine($"{sw.Elapsed.TotalMilliseconds,9:F1} ms  {nome}"); }
    var menu = tJ.GetField("menu", bf).GetValue(j);
    T("menu.Mostrar(false)", () => menu.GetType().GetMethod("Mostrar", bf).Invoke(menu, new object[] { false, false, false }));
    int modelo = (int)est.GetType().GetField("modelo").GetValue(est);
    T("AplicarModelo", () => tJ.GetMethod("AplicarModelo", bf).Invoke(j, new object[] { modelo }));
    T("AplicarEquipamento", () => tJ.GetMethod("AplicarEquipamento", bf).Invoke(j, null));
    T("EntrarNoJogo", () => tJ.GetMethod("EntrarNoJogo", bf).Invoke(j, null));
    var spawn = (Vector3)tJ.GetField("spawn", bf).GetValue(j);
    var jog = tJ.GetField("jogador", bf).GetValue(j);
    T("Teleportar", () => jog.GetType().GetMethod("Teleportar").Invoke(jog, new object[] { spawn }));
    var m = tJ.GetField("missao", bf).GetValue(j);
    int antes = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Length;
    T("Missao.GarantirPracaViva", () => tM.GetMethod("GarantirPracaViva", bf).Invoke(m, null));
    T("Missao.GarantirBairrosEmpinando", () => tM.GetMethod("GarantirBairrosEmpinando", bf).Invoke(m, null));
    T("Missao.IniciarLivre (resto)", () => tM.GetMethod("IniciarLivre", bf).Invoke(m, null));
    int depois = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Length;
    sb.AppendLine($"Animators na cena: {antes} -> {depois}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/travadas-npcs/medidas/inicio_medido_" + ARG + ".txt", sb.ToString());
    return sb.ToString().Replace("\n", " | ");
  }
}
