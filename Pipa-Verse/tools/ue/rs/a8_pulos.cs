// 11/11/2026 (agente a8, testes pendentes): pulo na calçada, dentro da Reelo Pipas (DentroDeLoja → SemPuloNoQuarto) e de novo
// na calçada. Anda de verdade (Jogo.DirTeste) pela porta aberta; pulo pelo mesmo caminho do Espaço (Jogo.PularTeste).
// Saída: production/qa/evidence/testes-pendentes-2026-11-11/t1_pulos.txt + prints.
using System.Collections; using System.IO; using System.Reflection; using System.Text; using UnityEngine;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/testes-pendentes-2026-11-11";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  static StringBuilder sb; static string arq;
  static void L(string s) { sb.AppendLine(s); Debug.Log("[a8] " + s); File.WriteAllText(arq, sb.ToString(), Encoding.UTF8); }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual;
    if (j == null || jog == null) return "sem jogo";
    var id = File.Exists(PASTA + "/_loja.txt") ? File.ReadAllText(PASTA + "/_loja.txt").Trim() : "pipas";
    var lista = typeof(PipaVerse.Jogo).GetField("lojasAndando", BF).GetValue(j) as IList;
    object l = null; foreach (var x in lista) if ((string)x.GetType().GetField("id").GetValue(x) == id) l = x;
    if (l == null) return "loja " + id + " não registrada (" + lista.Count + " lojas)";
    Directory.CreateDirectory(PASTA); sb = new StringBuilder(); arq = PASTA + "/t1_pulos_" + id + ".txt";
    j.StartCoroutine(T(j, jog, l, id)); return "iniciado " + id;
  }
  static bool SemPuloQ(PipaVerse.Jogo j) => (bool)typeof(PipaVerse.Jogo).GetProperty("SemPuloNoQuarto", BF).GetValue(j);
  static IEnumerator Pulos(PipaVerse.Jogo j, PipaVerse.Jogador jog, string rot, float[] res) {
    PipaVerse.Jogo.DirTeste = Vector3.zero; yield return new WaitForSeconds(0.8f);
    var ini = jog.Posicao; float max = 0f; bool saiu = false;
    L($"[{rot}] início {ini:F3} grounded {jog.grounded} semPulo {jog.semPulo} SemPuloNoQuarto {SemPuloQ(j)} DentroDeLoja {j.DentroDeLoja}");
    for (int k = 1; k <= 3; k++) {
      PipaVerse.Jogo.PularTeste = true; float este = 0f;
      for (float t = 0f; t < 1.3f; t += Time.deltaTime) { yield return null;
        este = Mathf.Max(este, jog.Posicao.y - ini.y); if (!jog.grounded) saiu = true;
        if (k == 1 && Mathf.Abs(t - 0.28f) < Time.deltaTime) ScreenCapture.CaptureScreenshot($"{PASTA}/t1_{rot}_pulo_0.28s.png"); }
      max = Mathf.Max(max, este);
      L($"[{rot}] pulo {k}: subiu {este:F3} m | semPulo {jog.semPulo} | DentroDeLoja {j.DentroDeLoja}");
    }
    res[0] = max; res[1] = saiu ? 1 : 0; res[2] = jog.semPulo ? 1 : 0;
    L($"[{rot}] RESUMO subida máx {max:F3} m | saiu do chão {saiu} | semPulo {jog.semPulo}");
  }
  static IEnumerator Andar(PipaVerse.Jogo j, PipaVerse.Jogador jog, Vector3 alvo, System.Func<bool> pronto, float lim) {
    float t = 0f;
    while (t < lim) { var d = alvo - jog.Posicao; d.y = 0f;
      if (pronto() || d.magnitude < 0.15f) break;
      PipaVerse.Jogo.DirTeste = d.normalized * 0.7f; PipaVerse.Jogo.CorrerTeste = false; t += Time.deltaTime; yield return null; }
    PipaVerse.Jogo.DirTeste = Vector3.zero;
  }
  static IEnumerator T(PipaVerse.Jogo j, PipaVerse.Jogador jog, object l, string id) {
    var tp = l.GetType(); var porta = (Transform)tp.GetField("porta").GetValue(l); var piso = (Bounds)tp.GetField("piso").GetValue(l);
    var est = typeof(PipaVerse.Jogo).GetField("estado", BF).GetValue(j);
    bool intro = (bool)est.GetType().GetField("introConcluida", BF).GetValue(est);
    if (!intro && PipaVerse.Demo.EstadoDemo.SemGravar) { est.GetType().GetField("introConcluida", BF).SetValue(est, true); L("introConcluida estava False: posta True SÓ na memória (sem gravar), para a loja abrir"); }
    L($"{System.DateTime.Now:HH:mm:ss} loja {id} porta {porta.position:F2} frente {porta.forward:F2} piso {piso.center:F2} {piso.size:F2} | introConcluida {intro} | semGravar {PipaVerse.Demo.EstadoDemo.SemGravar}");
    var f = new Vector3(porta.forward.x, 0, porta.forward.z).normalized;
    var fora = porta.position + f * 3.0f;
    var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", BF);
    mi.Invoke(j, new object[] { new Vector3(fora.x, float.NaN, fora.z) });
    jog.Virar(PipaVerse.Tri.YawDe(-f));
    yield return new WaitForSeconds(2.0f);
    L($"calçada: pos {jog.Posicao:F2} DentroDeLoja {j.DentroDeLoja}");
    ScreenCapture.CaptureScreenshot($"{PASTA}/t1_calcada_antes.png");
    yield return new WaitForSeconds(0.3f);
    var r1 = new float[3]; yield return Pulos(j, jog, "calcada", r1);
    // entra andando até o meio do piso
    var dentro = porta.position - f * 1.6f; dentro.y = jog.Posicao.y;
    yield return Andar(j, jog, dentro, () => false, 8f);
    yield return new WaitForSeconds(1.0f);
    L($"dentro: pos {jog.Posicao:F2} DentroDeLoja {j.DentroDeLoja} interiorAtual {typeof(PipaVerse.Jogo).GetField("interiorAtual", BF).GetValue(j) ?? "-"} semPulo {jog.semPulo}");
    ScreenCapture.CaptureScreenshot($"{PASTA}/t1_dentro_loja.png");
    yield return new WaitForSeconds(0.3f);
    var r2 = new float[3]; yield return Pulos(j, jog, "dentro_loja", r2);
    bool dentroOk = j.DentroDeLoja;
    // sai andando para a calçada
    var saida = porta.position + f * 3.0f; saida.y = jog.Posicao.y;
    yield return Andar(j, jog, saida, () => false, 8f);
    yield return new WaitForSeconds(1.0f);
    ScreenCapture.CaptureScreenshot($"{PASTA}/t1_calcada_depois.png"); yield return new WaitForSeconds(0.3f);
    L($"fora de novo: pos {jog.Posicao:F2} DentroDeLoja {j.DentroDeLoja} semPulo {jog.semPulo}");
    var r3 = new float[3]; yield return Pulos(j, jog, "calcada_depois", r3);
    PipaVerse.Jogo.DirTeste = null;
    bool t1 = r1[0] > 0.5f && r1[2] == 0;
    bool t2 = dentroOk && r2[0] < 0.005f && r2[2] == 1 && r3[0] > 0.5f && r3[2] == 0;
    L($"T1 PULO NA RUA: {(t1 ? "PASSOU" : "FALHOU")} (subida {r1[0]:F3} m, semPulo {r1[2] == 1})");
    L($"T2 PULO NA LOJA: {(t2 ? "PASSOU" : "FALHOU")} (dentro: DentroDeLoja {dentroOk}, subida {r2[0]:F3} m, semPulo {r2[2] == 1}; fora depois: subida {r3[0]:F3} m, semPulo {r3[2] == 1})");
    L("FIM");
  }
}
