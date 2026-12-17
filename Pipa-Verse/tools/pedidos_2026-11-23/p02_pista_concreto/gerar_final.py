# P02 (24/11): gera tools/ue/rs/p02_final.cs a partir do p02_confirma.cs (vistas que faltam para fechar o pedido)
R = 'D:/Pipa Verse/Pipa-Verse/tools/ue/rs/'
s = open(R + 'p02_confirma.cs', encoding='utf-8').read()
s = s.replace('// 24/11/2026 (P02 CONFIRMAÇÃO', '// 24/11/2026 (P02 FINAL: Reelo Centro com a tinta final, Laje Nova contra a calçada a < 20 m achada por raio, caixotes com a cantoneira nova, 07:00 contra a calçada perto, longe >= 75 m de cima de um telhado com a câmera para baixo; pontos da pista projetados na tela onde não há colisor — cena Medio). (P02 CONFIRMAÇÃO')
i = s.index('    lista = new List<V> {'); j = s.index('};', i) + 2
s = s[:i] + '''    lista = new List<V> {
      Vi("como_foto_12h", 664f, 84f, 660f, 104f, 12f, -0.28f, 5.5f),
      Vi("ledge1", 654f, 77f, 654f, 83f, 12f, -0.35f, 3.5f),
      Vi("ledge2", 672f, 106f, 678f, 106f, 12f, -0.35f, 3.5f),
      Vi("rua_norte_0700", 655f, 116f, 655f, 128f, 7.0f, -0.25f, 5f),
      Vi("rua_norte_12h", 655f, 116f, 655f, 128f, 12f, -0.25f, 5f),
      Vi("longe_teto", 665f, 200f, 665f, 100f, 12f, -0.14f, 6f),
      Vi("reelo_centro", 419f, 363f, 419f, 380f, 12f, -0.30f, 5f),
      Vi("reelo_laje_perto", -74f, 231f, -74f, 231f, 12f, -0.30f, 5f) };''' + s[j:]
s = s.replace('''lista = lista.Where(v => g == "praca" ? !(v.n.StartsWith("reelo_") || v.n.StartsWith("longe")) : g == "longe" ? v.n.StartsWith("longe") : v.n == "reelo_" + g).ToList(); }''',
              '''lista = lista.Where(v => g == "praca" ? !(v.n.StartsWith("reelo_") || v.n.StartsWith("longe")) : g == "longe" ? v.n.StartsWith("longe") : v.n.StartsWith("reelo_" + g)).ToList(); }''')
s = s.replace('''      j.Teleportar(v.p); j.facing = PipaVerse.Tri.YawDe(olhar); PipaVerse.CicloDiaNoite.DefinirHora(v.hora); etapa = 1; tE = t;''', '''      var pTel = v.p;
      if (v.n == "longe_teto") {   // telhado mais alto perto de (665;200): 75–100 m da pista
        float melhor = 0f; for (float xx = 640f; xx <= 690f; xx += 2.5f) for (float zz = 180f; zz <= 215f; zz += 2.5f)
          if (Physics.Raycast(new Vector3(xx, 60f, zz), Vector3.down, out var hh, 80f, ~0, QueryTriggerInteraction.Ignore) && hh.point.y > melhor && hh.point.y < 30f) { melhor = hh.point.y; pTel = hh.point + Vector3.up * 0.3f; }
        log.AppendLine($"   telhado escolhido: {pTel} (altura {melhor:F1} m)");
      }
      if (v.n == "reelo_laje_perto") {   // calçada (material com 'calcada') mais perto da pista da Laje, anel de 8–30 m
        Vector3 c0 = new Vector3(-74f, 0f, 231f), melhorC = Vector3.zero; float md = 1e9f; string mn = "";
        for (float r = 8f; r <= 30f; r += 2f) for (int a = 0; a < 36; a++) { var q = c0 + new Vector3(Mathf.Cos(a * 10f * Mathf.Deg2Rad), 0, Mathf.Sin(a * 10f * Mathf.Deg2Rad)) * r;
          if (Physics.Raycast(q + Vector3.up * 40f, Vector3.down, out var hc, 80f, ~0, QueryTriggerInteraction.Ignore)) { var mt = (PipaVerse.Mundo.ColisorSetor.NomeMaterial(hc.collider) ?? "") + "/" + hc.collider.name;
            if (mt.ToLowerInvariant().Contains("calcada") && r < md) { md = r; melhorC = hc.point; mn = mt; } } }
        if (md < 1e8f) { var meio = (c0 + melhorC) * 0.5f; var lado = Vector3.Cross(Vector3.up, (melhorC - c0).normalized); pTel = meio + lado * 10f + Vector3.up * 1f; olhar = (new Vector3(meio.x, 0, meio.z) - new Vector3(pTel.x, 0, pTel.z)).normalized; lajeOlhar = olhar; }
        log.AppendLine($"   Laje: calçada mais perto a {md:F0} m do centro da pista ({mn}) em {melhorC}; jogador em {pTel}");
      }
      j.Teleportar(pTel); j.facing = PipaVerse.Tri.YawDe(olhar); PipaVerse.CicloDiaNoite.DefinirHora(v.hora); etapa = 1; tE = t;''')
s = s.replace('  struct Ac {', '  static Vector3 lajeOlhar = Vector3.zero;\n  struct Ac {')
s = s.replace('''    } else if (etapa == 1) { Cam(olhar, v);''', '''    } else if (etapa == 1) { if (v.n == "reelo_laje_perto" && lajeOlhar != Vector3.zero) olhar = lajeOlhar; Cam(olhar, v);''')
s = s.replace('''    else if (etapa == 2) { Cam(olhar, v);''', '''    else if (etapa == 2) { if (v.n == "reelo_laje_perto" && lajeOlhar != Vector3.zero) olhar = lajeOlhar; Cam(olhar, v);''')
s = s.replace('''    var acc = new Dictionary<string, Ac>();''', '''    var acc = new Dictionary<string, Ac>();
    if (v.n.StartsWith("longe")) {   // cena Medio não tem colisor: pontos da pista projetados na tela
      foreach (var q in new[] { new Vector3(670f, 0.12f, 85f), new Vector3(656f, 0.12f, 95f), new Vector3(675f, 0.12f, 112f), new Vector3(648f, 0.12f, 80f), new Vector3(684f, 0.12f, 80f) }) {
        var sp = cam.WorldToScreenPoint(q); if (sp.z <= 0 || sp.x < 2 || sp.y < 2 || sp.x > cam.pixelWidth - 3 || sp.y > cam.pixelHeight - 3) { log.AppendLine($"   ponto {q} fora da tela"); continue; }
        bool tapado = Physics.Raycast(cam.transform.position, (q - cam.transform.position).normalized, out var ht, Vector3.Distance(cam.transform.position, q) - 1f, ~0, QueryTriggerInteraction.Ignore);
        string kk = tapado ? "pista_proj_TAPADO" : "pista_proj(Medio)";
        var cc = tex.GetPixel((int)(sp.x * fx), (int)(sp.y * fy)); var a0 = acc.TryGetValue(kk, out var qq) ? qq : new Ac(); a0.soma += cc; a0.n++; a0.dist += Vector3.Distance(cam.transform.position, q); acc[kk] = a0;
        if (tapado) log.AppendLine($"   ponto {q} tapado por {ht.collider.name}");
      } }''')
s = s.replace('cf_{ARG.Split', 'fn_{ARG.Split').replace('"cf_" + ARG.Split', '"fn_" + ARG.Split')
open(R + 'p02_final.cs', 'w', encoding='utf-8').write(s)
print('ok', s.count('longe_teto'), s.count('fn_'))
