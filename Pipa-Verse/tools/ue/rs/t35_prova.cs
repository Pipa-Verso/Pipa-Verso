// t35 (12/11/2026) — PROVA dentro de um Play JÁ ABERTO com a cidade carregada (não entra/sai do Play, não grava nada, não troca save).
// Laje de terra da Laje Nova: balaustrada no ar (bloco da laje tinha sido jogado a 4,8 km pelo r1_trocar.cs) -> bloco restaurado.
// Roda em corrotina (~45 s): fotos ANTES (bloco desligado SÓ neste Play) e DEPOIS, de baixo e de cima do degrau, + medições.
// Resultado: tools/agentes_12-11/t35_cerca/prova.txt e fotos em tools/agentes_12-11/t35_cerca/fotos/play_*.png
using UnityEngine; using System.Collections; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/";
  static GameObject[] Laje() => Resources.FindObjectsOfTypeAll<Transform>().Where(x => (x.name == "Laje_Principal_Base" || x.name == "Laje_Caixa_e_Floreiras")
      && x.parent && x.parent.name == "Bairro_LajeNova" && x.gameObject.scene.IsValid()).Select(x => x.gameObject).ToArray();
  static float Chao(float x, float z, float de = 40f) => Physics.Raycast(new Vector3(x, de, z), Vector3.down, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!j) return "sem Jogo (cidade não carregada)";
    System.IO.File.WriteAllText(D + "prova.txt", "rodando " + System.DateTime.Now + "\n");
    j.StartCoroutine(Rodar(j)); return "prova t35 iniciada (~45 s) -> " + D + "prova.txt";
  }
  static string Medir(StringBuilder sb, string rot) {
    // fundo da balaustrada na laje: menor y por célula de 0,25 m; raio 4 cm por dentro, ignorando a própria cerca
    var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Guarda_corpos"); var mf = g.GetComponent<MeshFilter>(); var t = g.transform; var col = g.GetComponent<Collider>();
    var cel = new Dictionary<(int, int), Vector3>();
    foreach (var lv in mf.sharedMesh.vertices) { var w = t.TransformPoint(lv); if (w.x < -110 || w.x > -49.5f || w.z < 368 || w.z > 396 || w.y < 14.9f) continue;
      var k = (Mathf.FloorToInt(w.x / 0.25f), Mathf.FloorToInt(w.z / 0.25f)); if (!cel.TryGetValue(k, out var o) || w.y < o.y) cel[k] = w; }
    int n = 0, vao = 0; float mx = 0;
    foreach (var kv in cel) { float mloc = 1e9f; for (int a = -2; a <= 2; a++) for (int c = -2; c <= 2; c++) if (cel.TryGetValue((kv.Key.Item1 + a, kv.Key.Item2 + c), out var q)) mloc = Mathf.Min(mloc, q.y);
      var p = kv.Value; if (p.y > mloc + 0.01f) continue; n++;
      var hs = Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider != col).OrderBy(h => h.distance).ToArray();
      float gap = hs.Length > 0 ? hs[0].distance - 0.3f : 30f; if (gap > 0.05f) { vao++; mx = Mathf.Max(mx, gap); } }
    var r = $"{rot}: base da cerca da laje {n} pontos, sem apoio (>5 cm) {vao}, maior vão {mx:F2} m";
    // raio horizontal de baixo (rua, 1 m acima) contra a frente da laje
    foreach (var x in new[] { -85f, -75.7f, -65f }) { float y0 = Chao(x, 362f, 14f); var o = new Vector3(x, y0 + 1f, 362f);
      r += Physics.Raycast(o, Vector3.forward, out var hh, 20f, ~0, QueryTriggerInteraction.Ignore) ? $" | raio x{x} -> {hh.collider.name} z{hh.point.z:F2}" : $" | raio x{x} -> nada (passa por baixo da cerca)"; }
    sb.AppendLine(r); return r;
  }
  static IEnumerator Rodar(PipaVerse.Jogo j) {
    var sb = new StringBuilder(); var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p0 = jog.Posicao;
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var laje = Laje(); sb.AppendLine($"objetos da laje: {laje.Length} " + string.Join(", ", laje.Select(l => $"{l.name} {l.GetComponent<Renderer>().bounds.min:F1}..{l.GetComponent<Renderer>().bounds.max:F1}")));
    IEnumerator Foto(Vector3 alvo, float seg, string nome) { for (float t = 0; t < seg; t += Time.unscaledDeltaTime) { olhar.Invoke(j, new object[] { alvo, false, 0f }); yield return null; }
      ScreenCapture.CaptureScreenshot(D + "fotos/" + nome + ".png"); for (int i = 0; i < 3; i++) { olhar.Invoke(j, new object[] { alvo, false, 0f }); yield return null; } sb.AppendLine("foto " + D + "fotos/" + nome + ".png"); }
    void Ir(float x, float z) { float y = Chao(x, z); jog.Teleportar(new Vector3(x, y + 0.05f, z)); }
    // DEPOIS (como ficou)
    Medir(sb, "DEPOIS");
    Ir(-71f, 361f); yield return new WaitForSecondsRealtime(1.5f);
    yield return Foto(new Vector3(-76f, 14.6f, 370f), 1.5f, "play_depois_baixo");
    Ir(-92f, 381f); yield return new WaitForSecondsRealtime(2f);
    sb.AppendLine($"jogador posto em cima da laje (-92;381): pés y {jog.Posicao.y:F2} depois de 2 s (topo da laje 15,25 = está em pé nela)");
    yield return Foto(new Vector3(-101f, 15.8f, 375.5f), 1.5f, "play_depois_cima_oeste");
    yield return Foto(new Vector3(-75.7f, 15.8f, 370f), 1.5f, "play_depois_cima_ponta");
    // ANTES (bloco desligado só neste Play = como estava desde 21/10)
    Ir(-71f, 361f); yield return new WaitForSecondsRealtime(1f);
    foreach (var l in laje) l.SetActive(false); yield return new WaitForSecondsRealtime(0.5f);
    Medir(sb, "ANTES (bloco desligado)");
    yield return Foto(new Vector3(-76f, 14.6f, 370f), 1.5f, "play_antes_baixo");
    foreach (var l in laje) l.SetActive(true); yield return new WaitForSecondsRealtime(0.5f);
    jog.Teleportar(p0); sb.AppendLine("jogador devolvido a " + p0 + "; bloco religado: " + string.Join(",", laje.Select(l => l.activeSelf)));
    sb.AppendLine("FIM " + System.DateTime.Now);
    System.IO.File.WriteAllText(D + "prova.txt", sb.ToString());
  }
}
