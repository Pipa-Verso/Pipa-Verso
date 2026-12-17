# Item 07 (lote 01/12/2026) — conferência POR CÁLCULO (fora do Play, lei so-codigo-sem-medir) da correção do PesNoChao.cs.
# Reproduz em Python, linha a linha, a conta do LateUpdateIK/AcharChao/Perna e do IK.DoisOssos (Pegada.cs) no pouso do planador:
# IK ligado na laje (chão guardado = laje), desligado no voo, religado na rua QUEDA metros abaixo. 60 quadros/s.
# Mede o joelho (ângulo coxa×canela que o IK.DoisOssos produz) quadro a quadro: ANTES (código de hoje) e DEPOIS (correção).
import math, sys

DT = 1 / 60
DESCE, SOBE = 0.32, 0.2
TORNOZELO = 0.08
JOELHO_INT_MIN = 180 - 140          # LEI: joelho 0…140° = ângulo interno ≥ 40°

def dois_ossos(la, lb, d_alvo):
    """IK.DoisOssos: distância limitada a [|la−lb|+1e-4, la+lb−1e-4]; devolve a flexão do joelho (°)."""
    d = min(max(d_alvo, abs(la - lb) + 1e-4), la + lb - 1e-4)
    cos_int = (la * la + lb * lb - d * d) / (2 * la * lb)       # ângulo interno no joelho (lei dos cossenos)
    return 180 - math.degrees(math.acos(max(-1, min(1, cos_int))))

def pouso(queda, la, lb, corrigido, hx=0.0):
    """hx: distância horizontal coxa→pé (o pé do andar/correr fica quase sob a coxa)."""
    base = 0.0                       # rua (raiz do jogador)
    coxa_y = base + 0.06 + (la + lb) * 0.98   # coxa com a perna quase reta em pé
    pe_anim = coxa_y - math.sqrt(max(0, ((la + lb) * 0.98) ** 2 - hx * hx))
    chao, tem = base + queda, True   # memória: chão da laje (ANTES); DEPOIS o ramo peso<=0 zerou tem
    if corrigido: tem = False
    peso, out = 0.0, []
    for q in range(30):              # 0,5 s depois de religar
        peso = min(1.0, peso + DT * 5)
        y = base                     # PisoEm acha a rua
        k = 1 - math.exp(-DT * 18)
        chao = chao + (y - chao) * k if tem else y
        tem = True
        fora = False
        if corrigido:                # NaFaixa
            lo, hi = base - DESCE - 0.03, base + SOBE + 0.03
            if not (lo <= chao <= hi): fora = True; chao = min(max(chao, lo), hi)
        piso = chao + TORNOZELO
        alvo_y = pe_anim + (piso - pe_anim) * peso          # Perna: Lerp(pé, alvoY, peso) (apoio=1 → alvo = piso)
        if corrigido:                # trava do joelho 140° no Perna
            dmin2 = la * la + lb * lb - 2 * la * lb * math.cos(math.radians(JOELHO_INT_MIN))
            alvo_y = min(alvo_y, coxa_y - math.sqrt(max(0, dmin2 - hx * hx)))
        d = math.hypot(alvo_y - coxa_y, hx)
        jo = dois_ossos(la, lb, d)
        out.append((q, chao - base, alvo_y - coxa_y, jo, fora))
    return out

def main():
    pior = {}
    linhas = []
    for corr in (False, True):
        jmax = 0; acima = 0; fora_n = 0
        for queda in (0.5, 1.0, 2.0, 3.0, 4.0, 6.0, 10.0, 14.0):
            for la in (0.30, 0.36, 0.42, 0.48):
                for lb in (0.30, 0.36, 0.42, 0.48):
                    for hx in (0.0, 0.1, 0.2, 0.3):
                        for q, ch, rel, jo, fora in pouso(queda, la, lb, corr, hx):
                            jmax = max(jmax, jo); acima += rel > 0; fora_n += fora
        pior[corr] = (jmax, acima, fora_n)
    # caso do vídeo, quadro a quadro (queda 4 m, coxa 0,42, canela 0,42, pé sob a coxa)
    for corr in (False, True):
        linhas.append(f"\n{'DEPOIS' if corr else 'ANTES'} — queda 4 m, coxa 0,42 m, canela 0,42 m (quadros a 60/s depois de o IK religar):")
        linhas.append(" q   chão−rua(m)  alvo do pé−coxa(m)  joelho(°)  chão preso")
        for q, ch, rel, jo, fora in pouso(4.0, 0.42, 0.42, corr)[:16]:
            linhas.append(f"{q:2d}  {ch:+9.3f}   {rel:+12.3f}      {jo:7.1f}    {'sim' if fora else '-'}")
    linhas.append("\nVARREDURA (quedas 0,5…14 m × coxa/canela 0,30…0,48 m × pé 0…0,3 m à frente da coxa, 30 quadros cada):")
    for corr in (False, True):
        jmax, acima, fora_n = pior[corr]
        linhas.append(f"  {'DEPOIS' if corr else 'ANTES '}: joelho máximo {jmax:.1f}° (LEI ≤ 140) | quadros com o pé acima da coxa: {acima}"
                      + (f" | quadros com o chão preso pela faixa: {fora_n}" if corr else ""))
    txt = "\n".join(linhas)
    print(txt)
    open(sys.argv[1] if len(sys.argv) > 1 else "conta_ik.txt", "w", encoding="utf-8").write(txt + "\n")
    assert pior[True][0] <= 140.0 + 1e-6 and pior[True][1] == 0, "correção fora da lei"

main()
