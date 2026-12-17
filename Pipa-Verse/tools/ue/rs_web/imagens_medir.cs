// agente R 05/11/2026: só MEDE as texturas da build da cópia (WebImagensGltf.Medir — nada é gravado). Saída: tools/web/relatorio_imagens_gltf.txt
using UnityEditor; using UnityEngine;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var t = System.Diagnostics.Stopwatch.StartNew();
    PipaVerse.Web.WebImagensGltf.Medir();
    return "ok em " + t.Elapsed.TotalSeconds.ToString("F0") + " s\n" + System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/web/relatorio_imagens_gltf.txt");
  }
}
