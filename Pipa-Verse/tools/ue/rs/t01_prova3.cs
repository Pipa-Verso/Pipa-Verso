// t01 PROVA 3 (rodada 3, 13/11) — SÓ AS FOTOS (os números já passaram na fase C: nos 6 quarters ANTES o raio atravessa a lateral e DEPOIS
// bate nela a 0 cm; arestas abertas 172 -> 12). Roda DENTRO de um Play já aberto com a cidade; não entra/sai do Play, não grava nada.
// Por que as fotos da fase C não valeram: com o CameraCinema desligado, o rig da câmera do jogo continuou mandando na Camera.main
// (a prova2 mediu a câmera 3,6 a 826 m longe do lugar pedido) e o cartão "Clique para jogar" cobria o centro.
// Agora: a câmera é posta pelo próprio jogo (Jogo.ConferirOlhar, a mesma das outras provas que deram certo), o cartão fica transparente,
// a fala fica desligada. Para cada quarter: foto ANTES (malha do FBX só na memória) e DEPOIS (malha _lateral da cena), mesmo enquadramento.
// Saída: tools/agentes_12-11/t01_rampa/prova3.txt + fotos/r3_*.png.
using UnityEngine; using UnityEditor; using System.Collections; using System.Linq; using System.Collections.Generic; using System.Text; using System.Reflection;
public static class Script {
  const string FBX = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
  const string PASTA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t01_rampa/";
  static readonly string[] ALVOS = { "vila;L;+", "vila;O;-", "laje;L;+", "centro;O;+" };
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

  static void Trocar(bool antes) {
    var orig = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Mesh>().Where(x => x.name.StartsWith("SM_Concreto_")).ToDictionary(x => x.name);
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!mf.sharedMesh || !mf.sharedMesh.name.StartsWith("SM_Concreto_PISTA")) continue;
      var nome = mf.sharedMesh.name.Replace("_lateral", "");
      var alvo = antes ? orig[nome] : AssetDatabase.LoadAssetAtPath<Mesh>(PASTA + nome + "_lateral.asset");
      if (alvo) mf.sharedMesh = alvo;
      var mc = mf.GetComponent<MeshCollider>(); if (mc && alvo) mc.sharedMesh = alvo;
    }
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = PipaVerse.Jogador.Atual; if (!j || jog == null) return "sem Jogo/jogador";
    var sb = new StringBuilder(); sb.AppendLine("t01_prova3 " + System.DateTime.Now.ToString("HH:mm:ss") + " | " + DialogoFora());
    var olhar = typeof(PipaVerse.Jogo).GetMethod("ConferirOlhar", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var fim = typeof(PipaVerse.Jogo).GetMethod("ConferirFim", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
    var p0 = jog.Posicao; System.IO.Directory.CreateDirectory(SAIDA + "fotos");
    IEnumerator R() {
      foreach (var arg in ALVOS) {
        var a = arg.Split(';'); var pf = GameObject.Find("PF_pista_skate_" + a[0]); if (!pf) { sb.AppendLine("não achei PF_pista_skate_" + a[0]); continue; }
        var mf = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.sharedMesh && m.sharedMesh.name.StartsWith("SM_Concreto_PISTA_SkateReelo"));
        if (!mf) continue; var t = mf.transform; bool leste = a[1] == "L"; float s = a[2] == "+" ? 1 : -1; float zl = s * (leste ? 4f : 5f);
        var alvo = t.TransformPoint(new Vector3(leste ? 14.8f : -15.0f, 0.5f, zl));             // dentro do perfil da lateral (perto da parede de trás)
        var pe = t.TransformPoint(new Vector3(leste ? 10.5f : -10.5f, 0.1f, zl + s * 5.5f));      // no flat, de lado para a lateral
        string nome = arg.Replace(";", "_").Replace("+", "p").Replace("-", "m");
        foreach (var antes in new[] { true, false }) {
          Trocar(antes); jog.Teleportar(pe);
          for (float k = 0; k < 3f; k += Time.unscaledDeltaTime) { olhar.Invoke(j, new object[] { alvo, false, 3f }); yield return null; }
          yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
          var n = "r3_" + (antes ? "antes_" : "depois_") + nome; System.IO.File.WriteAllBytes(SAIDA + "fotos/" + n + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
          sb.AppendLine($"[{nome}] foto {n}.png malha={mf.sharedMesh.name} | {Cam(alvo)}");
          System.IO.File.WriteAllText(SAIDA + "prova3.txt", sb.ToString());
        }
      }
      Trocar(false); fim?.Invoke(j, null); ChaoSeco(jog, p0); DialogoVolta();
      sb.AppendLine("FIM: malhas corrigidas devolvidas, jogador em chão seco"); System.IO.File.WriteAllText(SAIDA + "prova3.txt", sb.ToString());
    }
    j.StartCoroutine(R());
    System.IO.File.WriteAllText(SAIDA + "prova3.txt", sb.ToString());
    return "t01_prova3 começou (~30 s) -> " + SAIDA + "prova3.txt (linha FIM)";
  }
}
