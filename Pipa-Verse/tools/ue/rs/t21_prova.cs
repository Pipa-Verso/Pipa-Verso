// 12/11/2026 t21 PROVA (roda DENTRO de um Play já aberto com a cidade carregada; não entra/sai do Play, não grava nada).
// Eduardo: "Tem um objeto estranho em cima do asfalto, precisa limpar isso e deixar só o asfalto."
// 1) confere que os planos de chão dos prédios apagados não existem mais (renderers com esses nomes = 0);
// 2) em cada área onde estavam: grade de raios de cima a cada 1 m -> tem chão (sem buraco) e qual é a superfície de cima;
// 3) para cada local: teleporta o jogador para a rua ao lado, câmera do jogo olhando a área, print em t21_asfalto/fotos/depois_<local>.png.
// Resultado em tools/agentes_12-11/t21_asfalto/prova.txt (o retorno diz "indo"; a coroutine leva ~25 s).
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (j == null || jog == null) return "sem Jogo/jogador";
    var pasta = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t21_asfalto/";
    // nome do local, centro e meia-caixa (x,z) da área do plano apagado (medido antes, sobras_v1.txt), ponto de rua para o jogador
    var locais = new (string n, Vector2 c, Vector2 meia, Vector2 jogador)[] {
      ("beiramar", new Vector2(-209.6f, 233.3f), new Vector2(7.9f, 10.2f), new Vector2(-199.8f, 243.2f)),
      ("predio99", new Vector2(217.2f, 434.4f), new Vector2(5.9f, 10.3f), new Vector2(212.2f, 421.2f)),
      ("predio72", new Vector2(232.8f, 326.9f), new Vector2(8.0f, 18.0f), new Vector2(226.8f, 314.2f)),
      ("b154",     new Vector2(501.3f, 302.7f), new Vector2(8.7f, 6.6f),  new Vector2(509.2f, 314.2f)) };
    var nomes = new[] { "Object_16_Material7_0", "Plane002_Material #2_0", "Line196_23 - Default_0", "Office Building_Material.004_0", "pCube21_cal" };
    var sb = new StringBuilder();
    var restam = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => nomes.Any(n => r.name.StartsWith(n))).ToList();
    sb.AppendLine($"renderers dos planos apagados ainda na cena: {restam.Count} {string.Join(" ; ", restam.Select(r => r.name))}");
    foreach (var L in locais) {
      int n = 0, buraco = 0; var topo = new Dictionary<string, int>();
      for (float x = L.c.x - L.meia.x; x <= L.c.x + L.meia.x; x += 1f) for (float z = L.c.y - L.meia.y; z <= L.c.y + L.meia.y; z += 1f) {
        n++; var hs = Physics.RaycastAll(new Vector3(x, 3f, z), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.attachedRigidbody).OrderByDescending(h => h.point.y).ToList();
        if (hs.Count == 0) { buraco++; continue; } var k = hs[0].collider.name; topo[k] = topo.TryGetValue(k, out var c) ? c + 1 : 1; }
      sb.AppendLine($"{L.n}: pontos {n}, sem chão (buraco) {buraco}, superfície de cima: {string.Join(", ", topo.OrderByDescending(t => t.Value).Take(6).Select(t => t.Key + "=" + t.Value))}");
    }
    System.IO.File.WriteAllText(pasta + "prova.txt", sb.ToString());
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    IEnumerator R() {
      foreach (var L in locais) {
        float y = 0; if (Physics.Raycast(new Vector3(L.jogador.x, 300f, L.jogador.y), Vector3.down, out var h, 600f, ~0, QueryTriggerInteraction.Ignore)) y = h.point.y;
        jog.Teleportar(new Vector3(L.jogador.x, y + 0.05f, L.jogador.y));
        var alvo = new Vector3(L.c.x, y, L.c.y);
        for (float t = 0; t < 4f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, 9f }); yield return null; }
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(pasta + "fotos/depois_" + L.n + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        System.IO.File.AppendAllText(pasta + "prova.txt", $"foto depois_{L.n}.png (jogador em {jog.Posicao})\n");
      }
      fim?.Invoke(j, null); System.IO.File.AppendAllText(pasta + "prova.txt", "FIM\n");
    }
    j.StartCoroutine(R()); return "indo (~25 s) — resultado em t21_asfalto/prova.txt; " + sb.ToString().Replace("\n", " | ");
  }
}
