// T11_icones_mapa (21/10/2026): SÓ PARA O COORDENADOR, NO PLAY GERAL. Abre (ARG=abrir) ou fecha (ARG=fechar) o mapa grande do
// jogo, para tirar o print com cap_tela.cs (ScreenCapture). Não usa câmera nem RenderTexture; não grava nada.
using UnityEngine; using PipaVerse.UI;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play: nada feito";
    var g = Object.FindFirstObjectByType<GpsMapa>(); if (g == null) return "sem GpsMapa";
    g.Abrir("fechar" == "abrir");
    return "mapa aberto=" + g.open + " zoom=" + g.Zoom;
  }
}
