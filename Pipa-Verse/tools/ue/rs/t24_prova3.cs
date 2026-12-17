// t24 PROVA 3 (rodada 3, 13/11): igual à t24_prova2.cs + o cartão "Clique para jogar" fica transparente durante as fotos (na fase C ele
// cobria o centro de todas as fotos). E a câmera vai para o lado ABERTO do prédio (na fase C o 203 foi fotografado com um prédio vizinho na
// frente): de 16 direções, a primeira em que 14 m à frente da fachada estão livres a 1,6 m do chão. Roda DEPOIS do t24_cena3_apl.cs (Play novo).
// t24 PROVA 2 (rodada 2, 12/11) — depois da t24_cena2_apl.cs, num Play NOVO. Igual à t24_prova.cs + (a) fala do Digo desligada durante as
// fotos (na fase B as 13 fotos saíram com o rosto do Digo); (b) base medida só no LOD0 sem os Z_Rodape (o 167 deu base -10,95 m na
// fase B porque somava LOD1/rodapé); (c) 'placas largas' só as que ficam até 1,3 m acima do pé (antes contava telhado); (d) câmera conferida.
// Saída fotos/r3_<glb>.png e fotos/r3_log.txt.
// t24 (12/11/2026) PROVA (fase B, dentro do Play já aberto com a cidade): EM PLAY — para cada prédio do plano do t24, põe o jogador na calçada em frente (diagonal de 35°, a 10 m da
// fachada), a câmera do jogo olha a base do prédio (Jogo.ConferirOlhar, a mesma câmera, nenhuma nova) e tira print da tela em
// tools/agentes_12-11/t24_chao_predio/fotos/<ARG>_<glb>.png. ARG = antes | depois. Registro em fotos/<ARG>_log.txt.
using UnityEngine; using System.Collections; using System.Linq; using System.IO; using System.Text;
public static class Script {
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
  static bool EmLod1(Transform t) { for (; t != null; t = t.parent) if (t.name == "LOD1") return true; return false; }
  const string ARG = "r3";
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t24_chao_predio/";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!j) return "sem Jogo";
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var nomes = File.ReadAllLines(DIR + "plano.txt").Where(l => l.Contains("|") && !l.StartsWith("#")).Select(l => l.Split('|')[0]).ToList();
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
    var log = new StringBuilder();
    IEnumerator R() {
      foreach (var n in nomes) {
        var go = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos/Predio_" + n);
        if (!go) { log.AppendLine(n + ": não achei"); continue; }
        var rs = go.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !EmLod1(r.transform) && !r.name.StartsWith("Z_Rodape")).ToArray(); if (rs.Length == 0) { log.AppendLine(n + ": sem render"); continue; }
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var dir = Quaternion.Euler(0, 35, 0) * go.transform.forward; dir.y = 0; dir.Normalize();
        float meio = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(dir.x), 0, Mathf.Abs(dir.z))));
        for (int a = 0; a < 16; a++) {   // lado aberto: 14 m livres a partir de 1 m da fachada, 1,6 m acima do chão
          var d2 = Quaternion.Euler(0, 35 + a * 22.5f, 0) * go.transform.forward; d2.y = 0; d2.Normalize();
          float m2 = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(d2.x), 0, Mathf.Abs(d2.z))));
          var o2 = b.center + d2 * (m2 + 1f); o2.y = b.min.y + 1.6f;
          if (!Physics.Raycast(o2, d2, 14f, ~0, QueryTriggerInteraction.Ignore)) { dir = d2; meio = m2; break; } }
        var p = b.center + dir * (meio + 12f); p.y = b.min.y + 20f;
        if (Physics.Raycast(p, Vector3.down, out var h, 60f)) p.y = h.point.y + 0.05f; else p.y = b.min.y;
        jog.Teleportar(p);
        var olha = new Vector3(b.center.x, Mathf.Max(b.min.y, 0.15f) + 1.2f, b.center.z);
        for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { mi.Invoke(j, new object[] { olha, false, 0f }); yield return null; }
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(DIR + "fotos/" + ARG + "_" + n + ".png");
        var am = new System.Collections.Generic.List<float>();
        for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; var o = new Vector3(b.center.x + Mathf.Cos(a) * (b.extents.x + 1.2f), b.min.y + 30, b.center.z + Mathf.Sin(a) * (b.extents.z + 1.2f));
          foreach (var hh in Physics.RaycastAll(o, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) { if (hh.collider.transform.IsChildOf(go.transform)) continue; am.Add(hh.point.y); break; } }
        am.Sort(); float calc = am.Count > 0 ? am[am.Count / 2] : float.NaN;
        var chatasN = rs.Where(r => r.bounds.size.y < 1.3f && r.bounds.max.y < b.min.y + 1.3f && r.bounds.size.x * r.bounds.size.z > 0.3f * b.size.x * b.size.z).Select(r => r.name).ToList(); int chatas = chatasN.Count;
        log.AppendLine($"{n}: base do prédio {b.min.y:F3} | calçada em volta (mediana) {calc:F3} | prédio-calçada {(b.min.y - calc) * 1000:F0} mm (negativo = pé enterrado, não aparece; positivo = flutua) | placas no chão restantes {chatas} {string.Join(",", chatasN)} | {Cam(olha)}");
        log.AppendLine($"{n}: jogador {p.ToString("F2")} olha {olha.ToString("F2")} base {b.min.y:F3}");
        yield return new WaitForSecondsRealtime(0.5f);
      }
      DialogoVolta(); File.WriteAllText(DIR + "fotos/" + ARG + "_log.txt", log.ToString() + "FIM\n");
    }
    log.AppendLine("t24_prova3 " + System.DateTime.Now.ToString("HH:mm:ss") + " | " + DialogoFora());
    j.StartCoroutine(R()); return "prova t24 " + ARG + ": " + nomes.Count + " prédios (~3 s cada)";
  }
}
