# t11 rodada 3: gera tools/ue/rs/t11_prova3.cs a partir do t11_prova2.cs (trocas exatas; falha se algum trecho não bater).
# Fase C: ANTES só 2 pipas e DEPOIS 0 "a <= 60 m" — mas as fotos (t11_r2_depois_2.png) mostram ~10 pipas no céu: com 40–70 m de
# linha a pipa fica a mais de 60 m do jogador. O filtro estava errado, não as pipas. A prova3 escolhe as pipas pelos EMPINADORES a
# <= 35 m do jogador (Missao.cs:727 calcula essas a todo passo: d2 = min(pipa, criança)), sem limite de distância da pipa (só o corpo
# à mostra), e registra em cada fase a linha e a altura médias (para ver que o patch não muda o voo). Saída prova3.txt, fotos t11_r3_*.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t11_prova2.cs", encoding="utf-8").read()
def rep(a, b, n=1):
    global s
    if s.count(a) != n: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t11_prova2 (12/11 Fase B, rodada 2', '// t11_prova3 (13/11 Fase C, rodada 3): pipas dos empinadores a <= 35 m do jogador, sem limite de distância da pipa. Saída prova3.txt.\n// t11_prova2 (12/11 Fase B, rodada 2')
rep('t11_pipas_tremendo/prova2.txt', 't11_pipas_tremendo/prova3.txt', 2)
rep('const float MEDIR = 20f, ASSENTAR = 4f, RAIO = 60f;', 'const float MEDIR = 20f, ASSENTAR = 4f, RAIO = 200f, RAIO_EMP = 35f;')
rep('    Vector3 Centro() {\n      var pe = jog.Posicao; Vector3 s = Vector3.zero; int n = 0;\n'
    '      foreach (var k in kites) if (k.state == EstadoPipa.Voando && (k.position - pe).sqrMagnitude < 45f * 45f) { s += k.position; n++; }\n',
    '    var sel = new HashSet<Pipa>();\n'
    '    for (int i = 0; i < kites.Count; i++) if ((((GameObject)fGo.GetValue(lista[i])).transform.position - lugar).sqrMagnitude < RAIO_EMP * RAIO_EMP) sel.Add(kites[i]);\n'
    '    Log($"pipas escolhidas: as dos {sel.Count} empinadores a <= {RAIO_EMP} m do jogador (calculadas a todo passo)");\n'
    '    Vector3 Centro() {\n      var pe = jog.Posicao; Vector3 s = Vector3.zero; int n = 0;\n'
    '      foreach (var k in sel) if (k.state == EstadoPipa.Voando) { s += k.position; n++; }\n')
rep('if (k.state != EstadoPipa.Voando || (k.position - pe0).sqrMagnitude > RAIO * RAIO) continue;', 'if (k.state != EstadoPipa.Voando || !sel.Contains(k)) continue;')
rep('if (k.state != EstadoPipa.Voando || (k.position - pe).sqrMagnitude > RAIO * RAIO) { ras.Remove(k); continue; }',
    'if (k.state != EstadoPipa.Voando || !sel.Contains(k)) { ras.Remove(k); continue; }')
rep('          perto.Add(k);\n', '          perto.Add(k); somaLinha += k.lineLength; somaAlt += k.position.y - pe.y; somaDist += (k.position - pe).magnitude; nVoo++;\n')
rep('      var perto = new HashSet<Pipa>();\n', '      var perto = new HashSet<Pipa>(); float somaLinha = 0, somaAlt = 0, somaDist = 0; int nVoo = 0;\n')
rep('$"{nome}: pipas voando a <= {RAIO} m = {voando}, com corpo à mostra = {aMostra}"', '$"{nome}: pipas escolhidas voando = {voando}, com corpo à mostra = {aMostra}"')
rep('{perto.Count} pipas no ar a ≤ {RAIO} m, {am.Count} amostras");',
    '{perto.Count} pipas medidas, {am.Count} amostras; linha média {somaLinha / Mathf.Max(1, nVoo):F1} m, altura média {somaAlt / Mathf.Max(1, nVoo):F1} m, distância média {somaDist / Mathf.Max(1, nVoo):F1} m");')
rep('yield return Foto($"t11_r2_{nome.ToLower()}_{fotos + 1}");', 'yield return Foto($"t11_r3_{nome.ToLower()}_{fotos + 1}");')
io.open(RS + "t11_prova3.cs", "w", encoding="utf-8").write(s)
print("OK t11_prova3.cs")
