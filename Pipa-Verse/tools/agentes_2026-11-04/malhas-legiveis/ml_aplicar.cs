// agente G (malhas-legiveis) 04/11/2026: roda a etapa WebMalhasLegiveis.Aplicar() na CÓPIA (fora do Play).
using UnityEditor; using UnityEngine;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    PipaVerse.Web.WebMalhasLegiveis.Aplicar();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/web/relatorio_malhas_legiveis.txt";
    return System.IO.File.Exists(f) ? string.Join("\n", System.IO.File.ReadAllLines(f), 0, 8) : "sem relatório";
  }
}
