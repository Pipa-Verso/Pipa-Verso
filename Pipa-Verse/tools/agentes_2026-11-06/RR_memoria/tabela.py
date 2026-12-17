# RR: colunas de memória (Windows/placa) por trecho do percurso.txt novo
import io, sys
for l in io.open(sys.argv[1], encoding='utf-8'):
    c = [x.strip() for x in l.split('|')]
    if len(c) > 8: print(' | '.join([c[0][:48], c[1]] + c[-4:]))
