import io
p = 'p06_medir_regr.cs'
s = io.open(p, encoding='utf-8').read()
def tr(a, b):
    global s
    assert s.count(a) == 1, a[:90]
    s = s.replace(a, b)

# (c) 10 Hz de verdade: agenda fixa (recupera o atraso), e o jogador preso ao ponto da tomada (25/11: uma missão o levou à Vila)
tr('somaDt += Time.unscaledDeltaTime; nDt++; if (tt < tNext) continue; tNext = tt + 0.1f;',
   'somaDt += Time.unscaledDeltaTime; nDt++; if (tt < tNext) continue; tNext += 0.1f; if (tt - tNext > 0.5f) tNext = tt + 0.1f;\n'
   '          if ((jog.transform.position - new Vector3(pe.x, jog.transform.position.y, pe.z)).sqrMagnitude > 40f * 40f) {   // fora do ponto: volta e não mede\n'
   '            jog.Teleportar(new Vector3(pe.x, Chao(pe.x, pe.z) + 0.05f, pe.z)); foraDoPonto++; continue; }')
tr('var motivos = new Dictionary<string, int>();',
   'var motivos = new Dictionary<string, int>(); int foraDoPonto = 0; float maxSemMotivo = 0f; string motivoMaior = ""; float maiorParado = 0f;')
# (b) motivo de cada parada na vista: legítima = sinal/PARE (Regra), cruzamento cheio (Caixa), gente na frente, fila cuja cabeça é legítima
tr('            if (m != null) { parV = Mathf.Max(parV, m.Parado); if (m.Parado > 10f) vPar++;',
   '            if (m != null) { parV = Mathf.Max(parV, m.Parado); if (m.Parado > 10f) vPar++;\n'
   '              { var mot = m.MotivoParada; bool legit = mot == PipaVerse.Motorista.Motivo.Regra || mot == PipaVerse.Motorista.Motivo.Caixa || mot == PipaVerse.Motorista.Motivo.Gente || (mot == PipaVerse.Motorista.Motivo.Fila && m.EsperaLegitima());\n'
   '                if (m.Parado > maiorParado) { maiorParado = m.Parado; motivoMaior = $"{m.name} {mot}{(legit ? "(legítima)" : "(SEM MOTIVO)")} em ({m.pos.x:F0},{m.pos.z:F0})"; }\n'
   '                if (!legit && m.Parado > maxSemMotivo) maxSemMotivo = m.Parado; }')
tr('" rodas_medidas={0} roda_pior_cm={1:F1}',
   '" parado_sem_motivo_max_na_vista=" + maxSemMotivo.ToString("F1", ci) + " s maior_parado_na_vista=" + maiorParado.ToString("F1", ci) + " s [" + motivoMaior + "] fora_do_ponto=" + foraDoPonto + " duracao_s=" + SEGT.ToString("F0", ci) + " rodas_medidas={0} roda_pior_cm={1:F1}')
# (d) fotos de PERTO das 4 rodas de 2 carros parados (zoom no contato pneu × asfalto), com a folga medida de cada roda
tr('''          usados.Add(esc.GetInstanceID()); var pj = esc.pos + esc.direitaV * 6f;
          jog.Teleportar(new Vector3(pj.x, Chao(pj.x, pj.z) + 0.05f, pj.z));
          for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pj, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { esc.pos + Vector3.up * 0.8f, false, 3f }); yield return null; }
          yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
          System.IO.File.WriteAllBytes(dirF + rotulo + "_perto_carro" + (feitas + 1) + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
          System.IO.File.AppendAllText(and, $"foto de perto {feitas + 1}: {esc.name} parado {esc.Parado:F1} s em ({esc.pos.x:F0},{esc.pos.z:F0})" + System.Environment.NewLine); feitas++;''',
'''          usados.Add(esc.GetInstanceID()); var vrf = esc.GetComponent<PipaVerse.VeiculoRodas>();
          if (vrf == null || vrf.rodas == null) continue;
          foreach (var rd in vrf.rodas) {
            if (rd == null || rd.roda == null) continue;
            var cR = rd.roda.position; float lado = Mathf.Sign(Vector3.Dot(cR - esc.pos, esc.direitaV)); if (lado == 0f) lado = 1f;
            var pj = cR + esc.direitaV * lado * 2.2f - esc.frenteV * 0.6f;
            jog.Teleportar(new Vector3(pj.x, Chao(pj.x, pj.z) + 0.05f, pj.z));
            var alvoR = cR - Vector3.up * rd.raio * 0.85f;
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime) { PipaVerse.Mundo.StreamingSetores.Fixar(dono, pj, 120f, 2f); FecharMenu(); mi.Invoke(j, new object[] { alvoR, false, 1.0f }); yield return null; }
            float folgaR = float.NaN; if (PipaVerse.ChaoMundo.Medir(new Vector3(cR.x, cR.y - rd.raio, cR.z), esc.transform, out var yC, out _, out _, rd.raio + 0.3f)) folgaR = cR.y - rd.raio - yC;
            yield return new WaitForEndOfFrame(); var tx = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(dirF + rotulo + "_roda_carro" + (feitas + 1) + "_" + rd.roda.name + ".png", tx.EncodeToPNG()); Object.Destroy(tx);
            System.IO.File.AppendAllText(and, $"foto da roda: carro {feitas + 1} {esc.name} {rd.roda.name} folga {(float.IsNaN(folgaR) ? "sem chão" : (folgaR * 1000f).ToString("F1", ci) + " mm")} (parado {esc.Parado:F1} s, {esc.MotivoParada})" + System.Environment.NewLine);
          }
          feitas++;''')
io.open(p, 'w', encoding='utf-8').write(s)
print('ok')
