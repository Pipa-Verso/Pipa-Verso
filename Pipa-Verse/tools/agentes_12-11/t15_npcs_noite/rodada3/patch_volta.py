# t15 rodada 3: a volta de manhã só exige o LUGAR dele fora da vista (ele está invisível; onde sumiu não importa)
import io, sys
src, dst = sys.argv[1], sys.argv[2]
s = io.open(src, encoding='utf-8').read()
a = """                    if (!Escondido(p.casa) || !Escondido(m.transform.position)) break;"""
b = """                    // rodada 3 (Fase C: às 10h ainda 4 parados fora): quem sumiu está invisível — só o lugar dele precisa estar fora da
                    // vista. Exigir também o ponto onde sumiu (porta de casa, muitas vezes na frente da câmera) travava a volta.
                    if (!Escondido(p.casa)) break;"""
assert s.count(a) == 1, 'linha da volta não encontrada (arquivo mudou?)'
s = s.replace(a, b)
io.open(dst, 'w', encoding='utf-8', newline='').write(s)
print('ok', dst)
