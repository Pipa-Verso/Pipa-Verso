// 13/11/2026 avaliador da Fase F — nevoa_altura RODADA 6 (Play JÁ aberto com a cidade; não entra/sai do Play, não grava .cs, não troca o save).
// Eduardo: "pode fazer esse negocio da nevoa sim" — no perfil Baixa/mínimo, de telhado alto ver a cidade e não só névoa, sem mudar nada no chão.
// Por que a prova da Fase F (nevoa_prova.cs) deu "SÓ NÉVOA": (1) a câmera do jogo estava em PRIMEIRA PESSOA naquele Play (distCamJog 1,3 m em
// todas as provas desde o t14) — do olho, a 1,5 m da borda, a foto só mostrou o chão do telhado e o PARAPEITO; (2) mesmo com a câmera certa a conta
// da rodada 1 (mesmo alcance horizontal da rua) só abria o chão a > 45° abaixo do horizonte, que é o que o telhado tapa (Horizonte.cs rodada6).
// Esta prova: força a TERCEIRA pessoa (e devolve), câmera 11 m / pitch −0,75 (≈ 9 m acima do telhado, como a prova4 do t27), A/B pela chave
// Horizonte.AlturaLigada no mesmo Play; mede a VISTA por 100 raios na metade de cima da foto (telhado / cidade nítida / cidade na névoa / além do corte),
// a tabela NaAltura do código vivo (idêntico até 25 m) e o custo (triângulos/batches). Saída: tools/agentes_12-11/nevoa_altura/rodada6/prova6_resumo.txt
// e fotos rodada6/fotos/nevoa6_*.png.   Rodar: bash agentes_12-11/nevoa_altura/rodada6/prova.sh
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/nevoa_altura/rodada6/";
  const string RES = "prova6_resumo.txt", PRE = "fotos/nevoa6_";
  // T3_Recepcao (ReeloCityBairros), medido pela prova4 do t27: borda do telhado (jogador a 1,5 m dela), rua ao lado e meio do telhado
  static readonly Vector3 BORDA = new Vector3(423.66f, 100.22f, 464.40f), RUA = new Vector3(431.10f, 0.20f, 464.40f), TOPO = new Vector3(414.16f, 100.22f, 464.40f);
  static readonly (string nome, bool topo, bool altura, float espera)[] PASSOS = {
    ("rua_antes", false, false, 9f), ("rua_depois", false, true, 6f),
    ("topo_antes", true, false, 14f), ("topo_depois", true, true, 18f),
  };
  static double t0; static int i; static StringBuilder res; static float hora0, yaw0, pitch0, dist0; static bool pp0; static Vector3 volta;
  static int nivelH0 = -1, nivelS0 = -1; static bool fotografado, analisado; static string fotoPend;
  static PipaVerse.CameraRig Rig() => (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(Object.FindFirstObjectByType<PipaVerse.Jogo>());
  static PipaVerse.Jogador Jog() => Object.FindFirstObjectByType<PipaVerse.Jogador>();
  static readonly FieldInfo fRev = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F);
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (fRev != null && j != null) fRev.SetValue(j, esconder); }

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (PipaVerse.CicloDiaNoite.Instancia == null || Jog() == null) return "sem CicloDiaNoite/Jogador (cidade não carregada?)";
    var dlgJ = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(Object.FindFirstObjectByType<PipaVerse.Jogo>()) as PipaVerse.Demo.Dialogo;
    var dlgC = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if ((dlgJ != null && dlgJ.Ativo) || (dlgC != null && dlgC.Ativo)) return "ABORTADO: DIÁLOGO ABERTO — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    var fAng = typeof(PipaVerse.Mundo.Horizonte).GetField("ANGULO_CHAO", F);
    if (fAng == null) return "ABORTADO: Horizonte.cs SEM a rodada6 (ANGULO_CHAO não existe) — rodar antes agentes_12-11/nevoa_altura/rodada6/aplicar.sh";
    hora0 = PipaVerse.CicloDiaNoite.Hora; volta = Jog().transform.position; var rg = Rig(); yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa;
    res = new StringBuilder($"prova6 nevoa_altura {System.DateTime.Now:HH:mm:ss} — perfil ao entrar: Horizonte.Nivel={PipaVerse.Mundo.Horizonte.Nivel} " +
      $"Streaming.Nivel={PipaVerse.Mundo.StreamingSetores.Nivel} fraca={PipaVerse.Demo.MenuInicial.MaquinaFraca} mínimo={PipaVerse.Mundo.OrcamentoVideo.Minimo} | " +
      $"câmera ao entrar: {(pp0 ? "PRIMEIRA pessoa (a prova põe terceira e devolve)" : "terceira pessoa")}\n");
    nivelH0 = PipaVerse.Mundo.Horizonte.Nivel; nivelS0 = PipaVerse.Mundo.StreamingSetores.Nivel;
    if (nivelH0 != 0) typeof(PipaVerse.Mundo.Horizonte).GetProperty("Nivel", F).SetValue(null, 0);
    if (nivelS0 != 0) PipaVerse.Mundo.StreamingSetores.Nivel = 0;
    res.Append($"  forçado: Horizonte.Nivel={PipaVerse.Mundo.Horizonte.Nivel} Streaming.Nivel={PipaVerse.Mundo.StreamingSetores.Nivel} (devolvidos no fim para {nivelH0}/{nivelS0}); ANGULO_CHAO={fAng.GetValue(null)}° TETO={PipaVerse.Mundo.Horizonte.TETO_ALTURA:F2}\n");
    // tabela do código vivo: corte (115) e médio (110) por altura da câmera; até 25 m tem que ser IGUAL ao da rua
    var tab = new StringBuilder("  NaAltura (código vivo, Baixa) altura→corte/médio:"); bool igual = true;
    PipaVerse.Mundo.Horizonte.AlturaLigada = true;
    foreach (var y in new[] { 0f, 1.5f, 10f, 18f, 25f, 40f, 60f, 80f, 101.5f, 110f, 130f }) {
      float c = PipaVerse.Mundo.Horizonte.NaAltura(PipaVerse.Mundo.Horizonte.CorteRua, y), m = PipaVerse.Mundo.Horizonte.NaAltura(PipaVerse.Mundo.StreamingSetores.Medio, y);
      if (y <= 25f && (c != PipaVerse.Mundo.Horizonte.CorteRua || m != PipaVerse.Mundo.StreamingSetores.Medio)) igual = false;
      tab.Append($" {y:F0}m→{c:F0}/{m:F0}"); }
    res.Append(tab).Append(igual ? "  | ATÉ 25 m IGUAL À RUA\n" : "  | ERRO: MUDOU ABAIXO DE 25 m\n");
    Cartao(true); PipaVerse.CicloDiaNoite.DefinirHora(12f);
    i = 0; fotografado = false; Preparar(); t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova6 nevoa_altura começou (~60 s); resultado em " + PASTA + RES;
  }

  static void Segurar() {
    var p = PASSOS[i]; var rg = Rig(); var fo = (RUA - TOPO); fo.y = 0f; fo.Normalize();
    if (!p.topo) fo = -fo;   // na rua olhando para o prédio
    rg.primeiraPessoa = false;   // a Fase F inteira rodou em primeira pessoa (distCamJog 1,3 m): do olho só se via o parapeito
    rg.yaw = Mathf.Atan2(fo.x, -fo.z); rg.pitch = p.topo ? -0.75f : 0.05f; rg.distancia = p.topo ? 11f : 5.5f;
  }
  static void Preparar() {
    var p = PASSOS[i]; PipaVerse.Mundo.Horizonte.AlturaLigada = p.altura;
    var alvo = p.topo ? BORDA : RUA; var jog = Jog();
    if ((jog.transform.position - alvo).sqrMagnitude > 1f) jog.Teleportar(alvo);
    Segurar();
  }

  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double dt = EditorApplication.timeSinceStartup - t0; var p = PASSOS[i];
    if (dt < p.espera) { Segurar(); return; }
    if (!fotografado) { fotografado = true; analisado = false; Medir(p.nome); fotoPend = PASTA + PRE + p.nome + ".png"; ScreenCapture.CaptureScreenshot(fotoPend); return; }
    if (dt < p.espera + 1.3) return;
    if (!analisado) { analisado = true; Analisar(p.nome, fotoPend); System.IO.File.WriteAllText(PASTA + RES, res.ToString()); return; }
    fotografado = false; i++;
    if (i >= PASSOS.Length) { Fim(); return; }
    t0 = EditorApplication.timeSinceStartup; Preparar();
  }

  static void Fim() {
    EditorApplication.update -= Passo;
    PipaVerse.Mundo.Horizonte.AlturaLigada = true;
    if (nivelH0 >= 0 && nivelH0 != 0) typeof(PipaVerse.Mundo.Horizonte).GetProperty("Nivel", F).SetValue(null, nivelH0);
    if (nivelS0 >= 0 && nivelS0 != 0) PipaVerse.Mundo.StreamingSetores.Nivel = nivelS0;
    Jog().Teleportar(RUA); PipaVerse.CicloDiaNoite.DefinirHora(hora0);
    var rg = Rig(); rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0; Cartao(false);
    res.Append($"FIM (AlturaLigada=true, nível {PipaVerse.Mundo.Horizonte.Nivel}/{PipaVerse.Mundo.StreamingSetores.Nivel}, hora {hora0:F2}, câmera ({(pp0 ? "primeira" : "terceira")} pessoa) e cartão devolvidos; jogador na rua {RUA}, chão seco; ponto de antes era {volta})\n");
    System.IO.File.WriteAllText(PASTA + RES, res.ToString());
  }

  static void Medir(string nome) {
    var cam = Camera.main; var cp = cam.transform.position; var jog = Jog(); var topo = PASSOS[i].topo;
    float dj = Vector3.Distance(cp, jog.transform.position);
    string presa = Rig().primeiraPessoa ? " PRIMEIRA_PESSOA (inválida)" : dj > 15f ? " CAMERA_PRESA (inválida)" : dj < (topo ? 6f : 3f) ? " CAMERA_COLADA (inválida)" : " ok";
    res.Append($"[{nome}] AlturaLigada={PipaVerse.Mundo.Horizonte.AlturaLigada} cam=({cp.x:F1}, {cp.y:F1}, {cp.z:F1}) altura acima da rua {cp.y - PipaVerse.Mundo.Horizonte.Y_RUA:F1} m, distCamJog {dj:F1} m{presa}\n");
    res.Append($"  farClip {cam.farClipPlane:F1} m (corte da rua {PipaVerse.Mundo.Horizonte.CorteRua:F0}, FatorCorte {PipaVerse.GTA4.VisaoPorAltura.FatorCorte:F2}) | névoa {(RenderSettings.fog ? "ligada" : "DESLIGADA")} {RenderSettings.fogMode} {RenderSettings.fogStartDistance:F1}–{RenderSettings.fogEndDistance:F1} m" +
      $" | médio do streaming {PipaVerse.Mundo.Horizonte.NaAltura(PipaVerse.Mundo.StreamingSetores.Medio, cp.y):F1} m (rua {PipaVerse.Mundo.StreamingSetores.Medio:F0})\n");
    res.Append($"  streaming: {PipaVerse.Mundo.StreamingSetores.Estado}\n");
    res.Append($"  render (último quadro do Game): {UnityStats.triangles / 1e6f:F2} mi triângulos, {UnityStats.batches} batches, {UnityStats.setPassCalls} setpass\n");
    if (!topo) return;
    // VISTA: 10 × 10 raios na metade de cima da foto (onde fica a cidade por cima do parapeito). Profundidade = ao longo do olhar (como o corte e a névoa).
    int telhado = 0, nitida = 0, nevoa = 0, alem = 0; float somaD = 0f, maxD = 0f;
    float ini = RenderSettings.fogStartDistance, fim = Mathf.Max(ini + 1f, RenderSettings.fogEndDistance);
    for (int a = 0; a < 10; a++) for (int b = 0; b < 10; b++) {
      var ray = cam.ViewportPointToRay(new Vector3(0.12f + 0.08f * b, 0.50f + 0.05f * a, 0f));
      if (!Physics.Raycast(ray, out var h, 3000f, ~0, QueryTriggerInteraction.Ignore)) { alem++; continue; }
      if (h.point.y > TOPO.y - 3f) { telhado++; continue; }
      float prof = Vector3.Dot(h.point - cp, cam.transform.forward);
      if (prof >= cam.farClipPlane) { alem++; continue; }
      float nv = Mathf.Clamp01((prof - ini) / (fim - ini));
      if (nv < 0.6f) { nitida++; somaD += prof; maxD = Mathf.Max(maxD, prof); } else nevoa++;
    }
    int cidade = 100 - telhado;
    bool ok = nitida >= 10 && nitida * 4 >= cidade;
    res.Append($"  VISTA (100 raios, metade de cima): telhado/parapeito {telhado}, cidade nítida (névoa < 60%) {nitida}{(nitida > 0 ? $" (prof. média {somaD / nitida:F0} m, máx {maxD:F0} m)" : "")}, cidade na névoa {nevoa}, além do corte/céu {alem}" +
      $" → {(ok ? "VISTA OK (cidade de cima)" : "SEM CIDADE (só névoa/céu)")}\n");
  }

  // faixa da cidade da foto (18–72 % da altura, 8–86 % da largura, sem HUD): desvio da luminância e |Laplaciano| — névoa/céu liso ≈ 0
  static void Analisar(string nome, string arq) {
    var tex = new Texture2D(2, 2); if (!System.IO.File.Exists(arq) || !tex.LoadImage(System.IO.File.ReadAllBytes(arq))) { res.Append($"  [{nome}] foto não lida\n"); return; }
    int W = tex.width, H = tex.height; var px = tex.GetPixels32(); Object.DestroyImmediate(tex);
    int y0 = (int)(H * 0.50f), y1 = (int)(H * 0.86f), x0 = (int)(W * 0.08f), x1 = (int)(W * 0.86f);   // metade de cima (sem o HUD de cima)
    double n = 0, s = 0, s2 = 0, lap = 0;
    System.Func<int, float> L = k => { var q = px[k]; return 0.2126f * q.r + 0.7152f * q.g + 0.0722f * q.b; };
    for (int y = y0 + 1; y < y1 - 1; y += 2) for (int x = x0 + 1; x < x1 - 1; x += 2) {
      int k = y * W + x; float l = L(k); s += l; s2 += l * l; n++;
      lap += Mathf.Abs(4f * l - L(k - 1) - L(k + 1) - L(k - W) - L(k + W)); }
    double m = s / n, dp = System.Math.Sqrt(System.Math.Max(0, s2 / n - m * m));
    res.Append($"  FOTO {W}x{H} {arq}: metade de cima — luminância média {m:F1}, desvio {dp:F1}, |Lap| {lap / n:F2}  (névoa/céu liso ≈ desvio < 6 e |Lap| < 1,5)\n");
  }
}
