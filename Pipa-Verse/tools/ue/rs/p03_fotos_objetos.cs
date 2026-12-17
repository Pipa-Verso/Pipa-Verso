// 23–24/11/2026 (P03): fotos de perto e como o jogador vê de objetos da O12 (prédios low poly), no Play por setores.
// Lista em PONTOS: nome (para a foto), x, z do centro e distância da câmera. A câmera do jogo (rig) olha o centro do objeto.
// Saída: production/qa/evidence/pedidos_2026-11-23/p03_bancos/o12_objetos/
using UnityEngine; using System.Collections; using System.Reflection;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p03_bancos/o12_objetos/";
  static readonly (string n, float x, float z, float dist, float alt)[] PONTOS = {
    ("LP_137_sobrado_tipoK", 443.45f, 500.51f, 22f, 4f), ("LP_93_mega_encolhido_O12L", 410.8f, 361f, 30f, 8f),
    ("LP_55_textured", 414.31f, 430.72f, 22f, 4f), ("LP_Predio1", 54.09f, 278.22f, 26f, 6f) };
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "fotos O12 iniciadas";
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    var j = PipaVerse.Jogador.Atual; var rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(jogo) as PipaVerse.CameraRig;
    var rel = new System.Text.StringBuilder();
    foreach (var pt in PONTOS) {
      if (pt.dist <= 0f) continue;
      var c = new Vector3(pt.x, 0f, pt.z);
      foreach (var (lado, nome) in new[] { (new Vector3(0, 0, -1), "sul"), (new Vector3(1, 0, 0), "leste") }) {
        var pos = c + lado * pt.dist;
        float y = Physics.Raycast(pos + Vector3.up * 80f, Vector3.down, out var h, 200f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0.2f;
        j.Teleportar(new Vector3(pos.x, y + 0.3f, pos.z)); yield return new WaitForSeconds(14f);
        var alvo = c + Vector3.up * pt.alt; var d = alvo - j.transform.position;
        rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = 0.05f; rig.distancia = 4f;
        yield return new WaitForSeconds(1.5f); yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + $"{pt.n}_{nome}.png", t.EncodeToPNG()); Object.Destroy(t);
        rel.AppendLine($"{pt.n} {nome}: jogador em {j.transform.position}");
      }
    }
    System.IO.File.WriteAllText(P + "fotos.txt", rel.ToString()); System.IO.File.WriteAllText(P + "pronto.txt", "ok");
  }
}
