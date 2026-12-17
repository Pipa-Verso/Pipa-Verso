import io
p = 'p06_medir_regr.cs'
s = io.open(p, encoding='utf-8').read()
def tr(a, b):
    global s
    assert s.count(a) == 1, a[:90]
    s = s.replace(a, b)

# rodas: ±8 mm (pedido 6 do Eduardo, 25/11)
tr('if (fo > 0.01f) rodaFlut++; else if (fo < -0.01f) rodaEnt++;', 'if (fo > 0.008f) rodaFlut++; else if (fo < -0.008f) rodaEnt++;')
# fotos durante a medida: começo, meio e fim
tr('foreach (int s in new[] { 10, 60, 110 }) if (tt >= s && !fotos.Contains(s) && s < SEG) {',
   'foreach (int s in new[] { 10, (int)(SEG / 2f), (int)SEG - 10 }) if (tt >= s && !fotos.Contains(s) && s < SEG) {')
# ajudantes: malha de A dentro da casca de B; carro atravessando gente/poste
tr('    IEnumerator R() {',
'''    // 25/11 (pedido 6): vértices da MALHA de A (MeshFilter legível, até ~300 por peça) dentro de algum colisor de B (caixa/convexo)
    int VertsDentro(GameObject a, GameObject b, ref int pecasSemLeitura) {
      var cols = b.GetComponentsInChildren<Collider>(); int n = 0;
      foreach (var mf in a.GetComponentsInChildren<MeshFilter>()) {
        var mesh = mf.sharedMesh; if (mesh == null) continue; if (!mesh.isReadable) { pecasSemLeitura++; continue; }
        var vs = mesh.vertices; int passo = Mathf.Max(1, vs.Length / 300); var M = mf.transform.localToWorldMatrix;
        for (int i = 0; i < vs.Length; i += passo) { var w = M.MultiplyPoint3x4(vs[i]);
          foreach (var k in cols) { if (!k.enabled || k.isTrigger) continue; if (k is MeshCollider mc && !mc.convex) continue; if (!k.bounds.Contains(w)) continue;
            var cp = Physics.ClosestPoint(w, k, k.transform.position, k.transform.rotation); if ((cp - w).sqrMagnitude < 1e-8f) { n++; break; } } } }
      return n; }
    bool EhPoste(Transform t) { for (int i = 0; i < 4 && t != null; i++, t = t.parent) if (t.name.ToLowerInvariant().Contains("poste")) return true; return false; }
    // carro do trânsito (BoxCollider) entrando em gente (camadas 8/9) ou poste: maior penetração (m) e quem
    float Atravessa(GameObject car, out string quem) {
      quem = ""; var bc = car.GetComponent<BoxCollider>(); if (bc == null || !bc.enabled) return 0f; float pior = 0f;
      var t = car.transform; var meia = Vector3.Scale(bc.size * 0.5f, t.lossyScale); meia = new Vector3(Mathf.Abs(meia.x), Mathf.Abs(meia.y), Mathf.Abs(meia.z));
      foreach (var k in Physics.OverlapBox(t.TransformPoint(bc.center), meia + Vector3.one * 0.05f, t.rotation, ~0, QueryTriggerInteraction.Ignore)) {
        if (k == bc || k.transform.IsChildOf(t)) continue;
        bool gente = k.gameObject.layer == PipaVerse.Tri.CamadaMoradores || k.gameObject.layer == PipaVerse.Tri.CamadaJogador;
        if (!gente && !EhPoste(k.transform)) continue;
        try { if (Physics.ComputePenetration(bc, t.position, t.rotation, k, k.transform.position, k.transform.rotation, out _, out var d) && d > pior) { pior = d; quem = (gente ? "gente:" : "poste:") + k.name; } } catch { }
      }
      return pior; }
    IEnumerator R() {''')
# por amostra: malha x malha nos pares próximos e gente/poste em cada carro do trânsito na vista
tr('            float p1 = Mathf.Max(Pen(A, B), Pen(B, A)); if (p1 > pMax) { pMax = p1; pP = A.name + "/" + B.name; } }',
'''            float p1 = Mathf.Max(Pen(A, B), Pen(B, A)); if (p1 > pMax) { pMax = p1; pP = A.name + "/" + B.name; }
            if (fo < 0.5f) { int sl = 0; int vd = VertsDentro(A, B, ref sl) + VertsDentro(B, A, ref sl); paresMalha++; semLeitura += sl; if (vd > malhaAm) { malhaAm = vd; malhaQuem = A.name + "/" + B.name; } } }
          foreach (var g in carros) { if (g.GetComponent<PipaVerse.Motorista>() == null) continue; float at = Atravessa(g, out var qa); if (at > atAm) { atAm = at; atQuem = g.name + "/" + qa; } }''')
tr('          var carros = Carros(); int vista = 0, vPar = 0, ativosT = 0,',
   '          int paresMalha = 0, semLeitura = 0, malhaAm = 0; string malhaQuem = ""; float atAm = 0f; string atQuem = "";\n          var carros = Carros(); int vista = 0, vPar = 0, ativosT = 0,')
tr('          totRodas += nRodas; totFlut += rodaFlut;',
   '          totPares += paresMalha; totSemLeitura += semLeitura; if (malhaAm > 0) amMalha++; if (malhaAm > malhaMax) { malhaMax = malhaAm; malhaQuemG = malhaQuem; }\n'
   '          if (atAm > 0.01f) amAtr++; if (atAm > atMax) { atMax = atAm; atQuemG = atQuem; }\n'
   '          totRodas += nRodas; totFlut += rodaFlut;')
tr('int totRodas = 0, totFlut = 0, totEnt = 0;',
   'int totRodas = 0, totFlut = 0, totEnt = 0, totPares = 0, totSemLeitura = 0, amMalha = 0, malhaMax = 0, amAtr = 0; float atMax = 0f; string malhaQuemG = "", atQuemG = "";')
tr('" rodas_medidas={0} roda_pior_cm={1:F1} ({2}) rodas_flutuando={3} rodas_enterradas={4}", totRodas, rodaPiorG * 100f, rodaQuemG, totFlut, totEnt)',
   '" rodas_medidas={0} roda_pior_cm={1:F1} ({2}) rodas_flutuando={3} rodas_enterradas={4} pares_malha_medidos={5} pecas_sem_leitura={6} amostras_malha_dentro={7} malha_max_vertices={8} ({9}) amostras_atravessa_gente_poste={10} atravessa_max={11:F3} m ({12})", totRodas, rodaPiorG * 100f, rodaQuemG, totFlut, totEnt, totPares, totSemLeitura, amMalha, malhaMax, malhaQuemG, amAtr, atMax, atQuemG)')
# fotos de perto no fim: 2 carros parados na vista (a até 250 m) e o cruzamento do semáforo 10
tr('      fRev?.SetValue(j, false); typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);',
'''      {
        var trf = PipaVerse.TrafegoCidade.Instancia; int feitas = 0; var usados = new HashSet<int>(); float tf = Time.unscaledTime;
        var pe0 = jog.transform.position;
        while (trf != null && feitas < 2 && Time.unscaledTime - tf < 60f) {
          PipaVerse.Mundo.StreamingSetores.Fixar(dono, pe0, 120f, 2f); FecharMenu();
          PipaVerse.Motorista esc = null; float best = 250f * 250f;
          foreach (var m in trf.Motoristas) if (m != null && m.isActiveAndEnabled && m.v < 0.3f && m.Parado > 1f && !usados.Contains(m.GetInstanceID())) { float d = (m.pos - pe0).sqrMagnitude; if (d < best) { best = d; esc = m; } }
          if (esc == null) { yield return null; continue; }
          usados.Add(esc.GetInstanceID()); var pj = esc.pos + esc.direitaV * 6f;
          jog.Teleportar(new Vector3(pj.x, Chao(pj.x, pj.z) + 0.05f, pj.z));
          for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pj, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { esc.pos + Vector3.up * 0.8f, false, 3f }); yield return null; }
          yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
          System.IO.File.WriteAllBytes(dirF + rotulo + "_perto_carro" + (feitas + 1) + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
          System.IO.File.AppendAllText(and, $"foto de perto {feitas + 1}: {esc.name} parado {esc.Parado:F1} s em ({esc.pos.x:F0},{esc.pos.z:F0})" + System.Environment.NewLine); feitas++;
        }
        if (feitas < 2) System.IO.File.AppendAllText(and, $"fotos de perto: só {feitas} (nenhum carro parado a até 250 m em 60 s)" + System.Environment.NewLine);
        var pc = new Vector3(392f, 0f, -108f); jog.Teleportar(new Vector3(pc.x, Chao(pc.x, pc.z) + 0.05f, pc.z));
        for (float t = 0; t < 3f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pc, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { new Vector3(370f, Chao(pc.x, pc.z) + 1f, -130f), false, 4f }); yield return null; }
        yield return new WaitForEndOfFrame(); var tc = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(dirF + rotulo + "_cruzamento_semaforo10.png", tc.EncodeToPNG()); Object.Destroy(tc);
        System.IO.File.AppendAllText(and, "foto do cruzamento (semáforo 10) ok" + System.Environment.NewLine);
      }
      fRev?.SetValue(j, false); typeof(PipaVerse.Jogo).GetMethod("ConferirFim", T)?.Invoke(j, null);''')
io.open(p, 'w', encoding='utf-8').write(s)
print('ok')
