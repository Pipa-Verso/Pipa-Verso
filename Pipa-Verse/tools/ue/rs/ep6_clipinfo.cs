// 04/12/2026 (ep. 6): SÓ leitura. Comprimento, isLooping e wrapMode dos clipes andar_jogador / andar_natural / cadeira_levantar / idle_peso
// no Empinador_Caio e no Pai no piquenique 3 (o salto na emenda do ciclo). → clipinfo.txt
using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { var sb = new StringBuilder(); var f = typeof(PipaVerse.Personagem).GetField("porNome", BindingFlags.NonPublic | BindingFlags.Instance);
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name == "Empinador_Caio" || x.name == "Pai no piquenique 3")) {
      var d = f.GetValue(p) as Dictionary<string, AnimationClip>; sb.AppendLine($"== {p.name}");
      if (d != null) foreach (var kv in d.Where(k => k.Key.StartsWith("andar") || k.Key.StartsWith("cadeira") || k.Key == "idle_peso")) { var c = kv.Value; if (c == null) continue; var s = c.humanMotion ? "humano" : "genérico";
        sb.AppendLine($"   {kv.Key}: len={c.length:0.0000} fps={c.frameRate} isLooping={c.isLooping} wrap={c.wrapMode} {s} quadros={c.length * c.frameRate:0.0}"); } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/clipinfo.txt", sb.ToString()); return "ok"; } }
