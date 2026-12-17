// agente F: grava o relatório de memória (ARG = rótulo) na pasta do projeto e copia para medidas/
using UnityEngine;
public static class Script {
  public static string Run() {
    if (!UnityEditor.EditorApplication.isPlaying) return "parado";
    var arq = PipaVerse.MemoriaRelatorio.Gravar("on_cidade2");
    var dst = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/memoria-ram/medidas/memoria_on_cidade2.txt";
    System.IO.File.Copy(arq, dst, true);
    var l = System.IO.File.ReadAllLines(dst);
    return string.Join("\n", l, 0, Mathf.Min(40, l.Length));
  }
}
