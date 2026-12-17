# 11/11/2026 (agente 1E): grava no YAML da ReeloCity (com a cena FECHADA no editor) as 15 posições novas do painel de pipas da
# Reelo Pipas (quincôncio, o mesmo Layout de tools/ue/rs/p3v_painel_1e.cs). Só troca a linha m_LocalPosition de cada um dos 15
# Transforms (pelo fileID), conferindo antes o valor antigo; qualquer divergência = não grava nada.
import re, json, os
CENA = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"
ANTES = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1E/antes/painel_posicoes_antes.json", encoding='utf-8'))['pipas']
X, CZ, PASSO, LY = '29.715467', 53.08, 0.50, [1.30, 1.82, 2.34]
def fmt(v): return repr(round(v, 4)).rstrip('0').rstrip('.') if '.' in repr(round(v, 4)) else repr(round(v, 4))
raw = open(CENA, 'rb').read(); t = raw.decode('utf-8')
novo = t; n = 0
for nome, a in ANTES.items():
    lin, col = map(int, nome.split('_')[-2:])
    z = CZ + (col - 2) * PASSO + (1 if lin % 2 else -1) * PASSO / 4
    cab = '\n--- !u!4 &%s\n' % a['transform_fileID']
    i = novo.find(cab); assert i >= 0 and novo.count(cab) == 1, nome
    j = novo.find('\n--- !u!', i + 5); b = novo[i:j]
    velha = '  m_LocalPosition: %s\n' % a['m_LocalPosition']
    assert b.count(velha) == 1, (nome, 'posição antiga não confere')
    nova = '  m_LocalPosition: {x: %s, y: %s, z: %s}\n' % (X, fmt(LY[lin]) if LY[lin] != 1.82 else '1.8200002' if '1.8200002' in a['m_LocalPosition'] else fmt(LY[lin]), fmt(z))
    # y fica exatamente como estava (só z muda): reaproveita o texto do y antigo
    yv = re.search(r'y: ([^,]*)', a['m_LocalPosition']).group(1)
    nova = '  m_LocalPosition: {x: %s, y: %s, z: %s}\n' % (X, yv, fmt(z))
    novo = novo[:i] + b.replace(velha, nova) + novo[j:]; n += 1
    print(nome, a['m_LocalPosition'], '->', nova.strip())
assert n == 15 and len(novo) - len(t) < 200
tmp = CENA + '.1e_tmp'
open(tmp, 'wb').write(novo.encode('utf-8')); os.replace(tmp, CENA)
print('gravado', n, 'bytes', len(raw), '->', os.path.getsize(CENA))
