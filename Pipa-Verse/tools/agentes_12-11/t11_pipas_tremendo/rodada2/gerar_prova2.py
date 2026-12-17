# t11 rodada 2: gera tools/ue/rs/t11_prova2.cs a partir do t11_prova.cs (trocas exatas; falha se algum trecho não bater).
# Mudanças: fecha o diálogo aberto (na Fase B a câmera ficou presa no diálogo do Digo e as pipas fora da tela ficaram sem corpo à
# mostra: ANTES 0 amostras, DEPOIS 1 pipa); antes de medir espera até 20 s por >= 3 pipas com corpo à mostra a <= 60 m (e loga
# quantas estão voando x à mostra); saída em prova2.txt e fotos t11_r2_*.png.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t11_prova.cs", encoding="utf-8").read()
def rep(a, b):
    global s
    if s.count(a) != 1: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t11_prova (12/11/2026)', '// t11_prova2 (12/11 Fase B, rodada 2: fecha o diálogo, espera >= 3 pipas com corpo à mostra, saída prova2.txt/t11_r2_*.png)\n// t11_prova (12/11/2026)')
rep('t11_pipas_tremendo/prova.txt";', 't11_pipas_tremendo/prova2.txt";')
rep('resultado em tools/agentes_12-11/t11_pipas_tremendo/prova.txt', 'resultado em tools/agentes_12-11/t11_pipas_tremendo/prova2.txt')
rep('    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);\n',
    '    var jog = (Jogador)typeof(Jogo).GetField("jogador", F).GetValue(j);\n'
    '    var dlg = typeof(Jogo).GetField("dialogo", F).GetValue(j) as PipaVerse.Demo.Dialogo; bool tinhaDlg = dlg != null && dlg.Ativo;\n'
    '    if (tinhaDlg) dlg.Cancelar();\n'
    '    if (dlg != null && dlg.Ativo) { Log("diálogo continua aberto: rode db_modo_livre.cs e fechar_dialogo.cs antes"); Log("FIM (erro)"); yield break; }\n')
rep('    Log($"t11 — pipas da molecada tremendo, {System.DateTime.Now:dd/MM HH:mm:ss}; {lista.Count} empinadores;',
    '    Log($"t11 prova2 — diálogo aberto no início={tinhaDlg} (fechado), EmCena={PipaVerse.Historia.MotorHistoria.EmCena}");\n'
    '    Log($"t11 — pipas da molecada tremendo, {System.DateTime.Now:dd/MM HH:mm:ss}; {lista.Count} empinadores;')
rep('      for (float t = 0; t < ASSENTAR; t += Time.deltaTime) { Olhar(j, jog, Centro()); yield return null; }\n',
    '      for (float t = 0; t < ASSENTAR; t += Time.deltaTime) { Olhar(j, jog, Centro()); yield return null; }\n'
    '      int voando = 0, aMostra = 0;\n'
    '      for (float t = 0; t < 20f; t += Time.deltaTime) {\n'
    '        Olhar(j, jog, Centro()); voando = 0; aMostra = 0; var pe0 = jog.Posicao;\n'
    '        foreach (var k in kites) { if (k.state != EstadoPipa.Voando || (k.position - pe0).sqrMagnitude > RAIO * RAIO) continue; voando++;\n'
    '          var tr0 = fMesh.GetValue(k) as Transform; if (tr0 != null && tr0.gameObject.activeInHierarchy) aMostra++; }\n'
    '        if (aMostra >= 3) break; yield return null; }\n'
    '      Log($"{nome}: pipas voando a <= {RAIO} m = {voando}, com corpo à mostra = {aMostra}");\n')
rep('yield return Foto($"t11_{nome.ToLower()}_{fotos + 1}");', 'yield return Foto($"t11_r2_{nome.ToLower()}_{fotos + 1}");')
io.open(RS + "t11_prova2.cs", "w", encoding="utf-8").write(s)
print("OK t11_prova2.cs")
