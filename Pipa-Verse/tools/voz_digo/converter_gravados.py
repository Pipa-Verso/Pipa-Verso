# 15/10/2026: falas do tutorial GRAVADAS pelo Digo (pasta "Digos Audios Tutorial", nomes = texto da fala) -> WAV com o código
# da fala (falas.json) para Resources/VozDigo/falas/<id>.wav. Casa cada arquivo com a fala pelo texto normalizado.
import json, os, re, subprocess, sys, unicodedata
import imageio_ffmpeg

AQUI = os.path.dirname(os.path.abspath(__file__))
ORIGEM = sys.argv[1]
DESTINO = sys.argv[2]
ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()

def norm(s):
    s = unicodedata.normalize('NFD', s.lower())
    s = ''.join(c for c in s if unicodedata.category(c) != 'Mn')
    s = s.replace('reelo', 'relo').replace('predio', 'predio')
    return re.sub(r'[^a-z0-9]+', ' ', s).strip()

falas = json.load(open(os.path.join(AQUI, 'falas.json'), encoding='utf-8'))['falas']
# os avisos foram gravados com texto um pouco diferente do roteiro
extra = {'aviso_vem': 'vem e logo ali'}
alvos = {f['id']: norm(extra.get(f['id'], f['texto'])) for f in falas}

os.makedirs(DESTINO, exist_ok=True)
usados = {}
for arq in sorted(os.listdir(ORIGEM)):
    if not arq.lower().endswith('.ogg'):
        continue
    n = norm(os.path.splitext(arq)[0])
    achou = [i for i, t in alvos.items() if t == n]
    if not achou:
        # nome de arquivo sem pontuação: casa pela maior sobreposição de palavras
        pa = set(n.split())
        nota = sorted(((len(pa & set(t.split())) / max(len(pa | set(t.split())), 1), i) for i, t in alvos.items()), reverse=True)
        if nota[0][0] < 0.8:
            sys.exit(f'SEM PAR: {arq} (melhor {nota[0]})')
        achou = [nota[0][1]]
    i = achou[0]
    if i in usados:
        sys.exit(f'DUPLICADO: {i} <- {arq} e {usados[i]}')
    usados[i] = arq
    saida = os.path.join(DESTINO, i + '.wav')
    subprocess.run([ffmpeg, '-y', '-loglevel', 'error', '-i', os.path.join(ORIGEM, arq), '-ac', '1', '-ar', '48000', saida], check=True)
    print(f'{i:12s} <- {arq}')
faltam = [i for i in alvos if i not in usados]
print('convertidos', len(usados), 'faltando', faltam)
