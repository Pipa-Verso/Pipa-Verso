# ITEM 8 (29/10/2026): aplica SÓ o trecho do item 8 sobre o CicloDiaNoite.cs ATUAL (outro agente — item 11 — pode ter mudado o arquivo).
# uso: python patch_ciclo.py <arquivo> <E_ALVO> <forcaAmb> <deltaPosExpo noite>
import sys
p, e, amb, pe = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
b = open(p, 'rb').read().decode('utf-8'); crlf = '\r\n' in b; s = b.replace('\r\n', '\n')
def troca(velho, novo):
    global s
    assert s.count(velho) == 1, 'trecho não achado (ou repetido): ' + velho[:80]
    s = s.replace(velho, novo)
troca('const float RAIO_LUZES = 120f, E_ALVO = 2.2f,',
      '''// 29/10/2026 (item 8, Eduardo: "noite muito escura, o chão embaixo dos postes tem que ficar claro"): E_ALVO 2,2 → %s (mesmas
        // 32 luzes, sem sombra na rua: custo de GPU igual — só muda a força). A chuva recebe a força antiga (FATOR_CHUVA).
        const float RAIO_LUZES = 120f, E_ALVO = %sf,''' % (e.replace('.', ','), e))
troca('const float TEMPO_ACENDER = 0.6f, TROCA_LUZES = 0.25f;',
      'const float TEMPO_ACENDER = 0.6f, TROCA_LUZES = 0.25f;\n        const float FATOR_CHUVA = 2.2f / E_ALVO;   // gota de chuva perto do poste: brilho de antes (não estoura de branco)')
troca('amb = new Color(0.42f, 0.52f, 0.85f), forcaAmb = 0.32f,',
      'amb = new Color(0.42f, 0.52f, 0.85f), forcaAmb = %sf,   // 29/10 (item 8): era 0,32 — noite ainda azul e escura, mas dá para ver a rua' % amb)
troca('posExpo = posExpo0 - 0.2f, temperatura = temperatura0 - 18f',
      'posExpo = posExpo0 - %sf, temperatura = temperatura0 - 18f   // 29/10 (item 8): era −0,2' % pe)
troca('forca = l.intensity / (h * h) * 2f;', 'forca = l.intensity / (h * h) * 2f * FATOR_CHUVA;')
if crlf: s = s.replace('\n', '\r\n')
open(p, 'wb').write(s.encode('utf-8')); print('patch ok', e, amb, pe, 'CRLF' if crlf else 'LF')
