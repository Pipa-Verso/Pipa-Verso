# -*- coding: utf-8 -*-
# t17 rodada5 (13/11/2026) — monta a prova VISUAL do deslize do pé, FORA do Unity, depois do Play (t17_prova5.cs).
# Lê med5_<trecho>.txt (todo quadro a 60 Hz: corpo, tornozelo e ponta dos 2 pés no mundo) e cam5_<trecho>.txt (matriz da câmera
# de cada foto) e as fotos fotos/t17p5_<trecho>_NN.png. Para cada trecho (andar, correr):
#   - acha os APOIOS de cada pé (tornozelo parado na altura mínima: andar ±6 mm por ≥ 0,2 s, como analisa_pe2.py; correr ±2 cm
#     por ≥ 3 quadros) e escolhe o apoio inteiro dentro da janela das fotos, do pé mais perto da câmera;
#   - marca em cada foto: VERDE = onde o pé pisou (início do apoio, fixo no chão — a câmera é fixa, então o verde e o chão não
#     mexem), VERMELHO = onde o pé está agora; e escreve quantos cm o pé andou desde que pisou (pé cravado = 0 cm);
#   - t17_<trecho>_pe.gif   : a sequência da janela inteira (câmera lenta), recortada nas pernas;
#   - t17_<trecho>_apoio.png: montagem lado a lado dos quadros do apoio (até 10), mesmo recorte, posição do pé marcada;
#   - t17_comparacao.png    : andar em cima, correr embaixo.
# Uso (de tools/):  python agentes_12-11/t17_andar/rodada5/monta.py  [--desloc N]   (N = desloca a amostra ligada à foto; 0 = padrão)
import sys, os, math
from PIL import Image, ImageDraw, ImageFont

# t17 rodada6: lê os dados/fotos da prova5 (rodada5) e grava a montagem em rodada6_andar/ (o ANDAR novo tem o pé chapado
# por ~0,13 s: apoio do andar = tornozelo parado ≥ 6 quadros a 60 Hz, não 12)
SAIDA_DIR = os.path.dirname(os.path.abspath(__file__))
PASTA = os.path.join(os.path.dirname(SAIDA_DIR), "rodada5")
FOTOS = os.path.join(PASTA, "fotos")
VEL = {"andar": 2.6, "correr": 6.2}
DESLOC = 0
if "--desloc" in sys.argv: DESLOC = int(sys.argv[sys.argv.index("--desloc") + 1])
SAIDA = []
def log(s): print(s); SAIDA.append(s)
def br(s): return s.replace(".", ",")     # números com vírgula nos textos das imagens (pt-BR)
def sentido(cm): return "%.0f cm para a FRENTE" % cm if cm >= 0 else "%.0f cm para TRÁS" % -cm

def fonte(tam):
    for f in ("C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(f): return ImageFont.truetype(f, tam)
    return ImageFont.load_default()

def ler_med(nome):
    R = []
    for ln in open(os.path.join(PASTA, "med5_%s.txt" % nome), encoding="utf-8"):
        a = ln.split()
        if len(a) < 31: continue
        v = lambda i: (float(a[i]), float(a[i + 1]), float(a[i + 2]))
        R.append(dict(t=float(a[0]), q=int(a[2]), pos=v(4), te=v(8), pe=v(12), td=v(16), pd=v(20), speed=float(a[24]), anim=a[26], foto=a[30]))
    return R

def ler_cam(nome):
    C = {}
    for ln in open(os.path.join(PASTA, "cam5_%s.txt" % nome), encoding="utf-8"):
        a = ln.split()
        if len(a) < 32 or a[0] != "foto": continue
        vp = [float(x) for x in a[16:32]]
        C[a[1]] = dict(pq=int(a[3]), aq=int(a[5]), t=float(a[7]), W=int(a[9]), H=int(a[10]), campos=(float(a[12]), float(a[13]), float(a[14])), vp=vp)
    return C

def proj(p, cam, iw, ih):
    m = cam["vp"]; x, y, z = p
    cx = m[0] * x + m[1] * y + m[2] * z + m[3]; cy = m[4] * x + m[5] * y + m[6] * z + m[7]; cw = m[12] * x + m[13] * y + m[14] * z + m[15]
    if cw <= 1e-6: return None
    nx, ny = cx / cw, cy / cw
    return ((nx * 0.5 + 0.5) * cam["W"] * iw / cam["W"], (1.0 - (ny * 0.5 + 0.5)) * cam["H"] * ih / cam["H"])

def apoios(R, lado, nome):
    # ANDAR: tornozelo parado na altura mínima (±6 mm) por ≥ 12 quadros (0,2 s) — mesmo critério do analisa_pe2.py (pé chato no chão).
    # CORRER: quem corre pisa com a frente do pé (o tornozelo não desce até o chão): apoio = PONTA do pé a ≤ 7 cm da sua altura mínima
    # (na prova3 a ponta vai a −5 cm e o apoio fica entre −5 e +2 cm) por ≥ 4 quadros.
    if nome == "andar": k, tol, minq = ("te" if lado == "esq" else "td"), 0.006, 6
    else: k, tol, minq = ("pe" if lado == "esq" else "pd"), 0.07, 4
    hy = [r[k][1] - r["pos"][1] for r in R]
    reg = [h for r, h in zip(R, hy) if r["t"] >= 0.5]
    mn = min(reg) if reg else min(hy)
    ap = [r["t"] >= 0.5 and h <= mn + tol for r, h in zip(R, hy)]
    out = []; i = 0
    while i < len(R):
        if not ap[i]: i += 1; continue
        j = i
        while j < len(R) and ap[j]: j += 1
        if j - i >= minq: out.append((i, j - 1))
        i = j
    return out

NOME_ATUAL = ["andar"]
def meio(r, lado):
    # ponto do pé que conta no apoio: andar = meio do pé (tornozelo+ponta, como analisa_pe2.py); correr = ponta (é ela que pisa)
    a, b = (r["te"], r["pe"]) if lado == "esq" else (r["td"], r["pd"])
    if NOME_ATUAL[0] == "correr": return (b[0], b[2])
    return ((a[0] + b[0]) / 2, (a[2] + b[2]) / 2)

def processa(nome):
    NOME_ATUAL[0] = nome
    if not os.path.exists(os.path.join(PASTA, "med5_%s.txt" % nome)): log("== %s: sem med5 (a prova não rodou este trecho)" % nome); return None
    R = ler_med(nome); C = ler_cam(nome)
    # amostra ligada a cada foto (a do quadro seguinte ao pedido; --desloc corrige se o log mostrar outro número)
    idx_foto = {}
    for i, r in enumerate(R):
        if r["foto"] != "-":
            j = min(max(i + DESLOC, 0), len(R) - 1); idx_foto[r["foto"]] = j
    fotos = sorted(idx_foto.keys())
    troc = [f for f in fotos if f in C and C[f]["aq"] != C[f]["pq"] + 1]
    log("== %s: %d amostras, %d fotos; fotos com quadro trocado (amostra ≠ pedida+1): %d%s" % (nome, len(R), len(fotos), len(troc), (" " + ",".join(troc[:5])) if troc else ""))
    if not fotos: return None
    # direção do caminho e velocidade
    p0, p1 = R[0]["pos"], R[-1]["pos"]
    dx, dz = p1[0] - p0[0], p1[2] - p0[2]; n = math.hypot(dx, dz) or 1.0; d = (dx / n, dz / n)
    i0, i1 = idx_foto[fotos[0]], idx_foto[fotos[-1]]
    vjan = math.hypot(R[i1]["pos"][0] - R[i0]["pos"][0], R[i1]["pos"][2] - R[i0]["pos"][2]) / max(R[i1]["t"] - R[i0]["t"], 1e-3)
    log("   velocidade na janela das fotos: %.2f m/s (pedida %.1f); animação: %s" % (vjan, VEL[nome], ",".join(sorted(set(R[k]["anim"] for k in range(i0, i1 + 1))))))
    camp = C[fotos[0]]["campos"] if fotos[0] in C else None
    # todos os apoios; escolhe um INTEIRO dentro da janela, pé mais perto da câmera
    melhor = None
    for lado in ("esq", "dir"):
        for (a, b) in apoios(R, lado, nome):
            dentro = [f for f in fotos if a <= idx_foto[f] <= b]
            T = R[b]["t"] - R[a]["t"]
            ma, mb = meio(R[a], lado), meio(R[b], lado)
            desl = (mb[0] - ma[0]) * d[0] + (mb[1] - ma[1]) * d[1]
            log("   apoio pé %s: t=%.3f–%.3f s (%.2f s), pé andou %+.0f cm no chão (%+.2f m/s = %.0f%% da velocidade do corpo); fotos no apoio: %d" %
                (lado, R[a]["t"], R[b]["t"], T, desl * 100, desl / max(T, 1e-3), 100 * desl / max(T, 1e-3) / VEL[nome], len(dentro)))
            inteiro = a > i0 and b < i1
            perto = 0.0
            if camp:
                k = "te" if lado == "esq" else "td"
                perto = -math.dist((R[a][k][0], R[a][k][2]), (camp[0], camp[2]))
            nota = (inteiro, perto, len(dentro))
            if melhor is None or nota > melhor[0]: melhor = (nota, lado, a, b, desl, T)
    if melhor is None: log("   NENHUM apoio achado — não dá para montar"); return None
    _, lado, a, b, desl, T = melhor
    nomelado = "esquerdo" if lado == "esq" else "direito"
    log("   >> escolhido: pé %s, apoio de %.2f s %s, ESCORREGOU %s (%+.2f m/s) enquanto devia estar parado no chão" %
        (nomelado, T, "inteiro na janela" if melhor[0][0] else "(cortado pela janela)", sentido(desl * 100), desl / max(T, 1e-3)))
    ka, kp = ("te", "pe") if lado == "esq" else ("td", "pd")
    gy = R[a]["pos"][1]
    chao = lambda p: (p[0], gy, p[2])
    imgs = {}
    for f in fotos:
        arq = os.path.join(FOTOS, f + ".png")
        if os.path.exists(arq): imgs[f] = Image.open(arq).convert("RGB")
    if not imgs: log("   fotos não encontradas em " + FOTOS); return None
    iw, ih = next(iter(imgs.values())).size
    log("   fotos %dx%d (≤ 2560x1440: %s)" % (iw, ih, "OK" if iw <= 2560 and ih <= 1440 else "MAIOR"))
    cam0 = C[fotos[0]]
    P = lambda p: proj(p, cam0, iw, ih)
    # marcas fixas do pouso (verde)
    pa_t, pa_p = P(chao(R[a][ka])), P(chao(R[a][kp]))
    ft = fonte(max(16, ih // 32)); fp = fonte(max(13, ih // 42))

    def desenha(f, im):
        i = idx_foto[f]; r = R[i]; cam = C.get(f, cam0)
        Pc = lambda p: proj(p, cam, iw, ih)
        dr = ImageDraw.Draw(im)
        no_chao = a <= i <= b
        if i >= a and pa_t and pa_p:
            # verde: onde pisou (linha vertical de referência + pegada)
            dr.line([(pa_t[0], pa_t[1] + 25), (pa_t[0], pa_t[1] - ih * 0.18)], fill=(0, 230, 70), width=3)
            dr.line([pa_t, pa_p], fill=(0, 230, 70), width=7)
            dr.text((pa_t[0] + 6, pa_t[1] - ih * 0.18), "onde pisou", fill=(0, 230, 70), font=fp, stroke_width=2, stroke_fill=(0, 0, 0))
        ct, cp = Pc(chao(r[ka])), Pc(chao(r[kp]))
        if ct and cp:
            dr.line([ct, cp], fill=(255, 40, 40), width=5)
            for q in (ct, cp): dr.ellipse([q[0] - 6, q[1] - 6, q[0] + 6, q[1] + 6], outline=(255, 40, 40), width=3)
        tor = Pc(r[ka])
        if tor: dr.ellipse([tor[0] - 22, tor[1] - 22, tor[0] + 22, tor[1] + 22], outline=(255, 220, 0), width=3)
        if i >= a:
            ii = min(i, b); mi, ma_ = meio(R[ii], lado), meio(R[a], lado)
            cm = ((mi[0] - ma_[0]) * d[0] + (mi[1] - ma_[1]) * d[1]) * 100
            est = ("NO CHÃO — andou %+.0f cm desde que pisou" % cm) if no_chao else ("já saiu do chão (no apoio andou %+.0f cm)" % cm)
        else:
            est = "no ar (ainda vai pisar)"
        return est

    # ---------------- GIF da janela inteira (recorte nas pernas)
    xs, ys = [], []
    for f in fotos:
        r = R[idx_foto[f]]
        for k in ("te", "pe", "td", "pd"):
            q = P(chao(r[k]));
            if q: xs.append(q[0]); ys.append(q[1])
    x0 = max(0, int(min(xs) - 220)); x1 = min(iw, int(max(xs) + 220))
    y1 = min(ih, int(max(ys) + 90)); y0 = max(0, int(min(ys) - ih * 0.45))
    esc = min(2.0, 1000.0 / max(1, x1 - x0))
    quadros = []
    for n_, f in enumerate(fotos):
        if f not in imgs: continue
        im = imgs[f].copy(); est = desenha(f, im)
        cr = im.crop((x0, y0, x1, y1)).resize((int((x1 - x0) * esc), int((y1 - y0) * esc)), Image.LANCZOS)
        dr = ImageDraw.Draw(cr)
        t = R[idx_foto[f]]["t"]
        dr.rectangle([0, 0, cr.width, 58], fill=(0, 0, 0))
        dr.text((10, 4), br("%s %.1f m/s · câmera do jogo parada · quadro %d/%d · t=%.3f s (câmera lenta %dx)" %
                (nome.upper(), VEL[nome], n_ + 1, len(fotos), t, 3 if nome == "andar" else 7)), fill=(255, 255, 255), font=fp)
        dr.text((10, 30), br("pé %s: %s" % (nomelado, est)), fill=(255, 230, 80), font=fp)
        quadros.append(cr)
    gif = os.path.join(SAIDA_DIR, "t17_%s_pe.gif" % nome)
    dur = 100 if nome == "andar" else 120          # 30 fotos/s mostradas a 10/s = 3x mais lento; 60/s a 8,3/s = 7x
    pal = [q.convert("P", palette=Image.ADAPTIVE, colors=255) for q in quadros]
    pal[0].save(gif, save_all=True, append_images=pal[1:], duration=dur, loop=0, optimize=False, disposal=1)
    log("   GIF: %s (%d quadros)" % (gif, len(pal)))

    # ---------------- montagem lado a lado do apoio (até 10 quadros)
    noap = [f for f in fotos if a <= idx_foto[f] <= b and f in imgs]
    if len(noap) > 10: noap = [noap[round(k * (len(noap) - 1) / 9)] for k in range(10)]
    # recorte: do pouso até onde o pé foi, com folga
    pts = [P(chao(R[idx_foto[f]][k])) for f in noap for k in (ka, kp)] + [pa_t, pa_p]
    pts = [q for q in pts if q]
    mx0 = max(0, int(min(q[0] for q in pts) - 120)); mx1 = min(iw, int(max(q[0] for q in pts) + 120))
    my1 = min(ih, int(max(q[1] for q in pts) + 60)); my0 = max(0, int(my1 - max(200, (mx1 - mx0) * 0.75)))
    TW = 360; s2 = TW / max(1, mx1 - mx0); TH = int((my1 - my0) * s2)
    cols = 5; rows = max(1, math.ceil(len(noap) / cols)); top = 92
    mont = Image.new("RGB", (cols * (TW + 8) + 8, top + rows * (TH + 40) + 8), (24, 24, 28))
    dm = ImageDraw.Draw(mont)
    dm.text((10, 6), br("%s %.1f m/s — pé %s no chão por %.2f s: ESCORREGOU %s (%.2f m/s); pé certo = 0 cm" % (nome.upper(), VEL[nome], nomelado, T, sentido(desl * 100), abs(desl) / max(T, 1e-3))),
            fill=(255, 255, 255), font=ft)
    dm.text((10, 6 + ft.size + 8), "verde = onde o pé pisou (fixo no chão)   vermelho = onde o pé está   pé certo = vermelho parado em cima do verde",
            fill=(200, 200, 200), font=fp)
    for k, f in enumerate(noap):
        im = imgs[f].copy(); desenha(f, im)
        cr = im.crop((mx0, my0, mx1, my1)).resize((TW, TH), Image.LANCZOS)
        X = 8 + (k % cols) * (TW + 8); Y = top + (k // cols) * (TH + 40)
        mont.paste(cr, (X, Y))
        i = idx_foto[f]; mi, ma_ = meio(R[i], lado), meio(R[a], lado)
        cm = ((mi[0] - ma_[0]) * d[0] + (mi[1] - ma_[1]) * d[1]) * 100
        dm.text((X + 4, Y + TH + 6), br("%d/%d · %+.3f s · pé andou %+.0f cm" % (k + 1, len(noap), R[i]["t"] - R[a]["t"], cm)), fill=(255, 230, 80), font=fp)
    png = os.path.join(SAIDA_DIR, "t17_%s_apoio.png" % nome)
    mont.save(png); log("   montagem: %s (%d quadros do apoio)" % (png, len(noap)))
    return mont

m = [processa(n) for n in ("andar", "correr")]
m = [x for x in m if x is not None]
if m:
    W = max(x.width for x in m); H = sum(x.height for x in m) + 10 * (len(m) - 1)
    comp = Image.new("RGB", (W, H), (10, 10, 12)); y = 0
    for x in m: comp.paste(x, (0, y)); y += x.height + 10
    arq = os.path.join(SAIDA_DIR, "t17_comparacao.png"); comp.save(arq); log("comparação: " + arq)
open(os.path.join(SAIDA_DIR, "monta_resumo.txt"), "w", encoding="utf-8").write("\n".join(SAIDA) + "\n")
