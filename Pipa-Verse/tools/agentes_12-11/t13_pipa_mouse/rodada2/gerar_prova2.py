# t13 rodada 2: gera tools/ue/rs/t13_prova2.cs a partir do t13_prova.cs (trocas exatas; falha se algum trecho não bater).
# Na Fase B a prova rodou com o jogador dentro do LAGO (-112,-1,-253; o t04 deixou ele lá e o t11 devolveu para lá), às 05:00 e com
# o diálogo do Digo aberto: a pipa ficou "Caida" (17 m de linha, -2,2 m de altura) e o lado medido foi 0 m. A mão da linha e o steer
# seguiram o mouse (+0,94 / -0,93), mas sem pipa no ar não há o que medir.
# Mudanças: fecha o diálogo; 11 h; leva o jogador a chão seco e aberto (praça dos empinadores, 385,8; 65,3 — o mesmo ponto que o t11
# achou com 22 pipas no ar; NavMesh + raio para cima sem teto); confirma que não está nadando; lança e dá linha até a pipa estar
# Voando e >= 8 m acima da mão (até 2 tentativas); só então mexe o mouse. Saída prova2.txt e fotos/t13_r2_*.png.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t13_prova.cs", encoding="utf-8").read()
def rep(a, b):
    global s
    if s.count(a) != 1: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t13 (12/11/2026) — PROVA', '// t13_prova2 (12/11 Fase B, rodada 2): chão seco/aberto, 11 h, diálogo fechado, pipa confirmada no ar. Saída prova2.txt.\n// t13 (12/11/2026) — PROVA')
rep('System.IO.File.WriteAllText(D + "prova.txt", rel.ToString());', 'System.IO.File.WriteAllText(D + "prova2.txt", rel.ToString());')
rep('return "prova t13 começou (~30–50 s) → " + D + "prova.txt";', 'return "prova t13 (rodada 2) começou (~40–70 s) → " + D + "prova2.txt";')
rep('ScreenCapture.CaptureScreenshot(D + "fotos/" + nome + ".png");', 'ScreenCapture.CaptureScreenshot(D + "fotos/t13_r2_" + nome.Substring(4) + ".png");')
rep('    if (!(emp && pipa.state == PipaVerse.EstadoPipa.Voando)) {\n'
    '      if (pipa.Active) pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false); yield return Esperar(0.5f);\n'
    '      pipa.Lancar(jog.PosicaoMao()); tj.GetField("empinando", F).SetValue(jogo, true);\n'
    '      PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(8f); PipaVerse.Jogo.SoltarTeste = null;\n'
    '      yield return Esperar(10f);\n'
    '    }\n',
    '    var dlg = tj.GetField("dialogo", F).GetValue(jogo) as PipaVerse.Demo.Dialogo; bool tinhaDlg = dlg != null && dlg.Ativo; if (tinhaDlg) dlg.Cancelar();\n'
    '    if (dlg != null && dlg.Ativo) { Log("diálogo continua aberto: rode db_modo_livre.cs e fechar_dialogo.cs antes"); Log("FIM (erro)"); yield break; }\n'
    '    PipaVerse.CicloDiaNoite.DefinirHora(11f);\n'
    '    Vector3 lugar = new Vector3(385.8f, 3.2f, 65.3f);\n'
    '    if (UnityEngine.AI.NavMesh.SamplePosition(lugar, out var nh, 10f, UnityEngine.AI.NavMesh.AllAreas)) lugar = nh.position;\n'
    '    bool teto = Physics.Raycast(lugar + Vector3.up * 2.2f, Vector3.up, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n'
    '    if (pipa.Active) pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false);\n'
    '    jog.Teleportar(lugar + Vector3.up * 0.05f); yield return Esperar(1.5f);\n'
    '    Log($"diálogo aberto no início={tinhaDlg} (fechado); jogador em {jog.Posicao.ToString("F1")} nadando={jog.Nadando} teto acima={teto} hora 11");\n'
    '    if (jog.Nadando) { Log("PROVA INVÁLIDA: jogador na água"); Log("FIM (erro)"); yield break; }\n'
    '    for (int tent = 0; tent < 2 && !(pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() >= 8f); tent++) {\n'
    '      if (pipa.Active) pipa.Guardar(); tj.GetField("empinando", F).SetValue(jogo, false); yield return Esperar(0.5f);\n'
    '      pipa.Lancar(jog.PosicaoMao()); tj.GetField("empinando", F).SetValue(jogo, true);\n'
    '      PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(8f); PipaVerse.Jogo.SoltarTeste = null;\n'
    '      for (float t = 0; t < 12f && !(pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() >= 8f); t += Time.deltaTime) yield return null;\n'
    '      Log($"tentativa {tent + 1}: pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura {pipa.AlturaAcimaDaMao():0.0} m");\n'
    '    }\n'
    '    if (!(pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() >= 8f)) { Log("PROVA INVÁLIDA: a pipa não ficou no ar (>= 8 m)"); InputSystem.onBeforeUpdate -= AntesDoInput; Log("FIM (erro)"); yield break; }\n')
rep('Log("fotos: " + D + "fotos/t13_1_antes_do_mouse.png, t13_2_depois_mouse_direita.png, t13_3_depois_mouse_esquerda.png");',
    'Log("fotos: " + D + "fotos/t13_r2_1_antes_do_mouse.png, t13_r2_2_depois_mouse_direita.png, t13_r2_3_depois_mouse_esquerda.png");')
io.open(RS + "t13_prova2.cs", "w", encoding="utf-8").write(s)
print("OK t13_prova2.cs")
