// 22/11/2026 (T33): prova do GRIND BÁSICO (Espaço = ollie perto/por cima do corrimão → 50-50/boardslide sem manobra no inventário).
// Para cada trilho: chega rolando pelo chão (FrenteTeste), aperta o PULO de verdade (PularTeste = Espaço) na hora certa, sem vaga
// nenhuma; mede por quadro o contato malha do skate × perfil do corrimão (ContatoGrind), a distância deslizada, a saída e o pouso.
// Também: bater de lado SEM pular (não pode atravessar nem encaixar) e sair do corrimão com pulo no meio.
// Saída: production/qa/evidence/pedidos_2026-11-22/t33_corrimao/ (t33_prova.txt, t33_quadros.csv, fotos).
using UnityEngine; using System.Collections; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string P = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t33_corrimao/";
  static string ALVOS = "@ARG@";
  public static string Run() {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    System.IO.Directory.CreateDirectory(P); System.IO.File.Delete(P + "t33_pronto.txt");
    jogo.StartCoroutine(Tudo(jogo)); return "prova T33 iniciada: " + ALVOS;
  }
  static IEnumerator Tudo(PipaVerse.Jogo jogo) {
    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    var rel = new StringBuilder(); var csv = new StringBuilder("caso,t,grind,id,s_m,len_m,contato_mm,peca,noAr,vida,x,y,z\n");
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>();
    var meu = (PipaVerse.Skateboard)typeof(PipaVerse.Jogo).GetField("meuSkate", F).GetValue(jogo);
    var rig = typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(jogo);
    var T = typeof(PipaVerse.Skate);
    void Set(string n, object v) => T.GetField(n, F).SetValue(sk, v);
    object Get(string n) => T.GetField(n, F).GetValue(sk);
    void Vida() => typeof(PipaVerse.Jogo).GetField("vida", F).SetValue(jogo, PipaVerse.Jogo.VIDA_MAX);
    // inventário do save de teste: nenhuma manobra de grind (e o teste nunca aperta J I K L)
    string inv = "?";
    try { var est = typeof(PipaVerse.Jogo).GetField("estado", F)?.GetValue(jogo) as PipaVerse.Demo.EstadoDemo;
      if (est != null && est.skate != null) inv = "coleção=[" + string.Join(",", est.skate.colecao) + "] vagas=[" + string.Join(",", est.skate.equipadas) + "]"; } catch { }
    rel.AppendLine($"T33 grind básico {System.DateTime.Now:dd/MM HH:mm:ss} | inventário de skate do save de teste: {inv} | grindBasico={sk.grindBasico}");
    rel.AppendLine("Nenhuma tecla de vaga (J I K L) é apertada; só W (FrenteTeste) e Espaço (PularTeste).\n");
    var vagaAntes = PipaVerse.Skate.ManobraNaVaga;
    float Chao(Vector3 p) => Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
    void Camera(Vector3 olhar, Vector3 de, float pitch) { var d = olhar - de; rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z)); rig.GetType().GetField("pitch").SetValue(rig, pitch); }
    IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(P + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
    IEnumerator Montar(Vector3 p, Vector3 frente) {
      PipaVerse.Skate.FrenteTeste = null; if (sk.Ativo) sk.Desmontar(); yield return null;
      if (float.IsNaN(p.x + p.y + p.z)) yield break;
      for (int k = 0; k < 8 && !sk.Ativo; k++) {   // depois de uma queda o corpo leva um tempo para levantar
        meu.Estacionar(p, PipaVerse.Tri.YawDe(frente)); j.Teleportar(p + Vector3.Cross(Vector3.up, frente).normalized * -0.6f); yield return new WaitForSeconds(0.6f);
        sk.AlternarMontar(true); yield return new WaitForSeconds(0.8f); if (!sk.Ativo) yield return new WaitForSeconds(1.5f);
      }
    }
    int ok = 0, total = 0;
    foreach (var alvo in ALVOS.Split('|')) {
      Vector3 A, B; string nome;
      if (alvo.StartsWith("Extra/")) {   // trilho sem gatilho (Resources/trilhos_extra.json)
        var tx = Resources.Load<TextAsset>("trilhos_extra").text; int ix = tx.IndexOf("\"" + alvo + "\""); if (ix < 0) { rel.AppendLine($"[{alvo}] não está no trilhos_extra"); continue; }
        float[] Vet(string k) { int i0 = tx.IndexOf("\"" + k + "\":[", ix) + k.Length + 4; int i1 = tx.IndexOf("]", i0); var ps = tx.Substring(i0, i1 - i0).Split(','); return new[] { float.Parse(ps[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(ps[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(ps[2], System.Globalization.CultureInfo.InvariantCulture) }; }
        var va = Vet("a"); var vb = Vet("b"); A = new Vector3(va[0], va[1], va[2]); B = new Vector3(vb[0], vb[1], vb[2]); nome = alvo.Substring(alvo.LastIndexOf('/') + 1);
      } else {
        var go = GameObject.Find(alvo); if (go == null) { rel.AppendLine($"[{alvo}] NÃO ACHADO na cena"); continue; }
        var tr = go.transform; var bc = tr.GetComponent<BoxCollider>();
        var c0 = tr.TransformPoint(bc.center); var meio = tr.forward * (bc.size.z * tr.lossyScale.z * 0.5f);
        A = c0 - meio; B = c0 + meio; nome = tr.name;
      } if (A.y > B.y + 0.05f) { var x = A; A = B; B = x; }
      // inclinado: começa por CIMA (B) e desce até A
      bool inclinado = Mathf.Abs(B.y - A.y) > 0.2f; if (inclinado) { var x = A; A = B; B = x; }
      Vector3 dir = (B - A).normalized, dh = new Vector3(dir.x, 0, dir.z).normalized, lado = Vector3.Cross(Vector3.up, dh).normalized; float len = (B - A).magnitude;
      if (Vector3.Distance(j.transform.position, A) > 40f) { if (sk.Ativo) sk.Desmontar(); yield return null; var pp = A - dh * 3f; j.Teleportar(new Vector3(pp.x, A.y + 1.5f, pp.z)); yield return new WaitForSeconds(14f); }
      float hTopo = A.y - Chao(A + dh * 0.5f - lado * 0.7f);
      float corrida = 5f;
      if (inclinado) {
        // plataforma de cima: chão atrás da ponta de cima do corrimão, medido de 0,5 em 0,5 m
        var sb = new StringBuilder(); float yPlat = float.NaN; corrida = 0f;
        for (float d = 0.5f; d <= 5.01f; d += 0.5f) { float y = Chao(A - dh * d + lado * 0.3f); sb.Append($"{d:0.0}m:{(float.IsNaN(y) ? "-" : (y - A.y).ToString("0.00"))} ");
          if (!float.IsNaN(y) && A.y - y < 1.3f && (float.IsNaN(yPlat) || Mathf.Abs(y - yPlat) < 0.06f)) { if (float.IsNaN(yPlat)) yPlat = y; corrida = d; } else if (!float.IsNaN(yPlat)) break; }
        hTopo = A.y - yPlat;
        rel.AppendLine($"  chão atrás da ponta de cima (altura em relação ao topo do corrimão): {sb} → plataforma {corrida:0.0} m, topo do corrimão {hTopo * 100f:0} cm acima dela");
        if (corrida < 1.5f || float.IsNaN(hTopo)) { rel.AppendLine("  sem plataforma para pegar embalo antes do corrimão: casos pulados"); continue; }
      }
      if (float.IsNaN(hTopo)) { rel.AppendLine("  chão ao lado não carregado: pulado"); continue; }
      rel.AppendLine($"[{alvo}] comprimento {len:0.00} m, altura do topo sobre o chão ao lado ≈ {hTopo * 100f:0} cm{(inclinado ? ", INCLINADO (corrimão de escada)" : "")}");
      // casos: (ângulo de chegada, velocidade); 0° = paralelo a 30 cm do lado entrando no começo
      var casos = inclinado ? new[] { new Vector2(0, 4.5f), new Vector2(15, 5f) } : nome.Contains("funbox") ? new[] { new Vector2(0, 4f), new Vector2(25, 4.5f), new Vector2(45, 5f) } : new[] { new Vector2(0, 4f), new Vector2(25, 4.5f), new Vector2(45, 5f), new Vector2(75, 4f) };   // funbox: o trilho fica em cima da caixa, de 75° bate na caixa antes
      int ic = 0;
      foreach (var cs in casos) {
        float ang = cs.x, vel = cs.y; ic++; total++; Vida(); string caso = $"{nome}_{ang:0}g";
        var cruza = ang == 0f ? A + dh * (inclinado ? 0f : 0.5f) + lado * 0.3f : A + dh * Mathf.Min(len * 0.3f, 1.5f);
        var dChega = Quaternion.AngleAxis(-ang, Vector3.up) * dh;
        var ini = cruza - dChega * (inclinado ? corrida : 5f); float yc = Chao(ini); if (float.IsNaN(yc)) yc = A.y - hTopo; ini.y = yc;
        yield return Montar(ini, dChega);
        float vida0 = jogo.Vida; bool pediu = false, entrou = false, saiu = false, pousou = false; float t0 = Time.time, tg = 0f, sIni = 0f, sFim = 0f;
        bool noAlvo = false; float cMin = 999f, cMax = -999f; int nC = 0; string id = "", pecas = ""; bool foto1 = false, foto2 = false; float tSaiu = 0f; Vector3 pSaiu = Vector3.zero;
        // ollie: a decolagem sai ~0,1 s após o Espaço; o skate sobe 0,35 m em ~0,27 s → aperta quando faltam ~0,30 s até o trilho
        while (Time.time - t0 < 7f) {
          var pc = j.transform.position;
          if (!pediu) {
            PipaVerse.Skate.FrenteTeste = 1f; Set("v", vel);
            float falta = ang == 0f ? Vector3.Dot(A + dh * 0.3f - pc, dh) : Vector3.Dot(cruza - pc, dChega);
            if (falta <= vel * 0.32f) { PipaVerse.Skate.PularTeste = true; pediu = true; }
          } else if (!entrou && Time.time - t0 > 4f) break;
          if (entrou && !saiu) PipaVerse.Skate.FrenteTeste = null;
          bool g = sk.Grindando; float s = Vector3.Dot(pc - A, dir);
          if (g && !entrou) { entrou = true; sIni = s; id = (string)Get("gId"); var ga = (Vector3)Get("gA"); noAlvo = Vector3.Distance(new Vector3(ga.x, 0, ga.z), new Vector3(A.x, 0, A.z)) < 0.1f || Vector3.Distance(new Vector3(ga.x, 0, ga.z), new Vector3(B.x, 0, B.z)) < 0.1f; Camera(pc, pc - lado * 4f + dh * 1.5f, -0.18f); }
          if (g) {
            tg += Time.deltaTime; sFim = s; float c = sk.MedirContatoGrind();
            if (!float.IsNaN(c)) { cMin = Mathf.Min(cMin, c); cMax = Mathf.Max(cMax, c); nC++; }
            if (!pecas.Contains(sk.ContatoPeca)) pecas += sk.ContatoPeca + " ";
            if (!foto1 && tg > 0.12f) { foto1 = true; yield return Foto($"t33_{ic}_{nome}_encaixe"); }
            if (!foto2 && (s - sIni) > Mathf.Max(0.6f, (len - sIni) * 0.5f)) { foto2 = true; yield return Foto($"t33_{ic}_{nome}_meio"); }
          }
          if (entrou && !g && !saiu) { saiu = true; tSaiu = Time.time; pSaiu = pc; }
          if (saiu && !pousou && !sk.NoAr && Time.time - tSaiu > 0.05f) { pousou = true; yield return Foto($"t33_{ic}_{nome}_pouso"); }
          csv.AppendLine(System.FormattableString.Invariant($"{caso},{Time.time - t0:0.000},{(g ? 1 : 0)},{(g ? (string)Get("gId") : "")},{s:0.000},{len:0.00},{(g ? sk.MedirContatoGrind() * 1000f : float.NaN):0.00},{(g ? sk.ContatoPeca : "")},{(sk.NoAr ? 1 : 0)},{jogo.Vida:0},{pc.x:0.000},{pc.y:0.000},{pc.z:0.000}"));
          if (pousou && Time.time - tSaiu > 0.8f) break;
          yield return null;
        }
        PipaVerse.Skate.FrenteTeste = null;
        float desl = sFim - sIni; bool fimTrilho = entrou && sFim >= len - 0.25f;
        bool deu = inclinado ? !(entrou && noAlvo) && jogo.Vida >= vida0 - 0.5f && sk.Ativo   // inclinado: o básico NÃO encaixa (fica para o grind da vaga)
                             : entrou && pousou && jogo.Vida >= vida0 - 0.5f && sk.Ativo;
        if (deu) ok++;
        rel.AppendLine($"  {ang,2:0}° {vel:0.0} m/s: {(deu ? "OK" : "FALHOU")} | encaixou={entrou} ({id}{(entrou ? (noAlvo ? ", neste trilho" : ", em OUTRO trilho perto") : "")}) em s={sIni:0.00} m, deslizou {desl:0.00} m até s={sFim:0.00}/{len:0.00} ({(fimTrilho ? "até o FIM" : "parou antes do fim")}) em {tg:0.00} s"
          + $" | prancha×corrimão (malha): {(nC > 0 ? $"{cMin * 1000f:0.0}…{cMax * 1000f:0.0} mm em {nC} quadros" : "sem medida")} peças [{pecas.Trim()}] | saiu e pousou={pousou} | vida {vida0:0}→{jogo.Vida:0} | montado={sk.Ativo}");
      }
      // sair com PULO no meio (só nos retos)
      if (!inclinado) {
        total++; Vida(); var cruza = A + dh * 0.5f + lado * 0.3f; var ini = cruza - dh * 5f; float yc = Chao(ini); ini.y = float.IsNaN(yc) ? A.y - hTopo : yc;
        yield return Montar(ini, dh); bool pediu = false, entrou = false, pulou = false, pousou = false; float t0 = Time.time, sP = 0f; float vida0 = jogo.Vida;
        while (Time.time - t0 < 6f) {
          var pc = j.transform.position; float s = Vector3.Dot(pc - A, dir);
          if (!pediu) { PipaVerse.Skate.FrenteTeste = 1f; Set("v", 4.5f); if (Vector3.Dot(A + dh * 0.3f - pc, dh) <= 4.5f * 0.32f) { PipaVerse.Skate.PularTeste = true; pediu = true; } }
          else PipaVerse.Skate.FrenteTeste = null;
          if (sk.Grindando) entrou = true;
          if (entrou && sk.Grindando && !pulou && s > len * 0.45f) { PipaVerse.Skate.PularTeste = true; pulou = true; sP = s; }
          if (pulou && !sk.Grindando && !pousou && !sk.NoAr) { pousou = true; yield return Foto($"t33_{nome}_saida_pulo_pouso"); }
          csv.AppendLine(System.FormattableString.Invariant($"{nome}_saida_pulo,{Time.time - t0:0.000},{(sk.Grindando ? 1 : 0)},,{s:0.000},{len:0.00},,,{(sk.NoAr ? 1 : 0)},{jogo.Vida:0},{pc.x:0.000},{pc.y:0.000},{pc.z:0.000}"));
          if (pousou) break; yield return null;
        }
        PipaVerse.Skate.FrenteTeste = null; bool d2 = entrou && pulou && pousou && jogo.Vida >= vida0 - 0.5f; if (d2) ok++;
        rel.AppendLine($"  sair com Espaço no meio: {(d2 ? "OK" : "FALHOU")} | encaixou={entrou} pulou em s={sP:0.00} m, pousou={pousou}, vida {vida0:0}→{jogo.Vida:0}");
        // bater de LADO sem pular: chega perpendicular a 4 m/s; não pode atravessar nem encaixar
        total++; Vida(); var meioT = A + dh * (len * 0.5f); var ini2 = meioT - lado * 4f; yc = Chao(ini2); ini2.y = float.IsNaN(yc) ? A.y - hTopo : yc;
        yield return Montar(ini2, lado); t0 = Time.time; bool grindou = false; float ladoMax = -9f; bool fotoB = false; vida0 = jogo.Vida; int nQ = 0; float tQ = 0f; bool caiu = false;
        while (Time.time - t0 < 3f) {
          PipaVerse.Skate.FrenteTeste = 1f; if (Time.time - t0 < 0.3f) Set("v", 4f);
          var pc = j.transform.position; float w = Vector3.Dot(pc - meioT, lado); if (sk.Ativo) ladoMax = Mathf.Max(ladoMax, w); else caiu = true; if (sk.Grindando) grindou = true;
          if (!fotoB && w > -1.6f) { fotoB = true; Camera(meioT, meioT - dh * 4.5f, -0.12f); }
          if (fotoB && nQ < 8 && Time.time - tQ > 0.12f) { tQ = Time.time; nQ++; yield return Foto($"t33_{nome}_lado_q{nQ}"); }
          csv.AppendLine(System.FormattableString.Invariant($"{nome}_lado_sem_pulo,{Time.time - t0:0.000},{(sk.Grindando ? 1 : 0)},,{w:0.000},{len:0.00},,,{(sk.NoAr ? 1 : 0)},{jogo.Vida:0},{pc.x:0.000},{pc.y:0.000},{pc.z:0.000}"));
          yield return null;
        }
        PipaVerse.Skate.FrenteTeste = null; yield return Foto($"t33_{nome}_lado_sem_pulo");
        // o centro do jogador nunca passa da linha do corrimão (w = 0) para o outro lado
        bool d3 = !grindou && ladoMax < 0f; if (d3) ok++;   // montado, o skate/jogador nunca passa da linha do corrimão
        rel.AppendLine($"  bater de lado SEM pular: {(d3 ? "OK" : "FALHOU")} | encaixou={grindou}, montado, mais perto da linha do corrimão: {ladoMax * 100f:0} cm (negativo = do lado de onde veio) | caiu (bateu)={caiu} | vida {vida0:0}→{jogo.Vida:0} montado={sk.Ativo}");
      }
      rel.AppendLine();
    }
    PipaVerse.Skate.ManobraNaVaga = vagaAntes; PipaVerse.Skate.FrenteTeste = null;
    if (sk.Ativo) sk.Desmontar();
    rel.Insert(0, $"RESULTADO: {ok}/{total} casos OK | trilhos subidos ao topo real do corrimão nesta carga: {PipaVerse.Skate.TrilhosCorrigidos}\n");
    System.IO.File.WriteAllText(P + "t33_prova.txt", rel.ToString()); System.IO.File.WriteAllText(P + "t33_quadros.csv", csv.ToString());
    System.IO.File.WriteAllText(P + "t33_pronto.txt", "ok");
  }
}
