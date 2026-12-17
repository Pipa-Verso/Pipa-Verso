// t34 PROVA 3 (rodada 3, 13/11): igual à t34_prova2.cs + o cartão "Clique para jogar" fica transparente durante as fotos (na fase C ele
// cobria o centro de todas as fotos). Roda DEPOIS do t34_cena3_apl.cs (Play novo). Saída prova3.txt e fotos/r3_*.png.
// t34 PROVA 2 (rodada 2, 12/11). Roda DENTRO de um Play já aberto com a cidade; não entra/sai do Play, não grava nada, não troca save.
// Antes: rs.sh db_modo_livre.cs + fechar_dialogo.cs (aborta se a fala do Digo continuar aberta).
// Por que a 1ª prova não valeu: ela só fotografava "remendos de solo"; como o t34_cena não fez nenhum (0), ela escreveu "nenhum remendo"
// e parou — não mediu tufo nenhum, não tirou foto, nem olhou o lugar do print do Eduardo. E a conferência do t34_cena ("fora do chão > 1 cm
// = 283488", TODOS) estava errada: o G1 planta cada tufo 1,5 cm DENTRO do chão de propósito (g1_aplicar.cs:85), então |d| > 1 cm em todos.
// Esta prova mede o que o Eduardo reclamou — "grama voando" e "grama sem solo":
//  1) cada tufo do G1: chão mais perto a ±60 cm; d = altura do tufo − chão (normal = −0,015). Conta: VOANDO (d > +2 cm), SEM CHÃO
//     (nada a ±60 cm), ENTERRADO fundo (d < −10 cm) e SOBRE PISO QUE NÃO É TERRA (calçada/laje/escada/telhado/asfalto a ±6 cm);
//  2) agrupa (3 m) os tufos sobre piso que não é terra e os voando; lista os maiores grupos com o material do piso;
//  3) fotos (fala desligada, câmera conferida): o lugar do grupo de 1034 tufos apagado (58,1; 314,8) e os maiores grupos do item 2.
// Saída: tools/agentes_12-11/t34_solo/prova3.txt + fotos/r3_*.png.
using UnityEngine; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using System.IO;
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t34_solo/";
  const string BYTES = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/G1_Vegetacao_LajeNova.bytes";
  // ---- 12/11 rodada 2: a fala aberta do Digo ("Esse é o Marreco...") toma a câmera no Dialogo.LateUpdate e estragou TODAS as fotos
  // da fase B (todas saíram com o rosto do Digo). Desliga o Dialogo e esconde o cartão SÓ durante a prova; devolve no fim
  // (não mexe na fila de falas nem no fim da missão).
  static readonly System.Collections.Generic.List<(Behaviour d, bool en, GameObject[] o, bool[] at)> dlg = new System.Collections.Generic.List<(Behaviour, bool, GameObject[], bool[])>();
  static string DialogoFora() {
    InicioFora(); dlg.Clear(); int abertos = 0; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var objs = new System.Collections.Generic.List<GameObject>();
      foreach (var campo in new[] { "painel", "canto" }) { var rt = typeof(PipaVerse.Demo.Dialogo).GetField(campo, BF)?.GetValue(d) as RectTransform; if (rt) objs.Add(rt.gameObject); }
      if (d.Ativo) throw new System.Exception("ABORTADO: a fala do Digo continua aberta — rode db_modo_livre.cs e fechar_dialogo.cs antes desta prova");
      var at = new bool[objs.Count]; for (int i = 0; i < at.Length; i++) at[i] = objs[i].activeSelf;
      dlg.Add((d, d.enabled, objs.ToArray(), at));
      d.enabled = false; foreach (var o in objs) o.SetActive(false); }
    return $"fala aberta desligada durante a prova: {abertos} (Dialogo na cena: {dlg.Count})";
  }
  static void DialogoVolta() { InicioVolta(); foreach (var x in dlg) { if (!x.d) continue; for (int i = 0; i < x.o.Length; i++) if (x.o[i]) x.o[i].SetActive(x.at[i]); x.d.enabled = x.en; } dlg.Clear(); }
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
  // 13/11 rodada 3: o cartão "Clique para jogar" (HudUI.start, aparece quando o editor perde o foco) cobria o CENTRO de todas as fotos
  // da fase C. A HudUI liga/desliga o objeto todo quadro, então ele fica só transparente (CanvasGroup alpha 0) durante a prova.
  static CanvasGroup cgInicio; static bool cgNovo; static float cgAlfa;
  static void InicioFora() {
    var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return;
    var rt = typeof(PipaVerse.UI.HudUI).GetField("start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(hud) as RectTransform; if (!rt) return;
    cgInicio = rt.GetComponent<CanvasGroup>(); cgNovo = !cgInicio; if (cgNovo) cgInicio = rt.gameObject.AddComponent<CanvasGroup>(); cgAlfa = cgInicio.alpha; cgInicio.alpha = 0f;
  }
  static void InicioVolta() { if (!cgInicio) return; if (cgNovo) Object.Destroy(cgInicio); else cgInicio.alpha = cgAlfa; cgInicio = null; }

  static Material MatDoHit(RaycastHit h) {
    var r = h.collider.GetComponent<Renderer>(); if (!r) return null; var mats = r.sharedMaterials; if (mats.Length == 0) return null;
    var mc = h.collider as MeshCollider;
    if (mats.Length > 1 && mc && mc.sharedMesh && mc.sharedMesh.isReadable && h.triangleIndex >= 0) { var m = mc.sharedMesh; int idx = h.triangleIndex * 3;
      for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); if (idx >= d.indexStart && idx < d.indexStart + d.indexCount) return mats[Mathf.Min(s, mats.Length - 1)]; } }
    return mats[0];
  }
  // mesma regra do t34_cena.cs: terra/grama (ChaoTerraGrama, "terra", "grama", LN_piso) = chão de verdade
  static string Classe(RaycastHit h, out string nome) {
    var m = MatDoHit(h); nome = (m ? m.name : "-") + "@" + h.collider.name; string n = nome.ToLowerInvariant(); string sh = m && m.shader ? m.shader.name : "";
    if (n.Contains("asfalto")) return "asfalto";
    if (sh.Contains("ChaoTerraGrama") || n.Contains("terra") || n.Contains("grama") || (n.Contains("ln_piso") && !n.Contains("escuro"))) return "chao";
    return "outro";
  }
  class Grupo { public int n; public Vector3 soma; public Dictionary<string, int> pisos = new Dictionary<string, int>(); }
  static void Por(Dictionary<Vector2Int, Grupo> g, Vector3 p, string piso) { var k = new Vector2Int(Mathf.FloorToInt(p.x / 3), Mathf.FloorToInt(p.z / 3));
    if (!g.TryGetValue(k, out var x)) g[k] = x = new Grupo(); x.n++; x.soma += p; x.pisos[piso] = x.pisos.TryGetValue(piso, out var c) ? c + 1 : 1; }
  static List<(int n, Vector3 c, string pisos)> Juntar(Dictionary<Vector2Int, Grupo> g) {
    var vis = new HashSet<Vector2Int>(); var res = new List<(int n, Vector3 c, string pisos)>();
    foreach (var k0 in g.Keys) { if (!vis.Add(k0)) continue; var f = new Queue<Vector2Int>(); f.Enqueue(k0); int n = 0; Vector3 s = Vector3.zero; var pisos = new Dictionary<string, int>();
      while (f.Count > 0) { var k = f.Dequeue(); var x = g[k]; n += x.n; s += x.soma; foreach (var kv in x.pisos) pisos[kv.Key] = (pisos.TryGetValue(kv.Key, out var c) ? c : 0) + kv.Value;
        for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { var v = new Vector2Int(k.x + a, k.y + b); if (g.ContainsKey(v) && vis.Add(v)) f.Enqueue(v); } }
      res.Add((n, s / n, string.Join(", ", pisos.OrderByDescending(p => p.Value).Take(3).Select(p => p.Key + "=" + p.Value)))); }
    return res.OrderByDescending(r => r.n).ToList();
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (!j || jog == null) return "sem Jogo/jogador";
    var sb = new StringBuilder(); sb.AppendLine("t34_prova3 " + System.DateTime.Now.ToString("HH:mm:ss") + " | " + DialogoFora());
    var b = File.ReadAllBytes(BYTES); int n = System.BitConverter.ToInt32(b, 0);
    int ok = 0, voando = 0, semChao = 0, enterrado = 0, naoTerra = 0, asf = 0; float maxVoo = 0;
    var gNaoTerra = new Dictionary<Vector2Int, Grupo>(); var gVoando = new Dictionary<Vector2Int, Grupo>();
    for (int i = 0; i < n; i++) { int o = 4 + i * 21; var p = new Vector3(System.BitConverter.ToSingle(b, o), System.BitConverter.ToSingle(b, o + 4), System.BitConverter.ToSingle(b, o + 8));
      RaycastHit best = default; float bd = 99; bool achou = false;
      foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore)) { if (h.collider.attachedRigidbody) continue; float dd = Mathf.Abs(p.y - h.point.y); if (dd < bd) { bd = dd; best = h; achou = true; } }
      if (!achou) { semChao++; Por(gVoando, p, "sem chão a ±60 cm"); continue; }
      float d = p.y - best.point.y; var cl = Classe(best, out var piso);
      if (d > 0.02f) { voando++; maxVoo = Mathf.Max(maxVoo, d); Por(gVoando, p, piso); }
      else if (d < -0.10f) enterrado++;
      else if (cl == "asfalto") { asf++; Por(gNaoTerra, p, piso); }
      else if (cl == "outro") { naoTerra++; Por(gNaoTerra, p, piso); }
      else ok++; }
    sb.AppendLine($"TUFOS {n}: na terra ok {ok} | VOANDO (> 2 cm acima) {voando} (maior {maxVoo * 100:F0} cm) | SEM CHÃO a ±60 cm {semChao} | sobre piso que NÃO é terra {naoTerra} + asfalto {asf} | enterrados > 10 cm {enterrado}");
    var gv = Juntar(gVoando); var gn = Juntar(gNaoTerra);
    sb.AppendLine($"grupos VOANDO/SEM CHÃO: {gv.Count}: " + string.Join(" ; ", gv.Take(8).Select(g => $"{g.n} tufos em ({g.c.x:F1}; {g.c.y:F2}; {g.c.z:F1}) piso {g.pisos}")));
    sb.AppendLine($"grupos SOBRE PISO QUE NÃO É TERRA: {gn.Count}: " + string.Join(" ; ", gn.Take(12).Select(g => $"{g.n} tufos em ({g.c.x:F1}; {g.c.y:F2}; {g.c.z:F1}) piso {g.pisos}")));
    File.WriteAllText(SAIDA + "prova3.txt", sb.ToString());
    var alvos = new List<(string nome, Vector3 c)> { ("grupo1034_apagado_58_315", new Vector3(58.1f, float.NaN, 314.8f)) };
    foreach (var g in gn.Take(3)) alvos.Add(($"naoTerra_{g.n}_{g.c.x:F0}_{g.c.z:F0}", g.c));
    foreach (var g in gv.Where(x => x.n >= 20).Take(2)) alvos.Add(($"voando_{g.n}_{g.c.x:F0}_{g.c.z:F0}", g.c));
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var p0 = jog.Posicao; Directory.CreateDirectory(SAIDA + "fotos");
    IEnumerator R() {
      foreach (var a in alvos) {
        var c = a.c; if (float.IsNaN(c.y)) c.y = Physics.Raycast(new Vector3(c.x, 60f, c.z), Vector3.down, out var hc, 120f, ~0, QueryTriggerInteraction.Ignore) ? hc.point.y : 10f;
        Vector3 pe = c + new Vector3(5, 0, 0);
        foreach (var dir in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { var q = c + dir * 5f;
          if (Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.point.y - c.y) < 1.5f) { pe = h.point; break; } }
        jog.Teleportar(pe + Vector3.up * 0.05f);
        for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) { olhar.Invoke(j, new object[] { c, false, 7f }); yield return null; }
        yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(SAIDA + "fotos/r3_" + a.nome + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
        File.AppendAllText(SAIDA + "prova3.txt", $"foto r3_{a.nome}.png alvo ({c.x:F1}; {c.y:F2}; {c.z:F1}) | {Cam(c)}" + System.Environment.NewLine);
      }
      fim?.Invoke(j, null); ChaoSeco(jog, p0); DialogoVolta();
      File.AppendAllText(SAIDA + "prova3.txt", "jogador devolvido em chão seco; FIM " + System.DateTime.Now.ToString("HH:mm:ss") + System.Environment.NewLine);
    }
    j.StartCoroutine(R());
    return sb.ToString().Replace("\n", " | ") + $" fotos ({alvos.Count}) em ~{alvos.Count * 4} s -> {SAIDA}prova3.txt (linha FIM)";
  }
}
