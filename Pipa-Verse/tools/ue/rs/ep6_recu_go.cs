// 03/12/2026 (pipa-verse-5b, ep. 6 Cena 4): grava quadros da tela do jogo (câmera do jogo, sem câmera nova nem RenderTexture).
// ARG "NOME;QUADROS": Time.captureFramerate=24 e ScreenCapture.CaptureScreenshot a cada quadro em tools/episodios/ep06_cena4/NOME/.
// 04/12/2026: variante ep6_recu — por quadro grava em NOME/u.txt o "U" da linha desenhada abaixo da mão, taut, sobra (L − s) e a
// altura da pipa na tela (viewport y), para escolher 8 s sem U e com a pipa dentro do quadro.
// ARG "estado": diz quantos quadros já saíram. Ao terminar, captureFramerate volta a 0.
using System.Collections; using System.IO; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const string ARG = "corte45;960"; const string BASE = "C:/PipaVerse_tomadas_ep06/";   // 04/12/2026: D: cheio — tomadas direto no C:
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
    var pj = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador; var fO = pj.GetType().GetField("lineObj", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
    var sb = new StringBuilder(); var cr = new Vector3[33];
    for (int i = 0; i < total; i++) { ScreenCapture.CaptureScreenshot($"{BASE}{nome}/q{i:0000}.png"); feitos = i + 1; yield return new WaitForEndOfFrame();
      float u = -1f; var lr = (LineRenderer)fO.GetValue(pj); if (lr != null && lr.positionCount >= 33) { lr.GetPositions(cr); u = 0; for (int k = 1; k < 12; k++) u = Mathf.Max(u, cr[0].y - cr[k].y); }
      float angMax = 0f, angPipa = 0f; if (lr != null && lr.positionCount >= 33) for (int k = 1; k < 32; k++) { float a = Vector3.Angle(cr[k] - cr[k - 1], cr[k + 1] - cr[k]); angMax = Mathf.Max(angMax, a); if (k >= 22) angPipa = Mathf.Max(angPipa, a); }
      var vp = Camera.main.WorldToViewportPoint(pj.position);
      sb.AppendLine($"{i} U={u:0.000} taut={pj.taut:0.00} sobra={(pj.lineLength - (pj.position - pj.Ancora).magnitude):0.00} ang={angMax:0.0} angPipa={angPipa:0.0} vy={vp.y:0.000} vx={vp.x:0.000} z={vp.z:0.0} estado={pj.state}"); yield return null; }
    File.WriteAllText($"{BASE}{nome}/u.txt", sb.ToString());
    yield return null; Time.captureFramerate = 0;
  }
}
