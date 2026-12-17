// t21 PROVA 2 (rodada 2, 12/11): igual à t21_prova.cs + (a) fala do Digo desligada durante as fotos (na fase B as 4 fotos saíram com o
// rosto do Digo); (b) jogador posto na RUA (raio de 3 m para baixo; antes o raio de 300 m pôs o jogador no telhado do prédio 72, y 33);
// (c) lista os renderers CHATOS que ainda cobrem cada área (o raio de física não vê placa sem colisor); (d) conferência da câmera.
// Saída prova2.txt e fotos/r2_<local>.png.
// 12/11/2026 t21 PROVA (roda DENTRO de um Play já aberto com a cidade carregada; não entra/sai do Play, não grava nada).
// Eduardo: "Tem um objeto estranho em cima do asfalto, precisa limpar isso e deixar só o asfalto."
// 1) confere que os planos de chão dos prédios apagados não existem mais (renderers com esses nomes = 0);
// 2) em cada área onde estavam: grade de raios de cima a cada 1 m -> tem chão (sem buraco) e qual é a superfície de cima;
// 3) para cada local: teleporta o jogador para a rua ao lado, câmera do jogo olhando a área, print em t21_asfalto/fotos/depois_<local>.png.
// Resultado em tools/agentes_12-11/t21_asfalto/prova.txt (o retorno diz "indo"; a coroutine leva ~25 s).
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text;
public static class Script {
  // ---- 12/11 rodada 2: a fala aberta do Digo ("Esse é o Marreco...") toma a câmera no Dialogo.LateUpdate e estragou TODAS as fotos
  // da fase B (todas saíram com o rosto do Digo). Desliga o Dialogo e esconde o cartão SÓ durante a prova; devolve no fim
  // (não mexe na fila de falas nem no fim da missão).
  static readonly System.Collections.Generic.List<(Behaviour d, bool en, GameObject[] o, bool[] at)> dlg = new System.Collections.Generic.List<(Behaviour, bool, GameObject[], bool[])>();
  static string DialogoFora() {
    dlg.Clear(); int abertos = 0; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var objs = new System.Collections.Generic.List<GameObject>();
      foreach (var campo in new[] { "painel", "canto" }) { var rt = typeof(PipaVerse.Demo.Dialogo).GetField(campo, BF)?.GetValue(d) as RectTransform; if (rt) objs.Add(rt.gameObject); }
      if (d.Ativo) throw new System.Exception("ABORTADO: a fala do Digo continua aberta — rode db_modo_livre.cs e fechar_dialogo.cs antes desta prova");
      var at = new bool[objs.Count]; for (int i = 0; i < at.Length; i++) at[i] = objs[i].activeSelf;
      dlg.Add((d, d.enabled, objs.ToArray(), at));
      d.enabled = false; foreach (var o in objs) o.SetActive(false); }
    return $"fala aberta desligada durante a prova: {abertos} (Dialogo na cena: {dlg.Count})";
  }
  static void DialogoVolta() { foreach (var x in dlg) { if (!x.d) continue; for (int i = 0; i < x.o.Length; i++) if (x.o[i]) x.o[i].SetActive(x.at[i]); x.d.enabled = x.en; } dlg.Clear(); }
  // a câmera ficou onde a prova mandou? (alvo no centro da tela = ninguém tomou a câmera)
  static string Cam(Vector3 alvo) { var c = Camera.main; if (!c) return "sem câmera"; var v = alvo - c.transform.position; float ang = Vector3.Angle(c.transform.forward, v);
    return $"câmera em {c.transform.position.ToString("F1")}, alvo a {v.magnitude:F1} m e {ang:F0}° do centro{(ang > 25f ? " — FORA DO QUADRO, foto não vale" : "")}"; }
  // devolve o jogador num chão SECO (na fase B ele acabou dentro do lago depois do t04): se p0 está na água, vai para a calçada do Centro
  static readonly Vector3 SECO = new Vector3(318.33f, 0.04f, 404.54f);
  static void ChaoSeco(PipaVerse.Jogador jog, Vector3 p0) {
    var alvo = PipaVerse.AguaMundo.Nivel(p0) == null ? p0 : SECO;
    if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
    jog.Teleportar(alvo);
  }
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
    var sb = new StringBuilder(); sb.AppendLine("t21_prova2 " + System.DateTime.Now.ToString("HH:mm:ss") + " | " + DialogoFora());
    var restam = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => nomes.Any(n => r.name.StartsWith(n))).ToList();
    sb.AppendLine($"renderers dos planos apagados ainda na cena: {restam.Count} {string.Join(" ; ", restam.Select(r => r.name))}");
    foreach (var L in locais) {
      int n = 0, buraco = 0; var topo = new Dictionary<string, int>();
      for (float x = L.c.x - L.meia.x; x <= L.c.x + L.meia.x; x += 1f) for (float z = L.c.y - L.meia.y; z <= L.c.y + L.meia.y; z += 1f) {
        n++; var hs = Physics.RaycastAll(new Vector3(x, 3f, z), Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.attachedRigidbody).OrderByDescending(h => h.point.y).ToList();
        if (hs.Count == 0) { buraco++; continue; } var k = hs[0].collider.name; topo[k] = topo.TryGetValue(k, out var c) ? c + 1 : 1; }
      sb.AppendLine($"{L.n}: pontos {n}, sem chão (buraco) {buraco}, superfície de cima: {string.Join(", ", topo.OrderByDescending(t => t.Value).Take(6).Select(t => t.Key + "=" + t.Value))}");
      // placas que só têm malha (sem colisor): renderer chato (altura < 0,6 m) com topo entre 2 cm e 80 cm acima da rua, cobrindo > 4 m² da área
      var caixa = new Bounds(new Vector3(L.c.x, 0.4f, L.c.y), new Vector3(L.meia.x * 2, 0.8f, L.meia.y * 2)); var chatas = new List<string>();
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds;
        if (b.size.y > 0.6f || b.max.y < 0.02f || b.max.y > 0.8f || !b.Intersects(caixa)) continue;
        float ax = Mathf.Min(b.max.x, caixa.max.x) - Mathf.Max(b.min.x, caixa.min.x), az = Mathf.Min(b.max.z, caixa.max.z) - Mathf.Max(b.min.z, caixa.min.z);
        if (ax * az < 4f) continue; var nm = r.name.ToLowerInvariant();
        if (nm.Contains("asfalto") || nm.Contains("calcada") || nm.Contains("faixa") || nm.Contains("canteiro") || nm.Contains("meio") || nm.Contains("rua")) continue;
        chatas.Add($"{r.transform.parent?.name}/{r.name} topo y {b.max.y:F2} ({ax * az:F0} m²)"); }
      sb.AppendLine($"   {L.n}: placas sem colisor cobrindo a área (fora rua/calçada/faixa): {chatas.Count} {string.Join(" ; ", chatas.Take(8))}");
    }
    System.IO.File.WriteAllText(pasta + "prova2.txt", sb.ToString());
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    IEnumerator R() {
      foreach (var L in locais) {
        float y = 0; if (Physics.Raycast(new Vector3(L.jogador.x, 3f, L.jogador.y), Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) y = h.point.y;
        jog.Teleportar(new Vector3(L.jogador.x, y + 0.05f, L.jogador.y));
        var alvo = new Vector3(L.c.x, y, L.c.y);
        for (float t = 0; t < 4f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { alvo, false, 9f }); yield return null; }
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(pasta + "fotos/r2_" + L.n + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        System.IO.File.AppendAllText(pasta + "prova2.txt", $"foto r2_{L.n}.png (jogador em {jog.Posicao}) | {Cam(alvo)}\n");
      }
      fim?.Invoke(j, null); DialogoVolta(); System.IO.File.AppendAllText(pasta + "prova2.txt", "FIM\n");
    }
    j.StartCoroutine(R()); return "indo (~25 s) — resultado em t21_asfalto/prova2.txt; " + sb.ToString().Replace("\n", " | ");
  }
}
