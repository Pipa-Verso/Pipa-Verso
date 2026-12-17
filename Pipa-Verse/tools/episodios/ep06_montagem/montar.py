# -*- coding: utf-8 -*-
"""Montagem da chamada do ep. 6 (Pipaverso) — 03/12/2026.

Monta as duas versões (CORTA e APARA) a partir dos clipes aprovados pelo revisor de cenas, no formato do vídeo do ep. 5
(roteiro: design/episodios/ep06_chamada_digo_flow.md, seção "Formato da edição"):
  1. ffmpeg junta os cortes secos (1080x1920, 24 fps) e o áudio (falas originais + rajadas + falha + "PARTIU!" colado na Cena 6);
  2. este script compõe quadro a quadro as camadas: legendas karaokê, tag "DIAS ANTES", "VIDAS: 1", falha "NOVO JOGO",
     logo + site, pergunta + botões BORA/PARTIU com seta e toques, rajada, cartela final.

Uso:  python montar.py CORTA|APARA [--saida pasta] [--vozjogo] [--novas]
      --vozjogo: voz do Digo do jogo, saída com sufixo _vozjogo
      --novas:   falas do Eduardo (04/12): gancho, abertura APARA e cenas 2–6 de Ep06_Chamada_Digo_fitas/ (fala da
                 Cena 4 de falas_eduardo/scene-06), legendas nos tempos de tempos_falas.json (transcreve sozinho o que faltar); saída com sufixo _novas. Sem a flag, a versão antiga.
Os tempos das palavras vêm do faster_whisper (scratchpad/montagem/trans.txt) e do início real da voz medido por RMS.
"""
import os, sys, subprocess, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import imageio_ffmpeg

FF = imageio_ffmpeg.get_ffmpeg_exe()
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = "C:/Users/Usuário/flow-mcp-out/"
FONTES = os.path.join(RAIZ, "design", "identidade-visual", "fontes")
W, H, FPS = 1080, 1920, 24
AMARELO, AZUL, BRANCO = (255, 210, 31), (63, 169, 245), (255, 255, 255)
VERMELHO_BTN, AZUL_BTN = (229, 57, 53), (30, 136, 229)

# ---------------------------------------------------------------- clipes (arquivo, início, duração) na ordem da linha do tempo
ABERTURA = {
    "CORTA": (OUT + "Ep06_Chamada_Digo_C1d/scene-01.mp4", 0.30),
    "APARA": (OUT + "Ep06_Chamada_Digo_refeitas/scene-02.mp4", 0.15),
}
CENA5 = OUT + "Ep06_Chamada_Digo_cena5h/cena5j.mp4"   # 5g (0–5,458 s) + 5d (5,833 s em diante): emenda aprovada pelo revisor
D5 = 7.6667
T6 = 34.0 + D5                              # início da Cena 6 na linha do tempo
PARTIU_SRC = (OUT + "Ep06_Chamada_Digo_cena5g/scene-01.mp4", 6.24, 0.78)          # "PARTIU!" da Cena 5 colado na Cena 6 (o clipe da Cena 6 não tem a palavra)
PARTIU_EM = T6 + 3.55                       # já correndo (salto em ≈T6+5,0)
RAJADAS = [10.0, T6 + 5.0]

# ---------------------------------------------------------------- --vozjogo: voz do Digo do jogo (04/12/2026)
# Mesmos clipes e mesmos cortes; só o ÁUDIO dos clipes em que o Digo fala vem de Ep06_voz_digo_jogo/ — fundo original
# (Demucs) + voz convertida para o timbre das 24 falas gravadas do jogo (Seed-VC f0 44 kHz, mesma duração e mesmo tempo).
# Matheus (gancho e abertura CORTA) fica com a voz original.
VOZ_JOGO_DIR = OUT + "Ep06_voz_digo_jogo/"
VOZ_JOGO = {
    OUT + "Ep06_Chamada_Digo_refeitas/scene-02.mp4": "a1_apara",
    OUT + "Ep06_Chamada_Digo_cena2b/scene-01.mp4": "c2b",
    OUT + "Ep06_Chamada_Digo_cena2c/scene-03.mp4": "c2c",
    OUT + "Ep06_Chamada_Digo_cena3c/scene-01.mp4": "c3c",
    OUT + "Ep06_Chamada_Digo_cena4/cena4g.mp4": "c4f",
    CENA5: "c5j",
    OUT + "Ep06_Chamada_Digo_cena6/scene-01.mp4": "c6",
    PARTIU_SRC[0]: "c5g_partiu",
}
USAR_VOZ_JOGO = "--vozjogo" in sys.argv


def audio_de(arq):
    """Arquivo de onde sai o áudio do clipe: o próprio clipe, ou a faixa com a voz do jogo (--vozjogo)."""
    if USAR_VOZ_JOGO and arq in VOZ_JOGO:
        return VOZ_JOGO_DIR + VOZ_JOGO[arq] + "_vozjogo.wav"
    return arq


# ---------------------------------------------------------------- --novas: falas do Eduardo, cenas 2 a 6 novas (04/12/2026)
# Gancho + abertura + "NOVO JOGO" com os mesmos cortes; Cenas 2–6 = 5 clipes de 8 s (mapa abaixo, pasta fitas).
# Legendas = as do roteiro (grupos e palavra-chave), nos tempos das palavras transcritas (tempos_falas.py -> tempos_falas.json).
# Botões BORA/PARTIU entram junto da cartela, no fim da Cena 6, depois da última legenda (roteiro, Cena 6).
USAR_NOVAS = "--novas" in sys.argv
# 04/12/2026 (tarde): clipes refeitos em Ep06_Chamada_Digo_fitas/ (pipa quadrada com rabiola de fitas). Todos os clipes da
# pasta falas_eduardo estão PROIBIDOS, exceto o ÁUDIO da fala da Cena 4 (falas_eduardo/scene-06).
#   Gancho = fitas/scene-06 (0–3 s) · Abertura APARA = fitas/scene-07 (abertura CORTA = C1d, igual)
#   Cena 2 = fitas/scene-01 · Cena 3 = fitas/scene-02 · Cena 4 = imagem fitas/scene-05 (sem fala) + fala falas_eduardo/scene-06
#   Cena 5 = fitas/scene-03 · Cena 6 = fitas/scene-04
# Depois refeitos sem losango no céu: Cena 3 = fitas3/scene-01 · Cena 5 = fitas3/scene-02 · Cena 6 = fitas3/scene-03 ·
#   abertura APARA = fitas3/scene-04 · Cena 2 = fitas3/scene-05 · Cena 4 (imagem) = fitas3/scene-06 · gancho = fitas3/scene-07.
# MAPA FINAL (substitui os anteriores): Cena 2 = fitas4/scene-04 · Cena 3 = fitas4/scene-01 · Cena 4 (imagem) = fitas4/scene-05
#   + fala falas_eduardo/scene-06 · Cena 5 = fitas4/scene-06 · Cena 6 = fitas4/scene-02 · abertura APARA = fitas4/scene-03 ·
#   gancho = fitas3/scene-07 (reserva: fitas/scene-06).
# MAPA ATUAL (substitui todos): Cena 2 = fitas5/scene-06 · Cena 3 = fitas5/scene-01 · Cena 4 (imagem) = fitas5/scene-04 + fala
#   falas_eduardo/scene-06 · Cena 5 = fitas5/scene-05 · Cena 6 = fitas5/scene-02 · abertura APARA = fitas5/scene-03 ·
#   gancho = fitas3/scene-07 (APROVADO).
NOVAS_DIR = OUT + "Ep06_Chamada_Digo_fitas/"
NOVAS_DIR2 = OUT + "Ep06_Chamada_Digo_fitas3/"   # refeitos sem losango no céu (fitas/scene-02 REPROVADA; fitas2 cancelada)
NOVAS_DIR4 = OUT + "Ep06_Chamada_Digo_fitas4/"
NOVAS_DIR5 = OUT + "Ep06_Chamada_Digo_fitas5/"   # MAPA ATUAL (04/12): cenas 2–6 e abertura APARA
FALA_C4 = OUT + "Ep06_Chamada_Digo_falas_eduardo/scene-06.mp4"
NOVAS_DIR6 = OUT + "Ep06_Chamada_Digo_fitas6/"   # Cena 3 e 5 refeitas (pipa reta na mão); usa se existir
NOVAS_DIR7 = OUT + "Ep06_Chamada_Digo_fitas7/"   # refeitas em paralelo 04/12 12h10
NOVAS_DIR8 = OUT + "Ep06_Chamada_Digo_fitas8/"   # Cena 6 e Cena 4, 12h22
import os as _os
CLIP_C3 = NOVAS_DIR7 + "scene-02.mp4"   # fitas6/scene-01 REPROVADA (céu)
CLIP_C2 = NOVAS_DIR7 + "scene-03.mp4"   # fitas6/scene-03 REPROVADA (voo/losangos)
CLIP_C4 = NOVAS_DIR8 + "scene-02.mp4"   # fitas7/scene-04 REPROVADA (grafite com letras)
CLIP_C6 = NOVAS_DIR8 + "scene-01.mp4"   # fitas7/scene-01 REPROVADA (pipa do céu em losango)
CLIP_C5 = NOVAS_DIR6 + "scene-02.mp4"   # APROVADA (revisores D e E)
N_GANCHO = NOVAS_DIR2 + "scene-07.mp4"   # APROVADO
N_ABERTURA = {"CORTA": ABERTURA["CORTA"], "APARA": (NOVAS_DIR5 + "scene-03.mp4", 0.15)}
N_FALA_APARA = "Tá no ar o Programa de Auditório da Laje! E sábado… tem campeonato de pipa no campinho!"
NOVAS_VOZ = {  # clipe -> faixa da voz do jogo (mesma duração do clipe)
    CLIP_C2: VOZ_JOGO_DIR + "f_cena2_vozjogo.wav",
    CLIP_C3: VOZ_JOGO_DIR + "f_cena3_vozjogo.wav",
    CLIP_C5: VOZ_JOGO_DIR + "f_cena5_vozjogo.wav",
    CLIP_C6: VOZ_JOGO_DIR + "f_cena6_vozjogo.wav",
    FALA_C4: VOZ_JOGO_DIR + "n_scene06_vozjogo.wav",
    NOVAS_DIR5 + "scene-03.mp4": VOZ_JOGO_DIR + "f_apara_vozjogo.wav",
}
# falas do Eduardo, palavra por palavra (roteiro). "fala" = o que se ouve; "grupos" = legenda (a risada fica sem legenda).
NOVAS_CENAS = [  # (cena, clipe da imagem, clipe da fala, início na linha do tempo, fala, grupos da legenda)
    (2, CLIP_C2, CLIP_C2, 10.0,
     "E aí, família! Eu falei que vinha novidade, hein, cagonete?",
     ["E AÍ, *FAMÍLIA*!", "EU *FALEI*", "QUE VINHA *NOVIDADE*,", "HEIN, *CAGONETE*?"]),
    (3, CLIP_C3, CLIP_C3, 18.0,
     "E aí, cês tão curtindo esses videozinhos? Já imaginou toda essa história dentro de um jogo?",
     ["E *AÍ*,", "CÊS TÃO *CURTINDO*", "ESSES *VIDEOZINHOS*?", "JÁ *IMAGINOU*", "TODA ESSA *HISTÓRIA*", "DENTRO DE UM *JOGO*?"]),
    (4, CLIP_C4, FALA_C4, 26.0,
     "Você entra em mundo aberto, o Pipa Verso, e tirar uma resenha nesse pique com seus amigos?",
     ["VOCÊ *ENTRA*", "EM MUNDO *ABERTO*,", "O *PIPA VERSO*,", "E TIRAR UMA *RESENHA*", "NESSE *PIQUE*", "COM SEUS *AMIGOS*?"]),
    (5, CLIP_C5, CLIP_C5, 34.0,
     "Hahahaha, que isso, hein, cagonetiii! Cê é loco, seria da hora, né, família?",
     [None, "QUE *ISSO*,", "HEIN, *CAGONETIII*!", "CÊ É *LOCO*,", "SERIA DA *HORA*,", "NÉ, *FAMÍLIA*?"]),
    (6, CLIP_C6, CLIP_C6, 42.0,
     "O que vocês acham da ideia da gente criar essa história juntos dentro do Pipa Verso?",
     ["O QUE VOCÊS *ACHAM*", "DA *IDEIA*", "DA GENTE *CRIAR*", "ESSA *HISTÓRIA*", "*JUNTOS*", "DENTRO DO *PIPA VERSO*?"]),
]
N_DUR = 8.0                           # cada clipe novo usa os 8 s inteiros
N_T6 = 42.0
N_FIM = N_T6 + N_DUR                  # 50 s
N_C4_VOZ_EM = 0.30                    # a fala da Cena 4 começa 0,3 s depois do corte ("a voz entra no primeiro quadro")
N_C4_AMBIENTE_DB = -14.0              # som ambiente do scene-01 baixo, por baixo da fala
N_SALTO6 = 5.8                        # salto do Digo na Cena 6 (rajada) — conferido nos quadros do scene-05
N_CARTELA_MIN = 6.0                   # cartela + botões não antes de T6+6,0 (0:48) nem antes de a legenda sair


def audio_novas(arq):
    """Áudio da fala de um clipe novo: o próprio clipe, ou a faixa com a voz do jogo (--vozjogo)."""
    return NOVAS_VOZ[arq] if (USAR_VOZ_JOGO and arq in NOVAS_VOZ) else arq


def faltando_novas():
    """Arquivos que a montagem --novas ainda não tem (clipes e, com --vozjogo, as faixas da voz do jogo)."""
    req = [N_GANCHO, N_ABERTURA["APARA"][0], FALA_C4] + [img for _, img, _, _, _, _ in NOVAS_CENAS]
    if USAR_VOZ_JOGO:
        req += list(NOVAS_VOZ.values())
    return [f for f in req if not os.path.exists(f)]


def pares_para_transcrever():
    """(arquivo de áudio, fala) de todas as falas novas — o clipe e a faixa da voz do jogo."""
    out = []
    for cena, _, fala_arq, _, fala, _ in NOVAS_CENAS:
        out.append((fala_arq, fala))
        if fala_arq in NOVAS_VOZ:
            out.append((NOVAS_VOZ[fala_arq], fala))
    ap = N_ABERTURA["APARA"][0]
    out.append((ap, N_FALA_APARA))
    out.append((NOVAS_VOZ[ap], N_FALA_APARA))
    return out


def _norm(txt):
    import unicodedata
    t = unicodedata.normalize("NFD", txt.lower())
    return "".join(c for c in t if c.isalnum() and not unicodedata.combining(c))


def tempos_grupos(fala, grupos, palavras):
    """Casa as palavras do roteiro com as transcritas (por letras, tolera palavra emendada/partida pelo whisper) e devolve
    [(grupo, início, fim)] e a lista de palavras do roteiro sem par na transcrição (para a conferência)."""
    from difflib import SequenceMatcher
    rot_pal = fala.replace(",", " ").replace("!", " ").replace("?", " ").replace(".", " ").split()
    rc, rw = [], []
    for i, p in enumerate(rot_pal):
        for c in _norm(p):
            rc.append(c); rw.append(i)
    tc, ts, te = [], [], []
    for p, a, b in palavras:
        n = _norm(p)
        for k, c in enumerate(n):
            tc.append(c); ts.append(a + (b - a) * k / len(n)); te.append(a + (b - a) * (k + 1) / len(n))
    mapa = {}
    for blk in SequenceMatcher(None, "".join(rc), "".join(tc), autojunk=False).get_matching_blocks():
        for k in range(blk.size):
            mapa[blk.a + k] = blk.b + k

    def t_letra(i, fim):
        if i in mapa:
            return (te if fim else ts)[mapa[i]]
        ant = max((j for j in mapa if j < i), default=None)
        dep = min((j for j in mapa if j > i), default=None)
        if ant is None and dep is None:
            return 0.0
        if ant is None:
            return ts[mapa[dep]]
        if dep is None:
            return te[mapa[ant]]
        ta, td = te[mapa[ant]], ts[mapa[dep]]
        return ta + (td - ta) * (i - ant) / (dep - ant)

    w_ini, w_fim, sem_par = {}, {}, []
    for i in range(len(rot_pal)):
        idx = [k for k, w in enumerate(rw) if w == i]
        w_ini[i], w_fim[i] = t_letra(idx[0], False), t_letra(idx[-1], True)
        if sum(1 for k in idx if k in mapa) < max(1, len(idx) // 2):
            sem_par.append(rot_pal[i])
    out, k = [], 0
    for g in grupos:
        if g is None:   # risada: avança as palavras dela sem legenda
            k += len(NOVAS_RISADA_PAL)
            continue
        n = len(g.replace("*", "").replace(",", " ").replace("!", " ").replace("?", " ").split())
        out.append((g, round(w_ini[k], 3), round(w_fim[k + n - 1], 3)))
        k += n
    assert k == len(rot_pal), f"grupos ({k} palavras) não batem com a fala ({len(rot_pal)})"
    return out, sem_par, [(rot_pal[i], round(w_ini[i], 3), round(w_fim[i], 3)) for i in range(len(rot_pal))]


NOVAS_RISADA_PAL = ["Hahahaha"]   # palavras faladas que não viram legenda (grupo None)

# ---------------------------------------------------------------- legendas: (texto com *palavra-chave*, início, fim) em tempo do CLIPE
HOOK = [("SE EU *GANHASSE*,", 0.10, 1.00), ("ELE *PERDIA*", 1.00, 2.00), ("MAIS QUE A *TAÇA*.", 2.00, 2.95)]
LEG_ABERTURA = {
    "CORTA": [("…SÁBADO, ÀS *CINCO*,", 0.68, 1.82), ("O CARA DA *FITA*", 2.20, 2.90), ("VAI TE *CHAMAR*.", 2.90, 3.62),
              ("SE TU *FOR*,", 4.16, 4.72), ("TUA *VIDA*", 5.04, 5.50), ("ACABA AOS *DEZENOVE*.", 5.50, 6.64)],
    "APARA": [("TÁ NO *AR*", 0.27, 0.80), ("O *PROGRAMA*", 0.80, 1.48), ("DE *AUDITÓRIO*", 1.48, 2.14), ("DA *LAJE*!", 2.14, 2.82),
              ("E *SÁBADO*…", 3.22, 4.04), ("TEM *CAMPEONATO*", 4.04, 5.14), ("DE *PIPA*", 5.14, 5.68), ("NO *CAMPINHO*!", 5.68, 6.36)],
}
C2B = [("CALMA, *CAGONETE*!", 0.90, 1.94), ("O *CAMPEONATO*", 2.18, 2.72), ("É O *PRÓXIMO*…", 2.72, 3.62), ("ANTES, *NOVIDADE*!", 3.62, 4.62)]
C3 = [("CÊS TÃO *CURTINDO*", 1.05, 1.80), ("OS *VIDEOZINHOS*?", 1.80, 2.52), ("ENTÃO *SEGURA*:", 2.96, 3.78), ("ESSA *VILA*", 4.22, 4.88),
      ("VIROU *JOGO*.", 4.88, 5.68), ("*PIPA VERSO*!", 6.18, 7.54)]
C4 = [("CÊ *ENTRA*", 0.40, 0.74), ("NUM MUNDO *ABERTO*", 0.74, 1.82), ("E TIRA *RESENHA*", 1.82, 3.04), ("COM A *TURMA*", 3.04, 3.66),
      ("DA *VILA*.", 3.66, 4.28), ("QUE *ISSO*,", 5.70, 6.45), ("HEIN, *CAGONETIII*!", 6.48, 7.80)]
C5 = [("SERIA DA *HORA*,", 0.25, 1.16), ("NÉ, *FAMÍLIA*?", 1.26, 1.80), ("*BORA* CRIAR", 2.26, 2.74), ("ESSA *HISTÓRIA*", 2.74, 3.38),
      ("*JUNTO*", 3.38, 3.74), ("NO *PIPA VERSO*?", 3.74, 4.78), ("COMENTA *BORA*…", 5.10, 6.20), ("OU *PARTIU*!", 6.20, 7.39)]
C6 = [("E MARCA O *PARÇA*", 1.35, 2.22), ("QUE VAI *CORTAR*", 2.22, 2.78), ("*CONTIGO*!", 2.78, 3.40), ("*PARTIU*!", 3.55, 4.30)]


def fonte(nome, tam, peso=None):
    f = ImageFont.truetype(os.path.join(FONTES, nome), tam)
    if peso is not None:
        f.set_variation_by_axes([peso])
    return f


F_LEG = fonte("Nunito-wght.ttf", 82, 950)
F_TAG = fonte("LilitaOne-Regular.ttf", 96)
F_TAGP = fonte("Nunito-wght.ttf", 34, 800)
F_BTN = fonte("LilitaOne-Regular.ttf", 92)
F_BTNP = fonte("Nunito-wght.ttf", 28, 800)
F_PERG = fonte("Nunito-wght.ttf", 62, 900)
F_CART = fonte("LilitaOne-Regular.ttf", 150)
F_PEQ = fonte("Nunito-wght.ttf", 40, 850)
F_SITE = fonte("Nunito-wght.ttf", 50, 900)
F_GLITCH = fonte("LilitaOne-Regular.ttf", 190)
F_VIDAS = fonte("LilitaOne-Regular.ttf", 64)


# ---------------------------------------------------------------- camadas (imagem RGBA + posição)
class Camada:
    def __init__(self, img, x, y):
        self.img, self.x, self.y = img, int(x), int(y)
        a = np.asarray(img, dtype=np.float32)
        self.rgb, self.a = a[..., :3], a[..., 3:4] / 255.0


def recorta(img):
    bb = img.getbbox()
    return (img.crop(bb), bb[0], bb[1]) if bb else (img, 0, 0)


def legenda(txt, cor_chave):
    """Legenda karaokê: caixa alta, branca com contorno preto e sombra; a palavra entre *…* vem na cor da chave."""
    partes, chave = [], False
    for p in txt.split("*"):
        if p:
            partes.append((p, cor_chave if chave else BRANCO))
        chave = not chave
    larg = sum(F_LEG.getlength(p) for p, _ in partes)
    esc = min(1.0, 960 / larg)
    f = F_LEG if esc >= 1.0 else fonte("Nunito-wght.ttf", int(82 * esc), 950)
    larg = sum(f.getlength(p) for p, _ in partes)
    img = Image.new("RGBA", (W, 260), (0, 0, 0, 0))
    sombra = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ds, d = ImageDraw.Draw(sombra), ImageDraw.Draw(img)
    x = (W - larg) / 2
    for p, cor in partes:
        ds.text((x + 4, 86), p, font=f, fill=(0, 0, 0, 170), stroke_width=9, stroke_fill=(0, 0, 0, 170))
        d.text((x, 80), p, font=f, fill=cor, stroke_width=8, stroke_fill=(0, 0, 0))
        x += f.getlength(p)
    sombra = sombra.filter(ImageFilter.GaussianBlur(5))
    out = Image.alpha_composite(sombra, img)
    c, bx, by = recorta(out)
    return c, (W - c.width) // 2, int(H * 2 / 3) - c.height // 2


def caixa_arredondada(w, h, r, cor):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(img).rounded_rectangle((0, 0, w - 1, h - 1), r, fill=cor)
    return img


def texto_estreito(txt, f, cor, fator=0.80, contorno=0):
    l = int(f.getlength(txt)) + 20
    img = Image.new("RGBA", (l, int(f.size * 1.4)), (0, 0, 0, 0))
    ImageDraw.Draw(img).text((10, 0), txt, font=f, fill=cor, stroke_width=contorno, stroke_fill=(0, 0, 0))
    img = img.crop(img.getbbox())
    return img.resize((max(1, int(img.width * fator)), img.height), Image.LANCZOS)


def tag(titulo, linha):
    """Tag no estilo do ep. 5 (CORREIO ELEGANTE): caixa escura arredondada, título estreito amarelo, linha pequena branca."""
    t = texto_estreito(titulo, F_TAG, AMARELO)
    lp = Image.new("RGBA", (int(F_TAGP.getlength(linha)) + 10, 50), (0, 0, 0, 0))
    ImageDraw.Draw(lp).text((5, 0), linha, font=F_TAGP, fill=BRANCO)
    lp = lp.crop(lp.getbbox())
    w = max(t.width, lp.width) + 70
    h = t.height + lp.height + 58
    img = caixa_arredondada(w, h, 26, (20, 18, 24, 205))
    img.alpha_composite(t, ((w - t.width) // 2, 24))
    img.alpha_composite(lp, ((w - lp.width) // 2, 24 + t.height + 12))
    return img, (W - w) // 2, 150


def vidas():
    t = texto_estreito("VIDAS: 1", F_VIDAS, BRANCO, 0.9)
    w, h = t.width + 120, t.height + 34
    img = caixa_arredondada(w, h, 22, (20, 18, 24, 200))
    # coração vermelho
    hc = Image.new("RGBA", (64, 60), (0, 0, 0, 0)); dh = ImageDraw.Draw(hc)
    dh.ellipse((2, 2, 32, 32), fill=(235, 52, 64)); dh.ellipse((30, 2, 60, 32), fill=(235, 52, 64))
    dh.polygon([(4, 22), (58, 22), (31, 56)], fill=(235, 52, 64))
    img.alpha_composite(hc.resize((46, 43)), (22, (h - 43) // 2))
    img.alpha_composite(t, (84, (h - t.height) // 2))
    return img, 1080 - w - 24, 800


def botao(nome, sub, cor, w=420, h=168):
    img = Image.new("RGBA", (w + 16, h + 16), (0, 0, 0, 0))
    sh = caixa_arredondada(w, h, 30, (0, 0, 0, 120)).filter(ImageFilter.GaussianBlur(6))
    img.alpha_composite(sh, (8, 14))
    img.alpha_composite(caixa_arredondada(w, h, 30, cor + (255,)), (4, 4))
    t = texto_estreito(nome, F_BTN, BRANCO, 0.86)
    img.alpha_composite(t, (4 + (w - t.width) // 2, 4 + 26))
    sp = Image.new("RGBA", (int(F_BTNP.getlength(sub)) + 10, 44), (0, 0, 0, 0))
    ImageDraw.Draw(sp).text((5, 0), sub, font=F_BTNP, fill=BRANCO)
    sp = sp.crop(sp.getbbox())
    img.alpha_composite(sp, (4 + (w - sp.width) // 2, 4 + h - sp.height - 22))
    return img


def par_botoes(y):
    b1, b2 = botao("BORA", "eu tô dentro", VERMELHO_BTN), botao("PARTIU", "eu também tô, ué", AZUL_BTN)
    gap = 30
    x1 = (W - (b1.width + b2.width + gap)) // 2
    return (b1, x1, y), (b2, x1 + b1.width + gap, y)


def seta():
    img = Image.new("RGBA", (120, 170), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle((44, 0, 76, 100), fill=AMARELO + (255,)); d.polygon([(4, 92), (116, 92), (60, 166)], fill=AMARELO + (255,))
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0)); sh.paste((0, 0, 0, 140), mask=img.split()[3])
    out = Image.new("RGBA", (130, 180), (0, 0, 0, 0))
    out.alpha_composite(sh.filter(ImageFilter.GaussianBlur(4)), (6, 8)); out.alpha_composite(img, (2, 2))
    return out


def texto_centro(txt, f, cor, sombra=True, contorno=0):
    l = int(f.getlength(txt)) + 40
    img = Image.new("RGBA", (l, int(f.size * 1.6)), (0, 0, 0, 0))
    if sombra:
        s = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(s).text((22, 8), txt, font=f, fill=(0, 0, 0, 190), stroke_width=contorno, stroke_fill=(0, 0, 0, 190))
        img.alpha_composite(s.filter(ImageFilter.GaussianBlur(5)))
    ImageDraw.Draw(img).text((18, 4), txt, font=f, fill=cor, stroke_width=contorno, stroke_fill=(0, 0, 0))
    return img.crop(img.getbbox())


# ---------------------------------------------------------------- linha do tempo
def montar_eventos(versao):
    ev = []  # (inicio, fim, tipo, dados)
    cor_hook = AMARELO

    def add_leg(lista, off, cor, ate=None):   # ate: tempo do VÍDEO em que a última legenda do bloco tem que ter saído
        for i, (t, a, b) in enumerate(lista):
            fim = b + 0.30
            if i + 1 < len(lista) and lista[i + 1][1] - b < 0.6:
                fim = lista[i + 1][1]
            if ate is not None:
                fim = min(fim, ate - off)
            ev.append((off + a, off + fim, "leg", Camada(*legenda(t, cor))))

    add_leg(HOOK, 0.0, cor_hook, ate=3.0)   # sai seco no corte
    arq, ini = ABERTURA[versao]
    add_leg([(t, a, b) for t, a, b in LEG_ABERTURA[versao]], 3.0 - ini, AZUL, ate=9.45)   # antes do "NOVO JOGO"
    add_leg(C2B, 10.0 + 3.125 - 0.167, AMARELO)
    add_leg(C3, 18.0, AMARELO)
    add_leg(C4, 26.0, AMARELO, ate=26.0 + 7.70)   # fala acaba em 7,34
    add_leg(C5, 34.0, AMARELO, ate=34.0 + 7.45)   # antes dos botões (34+7,47)
    add_leg(C6, T6, AMARELO)
    ev.append((3.0, 5.0, "tag", Camada(*tag("DIAS ANTES", f"o voto de vocês: {versao}"))))
    ev.append((0.0, 3.0, "vidas", Camada(*vidas())))
    return ev


def degrade_topo(alt=620, a_max=0.62):
    g = np.zeros((alt, W, 1), np.float32)
    g[:, :, 0] = (np.linspace(a_max, 0, alt) ** 1.0)[:, None]
    return g


def mistura(fr, cam, alpha=1.0, escala=1.0, dx=0, dy=0):
    rgb, a = cam.rgb, cam.a
    x, y = cam.x + dx, cam.y + dy
    if escala != 1.0:
        im = cam.img.resize((max(1, int(cam.img.width * escala)), max(1, int(cam.img.height * escala))), Image.LANCZOS)
        arr = np.asarray(im, np.float32); rgb, a = arr[..., :3], arr[..., 3:4] / 255.0
        x += (cam.img.width - im.width) // 2; y += (cam.img.height - im.height) // 2
    h, w = rgb.shape[:2]
    x0, y0, x1, y1 = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if x0 >= x1 or y0 >= y1:
        return
    sub = fr[y0:y1, x0:x1]
    aa = a[y0 - y:y1 - y, x0 - x:x1 - x] * alpha
    sub[:] = sub * (1 - aa) + rgb[y0 - y:y1 - y, x0 - x:x1 - x] * aa


def pop(t, ini, dur=0.12):
    k = min(1.0, max(0.0, (t - ini) / dur))
    return 1.0 + 0.14 * (1 - k) ** 2, min(1.0, k * 2.5)


def glitch(fr, k, rng):
    """Falha de tela 9,5–10 s: canais deslocados, faixas horizontais e 'NOVO JOGO'."""
    out = fr.copy()
    s = int(8 + 30 * k)
    out[..., 0] = np.roll(fr[..., 0], s, axis=1)
    out[..., 2] = np.roll(fr[..., 2], -s, axis=1)
    for _ in range(int(6 + 10 * k)):
        y = rng.integers(0, H - 80); hh = rng.integers(10, 80); dx = rng.integers(-90, 90)
        out[y:y + hh] = np.roll(out[y:y + hh], dx, axis=1)
    out[::4] *= 0.78
    return out


def principal(versao, saida):
    os.makedirs(saida, exist_ok=True)
    SUF = "_vozjogo" if USAR_VOZ_JOGO else ""
    if USAR_NOVAS:
        SUF = "_novas" + SUF
        falta = faltando_novas()
        if falta:
            sys.exit("--novas: ainda faltam " + ", ".join(os.path.basename(f) for f in falta))
        dados = dados_novas()
    base = os.path.join(saida, f"_base_{versao}{SUF}.mp4")
    if USAR_NOVAS:
        construir_base_novas(versao, base, dados)
        ev = montar_eventos_novas(versao, dados)
        rajadas = [10.0, N_T6 + N_SALTO6]
        T_CART = dados["t_cartela"]
    else:
        construir_base(versao, base)
        ev = montar_eventos(versao)
        rajadas = RAJADAS
        T_CART = T6 + 6.0
    grad = degrade_topo()
    perg = [Camada(texto_centro("Bora criar essa", F_PERG, BRANCO), 0, 0), Camada(texto_centro("história junto?", F_PERG, BRANCO), 0, 0)]
    for i, c in enumerate(perg):
        c.x, c.y = (W - c.img.width) // 2, 210 + i * 84
    (b1, x1, yb), (b2, x2, _) = par_botoes(1130)
    B1, B2 = Camada(b1, x1, yb), Camada(b2, x2, yb)
    SETA = Camada(seta(), (W - 130) // 2, 1360)
    (c1, cx1, cyb), (c2, cx2, _) = par_botoes(1010)
    CB1, CB2 = Camada(c1, cx1, cyb), Camada(c2, cx2, cyb)
    cart1 = Camada(texto_estreito("ESSA HISTÓRIA", F_CART, BRANCO, 0.82, contorno=0), 0, 640)
    cart2 = Camada(texto_estreito("DEPENDE DE VOCÊ", F_CART, AMARELO, 0.82, contorno=0), 0, 800)
    for c in (cart1, cart2):
        c.x = (W - c.img.width) // 2
    com = Camada(texto_centro("comenta aí embaixo", F_PEQ, BRANCO), 0, 1220); com.x = (W - com.img.width) // 2
    sit = Camada(texto_centro("pipa-verso.com", F_PEQ, BRANCO), 0, 1280); sit.x = (W - sit.img.width) // 2
    glt = Camada(texto_centro("NOVO JOGO", F_GLITCH, BRANCO, contorno=6), 0, 0); glt.x, glt.y = (W - glt.img.width) // 2, 820
    T_BOT0, T_BOT1 = 34.0 + 7.47, T6 + 1.25   # depois do "PARTIU" (7,39 s) até antes da fala da Cena 6 (T6+1,35)
    if USAR_NOVAS:   # roteiro novo: os botões entram junto da cartela, no fim da Cena 6
        T_BOT0 = T_BOT1 = -1.0
    SETA_C = Camada(seta(), (W - 130) // 2, 1350)
    CTOQ1, CTOQ2 = T_CART + 0.45, T_CART + 1.0
    TOQ1, TOQ2 = T_BOT0 + 0.45, T_BOT0 + 1.0
    rng = np.random.default_rng(6)

    final = os.path.join(saida, f"Pipa Verso - Ep 6 chamada ({versao}){SUF}.mp4")
    dec = subprocess.Popen([FF, "-loglevel", "error", "-i", base, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"], stdout=subprocess.PIPE)
    enc = subprocess.Popen([FF, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-",
                            "-i", base, "-map", "0:v", "-map", "1:a", "-c:v", "libx264", "-crf", "17", "-preset", "medium",
                            "-pix_fmt", "yuv420p", "-c:a", "copy", "-movflags", "+faststart", final], stdin=subprocess.PIPE)
    n = 0
    while True:
        raw = dec.stdout.read(W * H * 3)
        if len(raw) < W * H * 3:
            break
        t = n / FPS
        fr = np.frombuffer(raw, np.uint8).reshape(H, W, 3).astype(np.float32)
        # falha "NOVO JOGO"
        if 9.5 <= t < 10.0:
            k = (t - 9.5) / 0.5
            fr = glitch(fr, k, rng)
            mistura(fr, glt, 1.0, 1.0, int(rng.integers(-12, 12)), int(rng.integers(-6, 6)))
        # rajada: faixa de poeira clara varrendo o quadro (0,55 s)
        for r in rajadas:
            if r <= t < r + 0.55:
                k = (t - r) / 0.55
                cx = -400 + k * (W + 800)
                xs = np.arange(W, dtype=np.float32)
                band = np.exp(-((xs - cx) / 260.0) ** 2) * 0.38 * math.sin(math.pi * k)
                fr[:] = fr * (1 - band[None, :, None]) + np.array([255, 236, 205], np.float32) * band[None, :, None]
        # VIDAS: 1 piscando
        for a0, a1, tipo, cam in ev:
            if not (a0 <= t < a1):
                continue
            if tipo == "vidas":
                if int(t / 0.35) % 2 == 0:
                    mistura(fr, cam)
            elif tipo == "tag":
                aa = min(1.0, (t - a0) / 0.15, (a1 - t) / 0.2)
                mistura(fr, cam, aa)
            else:
                esc, aa = pop(t, a0)
                mistura(fr, cam, aa, esc)
        # pergunta + botões + seta + dois toques
        if T_BOT0 <= t < T_BOT1:
            aa = min(1.0, (t - T_BOT0) / 0.15, (T_BOT1 - t) / 0.12)
            for c in perg:
                mistura(fr, c, aa)
            e1 = 0.92 if TOQ1 <= t < TOQ1 + 0.16 else 1.0
            e2 = 0.92 if TOQ2 <= t < TOQ2 + 0.16 else 1.0
            eb, _ = pop(t, T_BOT0, 0.18)
            mistura(fr, B1, aa, eb * e1); mistura(fr, B2, aa, eb * e2)
            mistura(fr, SETA, aa, 1.0, 0, int(14 * math.sin((t - T_BOT0) * 2 * math.pi * 2.2)))
            for tt, bb in ((TOQ1, B1), (TOQ2, B2)):
                if tt <= t < tt + 0.3:
                    k = (t - tt) / 0.3
                    cxp, cyp = bb.x + bb.img.width // 2, bb.y + bb.img.height // 2
                    yy, xx = np.ogrid[cyp - 120:cyp + 120, cxp - 120:cxp + 120]
                    d = np.sqrt((yy - cyp) ** 2 + (xx - cxp) ** 2)
                    ring = np.clip(1 - np.abs(d - (30 + 90 * k)) / 9, 0, 1)[..., None] * (1 - k) * 0.9
                    sub = fr[cyp - 120:cyp + 120, cxp - 120:cxp + 120]
                    sub[:] = sub * (1 - ring) + 255 * ring
        # cartela final
        if t >= T_CART:
            a = min(1.0, (t - T_CART) / 0.3)
            fr *= (1 - 0.62 * a)
            for c in (cart1, cart2, com, sit):
                mistura(fr, c, a)
            if not USAR_NOVAS:
                mistura(fr, CB1, a); mistura(fr, CB2, a)
            else:   # botões com pop e dois toques, seta amarela pulsando para baixo (para os comentários)
                e1 = 0.92 if CTOQ1 <= t < CTOQ1 + 0.16 else 1.0
                e2 = 0.92 if CTOQ2 <= t < CTOQ2 + 0.16 else 1.0
                eb, _ = pop(t, T_CART, 0.18)
                mistura(fr, CB1, a, eb * e1); mistura(fr, CB2, a, eb * e2)
                mistura(fr, SETA_C, a, 1.0, 0, int(14 * math.sin((t - T_CART) * 2 * math.pi * 2.2)))
                for tt, bb in ((CTOQ1, CB1), (CTOQ2, CB2)):
                    if tt <= t < tt + 0.3:
                        k = (t - tt) / 0.3
                        cxp, cyp = bb.x + bb.img.width // 2, bb.y + bb.img.height // 2
                        yy, xx = np.ogrid[cyp - 120:cyp + 120, cxp - 120:cxp + 120]
                        d = np.sqrt((yy - cyp) ** 2 + (xx - cxp) ** 2)
                        ring = np.clip(1 - np.abs(d - (30 + 90 * k)) / 9, 0, 1)[..., None] * (1 - k) * 0.9
                        sub = fr[cyp - 120:cyp + 120, cxp - 120:cxp + 120]
                        sub[:] = sub * (1 - ring) + 255 * ring
        enc.stdin.write(np.clip(fr, 0, 255).astype(np.uint8).tobytes())
        n += 1
    enc.stdin.close(); enc.wait(); dec.wait()
    print(f"{final}  {n} quadros = {n / FPS:.2f} s")


def construir_base(versao, base):
    """Junta os clipes em cortes secos (1080x1920, 24 fps) e monta o áudio com os efeitos."""
    arq_ab, ini_ab = ABERTURA[versao]
    segs = [  # (arquivo, início, duração, segundos de quadro congelado no fim)
        (OUT + "Ep06_Chamada_Digo_cena0e/scene-01.mp4", 0.0, 3.0, 0),
        (arq_ab, ini_ab, 6.5, 0.5),
        (OUT + "Ep06_Chamada_Digo_cena2b/scene-01.mp4", 0.458, 3.125, 0),
        (OUT + "Ep06_Chamada_Digo_cena2c/scene-03.mp4", 0.167, 4.875, 0),
        (OUT + "Ep06_Chamada_Digo_cena3c/scene-01.mp4", 0.0, 8.0, 0),
        (OUT + "Ep06_Chamada_Digo_cena4/cena4g.mp4", 0.0, 8.0, 0),
        (CENA5, 0.0, D5, 0),
        (OUT + "Ep06_Chamada_Digo_cena6/scene-01.mp4", 0.0, 8.0, 0),
    ]
    args, fv, fa = [FF, "-y", "-loglevel", "error"], [], []
    for i, (f, a, d, cong) in enumerate(segs):
        args += ["-i", f]
    nin = len(segs) + 1                       # entradas: clipes, "PARTIU!", depois as faixas da voz do jogo
    ent_audio = {}
    for i, (f, a, d, cong) in enumerate(segs):
        if audio_de(f) != f:
            ent_audio[i] = nin; nin += 1
    partiu_audio = audio_de(PARTIU_SRC[0])
    for i, (f, a, d, cong) in enumerate(segs):
        s0 = round(a * FPS)
        v = (f"[{i}:v]fps={FPS},trim=start_frame={s0}:end_frame={s0 + round(d * FPS)},setpts=PTS-STARTPTS,scale={W}:{H}:flags=lanczos,setsar=1"
             + f",tpad=stop_mode=clone:stop={round((cong + 0.25) * FPS)},trim=end_frame={round((d + cong) * FPS)}[v{i}]")   # completa até a duração exata
        au = (f"[{ent_audio.get(i, i)}:a]atrim=start={a}:duration={d},asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,"
              f"afade=t=in:d=0.02,afade=t=out:st={d - 0.03}:d=0.03,apad=whole_dur={d + cong}"
              + (",volume=4.5dB" if (i == 1 and versao == "CORTA") else "") + f"[a{i}]")   # voz do C1 vinha 5 dB abaixo
        fv.append(v); fa.append(au)
    n = len(segs)
    # efeitos: falha (9,5 s), rajadas, "PARTIU!" colado
    k = n
    args += ["-i", partiu_audio]
    for i in sorted(ent_audio):
        args += ["-i", audio_de(segs[i][0])]
    efe = [f"[{k}:a]atrim=start={PARTIU_SRC[1]}:duration={PARTIU_SRC[2]},asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,"
           f"afade=t=in:d=0.012,afade=t=out:st={PARTIU_SRC[2] - 0.08}:d=0.08,volume=1.15,adelay={int(PARTIU_EM * 1000)}|{int(PARTIU_EM * 1000)}[partiu]"]
    efe.append("anoisesrc=color=white:amplitude=0.35:duration=0.5:sample_rate=48000,aformat=channel_layouts=stereo,"
               "highpass=f=900,tremolo=f=28:d=0.9,afade=t=out:st=0.35:d=0.15,adelay=9500|9500[falha]")
    for j, r in enumerate(RAJADAS):
        efe.append(f"anoisesrc=color=pink:amplitude=0.8:duration=1.6:sample_rate=48000,aformat=channel_layouts=stereo,"
                   f"lowpass=f=1400,highpass=f=120,afade=t=in:d=0.18,afade=t=out:st=0.3:d=1.3,volume=0.55,"
                   f"adelay={int(r * 1000)}|{int(r * 1000)}[raj{j}]")
    cv = "".join(f"[v{i}]" for i in range(n)) + f"concat=n={n}:v=1:a=0,settb=1/{FPS},setpts=N,fps={FPS}[vv]"
    ca = "".join(f"[a{i}]" for i in range(n)) + f"concat=n={n}:v=0:a=1[fala]"
    mix = "[fala][partiu][falha]" + "".join(f"[raj{j}]" for j in range(len(RAJADAS))) + \
          f"amix=inputs={3 + len(RAJADAS)}:duration=first:normalize=0,alimiter=limit=0.95[aa]"
    fc = ";".join(fv + fa + efe + [cv, ca, mix])
    args += ["-filter_complex", fc, "-map", "[vv]", "-map", "[aa]", "-fps_mode", "cfr", "-r", str(FPS), "-c:v", "libx264", "-crf", "12", "-preset", "fast",
             "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k", base]
    subprocess.run(args, check=True)


# ---------------------------------------------------------------- --novas: tempos, eventos e base
def dados_novas():
    """Tempos das legendas das cenas 2–6 (tempo do CLIPE), deslocamento da fala da Cena 4 e conferência fala × roteiro."""
    import tempos_falas
    db = tempos_falas.atualizar(pares_para_transcrever())
    legs, conf, palavras_cena = {}, [], {}
    off4 = 0.0
    for cena, img, fala_arq, t0, fala, grupos in NOVAS_CENAS:
        arq = audio_novas(fala_arq)
        pal = db[arq]["palavras"]
        gs, sem_par, wt = tempos_grupos(fala, grupos, pal)
        if cena == 4:
            ini_fala = min(a for _, a, _ in pal) if pal else 0.0
            off4 = max(0.0, ini_fala - N_C4_VOZ_EM)
            gs = [(g, round(a - off4, 3), round(b - off4, 3)) for g, a, b in gs]
            wt = [(w, round(a - off4, 3), round(b - off4, 3)) for w, a, b in wt]
        legs[cena], palavras_cena[cena] = gs, wt
        conf.append((cena, os.path.basename(arq), db[arq]["livre"], sem_par, gs))
    # abertura APARA (fitas/scene-07): mesmos grupos de LEG_ABERTURA["APARA"], tempos pela transcrição
    ap = audio_novas(N_ABERTURA["APARA"][0])
    gs_ap, sem_ap, _ = tempos_grupos(N_FALA_APARA, [g for g, _, _ in LEG_ABERTURA["APARA"]], db[ap]["palavras"])
    legs["APARA"] = gs_ap
    conf.insert(0, ("A1", os.path.basename(ap), db[ap]["livre"], sem_ap, gs_ap))
    t_jogo = next(a for w, a, b in reversed(palavras_cena[3]) if _norm(w) == "jogo")
    fim6 = legs[6][-1][2]
    t_cart = N_T6 + max(N_CARTELA_MIN, fim6 + 0.30 + 0.10)
    print("---- conferência legenda × fala (tempo do clipe)")
    for cena, arq, livre, sem_par, gs in conf:
        print(f"Cena {cena} [{arq}] whisper sem dica: {livre}")
        if sem_par:
            print(f"   ATENÇÃO palavras do roteiro sem par na fala: {sem_par}")
        for g, a, b in gs:
            print(f"   {a:5.2f}–{b:5.2f}  {g}")
    print(f"Cena 4: fala do scene-06 deslocada {off4:.2f} s · logo em {18 + t_jogo:.2f} s · cartela em {t_cart:.2f} s")
    return {"legs": legs, "off4": off4, "t_jogo": t_jogo, "t_cartela": t_cart, "palavras": palavras_cena}


def montar_eventos_novas(versao, dados):
    ev = []

    def add_leg(lista, off, cor, ate=None):
        for i, (t, a, b) in enumerate(lista):
            fim = b + 0.30
            if i + 1 < len(lista) and lista[i + 1][1] - b < 0.6:
                fim = lista[i + 1][1]
            if ate is not None:
                fim = min(fim, ate - off)
            ev.append((off + a, off + fim, "leg", Camada(*legenda(t, cor))))

    add_leg(HOOK, 0.0, AMARELO, ate=3.0)
    arq, ini = N_ABERTURA[versao]
    add_leg(dados["legs"]["APARA"] if versao == "APARA" else LEG_ABERTURA[versao], 3.0 - ini, AZUL, ate=9.45)
    for cena, img, fala_arq, t0, fala, grupos in NOVAS_CENAS:
        ate = dados["t_cartela"] if cena == 6 else t0 + N_DUR
        add_leg(dados["legs"][cena], t0, AMARELO, ate=ate)
    ev.append((3.0, 5.0, "tag", Camada(*tag("DIAS ANTES", f"o voto de vocês: {versao}"))))
    ev.append((0.0, 3.0, "vidas", Camada(*vidas())))
    return ev


def construir_base_novas(versao, base, dados):
    """Cortes secos: gancho + abertura (iguais) + os 5 clipes novos de 8 s; áudio com as falas, rajadas e falha."""
    arq_ab, ini_ab = N_ABERTURA[versao]
    aud_ab = audio_novas(arq_ab) if versao == "APARA" else audio_de(arq_ab)
    segs = [  # (vídeo, início, duração, congelado no fim, [(áudio, início, ganho dB), ...])
        (N_GANCHO, 0.0, 3.0, 0, [(N_GANCHO, 0.0, 0.0)]),
        (arq_ab, ini_ab, 6.5, 0.5, [(aud_ab, ini_ab, 4.5 if versao == "CORTA" else 0.0)]),   # voz do C1 vinha 5 dB abaixo
    ]
    for cena, img, fala_arq, t0, fala, grupos in NOVAS_CENAS:
        if cena == 4:
            aud = [(img, 0.0, N_C4_AMBIENTE_DB), (audio_novas(fala_arq), dados["off4"], 0.0)]
        else:
            aud = [(audio_novas(fala_arq), 0.0, 0.0)]
        segs.append((img, 0.0, N_DUR, 0, aud))
    entradas = []

    def ent(f):
        if f not in entradas:
            entradas.append(f)
        return entradas.index(f)

    fv, fa = [], []
    for i, (f, a, d, cong, aud) in enumerate(segs):
        s0 = round(a * FPS)
        fv.append(f"[{ent(f)}:v]fps={FPS},trim=start_frame={s0}:end_frame={s0 + round(d * FPS)},setpts=PTS-STARTPTS,scale={W}:{H}:flags=lanczos,setsar=1"
                  f",tpad=stop_mode=clone:stop={round((cong + 0.25) * FPS)},trim=end_frame={round((d + cong) * FPS)}[v{i}]")
        partes = []
        for j, (fa_arq, fa_ini, db) in enumerate(aud):
            partes.append(f"[{ent(fa_arq)}:a]atrim=start={fa_ini}:duration={d},asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,"
                          f"apad=whole_dur={d},atrim=duration={d},volume={db}dB[a{i}_{j}]")
        fa += partes
        src = f"[a{i}_0]" if len(aud) == 1 else "".join(f"[a{i}_{j}]" for j in range(len(aud)))
        pre = "anull" if len(aud) == 1 else f"amix=inputs={len(aud)}:duration=first:normalize=0"
        fa.append(f"{src}{pre},afade=t=in:d=0.02,afade=t=out:st={d - 0.03}:d=0.03,apad=whole_dur={d + cong}[a{i}]")
    n = len(segs)
    rajadas = [10.0, N_T6 + N_SALTO6]
    efe = ["anoisesrc=color=white:amplitude=0.35:duration=0.5:sample_rate=48000,aformat=channel_layouts=stereo,"
           "highpass=f=900,tremolo=f=28:d=0.9,afade=t=out:st=0.35:d=0.15,adelay=9500|9500[falha]"]
    for j, r in enumerate(rajadas):
        efe.append(f"anoisesrc=color=pink:amplitude=0.8:duration=1.6:sample_rate=48000,aformat=channel_layouts=stereo,"
                   f"lowpass=f=1400,highpass=f=120,afade=t=in:d=0.18,afade=t=out:st=0.3:d=1.3,volume=0.55,"
                   f"adelay={int(r * 1000)}|{int(r * 1000)}[raj{j}]")
    cv = "".join(f"[v{i}]" for i in range(n)) + f"concat=n={n}:v=1:a=0,settb=1/{FPS},setpts=N,fps={FPS}[vv]"
    ca = "".join(f"[a{i}]" for i in range(n)) + f"concat=n={n}:v=0:a=1[fala]"
    mix = "[fala][falha]" + "".join(f"[raj{j}]" for j in range(len(rajadas))) + \
          f"amix=inputs={2 + len(rajadas)}:duration=first:normalize=0,alimiter=limit=0.95[aa]"
    fc = ";".join(fv + fa + efe + [cv, ca, mix])
    args = [FF, "-y", "-loglevel", "error"]
    for f in entradas:
        args += ["-i", f]
    args += ["-filter_complex", fc, "-map", "[vv]", "-map", "[aa]", "-fps_mode", "cfr", "-r", str(FPS), "-c:v", "libx264", "-crf", "12",
             "-preset", "fast", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k", base]
    subprocess.run(args, check=True)


if __name__ == "__main__":
    v = sys.argv[1].upper()
    s = sys.argv[sys.argv.index("--saida") + 1] if "--saida" in sys.argv else OUT + "Ep06_Chamada_Digo_final"
    principal(v, s)
