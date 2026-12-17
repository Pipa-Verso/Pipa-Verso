// 13/11/2026 agente nevoa_altura — PROVA (Play JÁ aberto com a cidade; não entra/sai do Play, não grava .cs, não troca o save).
// Eduardo: "pode fazer esse negocio da nevoa sim" — no perfil Baixa/mínimo, de telhado alto (> ~60 m) só se via névoa: Horizonte.cs
// cortava a câmera em 115 m e a névoa acabava em 108 m sem olhar a altura. Correção: Horizonte.NaAltura (corte + névoa) e o anel médio
// do StreamingSetores sobem com a altura da câmera só na Baixa, idêntico até 25 m.
// A/B no MESMO Play pela chave Horizonte.AlturaLigada (false = como antes): rua antes/depois (tem que dar IGUAL) e telhado do T3_Recepcao
// (borda a 100,2 m, coordenadas da prova4/5 do t27) antes/depois. Força o nível Baixa no Horizonte/StreamingSetores se não estiver (só os
// estáticos, sem tocar no asset URP) e devolve no fim. Esconde o cartão "Clique para jogar" (revisaoFotos, como t27_prova5). Meio-dia nas
// fotos, hora devolvida. Termina com o jogador na rua ao lado do prédio (chão seco).
// Saída: tools/agentes_12-11/nevoa_altura/prova_resumo.txt e fotos/nevoa_*.png.  Rodar: bash agentes_12-11/nevoa_altura/prova.sh
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/nevoa_altura/";
  const string RES = "prova_resumo.txt", PRE = "fotos/nevoa_";
  // T3_Recepcao (ReeloCityBairros), medido pela prova4 do t27: borda do telhado e rua ao lado
  static readonly Vector3 BORDA = new Vector3(423.66f, 100.22f, 464.40f), RUA = new Vector3(431.10f, 0.20f, 464.40f), TOPO = new Vector3(414.16f, 100.22f, 464.40f);
  static readonly (string nome, bool topo, bool altura, float espera)[] PASSOS = {
    ("rua_antes", false, false, 9f), ("rua_depois", false, true, 6f),
    ("topo_antes", true, false, 14f), ("topo_depois", true, true, 16f),
  };
  static double t0; static int i; static StringBuilder res; static float hora0, yaw0, pitch0, dist0; static Vector3 volta;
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
    hora0 = PipaVerse.CicloDiaNoite.Hora; volta = Jog().transform.position; var rg = Rig(); yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia;
    res = new StringBuilder($"prova nevoa_altura {System.DateTime.Now:HH:mm:ss} — perfil ao entrar: Horizonte.Nivel={PipaVerse.Mundo.Horizonte.Nivel} " +
      $"Streaming.Nivel={PipaVerse.Mundo.StreamingSetores.Nivel} fraca={PipaVerse.Demo.MenuInicial.MaquinaFraca} mínimo={PipaVerse.Mundo.OrcamentoVideo.Minimo}\n");
    // força Baixa (só os estáticos que decidem corte/névoa/anéis; nada no asset URP, que em Play grava no disco)
    nivelH0 = PipaVerse.Mundo.Horizonte.Nivel; nivelS0 = PipaVerse.Mundo.StreamingSetores.Nivel;
    if (nivelH0 != 0) typeof(PipaVerse.Mundo.Horizonte).GetProperty("Nivel", F).SetValue(null, 0);
    if (nivelS0 != 0) PipaVerse.Mundo.StreamingSetores.Nivel = 0;
    res.Append($"  forçado: Horizonte.Nivel={PipaVerse.Mundo.Horizonte.Nivel} Streaming.Nivel={PipaVerse.Mundo.StreamingSetores.Nivel} (devolvidos no fim para {nivelH0}/{nivelS0})\n");
    Cartao(true); PipaVerse.CicloDiaNoite.DefinirHora(12f);
    i = 0; fotografado = false; Preparar(); t0 = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return "prova nevoa_altura começou (~55 s); resultado em " + PASTA + RES;
  }

  static void Segurar() {
    var p = PASSOS[i]; var rg = Rig(); var fo = (RUA - TOPO); fo.y = 0f; fo.Normalize();
    if (!p.topo) fo = -fo;   // na rua olhando para o prédio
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
    Jog().Teleportar(RUA); PipaVerse.CicloDiaNoite.DefinirHora(hora0); var rg = Rig(); rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; Cartao(false);
    res.Append($"FIM (AlturaLigada=true, nível {PipaVerse.Mundo.Horizonte.Nivel}/{PipaVerse.Mundo.StreamingSetores.Nivel}, hora {hora0:F2}, câmera e cartão devolvidos; jogador na rua {RUA}, chão seco; ponto de antes era {volta})\n");
    System.IO.File.WriteAllText(PASTA + RES, res.ToString());
  }

  static void Medir(string nome) {
    var cam = Camera.main; var cp = cam.transform.position; var jog = Jog();
    float dj = Vector3.Distance(cp, jog.transform.position);
    string chao = Physics.Raycast(jog.transform.position + Vector3.up * 2f, Vector3.down, out var hc, 6f, ~0, QueryTriggerInteraction.Ignore) ? $"{hc.collider.name} y {hc.point.y:F2}" : "NADA (sem chão!)";
    res.Append($"[{nome}] AlturaLigada={PipaVerse.Mundo.Horizonte.AlturaLigada} cam=({cp.x:F1}, {cp.y:F1}, {cp.z:F1}) altura acima da rua {cp.y - PipaVerse.Mundo.Horizonte.Y_RUA:F1} m, distCamJog {dj:F1} m{(dj > 15f ? " CAMERA_PRESA (inválida)" : "")}; pés em {chao}\n");
    res.Append($"  farClip {cam.farClipPlane:F1} m (corte da rua {PipaVerse.Mundo.Horizonte.CorteRua:F0}, FatorCorte {PipaVerse.GTA4.VisaoPorAltura.FatorCorte:F2}) | névoa {(RenderSettings.fog ? "ligada" : "DESLIGADA")} {RenderSettings.fogMode} {RenderSettings.fogStartDistance:F1}–{RenderSettings.fogEndDistance:F1} m" +
      $" | médio do streaming {PipaVerse.Mundo.Horizonte.NaAltura(PipaVerse.Mundo.StreamingSetores.Medio, cp.y):F1} m (rua {PipaVerse.Mundo.StreamingSetores.Medio:F0})\n");
    res.Append($"  streaming: {PipaVerse.Mundo.StreamingSetores.Estado}\n");
    res.Append($"  render (último quadro do Game): {UnityStats.triangles / 1e6f:F2} mi triângulos, {UnityStats.batches} batches, {UnityStats.setPassCalls} setpass\n");
    if (PASSOS[i].topo) {
      // a vista vale? raio 8° acima do centro da foto tem que cair na cidade (abaixo do telhado) antes do fim da névoa
      var d = Quaternion.AngleAxis(-8f, cam.transform.right) * cam.transform.forward;
      bool bate = Physics.Raycast(cp, d, out var h, cam.farClipPlane, ~0, QueryTriggerInteraction.Ignore);
      bool ok = bate && h.point.y < TOPO.y - 5f && h.distance < RenderSettings.fogEndDistance;
      res.Append($"  raio +8°: {(bate ? $"{h.collider.name} a {h.distance:F0} m (horizontal {Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(h.point.x, h.point.z)):F0} m), y {h.point.y:F1}" : "nada dentro do corte")} → {(ok ? "VISTA OK (cidade antes do fim da névoa)" : "SÓ NÉVOA (cidade além do corte/névoa)")}\n");
    }
  }

  // faixa da cidade da foto (18–72 % da altura, 8–86 % da largura, sem HUD): desvio da luminância e |Laplaciano| — névoa pura = liso (~0)
  static void Analisar(string nome, string arq) {
    var tex = new Texture2D(2, 2); if (!System.IO.File.Exists(arq) || !tex.LoadImage(System.IO.File.ReadAllBytes(arq))) { res.Append($"  [{nome}] foto não lida\n"); return; }
    int W = tex.width, H = tex.height; var px = tex.GetPixels32(); Object.DestroyImmediate(tex);
    int y0 = (int)(H * 0.18f), y1 = (int)(H * 0.72f), x0 = (int)(W * 0.08f), x1 = (int)(W * 0.86f);
    double n = 0, s = 0, s2 = 0, lap = 0;
    System.Func<int, float> L = k => { var q = px[k]; return 0.2126f * q.r + 0.7152f * q.g + 0.0722f * q.b; };
    for (int y = y0 + 1; y < y1 - 1; y += 2) for (int x = x0 + 1; x < x1 - 1; x += 2) {
      int k = y * W + x; float l = L(k); s += l; s2 += l * l; n++;
      lap += Mathf.Abs(4f * l - L(k - 1) - L(k + 1) - L(k - W) - L(k + W)); }
    double m = s / n, dp = System.Math.Sqrt(System.Math.Max(0, s2 / n - m * m));
    res.Append($"  FOTO {W}x{H} {arq}: luminância média {m:F1}, desvio {dp:F1}, |Lap| {lap / n:F2}  (névoa lisa ≈ desvio < 6 e |Lap| < 1,5)\n");
  }
}
