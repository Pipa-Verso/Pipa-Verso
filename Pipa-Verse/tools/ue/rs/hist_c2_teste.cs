// 17/10/2026: teste da missão 2.1 (Capítulo 2) por ganchos, em Play. ARG:
//  iniciar            — Prólogo e Capítulo 1 dados como feitos, jogador na calçada, começa o Capítulo 2
//  estado             — missão/passo, posições, diálogo, escolha, interativos
//  avancar            — passa a fala do diálogo
//  escolher N         — escolhe a opção N (0 = primeira)
//  interagir NOME     — aciona o interativo cujo nome contém NOME
//  ir x;y;z           — teleporta o jogador
//  segurar 0/1        — simula o E segurado no conserto
//  foto NOME|px|py|pz|ax|ay|az — foto com a câmera do jogo posta só na hora de renderizar (sem câmera nova)
using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.UI; using UnityEngine.Rendering; using UnityEditor;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string CHAVE = "fotos_empinadores_cb";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static double t0; static int passo; static string nomeFoto;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var e = (PipaVerse.Demo.EstadoDemo)G(j, "estado"); var jog = (PipaVerse.Jogador)G(j, "jogador");
    var h = (PipaVerse.Historia.MotorHistoria)G(j, "historia"); var dlg = (PipaVerse.Demo.Dialogo)G(j, "dialogo");
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    if (ARG.StartsWith("iniciar")) {
      var c = e.campanha; c.prologoConcluido = true; c.missao = ""; c.passo = 0;
      c.missoesConcluidas.Clear(); foreach (var m in new[] { "1.1", "1.2", "1.3", "1.4", "1.5", "1.R" }) c.missoesConcluidas.Add(m);
      c.capitulosConcluidos.Clear(); c.capitulosConcluidos.Add("cap01"); e.Salvar();
      typeof(PipaVerse.Jogo).GetMethod("EntrarNoJogo", F).Invoke(j, null);
      var menu = (Component)G(j, "menu"); menu.SendMessage("Mostrar", false, SendMessageOptions.DontRequireReceiver);
      typeof(PipaVerse.Jogo).GetField("everLocked", F)?.SetValue(j, true);
      jog.Teleportar(new Vector3(-31.4f, 0.16f, 57.4f));
      var mi = (PipaVerse.Demo.Missao)G(j, "missao"); mi.SairDoConvite();
      if (ARG.Length > 8) {
        // "iniciar 5" = 2.1 no passo 5; "iniciar 2.2:0" = 2.2 no passo 0 (com a 2.1 dada como feita)
        var arg = ARG.Substring(8); string missaoT = "2.1"; if (arg.Contains(":")) { missaoT = arg.Split(':')[0]; arg = arg.Split(':')[1]; }
        c.capitulo = "cap02"; c.missao = missaoT; c.passo = int.Parse(arg); c.missoesConcluidas.Remove(missaoT);
        if (missaoT == "2.2" && !c.missoesConcluidas.Contains("2.1")) c.missoesConcluidas.Add("2.1");
        e.Salvar(); h.Continuar(); }
      var tc0 = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>(); if (tc0 && tc0.Aberta) ((Component)G(tc0, "raiz")).gameObject.SetActive(false);
      return "pronto (capítulo 1 feito): " + c.capitulo + "/" + c.missao; }
    if (ARG == "avancar") { if (!dlg.Ativo) return "sem diálogo"; typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F).Invoke(dlg, null); return "avançou"; }
    if (ARG.StartsWith("escolher")) { var esc = Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>(); if (!esc || !esc.Ativa) return "sem escolha";
      typeof(PipaVerse.Historia.EscolhaUI).GetMethod("Escolher", F).Invoke(esc, new object[] { int.Parse(ARG.Substring(9)) }); return "escolheu " + ARG.Substring(9); }
    if (ARG.StartsWith("interagir")) { var nome = ARG.Substring(10);
      var i = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.Contains(nome));
      if (i == null) return "nenhum interativo " + nome; i.aoInteragir?.Invoke(); return "acionado " + i.name; }
    // soltar: solta a pipa como o F (missão 2.4, tentativas 2 e 3)
    // baixar 0/1: segura a puxada da linha (clique esquerdo) — missão 2.5, cortar o Bruninho
    if (ARG.StartsWith("baixar")) { PipaVerse.Jogo.BaixarTeste = ARG.EndsWith("1"); return "baixar=" + PipaVerse.Jogo.BaixarTeste; }
    // darlinha 0/1: segura o botão direito (dá linha)
    if (ARG.StartsWith("darlinha")) { PipaVerse.Jogo.SoltarTeste = ARG.EndsWith("1") ? true : (bool?)null; return "darlinha=" + PipaVerse.Jogo.SoltarTeste; }
    // digo x;y;z: põe o Digo no ponto (warp do agente)
    if (ARG.StartsWith("digo ")) { var a = ARG.Substring(5).Split(';'); var p = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci)); var mi = (PipaVerse.Demo.Missao)G(j, "missao"); var ag = mi.digo.agente; var ok = ag != null && ag.isOnNavMesh; if (ok) ag.Warp(p); else mi.digo.transform.position = p; return "digo em " + p + " navmesh=" + ok; }
    // cap2feito: Capítulo 2 inteiro dado como concluído, sem missão em andamento (marcadores do Cap. 3 aparecem)
    if (ARG == "cap2feito") { var c = e.campanha; foreach (var m in new[] { "2.1", "2.2", "2.3", "2.4", "2.5", "2.R" }) if (!c.missoesConcluidas.Contains(m)) c.missoesConcluidas.Add(m);
      if (!c.capitulosConcluidos.Contains("cap02")) c.capitulosConcluidos.Add("cap02"); c.missao = ""; c.passo = 0; e.Salvar(); return "cap02 concluído"; }
    // feita X: marca a missão X como concluída (testar a ordem dos marcadores)
    if (ARG.StartsWith("feita ")) { var c = e.campanha; var m = ARG.Substring(6); if (!c.missoesConcluidas.Contains(m)) c.missoesConcluidas.Add(m); e.Salvar(); return "feita " + m; }
    // mapa 0/1: abre/fecha o mapa grande
    if (ARG.StartsWith("mapa")) { var g = (PipaVerse.UI.GpsMapa)G(j, "gps"); g.Abrir(ARG.EndsWith("1")); return "mapa " + ARG.EndsWith("1"); }
    if (ARG == "soltar") { PipaVerse.Jogo.LancarTeste = true; return "soltar=true"; }
    // regua X: para a régua da oficina (missão 2.2) com o erro X (−1..1)
    if (ARG.StartsWith("regua")) { var o = Object.FindFirstObjectByType<PipaVerse.Historia.OficinaUI>(); if (!o || !o.ReguaAtiva) return "sem régua";
      o.pararTeste = float.Parse(ARG.Substring(6), ci); return "régua parada em " + ARG.Substring(6); }
    if (ARG.StartsWith("ir")) { var a = ARG.Substring(3).Split(';'); var p = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci)); jog.Teleportar(p); return "jogador em " + p; }
    // segurar 0/1, ou "segurar 0.6" = segura E por 0,6 s e solta (barra pela metade, como o jogador segurando)
    if (ARG.StartsWith("segurar")) { var v = ARG.Substring(8);
      if (v == "1" || v == "0") { PipaVerse.Jogo.SegurarTeste = v == "1"; return "segurar=" + PipaVerse.Jogo.SegurarTeste; }
      var ate = EditorApplication.timeSinceStartup + double.Parse(v, ci); PipaVerse.Jogo.SegurarTeste = true;
      EditorApplication.CallbackFunction soltar = null; soltar = () => { if (EditorApplication.timeSinceStartup >= ate) { PipaVerse.Jogo.SegurarTeste = false; EditorApplication.update -= soltar; } };
      EditorApplication.update += soltar; return "segurando " + v + " s"; }
    // olhar x|y|z|dist|pitch|NOME: a câmera do JOGO (atrás do jogador) vira para o ponto; foto como o jogador vê (balões no lugar certo)
    if (ARG.StartsWith("olhar")) {
      var a = ARG.Substring(6).Split('|'); var alvo = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci));
      var rig = (PipaVerse.CameraRig)G(j, "rig"); var d = alvo - jog.Posicao; d.y = 0;
      rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = float.Parse(a[3], ci); rig.pitch = float.Parse(a[4], ci);
      var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>(); if (tc && tc.Aberta) ((Component)G(tc, "raiz")).gameObject.SetActive(false);
      nomeFoto = a[5]; t0 = EditorApplication.timeSinceStartup; passo = 0; EditorApplication.update -= T; EditorApplication.update += T; return "olhando " + nomeFoto; }
    // seguir: o jogador anda junto, 2,5 m atrás do Digo
    // seguir: o jogador vai até 2,5 m atrás do Digo pela navegação (ponto válido do chão, nunca dentro de parede)
    if (ARG == "seguir") { var mi = (PipaVerse.Demo.Missao)G(j, "missao"); var dg = mi.digo.transform; var v = mi.digo.agente ? mi.digo.agente.velocity : Vector3.zero; v.y = 0;
      var tras = v.sqrMagnitude > 0.1f ? -v.normalized : -dg.forward; var alvo = dg.position + tras * 2.5f;
      if (UnityEngine.AI.NavMesh.SamplePosition(alvo, out var hh, 2f, UnityEngine.AI.NavMesh.AllAreas)) alvo = hh.position; else alvo = dg.position;
      jog.Teleportar(alvo); return "jogador atrás do Digo em " + jog.Posicao; }
    if (ARG.StartsWith("foto")) {
      var a = ARG.Substring(5).Split('|'); nomeFoto = a[0];
      var tc = Object.FindFirstObjectByType<PipaVerse.Demo.TelaCarregando>();   // o teste pula o menu: a tela de carregamento fica aberta
      if (tc && tc.Aberta) ((Component)G(tc, "raiz")).gameObject.SetActive(false);
      var pos = new Vector3(float.Parse(a[1], ci), float.Parse(a[2], ci), float.Parse(a[3], ci)); var alvo = new Vector3(float.Parse(a[4], ci), float.Parse(a[5], ci), float.Parse(a[6], ci));
      var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>; if (velho != null) RenderPipelineManager.beginCameraRendering -= velho;
      var rot = Quaternion.LookRotation(alvo - pos);
      System.Action<ScriptableRenderContext, Camera> cb = (ctx, cam) => { if (cam == Camera.main) cam.transform.SetPositionAndRotation(pos, rot); };
      RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
      t0 = EditorApplication.timeSinceStartup; passo = 0; EditorApplication.update -= T; EditorApplication.update += T; return "foto " + nomeFoto; }
    // estado
    var s = $"missao={e.campanha.capitulo}/{e.campanha.missao} passo={e.campanha.passo} feitas=[{string.Join(",", e.campanha.missoesConcluidas)}] jog={jog.Posicao.ToString("F1")} ";
    var mis = (PipaVerse.Demo.Missao)G(j, "missao"); if (mis.digo) s += $"digo={mis.digo.transform.position.ToString("F1")} ";
    var bia = GameObject.Find("Bia"); if (bia) s += $"bia={bia.transform.position.ToString("F1")} ";
    var pp = (PipaVerse.Pipa)G(j, "pipa"); s += $"pipa={pp.state} linha={pp.lineLength:F1} alt={pp.AlturaAcimaDaMao():F1} ";
    s += $"dialogo={dlg.Ativo}:'{G(dlg, "textoCompleto")}' ";
    try { var hud = G(j, "hud"); s += $"obj='{((Text)G(hud, "objetivoTxt")).text}' "; } catch { }
    foreach (var i in Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None)) if (i.name.Contains("historia") || i.name.Contains("cap2") || i.name.Contains("cap02")) s += $"[{i.name}] ";
    var esc2 = Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>(); if (esc2 && esc2.Ativa) s += "ESCOLHA ABERTA ";
    var pc = GameObject.Find("Pipa_rasgada"); if (pc) s += $"pipaConserto={pc.transform.position.ToString("F2")} ";
    return s.Replace("\"", "'"); }
  static void T() { var dt = EditorApplication.timeSinceStartup - t0;
    if (passo == 0 && dt > 2.5) { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/" + nomeFoto + ".png"); passo = 1; }
    else if (passo == 1 && dt > 3.5) { EditorApplication.update -= T; var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
      if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); } }
}
