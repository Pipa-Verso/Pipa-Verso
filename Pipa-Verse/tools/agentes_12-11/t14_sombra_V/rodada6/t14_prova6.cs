// t14 rodada6 (avaliador Fase F, 13/11) = t14_prova5.cs com 1 conserto: a foto da sombra da PIPA só era escolhida pelo sol ANTIGO
// (melhorD só atualizava com "sol ANTIGO"), e com o sol antigo nenhuma pipa caiu a ≤ 15 m de um poste (a mais perto a 57 m) → não houve
// foto t14_v5_PIPA. Com o sol ATUAL (o do jogo hoje, t32) a prova5 achou CANDIDATOS a 4,8–12 m dos Poste_praca_017/018/026/028/029
// (Varetas/Linha=cabresto/VelaRef). Agora o candidato e a foto da PIPA usam o sol ATUAL, e as 2 primeiras fotos são PIPA (as pipas andam).
// Saída prova6.txt (FIM) e fotos t14_v6_*.
// t14 rodada5 (avaliador Fase E, 13/11) = t14_prova3.cs com 2 mudanças:
// (a) a Fase E fotografou com o cartão "Clique para jogar" (HudUI.start) no CENTRO das 12 fotos, bem em cima da base do poste,
//     onde fica o V da foto do Eduardo → fotos inconclusivas. Agora EsconderInicio=true + start desligado a cada quadro (como t07_prova3).
// (b) suspeita medida: sombra das pipas no ar (raiz "Pipa", Pipa.cs:137; LOD0 com sombra: Linha=cabresto em V, Varetas, VelaRef,
//     Cauda). Para cada renderer com sombra sob uma raiz "Pipa" projeta o centro no chão (y do poste) pela direção do sol antigo
//     17h30 e do atual e lista a distância ao Poste_praca mais perto (≤ 15 m = candidato). Mais uma foto por sol mirando a sombra da
//     pipa mais perto de um poste (t14_v5_PIPA_sol_*.png). Saída prova5.txt (FIM) e fotos t14_v5_*.
// t14 13/11 PROVA 3 (rodada3). A prova2 (Fase C, 00:04) fotografou o lugar ERRADO: os Poste_contorno do Bairro_Parque são
// lanternas, não globos. O "Campão" é o da Praça do Vento: ReeloCityBairros/Bairro_Praca/Campao_grama_terra (771; 0; 40), com os
// Poste_praca_001..036 = LIB_Poste_globo (tools/praca_vento/gerar_praca.py:227/943) — o poste de globo da foto do Eduardo.
// Mudanças: postes Poste_praca_* (pai Bairro_Praca), campo = Campao_grama_terra, sonda mais leve (grade 1 m, só renderers a até
// 450 m do Campão: a prova2 estourou os 120 s do pipeline), teleporte em 2 tempos (espera o setor carregar) e foto só vale com o
// jogador a ≤ 3 m do ponto (na prova2 P07–P13 caíram em (63;-99) etc. = foto inválida). Fotos t14_v3_*, resultado prova3.txt.
// Base: (PROVA 2, roda DENTRO do Play já aberto com a cidade; não entra/sai do Play, não grava .cs/cena/save).
// Por que existe: a 1ª sonda (21:44) rodou com o sol NOVO do t32 (fixo a 50°), sem foto. O "V" do Eduardo é de fim de tarde com o
// sol ANTIGO, baixo (~8° às 17h30: elev = sin(f·π)·62°, giro = solYaw0 + (f−0,5)·150°, f = (h−6)/12) — outra direção de sombra.
// Esta prova: (1) sonda com o sol antigo das 17h00 e 17h30 e com o sol atual, em volta dos 21 Poste_contorno (raio 6 m), SEM limite
// de tamanho, separando famílias conhecidas (árvore, cerca, poste, barraca, fio...) dos OUTROS (lista completa com caminho);
// (2) lista os renderers que fazem sombra sem aparecer (ShadowsOnly, ou camada fora da câmera) e os dinâmicos (não estáticos)
// que fazem sombra perto dos postes; (3) fotos no mesmo enquadramento do Eduardo (jogador do lado da sombra, câmera olhando para o
// poste e para o sol, por cima do campo) com o sol antigo (CicloDiaNoite/ClimaHorario parados ~2 s, depois religados) e com o atual.
// Saída: tools/agentes_12-11/t14_sombra_V/prova2.txt (última linha FIM) e fotos t14_sombra_V/fotos/t14_v2_P<NN>_sol_{antigo,atual}.png
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Reflection; using System.Collections.Generic;
using System.Text.RegularExpressions;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t14_sombra_V/";
  static readonly Regex CONHECIDOS = new Regex("^(Arvore|Palmeira|Cerca|Poste|Barraca|Fios_|Portao|Ligacao|Gramado|Contorno|Passeio|Trilha|PosteRE)", RegexOptions.IgnoreCase);
  static StringBuilder res; static List<Transform> postes; static List<int> escolhidos; static Bounds campo;
  static float yaw0, hora0; static bool forcada0; static Vector3 volta, seco; static object rig; static float rYaw0, rPitch0, rDist0;
  static int i, etapa; static Vector3 alvoFoto; static double t0; static Quaternion rotAntiga, rotAtual; static Vector3 dirH;

  static Quaternion SolAntigo(float h) { float f = (h - 6f) / 12f; return Quaternion.Euler(Mathf.Sin(f * Mathf.PI) * 62f, yaw0 + (f - 0.5f) * 150f, 0f); }
  static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
  static void Rig(string n, float v) => rig.GetType().GetField(n).SetValue(rig, v);
  static float RigG(string n) => (float)rig.GetType().GetField(n).GetValue(rig);

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "sem CicloDiaNoite (cidade não carregada?)";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    var dlg = typeof(PipaVerse.Jogo).GetField("dialogo", F)?.GetValue(jogo) as PipaVerse.Demo.Dialogo;
    var dlg2 = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
    if ((dlg != null && dlg.Ativo) || (dlg2 != null && dlg2.Ativo)) return "DIÁLOGO ATIVO: a câmera fica presa nele — rode antes db_modo_livre.cs (ORDEM.txt)";
    rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo); rYaw0 = RigG("yaw"); rPitch0 = RigG("pitch"); rDist0 = RigG("distancia");
    yaw0 = (float)typeof(PipaVerse.CicloDiaNoite).GetField("solYaw0", F).GetValue(ci);
    var fF = typeof(PipaVerse.CicloDiaNoite).GetField("horaForcada", F); forcada0 = (bool)fF.GetValue(ci);
    hora0 = PipaVerse.CicloDiaNoite.Hora; volta = PipaVerse.Jogador.Atual != null ? PipaVerse.Jogador.Atual.transform.position : Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position;
    postes = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Poste_praca_") && t.parent && t.parent.name == "Bairro_Praca").OrderBy(t => t.name).ToList();
    if (postes.Count == 0) return "sem Poste_praca (Bairro_Praca não carregado? teleporte para o Campão antes)";
    var gr = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Campao_grama_terra");
    if (gr != null) campo = gr.bounds; else { campo = new Bounds(postes[0].position, Vector3.zero); foreach (var p in postes) campo.Encapsulate(p.position); }
    res = new StringBuilder($"t14 prova6 {System.DateTime.Now:HH:mm:ss} solYaw0={yaw0:F1} postes={postes.Count} campo c={campo.center:F0} tam={campo.size:F0}\n");

    // (1) sondas: sol antigo 17h00 e 17h30, e o atual (17h30)
    PipaVerse.CicloDiaNoite.DefinirHora(17.5f);
    var atual = RenderSettings.sun != null ? RenderSettings.sun.transform.rotation : Quaternion.identity;
    var casters = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy
      && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && !(r is ParticleSystemRenderer) && r.bounds.size.magnitude < 200f && Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(campo.center.x, campo.center.z)) < 450f).ToArray();
    res.Append($"renderers com sombra ligada: {casters.Length}\n");
    Sonda("sol ANTIGO 17h00", SolAntigo(17f), casters);
    Sonda("sol ANTIGO 17h30", SolAntigo(17.5f), casters);
    Sonda("sol ATUAL 17h30 (t32)", atual, casters);
    rotAtual = atual; SombraPipas("sol ANTIGO 17h30", SolAntigo(17.5f)); SombraPipas("sol ATUAL 17h30 (t32)", atual);

    // (2) sombra sem aparecer + dinâmicos perto dos postes
    var cam = Camera.main; var c0 = campo.center; c0.y = 0;
    var perto = casters.Where(r => { var b = r.bounds.center; b.y = 0; return (b - c0).magnitude < Mathf.Max(campo.extents.x, campo.extents.z) + 300f; }).ToArray();
    res.Append("\n== ShadowsOnly (sombra sem malha visível) até 300 m do campo:\n");
    foreach (var r in perto.Where(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly).Take(60)) res.Append($"  {Caminho(r.transform)} [{r.GetType().Name}] c={r.bounds.center:F1} tam={r.bounds.size:F2} camada={LayerMask.LayerToName(r.gameObject.layer)}\n");
    res.Append("== camada fora da câmera mas com sombra (até 300 m):\n");
    if (cam != null) foreach (var r in perto.Where(r => (cam.cullingMask & (1 << r.gameObject.layer)) == 0).Take(60)) res.Append($"  {Caminho(r.transform)} [{r.GetType().Name}] c={r.bounds.center:F1} tam={r.bounds.size:F2} camada={LayerMask.LayerToName(r.gameObject.layer)} sombra={r.shadowCastingMode}\n");
    res.Append("== dinâmicos (não estáticos) com sombra a até 40 m de um poste (nome sem família conhecida):\n");
    foreach (var r in casters.Where(r => !r.gameObject.isStatic && !CONHECIDOS.IsMatch(r.name) && postes.Any(p => (r.bounds.center - p.position).magnitude < 40f)).Take(80)) {
      float chao = Physics.Raycast(r.bounds.center + Vector3.up * 0.1f, Vector3.down, out var hc, 200f, ~0, QueryTriggerInteraction.Ignore) ? r.bounds.center.y - hc.point.y : -1f;
      res.Append($"  {Caminho(r.transform)} [{r.GetType().Name}] c={r.bounds.center:F1} tam={r.bounds.size:F2} altura={chao:F1} sombra={r.shadowCastingMode}\n"); }
    System.IO.File.WriteAllText(P + "prova6.txt", res.ToString());

    // (3) fotos: postes cujo lado do sol (antigo 17h30) dá para o campo, como na foto do Eduardo (até 6)
    rotAntiga = SolAntigo(17.5f); var fw = rotAntiga * Vector3.forward; var paraSolH = new Vector3(-fw.x, 0, -fw.z).normalized;
    escolhidos = new List<int>();
    for (int k = 0; k < postes.Count; k++) { var q = postes[k].position + paraSolH * 30f; if (q.x > campo.min.x && q.x < campo.max.x && q.z > campo.min.z && q.z < campo.max.z) escolhidos.Add(k); }
    if (escolhidos.Count > 6) { var e = new List<int>(); for (int k = 0; k < 6; k++) e.Add(escolhidos[k * escolhidos.Count / 6]); escolhidos = e; }
    if (escolhidos.Count == 0) escolhidos.AddRange(new[] { 4, 8, 11 }.Where(k => k < postes.Count));
    if (melhorD <= 15f) { escolhidos.Insert(0, -1); escolhidos.Insert(0, -1); }   // 2 fotos de PIPA (sol ATUAL), cada uma refaz a projeção na hora   // -1 = foto da sombra da pipa mais perto de um poste (sol antigo), PRIMEIRO (a pipa anda)
    dirH = paraSolH; res.Append($"\nfotos nos postes: {string.Join(", ", escolhidos.Select(k => k < 0 ? $"PIPA (sombra em {melhorChao:F1}, {melhorD:F1} m do poste)" : postes[k].name))}\n");
    System.IO.Directory.CreateDirectory(P + "fotos");
    i = 0; etapa = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"t14 prova6 começou (~{escolhidos.Count * 9 + 3} s); sondas já em {P}prova6.txt; fim = linha FIM";
  }

  static void Sonda(string titulo, Quaternion rot, Renderer[] casters) {
    var paraSol = -(rot * Vector3.forward); var cont = new Dictionary<Renderer, int>(); var onde = new Dictionary<Renderer, string>(); var fam = new Dictionary<string, int>();
    foreach (var p in postes) { var c = p.position;
      for (float x = -6; x <= 6; x += 1f) for (float z = -6; z <= 6; z += 1f) {
        if (x * x + z * z > 36f) continue;
        if (!Physics.Raycast(new Vector3(c.x + x, c.y + 50f, c.z + z), Vector3.down, out var h, 100f, ~0, QueryTriggerInteraction.Ignore)) continue;
        var ray = new Ray(h.point + paraSol * 0.05f, paraSol);
        foreach (var r in casters) if (r.bounds.IntersectRay(ray, out var d) && d < 600f) {
          if (r.transform == p || r.transform.IsChildOf(p)) continue;
          cont.TryGetValue(r, out var n); cont[r] = n + 1; if (!onde.ContainsKey(r)) onde[r] = $"{p.name} ({x:F1},{z:F1}) d={d:F0}m"; } } }
    res.Append($"\n== {titulo}: luz rot ({rot.eulerAngles.x:F1}, {rot.eulerAngles.y:F1})\n");
    foreach (var kv in cont) if (CONHECIDOS.IsMatch(kv.Key.name)) { var f = CONHECIDOS.Match(kv.Key.name).Value; fam.TryGetValue(f, out var n); fam[f] = n + kv.Value; }
    res.Append("  famílias conhecidas (pontos): " + string.Join(", ", fam.OrderByDescending(k => k.Value).Select(k => $"{k.Key}={k.Value}")) + "\n");
    res.Append("  OUTROS (candidatos ao V):\n");
    foreach (var kv in cont.Where(k => !CONHECIDOS.IsMatch(k.Key.name)).OrderByDescending(k => k.Value).Take(60))
      res.Append($"   {kv.Value}× {Caminho(kv.Key.transform)} [{kv.Key.GetType().Name}] c={kv.Key.bounds.center:F1} tam={kv.Key.bounds.size:F2} sombra={kv.Key.shadowCastingMode} estatico={kv.Key.gameObject.isStatic} {onde[kv.Key]}\n");
  }

  static void SemCartao() { var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>(); if (!hud) return; hud.EsconderInicio = true;
    var st = typeof(PipaVerse.UI.HudUI).GetField("start", F)?.GetValue(hud) as Component; if (st) st.gameObject.SetActive(false); }
  static void SombraPipas(string titulo, Quaternion rot) {
    var luz = rot * Vector3.forward; if (luz.y > -0.02f) { res.Append($"\n== pipas no ar ({titulo}): sol rente, sem projeção\n"); return; }
    res.Append($"\n== sombra das pipas no ar ({titulo}, luz {luz:F2}): renderer → ponto da sombra no chão → poste mais perto\n"); int n = 0;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.gameObject.activeInHierarchy || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
      var raiz = r.transform.root; if (raiz.name != "Pipa") continue; var c = r.bounds.center; if (c.y < 3f) continue;
      float k = (c.y - postes[0].position.y) / -luz.y; var chao = c + luz * k; chao.y = postes[0].position.y;
      var pm = postes.OrderBy(p => (p.position - chao).sqrMagnitude).First(); float dd = Vector3.Distance(new Vector3(pm.position.x, chao.y, pm.position.z), chao);
      if (dd > 60f) continue; n++;
      if (dd < melhorD && titulo.StartsWith("sol ATUAL")) { melhorD = dd; melhorChao = chao; }
      res.Append($"  {(dd <= 15f ? "CANDIDATO " : "")}{Caminho(r.transform)} [{r.GetType().Name}] mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")} fila={(r.sharedMaterial ? r.sharedMaterial.renderQueue : -1)} c={c:F1} sombra no chão={chao:F1} → {pm.name} a {dd:F1} m\n"); }
    res.Append($"  ({n} renderers de pipa com sombra a ≤ 60 m de um poste)\n"); }
  static float melhorD = 1e9f; static Vector3 melhorChao;

  static void Mirar() { Rig("yaw", Mathf.Atan2(dirH.x, -dirH.z)); Rig("pitch", -0.35f); Rig("distancia", 5.5f); }

  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    SemCartao();
    double t = EditorApplication.timeSinceStartup - t0; var ci = PipaVerse.CicloDiaNoite.Instancia; var cl = PipaVerse.GTA4.ClimaHorario.Instancia;
    if (i < escolhidos.Count) Mirar();
    if (i >= escolhidos.Count) {
      EditorApplication.update -= Passo;
      var jg = Object.FindFirstObjectByType<PipaVerse.Jogador>(); jg.Teleportar(seco);   // chão seco: a calçada do último poste (o "volta" podia ser dentro do lago, Fase B)
      PipaVerse.CicloDiaNoite.DefinirHora(hora0); typeof(PipaVerse.CicloDiaNoite).GetField("horaForcada", F).SetValue(ci, forcada0);
      Rig("yaw", rYaw0); Rig("pitch", rPitch0); Rig("distancia", rDist0);
      res.Append($"FIM (hora e câmera devolvidas; jogador deixado em chão seco {seco:F1}, não no ponto de antes {volta:F1})\n"); System.IO.File.WriteAllText(P + "prova6.txt", res.ToString()); return; }
    bool ehPipa = escolhidos[i] < 0; var poste = ehPipa ? postes.OrderBy(p => (p.position - melhorChao).sqrMagnitude).First() : postes[escolhidos[i]];
    string nome = ehPipa ? $"t14_v6_PIPA{i + 1}" : $"t14_v6_P{escolhidos[i] + 1:00}";
    if (etapa == 0) {   // jogador 4 m do lado da sombra, olhando para o poste e o sol
      if (ehPipa) { melhorD = 1e9f; SombraPipas($"sol ATUAL 17h30 (na hora da foto da PIPA {i + 1})", rotAtual); res.Append($"PIPA {i + 1}: sombra mais perto em {melhorChao:F1}, {melhorD:F1} m do poste\n"); }
      var alvo = (ehPipa ? melhorChao : poste.position) - dirH * 4f; if (Physics.Raycast(alvo + Vector3.up * 5f, Vector3.down, out var h, 20f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
      seco = alvo; alvoFoto = alvo; Object.FindFirstObjectByType<PipaVerse.Jogador>().Teleportar(alvo + Vector3.up * 0.5f); PipaVerse.CicloDiaNoite.DefinirHora(17.5f); etapa = 10; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 10 && t > 3.0) {   // setor carregado: refaz o chão e o teleporte
      var a2 = alvoFoto; if (Physics.Raycast(a2 + Vector3.up * 5f, Vector3.down, out var h2, 20f, ~0, QueryTriggerInteraction.Ignore)) a2.y = h2.point.y + 0.05f;
      alvoFoto = a2; seco = a2; Object.FindFirstObjectByType<PipaVerse.Jogador>().Teleportar(a2); etapa = 1; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 1 && t > 3.5) {   // sol antigo (ciclo e clima parados)
      ci.enabled = false; if (cl) cl.enabled = false; var s = RenderSettings.sun;
      if (s) { s.transform.rotation = rotAntiga; s.intensity = Mathf.Max(s.intensity, 1.0f); s.shadowStrength = 1f; }
      etapa = 2; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 2 && t > 1.2) { ScreenCapture.CaptureScreenshot(P + "fotos/" + nome + "_sol_antigo.png");
      res.Append($"{nome} {poste.name} sol antigo rot ({rotAntiga.eulerAngles.x:F1},{rotAntiga.eulerAngles.y:F1}) cam={Camera.main.transform.position:F1} jogador={Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position:F1} {(Vector3.Distance(Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position, alvoFoto) <= 3f ? "LUGAR_OK" : "FORA_DO_LUGAR (foto inválida)")}\n");
      etapa = 3; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 3 && t > 0.8) { ci.enabled = true; if (cl) cl.enabled = true; PipaVerse.CicloDiaNoite.DefinirHora(17.5f); etapa = 4; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 4 && t > 2.0) { ScreenCapture.CaptureScreenshot(P + "fotos/" + nome + "_sol_atual.png");
      var s = RenderSettings.sun; res.Append($"{nome} sol atual rot ({s.transform.eulerAngles.x:F1},{s.transform.eulerAngles.y:F1}) força {s.intensity:F2}\n");
      System.IO.File.WriteAllText(P + "prova6.txt", res.ToString()); etapa = 5; t0 = EditorApplication.timeSinceStartup; return; }
    if (etapa == 5 && t > 0.8) { i++; etapa = 0; }
  }
}
