// item 2 (29/10/2026): prova no Play da instrução do começo. ARG: ini | estado | toque | teclado | avancar | foto_<nome>
using UnityEngine; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
    var ent = (PipaVerse.Entrada)typeof(PipaVerse.Jogo).GetField("entrada", F).GetValue(j);
    var dlg = (PipaVerse.Demo.Dialogo)typeof(PipaVerse.Jogo).GetField("dialogo", F).GetValue(j);
    var ins = j.GetComponent<PipaVerse.UI.InstrucaoEnredo>();
    if (ARG == "ini") { PipaVerse.Demo.EstadoDemo.SemGravar = true; typeof(PipaVerse.Jogo).GetMethod("IniciarPrologo", F).Invoke(j, null); typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true); return "prólogo iniciado"; }
    if (ARG == "toque") { ent.touchMode = true; }
    if (ARG == "teclado") { ent.touchMode = false; }
    if (ARG == "avancar") typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F).Invoke(dlg, null);
    if (ARG.StartsWith("foto_")) ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item02_instrucao_inicio/" + ARG.Substring(5) + ".png");
    string txt = "";
    var c = GameObject.Find("instrucao_enredo");
    if (c != null) foreach (var t in c.GetComponentsInChildren<UnityEngine.UI.Text>(true)) txt += t.name + "='" + t.text + "' ";
    var dica = GameObject.Find("dialogo");
    string d = "";
    if (dica != null) { var tr = dica.transform.Find("dica"); if (tr != null) d = tr.GetComponent<UnityEngine.UI.Text>().text; }
    return $"{ARG}: instrucao={(ins != null && ins.Ativo)} cartaoNaTela={(c != null && c.activeInHierarchy)} dialogo={dlg.Ativo} toque={ent.touchMode} dicaFala='{d}' | {txt}";
  }
}
