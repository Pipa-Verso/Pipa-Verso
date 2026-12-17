  // ===================================================================================================================================
  // BLOCO COPIÁVEL — FotoProva: foto limpa em Play pela CÂMERA DO JOGO (nenhuma câmera temporária, nenhuma RenderTexture, nada em Assets).
  // Copie esta classe inteira para dentro do "public static class Script" de outro teste do rs.sh. Uso:
  //     FotoProva.Passo();                                   // em TODO quadro do EditorApplication.update do teste
  //     if (!FotoProva.Ocupada) log = FotoProva.Pedir(arquivoPng, pontoX, raioR, direcaoD [, distMin, distMax, alternativas...]);
  //     FotoProva.Restaurar();                               // no fim/erro do teste (devolve a câmera se sobrou foto pendente)
  // "Enquadrar o ponto X com raio R olhando da direção D": a câmera fica em X + D̂ × dist, mirando X; dist = a que faz a esfera de raio R
  // caber na tela (campo de visão vertical e horizontal), limitada a [distMin, distMax] quando > 0. D pode ter componente vertical.
  // Um Linecast (Tri.MascaraCamera) de X até a câmera confere a visão; tapada, tenta as alternativas na ordem; todas tapadas, usa a de
  // maior vão livre encurtada até antes do obstáculo e escreve "TAPADA" no texto devolvido.
  // O que mexe no jogo (e devolve em Restaurar):
  //   - Jogo.revisaoFotos = true  -> JogoDemo.cs:1363 põe HudUI.EsconderInicio -> HudUI.cs:404 desliga o cartão "Clique para jogar"
  //     (EsconderInicio direto não serve: o Jogo o reescreve todo quadro na :1363). O resto da HUD continua na tela.
  //   - CameraRig.primeiraPessoa = false -> Jogo.cs:481 volta a mostrar o corpo inteiro (em 1ª pessoa só há braços).
  //   - CameraRig.retrato = (X, D horizontal, dist) -> CameraRig.cs:110-117: câmera parada, sem ombro, sem assistência e SEM a colisão
  //     que cola a câmera na cabeça junto de parede (CameraRig.cs:165-175).
  //   - RenderPipelineManager.beginCameraRendering (mesmo recurso do tools/ue/rs/t26_teste.cs:29): acerta a pose exata (D com vertical,
  //     tremor de câmera) só na hora de desenhar a câmera do jogo.
  // Espera QUADROS_ANTES quadros de jogo, chama ScreenCapture.CaptureScreenshot, segura QUADROS_DEPOIS e restaura. Não pausa o jogo.
  // ===================================================================================================================================
  static class FotoProva {
    const int QUADROS_ANTES = 3, QUADROS_DEPOIS = 2; const double TEMPO_MAXIMO = 6.0;
    const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    static PipaVerse.Jogo jogo; static PipaVerse.CameraRig rig; static System.Reflection.FieldInfo fRevisao;
    static bool ativa, capturada, primeiraAntes, revisaoAntes; static (Vector3 alvo, Vector3 frente, float dist)? retratoAntes, retratoFoto;
    static int quadroPedido, quadroCaptura; static double tPedido; static string arquivo; static Vector3 camPos, camAlvo;
    /// <summary>true enquanto a câmera está presa numa foto (não peça outra nem teleporte o jogador).</summary>
    public static bool Ocupada => ativa;
    /// <summary>Preenchido quando a foto termina: "gravada" ou o motivo de não ter saído.</summary>
    public static string Resultado = "";
    static System.Reflection.FieldInfo Campo(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BF); if (f != null) return f; } return null; }
    static string M(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Pede a foto. Devolve um texto para o log (lado escolhido, distância, se ficou tapada, como a câmera estava antes).</summary>
    public static string Pedir(string arquivoPng, Vector3 ponto, float raio, Vector3 direcao, float distMin = 0f, float distMax = 0f, params Vector3[] alternativas) {
      if (ativa) return "[foto NÃO pedida: outra em andamento]";
      if (!EditorApplication.isPlaying) return "[foto NÃO pedida: fora do Play]";
      jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "[foto NÃO pedida: sem Jogo na cena]";
      rig = Campo(jogo, "rig")?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null || rig.camera == null) return "[foto NÃO pedida: Jogo sem CameraRig]";
      fRevisao = Campo(jogo, "revisaoFotos");
      float meioV = rig.camera.fieldOfView * 0.5f * Mathf.Deg2Rad, meioH = Mathf.Atan(Mathf.Tan(meioV) * rig.camera.aspect);
      float dist = Mathf.Max(raio, 0.05f) / Mathf.Sin(Mathf.Min(meioV, meioH)) * 1.08f;
      if (distMin > 0f) dist = Mathf.Max(dist, distMin);
      if (distMax > 0f) dist = Mathf.Min(dist, distMax);
      var lista = new List<Vector3> { direcao }; if (alternativas != null) lista.AddRange(alternativas);
      int escolhida = -1, melhor = -1; float livre = -1f;
      for (int i = 0; i < lista.Count; i++) {
        if (lista[i].sqrMagnitude < 1e-6f) continue;
        var d = lista[i].normalized;
        if (!Physics.Linecast(ponto + d * 0.05f, ponto + d * dist, out var h, PipaVerse.Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) { escolhida = i; break; }
        if (h.distance > livre) { livre = h.distance; melhor = i; }
      }
      if (escolhida < 0 && melhor < 0) return "[foto NÃO pedida: nenhuma direção válida]";
      bool tapada = escolhida < 0; int k = tapada ? melhor : escolhida; var dn = lista[k].normalized;
      float distFoto = tapada ? Mathf.Max(0.3f, livre + 0.05f - 0.20f) : dist;
      camAlvo = ponto; camPos = ponto + dn * distFoto;
      var plano = new Vector3(dn.x, 0f, dn.z); if (plano.sqrMagnitude < 1e-6f) plano = Vector3.forward;
      float antes = (rig.camera.transform.position - ponto).magnitude;
      primeiraAntes = rig.primeiraPessoa; retratoAntes = rig.retrato; revisaoAntes = fRevisao != null && (bool)fRevisao.GetValue(jogo);
      retratoFoto = (ponto, plano.normalized, distFoto);
      arquivo = arquivoPng; capturada = false; ativa = true; Resultado = ""; quadroPedido = Time.frameCount; tPedido = EditorApplication.timeSinceStartup;
      Manter();
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesRender; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += AntesRender;
      string visao = tapada ? " — TAPADA: todas as direções tinham obstáculo, câmera encurtada" : ", visão livre (Linecast)";
      string cartao = fRevisao == null ? "; SEM o campo Jogo.revisaoFotos: o cartão pode aparecer" : "";
      return $"[câmera do jogo em 3ª pessoa: direção {k + 1} de {lista.Count}, a {M(distFoto)} m do ponto{visao}; antes da foto: 1ª pessoa {(primeiraAntes ? "sim" : "não")}, câmera a {M(antes)} m do ponto{cartao}]";
    }

    static void Manter() {
      rig.primeiraPessoa = false; rig.retrato = retratoFoto;
      if (fRevisao != null) fRevisao.SetValue(jogo, true);
    }

    static void AntesRender(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam) {
      if (!ativa || rig == null || cam != rig.camera) return;
      cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(camAlvo - camPos, Vector3.up));
    }

    /// <summary>Chamar em todo quadro do editor: mantém a câmera, fotografa depois de QUADROS_ANTES e restaura depois de QUADROS_DEPOIS.</summary>
    public static void Passo() {
      if (!ativa) return;
      if (!EditorApplication.isPlaying || jogo == null || rig == null) { Resultado = "NÃO gravada: saiu do Play/Jogo sumiu"; Restaurar(); return; }
      Manter();
      if (!capturada) {
        if (Time.frameCount - quadroPedido >= QUADROS_ANTES) { ScreenCapture.CaptureScreenshot(arquivo); capturada = true; quadroCaptura = Time.frameCount; }
        else if (EditorApplication.timeSinceStartup - tPedido > TEMPO_MAXIMO) { Resultado = "NÃO gravada: o jogo não avançou 3 quadros em 6 s (pausado?)"; Restaurar(); }
      }
      else if (Time.frameCount - quadroCaptura >= QUADROS_DEPOIS || EditorApplication.timeSinceStartup - tPedido > TEMPO_MAXIMO) { Resultado = "gravada"; Restaurar(); }
    }

    /// <summary>Devolve a câmera, o modo de câmera e o cartão ao que eram. Pode chamar a qualquer hora (sem foto pendente não faz nada).</summary>
    public static void Restaurar() {
      UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= AntesRender;
      if (!ativa) return;
      ativa = false;
      if (rig != null) { rig.primeiraPessoa = primeiraAntes; rig.retrato = retratoAntes; }
      if (fRevisao != null && jogo != null) fRevisao.SetValue(jogo, revisaoAntes);
    }
  }
