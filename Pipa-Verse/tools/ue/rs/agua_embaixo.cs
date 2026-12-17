// [18/10/2026] Teste do visual embaixo d'água (EmbaixoDagua.cs). Modo em @ARG@ (sed → _ae_tmp.cs):
//   por            → jogador no meio do lago nadando      mergulhar → afunda (clique esquerdo)
//   descer P       → nada para a frente com a câmera no pitch P (ex.: -0.7 desce, 0.6 olha para cima)
//   parar          → sem tecla (paira)                    subir → Espaço
//   pitch P        → só gira a câmera                      foto NOME → print em tools/fotos_agua
//   estado         → câmera/nível/mergulho/telas
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "ERRO: fora do Play";
    var a = "@ARG@".Split(' '); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = typeof(PipaVerse.Jogo).GetField("rig", BF).GetValue(jogo);
    switch (a[0]) {
      case "por": {
        var alvo = new Vector3(-112f, 0f, -232f); float? ag = PipaVerse.AguaMundo.Nivel(alvo);
        if (ag == null) return "ERRO: sem água";
        j.Teleportar(new Vector3(alvo.x, ag.Value - 1.0f, alvo.z)); PipaVerse.Jogo.DirTeste = null;
        return $"no lago, água {ag:F2}"; }
      case "mergulhar": PipaVerse.Jogo.MergulharTeste = true; return "mergulhar";
      case "descer": case "pitch": {
        float p = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
        rig.GetType().GetField("pitch").SetValue(rig, p);
        var f = PipaVerse.Tri.Frente(j.facing); rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(f.x, -f.z));
        if (a[0] == "descer") PipaVerse.Jogo.DirTeste = new Vector3(f.x, 0f, f.z);
        return "pitch " + p; }
      case "fim": { var hud = typeof(PipaVerse.Jogo).GetField("hud", BF).GetValue(jogo); hud.GetType().GetField("EsconderInicio", BF).SetValue(hud, false); typeof(PipaVerse.Jogo).GetField("everLocked", BF).SetValue(jogo, false); PipaVerse.Jogo.DirTeste = null; return "fim"; }
      case "parar": PipaVerse.Jogo.DirTeste = null; return "parado";
      case "subir": PipaVerse.Jogo.DirTeste = Vector3.zero; PipaVerse.Jogo.PularTeste = true; return "subir";
      case "foto": {
        { var hud = typeof(PipaVerse.Jogo).GetField("hud", BF).GetValue(jogo); hud.GetType().GetField("EsconderInicio", BF).SetValue(hud, true); typeof(PipaVerse.Jogo).GetField("everLocked", BF).SetValue(jogo, true); }
        var dir = "D:/Pipa Verse/Pipa-Verse/tools/fotos_agua"; System.IO.Directory.CreateDirectory(dir);
        ScreenCapture.CaptureScreenshot($"{dir}/{a[1]}.png"); return "foto " + a[1]; }
      default: {
        var c = Camera.main; var e = PipaVerse.EmbaixoDagua.Instancia; var mg = j.GetComponent<PipaVerse.Mergulho>();
        float? n = PipaVerse.AguaMundo.Nivel(c.transform.position);
        string telas = e == null ? "sem EmbaixoDagua" : string.Join(",", e.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.name + "=" + r.enabled + (r.sharedMaterial ? "" : "(SEM MATERIAL)")));
        var ps = e == null ? "" : string.Join(",", e.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.name + ":" + p.particleCount));
        var lp = Object.FindAnyObjectByType<AudioListener>()?.GetComponent<AudioLowPassFilter>();
        return $"cam {c.transform.position:F2} nivel {n:F2} submersa={PipaVerse.EmbaixoDagua.CameraSubmersa} mergulho={mg?.Submerso} folego={mg?.Folego:F1} jogador {j.transform.position:F2} | {telas} | {ps} | lowpass={(lp ? lp.enabled + " " + lp.cutoffFrequency.ToString("F0") : "-")}"; }
    }
  }
}
