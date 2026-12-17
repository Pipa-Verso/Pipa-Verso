# t06 rodada3: candidatos de ponto de câmera para CASAS (fora do Centro), na rua em frente às janelas; o t06_prova3.cs testa no jogo
# (cápsula livre + linha de visão) e usa o 1º que passa. Saída: spots3.txt  "CAND x;z;alvo_x;alvo_y;alvo_z;n"
import csv, math, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
R = list(csv.DictReader(open('bake_vidros.csv'), delimiter=';'))
for r in R:
    for k in r: r[k] = float(r[k].replace(',', '.'))
def centro(r): return 225 < r['x'] < 530 and 215 < r['z'] < 535
casas = [r for r in R if not centro(r) and r['y'] < 9]
print('janelas de casa', len(casas))
def score(c, n, d=13):
    cam = (c['x'] + n[0] * d, c['z'] + n[1] * d); cnt = 0
    for r in casas:
        dx = r['x'] - cam[0]; dz = r['z'] - cam[1]; dd = math.hypot(dx, dz)
        if dd < 4 or dd > 40: continue
        if (dx * -n[0] + dz * -n[1]) / dd < 0.5: continue          # dentro do cone de visão
        if r['nx'] * -dx / dd + r['nz'] * -dz / dd < 0.3: continue  # janela virada para a câmera
        cnt += 1
    return cnt, cam
cand = []
for r in casas[::max(1, len(casas) // 1500)]:
    s, cam = score(r, (r['nx'], r['nz'])); cand.append((s, cam, r))
cand.sort(key=lambda c: -c[0]); out = []
for s, cam, r in cand:
    if any(math.hypot(cam[0] - o[1][0], cam[1] - o[1][1]) < 25 for o in out): continue
    out.append((s, cam, r))
    if len(out) >= 20: break
with open('spots3.txt', 'w') as f:
    for s, cam, r in out: f.write('CAND %.2f;%.2f;%.2f;%.2f;%.2f;%d\n' % (cam[0], cam[1], r['x'], r['y'], r['z'], s))
print(open('spots3.txt').read())
