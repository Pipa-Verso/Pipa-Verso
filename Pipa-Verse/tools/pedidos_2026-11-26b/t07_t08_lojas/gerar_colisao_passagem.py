# 26/11/2026 (t07, Eduardo: "todas as entradas das lojas travam") — v2 depois da reprovação do controle de qualidade:
# NADA sai da colisão. Só as peças da fachada cuja base fica a até DELTA_MAX abaixo do vão da cápsula PARADA sobem na malha de
# COLISÃO (cópia legível da malha da fachada, em Resources/ColisaoLojas, posta no MeshCollider em runtime por PassagemLojas.cs).
# A malha visível não muda.
#
# Conta (dados do disco):
#   cápsula (Jogador.cs:46-48, 537-542): altura 1,84, pele 0,02, stepOffset 0,2
#   calçada em frente às 3 lojas: y 0,16 (Calcadas_t18.asset)
#   topo da cápsula parada = 0,16 + 0,02 + 1,84 = 2,02; com a pele (contato) 2,04; + 0,01 de folga = VÃO PARADO 2,05
#   avatar do jogador (jb_p5.csv, jogador ao vivo, pose de descanso): osso Head a 1,278 m do chão; malha AvatarBase_*: crânio até
#   1,500 (unid. da malha), base da cabeça 1,150 -> escala 1,278/1,150 = 1,112 (joelho: 0,41/0,37 = 1,108)
#   peça mais alta do catálogo (cabelo/chapéu, WardrobeGear_rectgamO8Xc5xvIto_11): 1,618 -> 1,799 m acima do chão
#   andando a cabeça fica até 12 mm mais baixa que parada (Head − pé mín.: 1,228 andando x 1,240 parado)
#   topo do cabelo mais alto sobre a calçada = 0,16 + 1,799 = 1,959 m
#   folga cápsula − cabelo = 2,02 − 1,959 = 0,061 m; a colisão pode subir no máximo 0,061 − 0,02 = DELTA_MAX 0,041 m sem a cabeça
#   chegar na peça visível em nenhum estado (andar, pular, skate, bike: a cápsula vai junto com o avatar e bate antes)
#   O resto (verga 2,05, vidraça 2,05, sanefa 2,18…) já está acima do VÃO PARADO: o que barrava ali era o degrau automático
#   (+0,2) — PassagemLojas.AjustarDegrau baixa o stepOffset sob teto baixo.
import os, re, sys, uuid
import numpy as np

UNITY = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse"
ORIG = os.path.join(UNITY, r"Environment\Shops\Shared\MalhasCortadas")
NOVO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "novo")
CHAO, CABECA, VAO_PARADO, DELTA_MAX = 0.16, 1.5, 2.05, 0.041
# 26/11 (coordenador): bandeirinhas (tecido/papel) da Reelo Pipas e sanefa recortada da barbearia SAEM da colisão de passagem só no vão
# da porta: x da porta ± 0,3 m, base do triângulo entre 1,9 e 2,1 m, e na linha do toldo (z >= 56,2; a verga, z 55,03–55,09, fica).
# Vão da porta (disco): Reelo Pipas folhas abertas x 25,22–26,78 -> 24,92–27,08; barbearia batentes x 39,345–40,205 -> 39,045–40,505.
TIRAR = {"i12_pipas_SM_Facade_ReeloPipas_sem_folhas": (24.92, 27.08),
         "i12_barbearia_SM_Facade_BarbeariaDaQuebrada_sem_folhas": (39.045, 40.505)}
TIRAR_Y, TIRAR_Z = (1.9, 2.1), 56.2
NOMES = ["i12_pipas_SM_Facade_ReeloPipas_sem_folhas", "i12_roupas_SM_Facade_ReeloWear_sem_folhas",
         "i12_barbearia_SM_Facade_BarbeariaDaQuebrada_sem_folhas"]


def canais(t):
    vc = int(re.search(r"m_VertexCount: (\d+)", t).group(1))
    chans = [tuple(map(int, c)) for c in re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", t)]
    tam = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
    s0 = [(o, f, d) for (s, o, f, d) in chans if s == 0 and d > 0]
    passo = max(o + tam[f] * (d & 15) for o, f, d in s0)
    assert chans[0][2] == 0 and chans[0][3] == 3 and chans[0][0] == 0, "posição não é float3 no stream 0"
    return vc, passo, chans[0][1]


def componentes(idx, n):
    pai = np.arange(n)
    def raiz(a):
        while pai[a] != a:
            pai[a] = pai[pai[a]]; a = pai[a]
        return a
    for a, b, c in idx:
        for u, v in ((a, b), (b, c)):
            ru, rv = raiz(u), raiz(v)
            if ru != rv: pai[ru] = rv
    return np.array([raiz(i) for i in range(n)])


def gerar(nome):
    t = open(os.path.join(ORIG, nome + ".asset"), encoding="utf-8").read()
    vc, passo, off = canais(t)
    m = re.search(r"_typelessdata: ([0-9a-f]*)", t)
    data = bytearray(bytes.fromhex(m.group(1)))
    a = np.frombuffer(data, dtype=np.uint8, count=vc * passo).reshape(vc, passo)
    p = a[:, off:off + 12].copy().view(np.float32).reshape(vc, 3)
    idx = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", t).group(1)), dtype=np.uint16).reshape(-1, 3)
    idx = idx.copy()
    tirados = 0
    if nome in TIRAR:
        xa, xb = TIRAR[nome]; tri = p[idx]; mn = tri.min(1); mx = tri.max(1)
        sel = (mx[:, 0] >= xa) & (mn[:, 0] <= xb) & (mn[:, 1] >= TIRAR_Y[0]) & (mn[:, 1] < TIRAR_Y[1]) & (mn[:, 2] >= TIRAR_Z)
        idx[sel] = idx[sel][:, :1]      # degenerado (a, a, a): o cozimento do PhysX descarta
        tirados = int(sel.sum())
    comp = componentes(idx, vc)
    usados = np.unique(idx)
    subidas, ficam = [], []
    for c in np.unique(comp[usados]):
        vs = np.where(comp == c)[0]
        ymin = float(p[vs, 1].min())
        if not (CHAO + CABECA <= ymin < VAO_PARADO): continue
        precisa = VAO_PARADO - ymin
        caixa = (p[vs].min(0).round(3), p[vs].max(0).round(3))
        if precisa <= DELTA_MAX + 1e-6:
            p[vs, 1] += precisa
            subidas.append((ymin, precisa, caixa, len(vs)))
        else:
            ficam.append((ymin, precisa, caixa, len(vs)))
    a2 = np.frombuffer(data, dtype=np.uint8, count=vc * passo).reshape(vc, passo)
    a2[:, off:off + 12] = p.astype(np.float32).view(np.uint8).reshape(vc, 12)
    novo = nome + "_passagem"
    mi = re.search(r"m_IndexBuffer: ([0-9a-f]*)", t)
    t = t[:mi.start(1)] + idx.astype(np.uint16).tobytes().hex() + t[mi.end(1):]
    m = re.search(r"_typelessdata: ([0-9a-f]*)", t)
    t2 = t[:m.start(1)] + bytes(data).hex() + t[m.end(1):]
    t2 = re.sub(r"m_Name: .*", "m_Name: " + novo, t2, count=1)
    t2 = re.sub(r"m_IsReadable: 0", "m_IsReadable: 1", t2, count=1)
    # caixa local da malha: o topo pode ter subido
    os.makedirs(NOVO, exist_ok=True)
    with open(os.path.join(NOVO, novo + ".asset"), "w", encoding="utf-8", newline="\n") as w:
        w.write(t2)
    meta = os.path.join(NOVO, novo + ".asset.meta")
    if not os.path.exists(meta):
        with open(meta, "w", encoding="utf-8", newline="\n") as w:
            w.write("fileFormatVersion: 2\nguid: %s\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 4300000\n"
                    "  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % uuid.uuid4().hex)
    print(f"== {nome}: {len(idx)} triângulos, {tirados} saem da colisão (vão da porta)")
    for ymin, pr, cx, n in subidas:
        print(f"   SOBE {pr*1000:.0f} mm na colisão: base {ymin:.3f} -> {ymin+pr:.3f}  caixa {cx[0]}…{cx[1]} ({n} vért.)")
    for ymin, pr, cx, n in ficam:
        print(f"   FICA (precisaria subir {pr*1000:.0f} mm > {DELTA_MAX*1000:.0f}): base {ymin:.3f}  caixa {cx[0]}…{cx[1]} ({n} vért.)")


if __name__ == "__main__":
    for n in NOMES:
        gerar(n)
