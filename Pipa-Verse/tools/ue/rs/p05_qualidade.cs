// P05 (24/11): em Play (sem gravar), perfil MÍNIMO para a foto caber na memória: finge placa de 1 GB (OrcamentoVideo.vram = 1024,
// como o -vram 1024 da build) e põe a qualidade 0 (Baixa) à mão, sem gravar PlayerPrefs.
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    var ov = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.OrcamentoVideo") ?? a.GetType("PipaVerse.Mundo.OrcamentoVideo")).FirstOrDefault(x => x != null);
    if (ov != null) { ov.GetField("vram", F)?.SetValue(null, 1024); ov.GetField("emulaVram", F)?.SetValue(null, true); }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    var menu = typeof(PipaVerse.Jogo).GetField("menu", F)?.GetValue(j) as PipaVerse.Demo.MenuInicial; if (menu == null) return "sem menu";
    menu.escolhaManual = true; typeof(PipaVerse.Demo.MenuInicial).GetField("qual", F).SetValue(menu, 0);
    typeof(PipaVerse.Demo.MenuInicial).GetMethod("Atualizar", F).Invoke(menu, null);
    return $"qualidade {menu.Qualidade} | {(ov != null ? ov.GetProperty("Estado")?.GetValue(null) : "sem OrcamentoVideo")}";
  }
}
