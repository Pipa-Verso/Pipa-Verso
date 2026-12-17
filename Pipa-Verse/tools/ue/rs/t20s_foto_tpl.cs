// 12/11/2026 t20 (Play): ARG "px;pz;tx;tz;dist;nome" -> teleporta o jogador para (px,pz) no chão, câmera do jogo olhando (tx,tz)
// a dist m (3ª pessoa) por 3 s e grava o print da tela em tools/agentes_12-11/t20_sombra_chao/fotos/<nome>.png (sem câmera extra).
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; float F(int i) => float.Parse(a[i], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
  var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
  float y = 0; if (Physics.Raycast(new Vector3(F(0), 300f, F(1)), Vector3.down, out var h, 600f, ~0, QueryTriggerInteraction.Ignore)) y = h.point.y;
  jog.Teleportar(new Vector3(F(0), y + 0.05f, F(1)));
  float ty = 0; if (Physics.Raycast(new Vector3(F(2), 300f, F(3)), Vector3.down, out var h2, 600f, ~0, QueryTriggerInteraction.Ignore)) ty = h2.point.y;
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  var alvo = new Vector3(F(2), ty, F(3)); float dist = F(4); string nome = a[5]; if (a.Length > 6) PipaVerse.CicloDiaNoite.DefinirHora(F(6));
  IEnumerator R() {
    for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, dist }); yield return null; }
    yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t20_sombra_chao/fotos/" + nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
    for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) yield return null;
    typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(j, null);
  }
  j.StartCoroutine(R()); return $"indo foto {nome} chão y={y:F2} alvo y={ty:F2} chão-hit={h.collider?.name}";
} }
