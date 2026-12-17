# t13 rodada 4 (opcional, confirmação): gera tools/ue/rs/t13_prova4.cs a partir do t13_prova3.cs.
# Na Fase D a prova3 deu "FALHOU" pelo critério "metros para a direita da CÂMERA", mas a câmera segue a pipa (Jogo.cs:465
# focus = pipa.position → rig.Update): esse eixo gira junto com a pipa e a medida tende a 0 por construção. A medida no mundo
# ("lado" em graus) mostrou a pipa indo +4,5° com o mouse à direita e -26,8° à esquerda. A prova4 mede num eixo FIXO no mundo
# (horizontal, perpendicular ao vento, tomado uma vez antes do mouse) e o critério passa a ser esse. Saída prova4.txt, fotos t13_r4_*.
import io, sys
RS = "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/"
s = io.open(RS + "t13_prova3.cs", encoding="utf-8").read()
def rep(a, b):
    global s
    if s.count(a) != 1: print("FALHA", s.count(a), a[:80]); sys.exit(1)
    s = s.replace(a, b)
rep('// t13_prova3 (13/11 Fase C, rodada 3)', '// t13_prova4 (13/11 Fase D, rodada 4): eixo fixo no mundo (perpendicular ao vento), não o da câmera que segue a pipa. Saída prova4.txt.\n// t13_prova3 (13/11 Fase C, rodada 3)')
rep('D + "prova3.txt", rel.ToString());', 'D + "prova4.txt", rel.ToString());')
rep('return "prova t13 (rodada 3) começou (~50–90 s) → " + D + "prova3.txt";', 'return "prova t13 (rodada 4) começou (~50–90 s) → " + D + "prova4.txt";')
rep('D + "fotos/t13_r3_" + nome.Substring(4)', 'D + "fotos/t13_r4_" + nome.Substring(4)')
rep('  static float Direita(PipaVerse.Pipa p) { var c = Camera.main; if (c == null) return 0f; var r = c.transform.right; r.y = 0f; return Vector3.Dot(p.position - p.Ancora, r.normalized); }',
    '  static Vector3 eixo = Vector3.right;   // fixo no mundo: horizontal, perpendicular ao vento (direita de quem olha a favor do vento)\n'
    '  static float Direita(PipaVerse.Pipa p) => Vector3.Dot(p.position - p.Ancora, eixo);')
rep('    Log($"pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura {pipa.AlturaAcimaDaMao():0.0} m, automatico={pipa.automatico}");',
    '    var vt = tj.GetField("vento", F).GetValue(jogo) as PipaVerse.Vento; var wd = vt != null ? vt.DirecaoBase() : Vector3.forward; wd.y = 0f;\n'
    '    eixo = Vector3.Cross(Vector3.up, wd.normalized).normalized;\n'
    '    Log($"eixo fixo da medida (perpendicular ao vento) = {eixo.ToString("F2")}; \'m p/ a direita da câmera\' abaixo = metros nesse eixo do mundo");\n'
    '    Log($"pipa {pipa.state}, linha {pipa.lineLength:0.0} m, altura {pipa.AlturaAcimaDaMao():0.0} m, automatico={pipa.automatico}");')
rep('"fotos/t13_r3_1_antes_do_mouse.png, t13_r3_2_depois_mouse_direita.png, t13_r3_3_depois_mouse_esquerda.png"',
    '"fotos/t13_r4_1_antes_do_mouse.png, t13_r4_2_depois_mouse_direita.png, t13_r4_3_depois_mouse_esquerda.png"')
io.open(RS + "t13_prova4.cs", "w", encoding="utf-8").write(s)
print("OK t13_prova4.cs")
