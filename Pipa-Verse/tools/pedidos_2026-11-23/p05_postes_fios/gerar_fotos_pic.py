# P05 POSTES_FIOS_PICOTADOS (26/11): gera tools/ue/rs/p05_fotos_pic.cs = p05_fotos_p04.cs (câmera de perto DE LADO na altura da
# cruzeta, poste no quadro) + os 4 postes do p05_fotos_iso.cs (Poste_33, Poste_27, LN_033, LN_025) + CHAVE no mesmo Play:
# cada foto sai 2 vezes, _desl (Shader global _FioDesligado = 1, malha no tamanho real) e _lig (= 0, espessura mínima de 1 px),
# e na vista do jogador mede o fps em 3 janelas de 1,0 s de cada estado (1,5 s estourou a guarda de 240 s), alternadas (mediana no log). Leve: só texto.
import re, sys, json
# 26/11 05:20: modo "pic" (shader, chave global) ou "lod" (FiosLod por reflexão, sem foto _debug, Poste_33 com 6 janelas por estado).
# Lista de postes = medidas/focos_fotos.json (pontas REAIS do disco, medir_postes_leve.py): o foco antigo do p05_fotos_iso.cs somava a
# operação 2 vezes (LN_025 a 12,30 m, 3 m acima do poste) e a câmera de perto mirava o céu.
MODO = sys.argv[1] if len(sys.argv) > 1 else "pic"
RS = "../../ue/rs/"
F = lambda a: f"new Vector3({a[0]:.3f}f, {a[1]:.3f}f, {a[2]:.3f}f)"
BA = {"Poste_33": "vila", "Poste_27": "vila"}
lista = "    lista = new List<Alvo> {   // 4 postes, foco = ponta real do cabo no isolador (disco, medir_postes_leve.py)\n" + "\n".join(
    f'      A("{BA.get(f["poste"], "ln")}", "{f["poste"]}", "{f["cabo"]}", {F(f["pe"])}, {F(f["foco"])}, {F(f["outra"])}, 0.0f),'
    for f in json.load(open("medidas/focos_fotos.json", encoding="utf-8"))) + "\n    };"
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
if MODO == "lod":
    s = s.replace('Shader.SetGlobalFloat("_FioDesligado", jan % 2 == 0 ? 1f : 0f)', 'ChaveLod(jan % 2 != 0)')
    s = s.replace('Shader.SetGlobalFloat("_FioDesligado", 1f)', 'ChaveLod(false)').replace('Shader.SetGlobalFloat("_FioDesligado", 0f); Shader.SetGlobalFloat("_FioDebug", 0f); EditorApplication', 'ChaveLod(true); EditorApplication').replace('Shader.SetGlobalFloat("_FioDesligado", 0f)', 'ChaveLod(true)')
    s = s.replace('Shader.SetGlobalFloat("_FioDebug", 1f); etapa = 45;', 'etapa = 46;').replace('Shader.SetGlobalFloat("_FioDebug", 0f);', '')
    s = s.replace('if (jan >= 6) {', 'if (jan >= 12) {')   # 26/11 06:15: 6 janelas por estado em TODOS os postes (ordem do coordenador)
    s = s.replace("3 janelas de 1,0 s cada", "6 janelas de 1,0 s cada por estado")
    s = s.replace("if (!medindo && t - tEtapa > 1.0) {", "if (!medindo && t - tEtapa > 0.3) {")   # espera menor entre janelas: cabe nos 240 s
    s = s.replace("else if (medindo && fIni < 0 && t - tEtapa > 0.5) {", "else if (medindo && fIni < 0 && t - tEtapa > 0.3) {")
    # prova da troca: o que o FiosLod desenha com a chave desligada (logo após a foto _desl) e ligada (após a _lig)
    s = s.replace("else if (etapa == 41 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { ChaveLod(true);",
                  'else if (etapa == 41 && t - tEtapa > 0.5 && System.IO.File.Exists(pngEsperado)) { log.AppendLine($"  {a.poste} vista do jogador DESLIGADO: {RelLod()}"); ChaveLod(true);')
    s, k = re.subn(r'log\.AppendLine\(\$"  diagnóstico \{a\.poste\}:.*?"\);', 'log.AppendLine($"  {a.poste} vista do jogador LIGADO: {RelLod()}");', s, count=1, flags=re.S)
    assert k == 1, "diagnóstico"
    s = s.replace('log.AppendLine("P05 fotos FIO PICOTADO (chave desligado × ligado) "', 'log.AppendLine("P05 fotos FIOS LOD (chave desligado × ligado) " + RelLod() + " | "')
    s = s.replace("  static bool CartaoAtivo() {", """  static System.Type TipoLod() { foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies()) { var t = asm.GetType("PipaVerse.FiosLod"); if (t != null) return t; } return null; }
  static void ChaveLod(bool ligar) { TipoLod()?.GetMethod("Ligar")?.Invoke(null, new object[] { ligar }); }
  static string RelLod() { var t = TipoLod(); return t == null ? "FiosLod AUSENTE" : (string)t.GetProperty("Relatorio").GetValue(null); }
  static bool CartaoAtivo() {""", 1)
    assert "_FioDesligado" not in s and "_FioDebug" not in s, "sobrou chave do shader"
saida = "p05_fotos_lod.cs" if MODO == "lod" else "p05_fotos_pic.cs"
open(RS + saida, "w", encoding="utf-8", newline="\n").write(s)
print(saida + ":", len(s.splitlines()), "linhas;", lista.count('A("'), "postes")
