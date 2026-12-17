import re
p = r'D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\basquete.py'
s = open(p, encoding='utf-8').read()


def rep(a, b):
    global s
    assert a in s, a[:70]; s = s.replace(a, b)


rep('''def pe(l, ponto_sola, pitch, yaw_g=0.0, polo_fora=0.10):
    """Pé do lado l: bola do pé em ponto_sola, ponta 'pitch' graus (+ = para baixo, plantar), virado yaw_g (+ = para fora)."""
    fora = RIGHT if l == 'Right' else -RIGHT; sy = 1.0 if l == 'Right' else -1.0
    qy = Quaternion(UP, math.radians(-yaw_g * sy)); qp = Quaternion(qy @ RIGHT, math.radians(pitch))
    Rn = (qp @ qy).to_matrix() @ RF[l]
    ponto_sola = ponto_sola + FWD * AJ_PE                                   # as chaves dos pés são o TORNOZELO; a bola do pé fica 12 cm à frente
    tornozelo = ponto_sola - (qp @ qy) @ PE0[l] + UP * 0.012 * ESC''',
    '''def pe(l, ponto, pitch, yaw_g=0.0, polo_fora=0.10):
    """Pé do lado l: TORNOZELO em 'ponto' (z = altura do solado; no chão o tornozelo fica a TORN_Z), ponta 'pitch' graus
    (+ = plantar, calcanhar sobe: o tornozelo sobe junto), virado yaw_g (+ = para fora)."""
    fora = RIGHT if l == 'Right' else -RIGHT; sy = 1.0 if l == 'Right' else -1.0
    qy = Quaternion(UP, math.radians(-yaw_g * sy)); qp = Quaternion(qy @ RIGHT, math.radians(pitch))
    Rn = (qp @ qy).to_matrix() @ RF[l]
    tornozelo = ponto + UP * (TORN_Z + max(0.0, math.sin(math.radians(pitch))) * AJ_PE)''')
rep('''AJ_PE = PE0['Right'].dot(FWD)                        # comprimento tornozelo→bola do pé (as chaves dos pés = tornozelo)''',
    '''AJ_PE = PE0['Right'].dot(FWD)                        # comprimento tornozelo→bola do pé
TORN_Z = PH('RightFoot').z - CHAO                    # altura do tornozelo com o pé plano no chão
LPERNA_H = lambda hz: math.sqrt(max(0.0, (0.985 * LPERNA) ** 2 - (hz - TORN_Z) ** 2))   # alcance horizontal do pé no chão para o quadril a hz''')
rep('''            aj = 0.0
            for _ in range(3):
                mao_na_bola(l, d['bola'], h[1], h[2], aj); c = contato_mao(l, d['bola'])
                if -0.0005 <= c <= 0.006: break
                aj += (0.002 - c) if c < -0.0005 else (0.003 - c)''',
    '''            aj = 0.0
            for _ in range(5):
                mao_na_bola(l, d['bola'], h[1], h[2], aj); c = contato_mao(l, d['bola'])
                if -0.0005 <= c <= 0.006: break
                aj += 0.002 - c''')
rep('''    for l, chave in (('Right', 'peR'), ('Left', 'peL')):
        fw, lat, alt, pitch = d[chave]; err[l] = pe(l, no_mundo(fw, lat, alt), pitch)
    cont = {}''', '''    for l, chave in (('Right', 'peR'), ('Left', 'peL')):
        pk = d[chave]
        if pk[0] == 'abs': err[l] = pe(l, pk[1] - UP * TORN_Z, pk[2])
        else: fw, lat, alt, pitch = pk; err[l] = pe(l, no_mundo(fw, lat, alt), pitch)
    cont = {}''')
rep('''        for l, chave in (('Right', 'peR'), ('Left', 'peL')):
            fw, lat, alt, _ = d[chave]
            if alt <= 1e-6:''', '''        for l, chave in (('Right', 'peR'), ('Left', 'peL')):
            if d[chave][0] == 'abs': continue
            fw, lat, alt, _ = d[chave]
            if alt <= 1e-6:''')
i0 = s.index('# ================================================================ MOVIMENTOS'); i1 = s.index('# ================================================================ aplica um quadro')
MOVS = open(r'D:\Pipa Verse\Pipa-Verse\tools\animacao\basquete\_movs.py', encoding='utf-8').read()
s = s[:i0] + MOVS + '\n\n' + s[i1:]
open(p, 'w', encoding='utf-8').write(s); print('ok')
