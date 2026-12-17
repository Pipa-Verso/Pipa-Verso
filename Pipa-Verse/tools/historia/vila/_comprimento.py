import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = io.open('gerar_pistas_vento.py', encoding='utf-8').read()
a = '''    r = random.Random(semente); f1, f2 = r.uniform(0, 6.3), r.uniform(0, 6.3)
    for v in o.data.vertices:'''
b = '''    r = random.Random(semente); f1, f2 = r.uniform(0, 6.3), r.uniform(0, 6.3)
    orig = [v.co.copy() for v in o.data.vertices]
    for v in o.data.vertices:'''
assert a in t; t = t.replace(a, b)
a = '''        v.co.x += 0.04 * h * d * d * math.sin(f1)                   # e puxa de lado
    o.data.update()'''
b = '''        v.co.x += 0.04 * h * d * d * math.sin(f1)                   # e puxa de lado
    preservar_comprimento(o, orig)
    o.data.update()


def preservar_comprimento(o, orig, passo=0.02):
    """Tecido não estica: depois de inflar, cada fileira encolhe para o centro e cada coluna sobe, mantendo o
    comprimento original de cada segmento (o pano infla 'gastando' largura e altura, como pano de verdade)."""
    vs = o.data.vertices
    chave = lambda c: (round(c.x / passo), round(c.z / passo))
    linhas, colunas = {}, {}
    for v in vs:
        cx, cz = chave(orig[v.index])
        linhas.setdefault(cz, []).append(v.index); colunas.setdefault(cx, []).append(v.index)
    for _ in range(3):
        for idx in linhas.values():                       # fileiras: do centro para as pontas
            idx.sort(key=lambda i: orig[i].x)
            meio = min(range(len(idx)), key=lambda k: abs(orig[idx[k]].x))
            for lado in (1, -1):
                k = meio + lado
                while 0 <= k < len(idx):
                    a_, b_ = vs[idx[k - lado]].co, vs[idx[k]].co
                    seg0 = abs(orig[idx[k]].x - orig[idx[k - lado]].x)
                    dy, dz = b_.y - a_.y, b_.z - a_.z
                    dx = math.sqrt(max(seg0 * seg0 - dy * dy - dz * dz, (0.3 * seg0) ** 2))
                    b_.x = a_.x + lado * dx
                    k += lado
        for idx in colunas.values():                      # colunas: do fio para baixo
            idx.sort(key=lambda i: -orig[i].z)
            for k in range(1, len(idx)):
                a_, b_ = vs[idx[k - 1]].co, vs[idx[k]].co
                seg0 = abs(orig[idx[k - 1]].z - orig[idx[k]].z)
                dx, dy = b_.x - a_.x, b_.y - a_.y
                b_.z = a_.z - math.sqrt(max(seg0 * seg0 - dx * dx - dy * dy, (0.3 * seg0) ** 2))'''
assert a in t; t = t.replace(a, b)
io.open('gerar_pistas_vento.py', 'w', encoding='utf-8').write(t)
print('ok')
