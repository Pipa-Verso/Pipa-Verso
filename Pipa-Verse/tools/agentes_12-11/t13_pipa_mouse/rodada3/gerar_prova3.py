# t13 rodada 3: gera tools/ue/rs/t13_prova3.cs a partir do t13_prova2.cs (trocas exatas; falha se algum trecho não bater).
# Fase C: a pipa caiu nas 2 tentativas (linha 15,9 m, altura -1,3 m) porque a prova dava linha 8 s SEGUIDOS logo depois do Lancar
# (pipa a 4 m): a linha afrouxa e o "giro de soltar" (5 rad/s) roda a pipa, que cai em ~2 s. sim_lancar.py (porte do Pipa.Passo)
# reproduz: caiu em 2,1 s com 16,6 m de linha e -1,3 m. Sem dar linha ela fica no ar; esperando 4 s e dando linha em pulsos
# (1 s dando / 1,5 s parado) ela sobe a 24 m com 30 m de linha. A prova3 lança assim. Saída prova3.txt e fotos t13_r3_*.png.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t13_prova2.cs", encoding="utf-8").read()
def rep(a, b):
    global s
    if s.count(a) != 1: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t13_prova2 (12/11 Fase B, rodada 2)', '// t13_prova3 (13/11 Fase C, rodada 3): lança como o jogador — espera 4 s e dá linha em pulsos. Saída prova3.txt.\n// t13_prova2 (12/11 Fase B, rodada 2)')
rep('D + "prova2.txt", rel.ToString());', 'D + "prova3.txt", rel.ToString());')
rep('return "prova t13 (rodada 2) começou (~40–70 s) → " + D + "prova2.txt";', 'return "prova t13 (rodada 3) começou (~50–90 s) → " + D + "prova3.txt";')
rep('D + "fotos/t13_r2_" + nome.Substring(4)', 'D + "fotos/t13_r3_" + nome.Substring(4)')
rep('      PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(8f); PipaVerse.Jogo.SoltarTeste = null;\n'
    '      for (float t = 0; t < 12f && !(pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() >= 8f); t += Time.deltaTime) yield return null;\n',
    '      yield return Esperar(4f);                                   // sobe sozinha com a linha curta (sem afrouxar)\n'
    '      for (float t = 0; t < 30f && pipa.state == PipaVerse.EstadoPipa.Voando && pipa.AlturaAcimaDaMao() < 12f && pipa.lineLength < 35f; t += 2.5f) {\n'
    '        PipaVerse.Jogo.SoltarTeste = true; yield return Esperar(1f); PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(1.5f); }\n'
    '      PipaVerse.Jogo.SoltarTeste = null; yield return Esperar(2f);\n')
rep('"fotos/t13_r2_1_antes_do_mouse.png, t13_r2_2_depois_mouse_direita.png, t13_r2_3_depois_mouse_esquerda.png"',
    '"fotos/t13_r3_1_antes_do_mouse.png, t13_r3_2_depois_mouse_direita.png, t13_r3_3_depois_mouse_esquerda.png"')
io.open(RS + "t13_prova3.cs", "w", encoding="utf-8").write(s)
print("OK t13_prova3.cs")
