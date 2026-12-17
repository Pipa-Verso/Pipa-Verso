// 15/10/2026: saudação + m1_1 — a primeira fala espera a saudação terminar; depois de ~4 s confere o que toca.
using UnityEngine; using UnityEditor; using PipaVerse.Demo;
public static class Script {
  static double t0; static AudioSource fonte; static string antes;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists(Arq)) { var r = System.IO.File.ReadAllText(Arq); System.IO.File.Delete(Arq); return r; }
    var m = Object.FindFirstObjectByType<Missao>(); var dlg = Object.FindFirstObjectByType<Dialogo>();
    var voz = VozDigo.Em(m.digoP.gameObject); fonte = m.digoP.GetComponentInChildren<AudioSource>();
    int q = voz.Saudacao();
    dlg.Falar(null, Dialogo.F("Digo", $"{VozDigo.TextoSaudacao[q]} Chegou agora em Reelo City? Eu sou o Digo, o cara das pipas por aqui."));
    antes = $"logo após abrir: {fonte.clip.name} ({fonte.clip.length:F1}s)";
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return antes + " — rode de novo em 6 s";
  }
  const string Arq = "Temp/voz_saudacao.txt";
  static void T() {
    if (EditorApplication.timeSinceStartup - t0 < 4.5) return; EditorApplication.update -= T;
    System.IO.File.WriteAllText(Arq, antes + $" | depois de 4,5 s: {(fonte.clip != null ? fonte.clip.name : "-")} tocando={fonte.isPlaying}");
  }
}
