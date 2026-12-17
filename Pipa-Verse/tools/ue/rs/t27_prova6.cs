// 13/11/2026 avaliador da Fase F — t27 PROVA 6 = prova5 com a câmera FORÇADA em terceira pessoa (a Fase F inteira rodou em primeira
// pessoa: distCamJog 1,3 m, as fotos de topo só mostraram o chão do telhado e o parapeito) e a vista medida por 100 raios (não 1).
// Saída tools/agentes_12-11/t27_noite/rodada6/prova6_resumo.txt, fotos fotos/t27_v6_*.png. Rodar: bash agentes_12-11/t27_noite/rodada6/prova.sh
// 13/11 t27 PROVA 5 (rodada5). Fase E: a prova4 ficou INVÁLIDA de novo — do telhado de 100 m do T3_Recepcao a cidade não aparece
// porque, no perfil em que o editor roda, o Horizonte corta a câmera em 115 m (Mundo/Horizonte.cs CORTE[0], MULT_ALTURA[0] = 1,0;
// névoa acaba em 108 m): do alto de 100 m TODO o chão está a mais de 110 m, então acima do parapeito só sai a cor da névoa.
// Agora: prédio de 18–42 m de altura perto do Centro (a cidade fica a 40–110 m da câmera, dentro do corte), cartão "Clique para
// jogar" escondido, e cada foto diz se a vista vale (raio 8° acima do centro tem que bater na cidade abaixo do telhado, dentro do
// corte) + o perfil (Horizonte.Nivel/Corte, farClip, névoa). Fotos t27_v5_*, resultado rodada5/prova5_resumo.txt.
// 13/11 t27 PROVA 4 (rodada4): na prova3 (Fase D) a câmera ficou na altura do telhado e o PARAPEITO tapou a cidade (só céu + mureta).
// Agora câmera alta olhando para baixo por cima da borda (pitch −0,70 → câmera ~9 m acima do telhado, 11 m atrás; o raio do meio
// passa o parapeito a 44° e cai na cidade a ~130 m), como na foto do Eduardo. Resultado prova4_resumo.txt, fotos t27_v4_*.
// 13/11/2026 t27 — PROVA 3 (rodada3). A prova2 (Fase C, 00:35) teve a câmera certa (distCamJog 9,9 m) mas olhando o PRÓPRIO
// telhado (jogador no meio de um telhado largo, pitch −0,42): a cidade não aparece, então não dá para ver lilás/janelas brancas.
// Agora: jogador a 1,5 m da BORDA do telhado (achada por raios para baixo andando para fora), câmera baixa (pitch −0,18, 4 m)
// olhando a cidade por cima do parapeito, como na foto do Eduardo; e cada foto é MEDIDA (faixa da cidade, sem HUD): % de pixel
// estourado (lum > 235), saturação/matiz médios (roxo = matiz 250–300) e "chuvisco" = média do |Laplaciano| da luminância.
// Fotos t27_v3_*, resultado prova3_resumo.txt.
// Base: PROVA 2 (rodada2). A 1ª (22:19) fotografou o diálogo do Digo ("Esse é o Marreco…"): a câmera ficou presa nele
// e as 7 fotos saíram iguais (cam=(2.9,1.4,56.3) em todas). Esta aborta se houver diálogo aberto (rodar antes db_modo_livre.cs +
// fechar_dialogo.cs), confere em cada foto que a câmera está a ≤ 15 m do jogador (senão marca CAMERA_PRESA), segura a câmera
// todo quadro, espera 7 s por foto e no fim deixa o jogador na rua ao lado do prédio (chão seco), não no ponto de antes.
// Base: PROVA da noite (Eduardo: "De noite tá bugado."). Rodar com o Play aberto e a cidade carregada:
//   bash rs.sh t27_prova.cs 60   → ~60 s depois ler tools/agentes_12-11/t27_noite/prova_resumo.txt e as fotos em t27_noite/fotos/
// Não entra/sai do Play, não grava nada. Teleporta para o telhado do prédio mais alto do Centro e para a rua ao lado, põe a hora,
// fotografa e mede (luz, ambiente, reflexo, pós, materiais visíveis, brilho/saturação/ruído da imagem).
// "ANTES" = os números antigos da noite (amb 0,55/0,65/1 ×1,1, reflexo ×0,25, temperatura −18, exposição +0,3, lua com a tinta
// rosa das 21h do clima) aplicados por cima só nesta foto, com o CicloDiaNoite/ClimaHorario parados por 1 s e religados depois.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t27_noite/";
  const string RES = "rodada6/prova6_resumo.txt", PRE = "fotos/t27_v6_";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static double tPasso; static int i; static StringBuilder res; static float hora0; static Vector3 volta, topo, rua, borda; static string fotoPend; static bool analisado; static float yaw0, pitch0, dist0; static bool pp0;
  // (nome, lugar 0=topo 1=rua, hora, antes?, yaw, pitch, dist)
  static readonly (string nome, int lugar, float hora, bool antes, float yaw, float pitch, float dist)[] PASSOS = {
    ("depois_topo_22h", 0, 22f, false, float.NaN, -0.75f, 11f),
    ("antes_topo_22h", 0, 22f, true, float.NaN, -0.75f, 11f),
    ("depois_topo_2030", 0, 20.5f, false, float.NaN, -0.75f, 11f),
    ("antes_topo_2030", 0, 20.5f, true, float.NaN, -0.75f, 11f),
    ("dia_topo_12h", 0, 12f, false, float.NaN, -0.75f, 11f),
    ("depois_rua_22h", 1, 22f, false, float.NaN, 0.05f, 5.5f),
    ("antes_rua_22h", 1, 22f, true, float.NaN, 0.05f, 5.5f),
  };
  static PipaVerse.CameraRig Rig() => (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(Object.FindFirstObjectByType<PipaVerse.Jogo>());
  static PipaVerse.Jogador Jog() => Object.FindFirstObjectByType<PipaVerse.Jogador>();

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (PipaVerse.CicloDiaNoite.Instancia == null) return "sem CicloDiaNoite (cidade não carregada?)";
    var dlgJ = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(Object.FindFirstObjectByType<PipaVerse.Jogo>()) as PipaVerse.Demo.Dialogo;
    var dlgC = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if ((dlgJ != null && dlgJ.Ativo) || (dlgC != null && dlgC.Ativo)) return "ABORTADO: DIÁLOGO ABERTO (a câmera fica presa nele) — rode db_modo_livre.cs e fechar_dialogo.cs antes";
    hora0 = PipaVerse.CicloDiaNoite.Hora; volta = Jog().transform.position; var rg = Rig(); yaw0 = rg.yaw; pitch0 = rg.pitch; dist0 = rg.distancia; pp0 = rg.primeiraPessoa;
    // prédio mais alto do Centro: colisor alto (25–120 m) e de planta de prédio
    var cols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(k => k.enabled && !k.isTrigger && k.bounds.size.y > 25f && k.bounds.size.y < 120f
      && k.bounds.size.x > 10f && k.bounds.size.z > 10f && k.bounds.size.x < 60f && k.bounds.size.z < 60f).OrderByDescending(k => k.bounds.max.y).ToList();
    if (cols.Count == 0) return "sem prédio alto carregado";
    var cCentro = cols[0].bounds.center;
    var baixos = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(k => k.enabled && !k.isTrigger && k.bounds.size.y > 18f && k.bounds.size.y < 42f
      && k.bounds.max.y < 45f && k.bounds.min.y < 3f && k.bounds.size.x > 10f && k.bounds.size.z > 10f && k.bounds.size.x < 60f && k.bounds.size.z < 60f
      && Vector2.Distance(new Vector2(k.bounds.center.x, k.bounds.center.z), new Vector2(cCentro.x, cCentro.z)) < 250f).OrderByDescending(k => k.bounds.max.y).ToList();
    if (baixos.Count == 0) return "sem prédio de 18–42 m perto do Centro";
    cols = baixos;
    var b = cols[0].bounds; int mask = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
    topo = new Vector3(b.center.x, b.max.y + 0.05f, b.center.z);
    if (Physics.Raycast(new Vector3(b.center.x, b.max.y + 5f, b.center.z), Vector3.down, out var h, 30f, mask, QueryTriggerInteraction.Ignore)) topo = h.point + Vector3.up * 0.05f;
    rua = Vector3.zero; foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
      var q = b.center + Vector3.Scale(d, b.extents) + d * 7f;
      if (Physics.Raycast(new Vector3(q.x, b.min.y + 40f, q.z), Vector3.down, out var hr, 80f, mask, QueryTriggerInteraction.Ignore) && hr.point.y < b.min.y + 3f) { rua = hr.point + Vector3.up * 0.05f; break; } }
    if (rua == Vector3.zero) rua = new Vector3(b.max.x + 7f, b.min.y + 0.05f, b.center.z);
    { var fo = rua - topo; fo.y = 0f; if (fo.sqrMagnitude < 0.01f) fo = Vector3.forward; fo.Normalize(); borda = topo;
      for (float d = 1f; d < 80f; d += 0.5f) { var q = topo + fo * d;
        if (!Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out var hb, 8f, mask, QueryTriggerInteraction.Ignore) || hb.point.y < topo.y - 1.5f) break;
        if (hb.point.y < topo.y + 0.6f) borda = hb.point + Vector3.up * 0.05f; }
      borda -= fo * 1.5f; }
    Cartao(true); res = new StringBuilder($"prova6 t27 (câmera ao entrar: {(pp0 ? "PRIMEIRA pessoa — a prova põe terceira e devolve" : "terceira pessoa")}) {System.DateTime.Now:HH:mm:ss} prédio {cols[0].name} ({cols[0].transform.root.name}) topo {topo} rua {rua} borda {borda}\n");
    i = 0; fotografado = false; antesAplicado = false; tPasso = EditorApplication.timeSinceStartup; EditorApplication.update -= Passo; EditorApplication.update += Passo;
    Preparar();
    return "prova6 t27 começou (~60 s); resultado em " + PASTA + RES;
  }

  static void Preparar() {
    var p = PASSOS[i]; var jog = Jog();
    var alvo = p.lugar == 0 ? borda : rua;
    if ((jog.transform.position - alvo).sqrMagnitude > 1f) jog.Teleportar(alvo);
    PipaVerse.CicloDiaNoite.DefinirHora(p.hora);
    var rg = Rig();
    // olhar para o centro da cidade a partir do telhado (do prédio para a média das casas visíveis: vira para fora do prédio pela rua)
    var fora = rua - topo; fora.y = 0f; if (fora.sqrMagnitude < 0.01f) fora = Vector3.forward; fora.Normalize();
    if (p.lugar == 1) fora = -fora;   // na rua, olhando para o prédio
    rg.primeiraPessoa = false; rg.yaw = Mathf.Atan2(fora.x, -fora.z); rg.pitch = p.pitch; rg.distancia = p.dist;
  }

  static void Antes(bool ligar) {
    var ci = PipaVerse.CicloDiaNoite.Instancia; var cl = PipaVerse.GTA4.ClimaHorario.Instancia;
    if (!ligar) { ci.enabled = true; if (cl) cl.enabled = true; return; }
    ci.enabled = false; if (cl) cl.enabled = false;
    float n = PipaVerse.CicloDiaNoite.Noite;
    var k = Color.Lerp(Color.white, new Color(0.55f, 0.65f, 1f) * 1.1f, n);
    RenderSettings.ambientSkyColor = (Color)G(ci, "ambCeu0") * k; RenderSettings.ambientEquatorColor = (Color)G(ci, "ambMeio0") * k; RenderSettings.ambientGroundColor = (Color)G(ci, "ambChao0") * k;
    var sh = (SphericalHarmonicsL2)G(ci, "sondaAmb0"); for (int c = 0; c < 9; c++) { sh[0, c] *= k.r; sh[1, c] *= k.g; sh[2, c] *= k.b; } RenderSettings.ambientProbe = sh;
    RenderSettings.reflectionIntensity = (float)G(ci, "reflexo0") * Mathf.Lerp(1f, 0.25f, n);
    var aj = (ColorAdjustments)G(ci, "ajuste"); if (aj != null) aj.postExposure.value = (float)G(ci, "posExpo0") + 0.3f * n;
    var wb = (WhiteBalance)G(ci, "balanco"); if (wb != null) wb.temperature.value = (float)G(ci, "temperatura0") - 18f * n;
    var sol = RenderSettings.sun;
    if (sol) { float hr = PipaVerse.CicloDiaNoite.Hora; float peso = hr < 21f ? Mathf.Lerp(0.3f, 0.2f, hr - 20f) : Mathf.Lerp(0.2f, 0.15f, Mathf.Clamp01(hr - 21f));
      var tinta = hr < 21f ? Color.Lerp(new Color(1f, 0.525f, 0.165f), new Color(0.98f, 0.49f, 0.46f), hr - 20f) : Color.Lerp(new Color(0.98f, 0.49f, 0.46f), new Color(0.59f, 0.61f, 0.61f), Mathf.Clamp01(hr - 21f));
      sol.color = Color.Lerp(new Color(0.62f, 0.72f, 1f), tinta, peso); }
  }

  static readonly FieldInfo fRev = typeof(PipaVerse.Jogo).GetField("revisaoFotos", F);
  static void Cartao(bool esconder) { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (fRev != null && j != null) fRev.SetValue(j, esconder); }
  // a vista vale? 10 × 10 raios na metade de cima da foto: quantos caem na cidade (abaixo do telhado), dentro do corte e com névoa < 60%
  static string Vista(string nome) {
    var cam = Camera.main; var cp = cam.transform.position;
    string perfil = $"Horizonte nível {PipaVerse.Mundo.Horizonte.Nivel} corte {PipaVerse.Mundo.Horizonte.Corte:F0} m (fraca={PipaVerse.Demo.MenuInicial.MaquinaFraca} mínimo={PipaVerse.Mundo.OrcamentoVideo.Minimo}) farClip {cam.farClipPlane:F0} m névoa {RenderSettings.fogStartDistance:F0}–{RenderSettings.fogEndDistance:F0} m";
    if (!PASSOS[i].nome.Contains("topo")) return $"  [{nome}] {perfil}\n";
    int telhado = 0, nitida = 0, nevoa = 0, alem = 0; float ini = RenderSettings.fogStartDistance, fim = Mathf.Max(ini + 1f, RenderSettings.fogEndDistance);
    for (int a = 0; a < 10; a++) for (int b2 = 0; b2 < 10; b2++) {
      var ray = cam.ViewportPointToRay(new Vector3(0.12f + 0.08f * b2, 0.50f + 0.05f * a, 0f));
      if (!Physics.Raycast(ray, out var h, 3000f, ~0, QueryTriggerInteraction.Ignore)) { alem++; continue; }
      if (h.point.y > topo.y - 3f) { telhado++; continue; }
      float prof = Vector3.Dot(h.point - cp, cam.transform.forward);
      if (prof >= cam.farClipPlane) { alem++; continue; }
      if (Mathf.Clamp01((prof - ini) / (fim - ini)) < 0.6f) nitida++; else nevoa++; }
    bool ok = nitida >= 10 && nitida * 4 >= 100 - telhado;
    return $"  [{nome}] {perfil} | VISTA (100 raios, metade de cima): telhado {telhado}, cidade nítida {nitida}, na névoa {nevoa}, além do corte/céu {alem} → {(ok ? "VISTA OK (cidade na foto)" : "VISTA_INVALIDA (sem cidade na foto)")}\n";
  }
  static bool fotografado, antesAplicado;
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double dt = EditorApplication.timeSinceStartup - tPasso; var p = PASSOS[i];
    if (dt < 7.0) { var rg = Rig(); rg.primeiraPessoa = false; rg.pitch = p.pitch; rg.distancia = p.dist; { var fo = rua - topo; fo.y = 0f; if (fo.sqrMagnitude < 0.01f) fo = Vector3.forward; fo.Normalize(); if (p.lugar == 1) fo = -fo; rg.yaw = Mathf.Atan2(fo.x, -fo.z); } if (p.antes && dt > 5.5 && !antesAplicado) { Antes(true); antesAplicado = true; } return; }
    if (!fotografado) { fotografado = true; analisado = false; Medir(p.nome); res.Append(Vista(p.nome)); fotoPend = PASTA + PRE + p.nome + ".png"; ScreenCapture.CaptureScreenshot(fotoPend); return; }
    if (dt < 8.2) return;
    if (!analisado) { analisado = true; Analisar(p.nome, fotoPend); return; }
    if (dt < 8.5) return;
    if (antesAplicado) { Antes(false); antesAplicado = false; }
    fotografado = false; i++;
    if (i >= PASSOS.Length) {
      EditorApplication.update -= Passo;
      /* chão seco: na Fase B o ponto de antes era dentro do lago */ Jog().Teleportar(rua); PipaVerse.CicloDiaNoite.DefinirHora(hora0); var rg = Rig(); rg.yaw = yaw0; rg.pitch = pitch0; rg.distancia = dist0; rg.primeiraPessoa = pp0;
      Cartao(false); res.Append($"FIM (hora, câmera e cartão devolvidos; jogador na rua {rua}, chão seco; ponto de antes era {volta})\n");
      System.IO.File.WriteAllText(PASTA + RES, res.ToString()); return;
    }
    tPasso = EditorApplication.timeSinceStartup; Preparar();
    System.IO.File.WriteAllText(PASTA + RES, res.ToString());
  }

  static void Analisar(string nome, string arq) {
    var tex = new Texture2D(2, 2); if (!System.IO.File.Exists(arq) || !tex.LoadImage(System.IO.File.ReadAllBytes(arq))) { res.Append($"  [{nome}] foto não lida\n"); return; }
    int W = tex.width, H = tex.height; var px = tex.GetPixels32();
    // faixa da cidade: 18%–72% da altura a partir de baixo (sem HUD de baixo e de cima), 8%–86% da largura (sem retrato/minimapa); sem o cartão do meio
    int y0 = (int)(H * 0.18f), y1 = (int)(H * 0.72f), x0 = (int)(W * 0.08f), x1 = (int)(W * 0.86f);
    double n = 0, est = 0, sat = 0, lap = 0, roxo = 0; float hh, ss, vv;
    for (int y = y0 + 1; y < y1 - 1; y += 2) for (int x = x0 + 1; x < x1 - 1; x += 2) {
      
      var c = px[y * W + x]; float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
      System.Func<int, float> L = k => { var q = px[k]; return 0.2126f * q.r + 0.7152f * q.g + 0.0722f * q.b; };
      lap += Mathf.Abs(4f * l - L(y * W + x - 1) - L(y * W + x + 1) - L((y - 1) * W + x) - L((y + 1) * W + x));
      Color.RGBToHSV(c, out hh, out ss, out vv); sat += ss; if (ss > 0.15f && hh * 360f > 250f && hh * 360f < 300f) roxo++;
      if (l > 235f) est++; n++; }
    Object.DestroyImmediate(tex);
    res.Append($"  [{nome}] FOTO cidade: estourado={100 * est / n:F2}% roxo={100 * roxo / n:F1}% saturação={sat / n:F3} chuvisco(|Lap|)={lap / n:F2}\n");
  }

  static float DJ() => Vector3.Distance(Camera.main.transform.position, Jog().transform.position);
  static void Medir(string nome) {
    var s = RenderSettings.sun; var ci = PipaVerse.CicloDiaNoite.Instancia;
    var aj = (ColorAdjustments)G(ci, "ajuste"); var wb = (WhiteBalance)G(ci, "balanco"); var sh = RenderSettings.ambientProbe;
    res.Append($"[{nome}] hora={PipaVerse.CicloDiaNoite.Hora:F2} noite={PipaVerse.CicloDiaNoite.Noite:F2} lua/sol int={s.intensity:F2} cor=({s.color.r:F2},{s.color.g:F2},{s.color.b:F2}) " +
      $"ambSonda L0=({sh[0,0]:F3},{sh[1,0]:F3},{sh[2,0]:F3}) reflexo={RenderSettings.reflectionIntensity:F3} expo={(aj != null ? aj.postExposure.value : -9):F2} temp={(wb != null ? wb.temperature.value : -99):F0} " +
      $"cam={Camera.main.transform.position} distCamJog={DJ():F1}m{(Rig().primeiraPessoa ? " PRIMEIRA_PESSOA (foto inválida)" : DJ() > 15f ? " CAMERA_PRESA (foto inválida)" : DJ() < (PASSOS[i].lugar == 0 ? 6f : 3f) ? " CAMERA_COLADA (foto inválida)" : " ok")}\n");
    if (nome == "depois_topo_22h") {   // materiais visíveis: o que pode dar branco estourado (liso/metálico) à noite
      var cam = Camera.main; var planos = GeometryUtility.CalculateFrustumPlanes(cam); var conta = new Dictionary<string, int>(); int lisos = 0, total = 0;
      foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
        if (!r.enabled || !r.gameObject.activeInHierarchy || Vector3.Distance(r.bounds.center, cam.transform.position) > 250f || !GeometryUtility.TestPlanesAABB(planos, r.bounds)) continue;
        foreach (var m in r.sharedMaterials) { if (m == null) continue; total++;
          float sm = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : m.HasProperty("roughnessFactor") ? 1f - m.GetFloat("roughnessFactor") : -1f;
          if (sm > 0.6f) { lisos++; var key = $"{m.shader.name} sm={sm:F2}"; conta[key] = conta.TryGetValue(key, out var c) ? c + 1 : 1; } } }
      res.Append($"  materiais visíveis até 250 m: {total}, lisos (smoothness>0,6): {lisos}; " + string.Join(" | ", conta.OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Value}x {x.Key}")) + "\n");
    }
  }
}
