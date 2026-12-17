# 16/10/2026 — lote 2: casa (bike na garagem, câmera do quarto, virar para a rua ao sair) + baús de equipamentos + venda à loja.
# Só com o Unity FORA do Play. Confere que Equipamento.cs/Inventario.cs não mudaram desde a cópia (outra sessão).
import hashlib, os, shutil, sys
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.path.normpath(os.path.join(AQUI, '..', '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Scripts'))
BK = os.path.normpath(os.path.join(AQUI, '..', '..', '..', 'Backups'))
SUF = '.antes-lote2-2026-10-16'
md5 = lambda p: hashlib.md5(open(p, 'rb').read()).hexdigest()
orig = dict(reversed(l.split()) for l in open(os.path.join(AQUI, 'novo2', 'originais.md5')).read().splitlines() if l.strip())
alvos = {'Historia/Equipamento.cs': os.path.join(AQUI, 'novo2', 'Equipamento.cs'),
         'Demo/Inventario.cs': os.path.join(AQUI, 'novo2', 'Inventario.cs'),
         'JogoEquipamento.cs': os.path.join(AQUI, '..', 'casa', 'novo', 'JogoEquipamento.cs')}
for rel in ('Historia/Equipamento.cs', 'Demo/Inventario.cs'):
    chave = [k for k in orig if os.path.normpath(k).endswith(os.path.normpath(rel))][0]
    if md5(os.path.join(S, rel)) != orig[chave]: sys.exit(f'ERRO: {rel} mudou desde a cópia — nada gravado')
# JogoInteriores: ao sair, o jogador vira de verdade para a rua (o Jogador gira pelo facing)
ji = os.path.join(S, 'JogoInteriores.cs')
raw = open(ji, 'rb').read(); bom = raw.startswith(b'\xef\xbb\xbf'); crlf = b'\r\n' in raw
s = raw.decode('utf-8-sig').replace('\r\n', '\n')
a = '                jogador.transform.rotation = Quaternion.LookRotation(Vector3.forward);\n'
b = '                jogador.Virar(Tri.YawDe(Vector3.forward));   // de frente para a rua (16/10/2026: só o transform era desfeito pelo facing)\n'
if b not in s:
    if s.count(a) != 1: sys.exit('ERRO JogoInteriores: trecho não achado')
    s = s.replace(a, b)
if crlf: s = s.replace('\n', '\r\n')
if '--testar' in sys.argv: print('teste ok'); sys.exit(0)
os.makedirs(BK, exist_ok=True)
for rel in list(alvos) + ['JogoInteriores.cs']:
    bk = os.path.join(BK, os.path.basename(rel) + SUF)
    if not os.path.exists(bk): shutil.copy2(os.path.join(S, rel), bk)
open(ji, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(s); print('ok JogoInteriores.cs')
for rel, src in alvos.items():
    shutil.copy2(src, os.path.join(S, rel)); print('ok', rel)
