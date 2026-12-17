# P05 POSTES_FIOS_PICOTADOS (26/11): gera tools/ue/rs/p05_fotos_pic.cs = p05_fotos_p04.cs (câmera de perto DE LADO na altura da
# cruzeta, poste no quadro) + os 4 postes do p05_fotos_iso.cs (Poste_33, Poste_27, LN_033, LN_025) + CHAVE no mesmo Play:
# cada foto sai 2 vezes, _desl (Shader global _FioDesligado = 1, malha no tamanho real) e _lig (= 0, espessura mínima de 1 px),
# e na vista do jogador mede o fps em 3 janelas de 1,0 s de cada estado (1,5 s estourou a guarda de 240 s), alternadas (mediana no log). Leve: só texto.
import re
RS = "../../ue/rs/"
iso = open(RS + "p05_fotos_iso.cs", encoding="utf-8").read()
i0 = iso.index("    lista = new List<Alvo> {"); i1 = iso.index("    };", i0) + len("    };")
lista = iso[i0:i1]
s = open(RS + "p05_fotos_p04.cs", encoding="utf-8").read()
j0 = s.index("    lista = new List<Alvo> {"); j1 = s.index("    };", j0) + len("    };")
s = s[:j0] + lista + s[j1:]
def troca(a, b):
    global s
    assert s.count(a) == 1, ("âncora", a[:80], s.count(a)); s = s.replace(a, b)
troca('log.AppendLine("P05 fotos isolador "', 'log.AppendLine("P05 fotos FIO PICOTADO (chave desligado × ligado) "')
# ---- perto: desl → (PNG no disco) → lig
troca('''      if (t - tEtapa > 1.3) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_perto.png"; ScreenCapture.CaptureScreenshot(pngEsperado);
        log.AppendLine($"  foto {ARG}_{a.poste}_perto: câmera {camPerto:F2}, {Vector3.Distance(camPerto, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {obsPerto}"); etapa = 3; tEtapa = t; }''',
'''      if (t - tEtapa > 1.3) { Shader.SetGlobalFloat("_FioDesligado", 1f); etapa = 20; tEtapa = t; }
    } else if (etapa == 20 || etapa == 21 || etapa == 22) {   // chave: desligado, espera o PNG, ligado
      var cam = Camera.main; focoAtual = a.foco;
      if (etapa == 20 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_perto_desl.png"; ScreenCapture.CaptureScreenshot(pngEsperado); etapa = 21; tEtapa = t; }
      else if (etapa == 21 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDesligado", 0f); etapa = 22; tEtapa = t; }
      else if (etapa == 22 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_perto_lig.png"; ScreenCapture.CaptureScreenshot(pngEsperado);
        log.AppendLine($"  foto {ARG}_{a.poste}_perto (_desl e _lig): câmera {camPerto:F2}, {Vector3.Distance(camPerto, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {obsPerto}"); etapa = 3; tEtapa = t; }''')
# ---- jogador: o rig fica preso durante as sub-etapas 40..43
troca("    } else if (etapa == 4) {   // jogador: câmera do jogo, de baixo, olhando o poste",
      "    } else if (etapa == 4 || (etapa >= 40 && etapa <= 46)) {   // jogador: câmera do jogo, de baixo, olhando o poste (40–43: chave e fps)")
troca("      var rig = Rig(); if (rig != null) { rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = 0.6f; rig.distancia = 3.5f; }",
      "      var rig = Rig(); if (rig != null) { rig.yaw = Mathf.Atan2(olhar.x, -olhar.z); rig.pitch = 0.6f; rig.distancia = 3.5f; }\n      if (etapa >= 40) { Jogador40(a, t); return; }")
troca('''      if (t - tEtapa > 4.0) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador.png"; ScreenCapture.CaptureScreenshot(pngEsperado); var cam = Camera.main;
        log.AppendLine($"  foto {ARG}_{a.poste}_jogador: jogador {j.transform.position:F2}, câmera {cam.transform.position:F2}, {Vector3.Distance(cam.transform.position, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {NaFrente(cam.transform.position, a.foco, Poste(a))}");
        etapa = 5; tEtapa = t; }''',
'''      if (t - tEtapa > 4.0) { Shader.SetGlobalFloat("_FioDesligado", 1f); etapa = 40; tEtapa = t; }''')
troca("  static bool CartaoAtivo() {", '''  // 40: foto desligado | 41: espera PNG, liga | 42: foto ligado | 43: fps, 6 janelas alternadas (desl, lig, desl, lig, desl, lig)
  static int jan, fIni; static float rIni; static bool medindo; static List<float> fpsDesl = new List<float>(), fpsLig = new List<float>();
  static void Jogador40(Alvo a, double t) {
    var cam = Camera.main;
    if (etapa == 40 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador_desl.png"; ScreenCapture.CaptureScreenshot(pngEsperado, 2); etapa = 41; tEtapa = t; }
    else if (etapa == 41 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDesligado", 0f); etapa = 42; tEtapa = t; }
    else if (etapa == 42 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador_lig.png"; ScreenCapture.CaptureScreenshot(pngEsperado, 2);
      var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
      log.AppendLine($"  foto {ARG}_{a.poste}_jogador (_desl e _lig): jogador {j.transform.position:F2}, câmera {cam.transform.position:F2}, {Vector3.Distance(cam.transform.position, a.foco):F1} m do foco | {Tela(cam, a.foco)} | na frente: {NaFrente(cam.transform.position, a.foco, Poste(a))}");
      etapa = 44; tEtapa = t; }
    else if (etapa == 44 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDebug", 1f); etapa = 45; tEtapa = t; }
    else if (etapa == 45 && t - tEtapa > 0.4) { pngEsperado = $"{FOTOS}{ARG}_{a.poste}_jogador_debug.png"; ScreenCapture.CaptureScreenshot(pngEsperado, 2); etapa = 46; tEtapa = t; }
    else if (etapa == 46 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { Shader.SetGlobalFloat("_FioDebug", 0f);
      var pm = cam.projectionMatrix; log.AppendLine($"  diagnóstico {a.poste}: foto _debug (fio VERMELHO = P._m11 < 0; VERDE = acréscimo > 0) | P[1,1] câmera {pm[1, 1]:F3}, GPU p/ textura {GL.GetGPUProjectionMatrix(pm, true)[1, 1]:F3}, GPU p/ tela {GL.GetGPUProjectionMatrix(pm, false)[1, 1]:F3} | {SystemInfo.graphicsDeviceType}, UV no topo {SystemInfo.graphicsUVStartsAtTop} | tela {Screen.width}×{Screen.height}");
      etapa = 43; tEtapa = t; jan = 0; medindo = false; fpsDesl.Clear(); fpsLig.Clear(); }
    else if (etapa == 43) {
      if (!medindo && t - tEtapa > 1.0) { Shader.SetGlobalFloat("_FioDesligado", jan % 2 == 0 ? 1f : 0f); medindo = true; tEtapa = t; fIni = -1; }
      else if (medindo && fIni < 0 && t - tEtapa > 0.5) { fIni = Time.frameCount; rIni = Time.realtimeSinceStartup; }
      else if (medindo && fIni >= 0 && Time.realtimeSinceStartup - rIni >= 1.0f) {
        float fps = (Time.frameCount - fIni) / (Time.realtimeSinceStartup - rIni); (jan % 2 == 0 ? fpsDesl : fpsLig).Add(fps);
        jan++; medindo = false; tEtapa = t;
        if (jan >= 6) { Shader.SetGlobalFloat("_FioDesligado", 0f);
          float Med(List<float> l) { var o = l.OrderBy(x => x).ToList(); return o[o.Count / 2]; }
          log.AppendLine($"  fps {a.poste} (vista do jogador, 3 janelas de 1,0 s cada): desligado mediana {Med(fpsDesl):F1} ({string.Join(", ", fpsDesl.Select(x => x.ToString("F1")))}) | ligado mediana {Med(fpsLig):F1} ({string.Join(", ", fpsLig.Select(x => x.ToString("F1")))})");
          etapa = 5; tEtapa = t; } } }
  }
  static bool CartaoAtivo() {''')
troca('    EditorApplication.update -= Tick; pngEsperado = null;', '    Shader.SetGlobalFloat("_FioDesligado", 0f); Shader.SetGlobalFloat("_FioDebug", 0f); EditorApplication.update -= Tick; pngEsperado = null;')
open(RS + "p05_fotos_pic.cs", "w", encoding="utf-8", newline="\n").write(s)
print("p05_fotos_pic.cs:", len(s.splitlines()), "linhas;", lista.count("A(\""), "postes")
