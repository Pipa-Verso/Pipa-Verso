# Conferência contra regressão do item 01 (02/12/2026): skate na rampa sem descer de costas e sem remar contra o sentido.
# Uso: python -I conferir_item01.py [caminho do Skate.cs]   -> imprime OK ou REPROVADO com o motivo (código de saída 1).
import re, sys

p = sys.argv[1] if len(sys.argv) > 1 else r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts\Skate.cs"
s = open(p, encoding='utf-8-sig').read().replace('\r\n', '\n')
falhas = []

def corpo(nome):
    m = re.search(r'\n\s*(?:bool|void|int)\s+' + nome + r'\s*\(', s)
    if not m: falhas.append('função %s não encontrada' % nome); return ''
    i = s.index('{', m.end()); d = 0
    for k in range(i, len(s)):
        d += s[k] == '{'; d -= s[k] == '}'
        if d == 0: return s[i:k + 1]
    return ''

def sem_comentario(t): return re.sub(r'//[^\n]*', '', t)

ar = sem_comentario(corpo('AtualizarRampa'))
er = sem_comentario(corpo('EntrarRampa'))
an = sem_comentario(corpo('Animar'))
co = sem_comentario(corpo('Colocar'))

# 1) na rampa (parou no alto / voltou do vert / entrou de ré) não alterna o fakie: é meia-volta
if 'fakie' in ar: falhas.append('AtualizarRampa mexe no fakie (volta a descer de costas)')
if 'fakie' in er: falhas.append('EntrarRampa mexe no fakie (entrar de ré volta a ser fakie)')
if not re.search(r'if\s*\(\s*inverteu\s*\)\s*\{[^}]*MeiaVolta\(', ar): falhas.append('parou no alto sem MeiaVolta')
if 'RotVert(-lipT, lipN, giroVis' not in ar: falhas.append('vert sem o giro de 180° no ar')
if not re.search(r'Assentar\(rP,\s*tVis', ar): falhas.append('shape assentado sem o rumo visível (giro não aparece)')
if not re.search(r'if\s*\(\s*v\s*<\s*0f\s*\)\s*\{[^}]*MeiaVolta\(', er): falhas.append('entrar de ré sem MeiaVolta')
# 2) remada nunca de fakie: primeiro a meia-volta
if not re.search(r'if\s*\(\s*fakie\s*\)\s*\{\s*fakie\s*=\s*false;\s*MeiaVolta\(', an): falhas.append('remada de fakie sem a meia-volta antes')
if re.search(r'rp\s*&&\s*!desc\s*&&\s*v\s*<\s*TetoRemada\)\s*Trocar\(Anim\.RemarEntra\)', an): falhas.append('remada entra direto (sem conferir fakie)')
# 3) o giro aparece fora da rampa (shape e corpo)
if 'GiroLocal' not in co or 'GiroLocal' not in an: falhas.append('meia-volta não aplicada no shape/corpo fora da rampa')

if falhas:
    print('REPROVADO item 01:'); [print(' -', f) for f in falhas]; sys.exit(1)
print('OK item 01: rampa com meia-volta de 180° (alto, vert, entrada de ré) e remada sempre no sentido do skate')
