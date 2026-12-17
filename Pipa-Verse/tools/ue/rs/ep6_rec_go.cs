// 03/12/2026 (pipa-verse-5b, ep. 6 Cena 4): grava quadros da tela do jogo (câmera do jogo, sem câmera nova nem RenderTexture).
// ARG "NOME;QUADROS": Time.captureFramerate=24 e ScreenCapture.CaptureScreenshot a cada quadro em tools/episodios/ep06_cena4/NOME/.
// ARG "estado": diz quantos quadros já saíram. Ao terminar, captureFramerate volta a 0.
using System.Collections; using System.IO; using UnityEngine;
public static class Script {
  const string ARG = "corte37;1440"; const string BASE = "D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/";
  public static int feitos, total; public static string nome;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (ARG == "estado") return $"{nome}: {feitos}/{total} tela {Screen.width}x{Screen.height} cf={Time.captureFramerate}";
    var a = ARG.Split(';'); nome = a[0]; total = int.Parse(a[1]); feitos = 0;
    Directory.CreateDirectory(BASE + nome);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Rec());
    return $"gravando {nome} {total} quadros, tela {Screen.width}x{Screen.height}";
  }
  static IEnumerator Rec() {
    Time.captureFramerate = 24;
    for (int i = 0; i < total; i++) { ScreenCapture.CaptureScreenshot($"{BASE}{nome}/q{i:0000}.png"); feitos = i + 1; yield return null; }
    yield return null; Time.captureFramerate = 0;
  }
}
