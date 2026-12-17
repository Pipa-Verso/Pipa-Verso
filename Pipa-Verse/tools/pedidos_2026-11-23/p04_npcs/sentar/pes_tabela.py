# 26/11/2026 (P04 SENTAR): TABELA dos pes de quem senta — UMA conta, a do patch (sentar/v3_pes.py), partindo do que se MEDE DIRETO no despejo.
# Correcao (26/11 04:30): a versao anterior desta tabela calculava a "falta com o pe plano" como (osso do QUADRIL - canela) - pe, com a canela tirada
# do topo da regiao da canela ate o topo do pe. Duas entradas erradas: o campo "quadril" do despejo e o osso Hips (5-8 cm ACIMA da junta da coxa) e a
# canela pela regiao da malha sai curta (o joelho fica acima do topo da regiao; no Morador sentado deu 177 mm). Dava +37 a +214 mm para corpos
# parecidos. A conta certa nao precisa dessas duas medidas: a falta com a canela a prumo e o pe plano E a sola que se mede no ar menos o que a
# canela ganha ao ficar a prumo:   falta = sola_no_ar - canela x (1 - cos(inclinacao)).   (E a mesma grandeza que o patch calcula no jogo com os
# ossos reais: (tampo + hp - S) - (chao + hF).)  Dai em diante a conta do patch:
#   ponta do pe:  sen(phi) = min(sen 33, falta / Lb),  Lb = 0,62 x comprimento do pe;      resto = falta - Lb sen(phi)
#   coxa:         sen(theta) = min(sen 25, resto / T), sentando na borda (junta a 6 cm);   residuo = resto - T sen(theta)
# Angulos: joelho = 90 - theta (canela a prumo), quadril = 90 - theta, tornozelo = phi para baixo; limites da classe Biomecanica (biomecanica.py):
# joelho_flex 0..140, quadril_flex -20..125, tornozelo ate 35 para baixo. A coluna "Biomecanica" e por esses limites, nao angulo medido de osso.
# Medidas da malha (uma perna; erro ~2 cm): canela = extensao no eixo principal; pe = extensao ao longo da frente; coxa = idem.
# Uso (pasta medidas/): python -I ../sentar/pes_tabela.py <tag> [<tag2> ...]     (um NPC por tag: o despejo mais recente em que esta sentado)
import glob, math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import juiz


def eixo(v):
    w, vec = np.linalg.eigh(np.cov((v - v.mean(0)).T))
    return vec[:, -1]


print("tag | NPC | tampo | canela / pe / coxa (mm) | sola no ar | falta (canela a prumo, pe plano) | ponta do pe | senta | coxa cai | joelho | tornozelo | sola calculada | Biomecanica (limites)")
for tag in sys.argv[1:]:
    visto = {}
    for f in sorted(glob.glob("sentado_" + tag + "_*.json"), key=os.path.getmtime):
        d, P, R, A, AT = juiz.carregar(f)
        if len(P) and len(A) and juiz.coxa_graus(P, R) >= 55:
            visto[d["nome"]] = (d, P, R, A, AT)
    for nome, (d, P, R, A, AT) in sorted(visto.items()):
        fr = np.array(d["frente"], float); fr[1] = 0; fr /= np.linalg.norm(fr)
        lado = np.cross(np.array([0, 1.0, 0]), fr)
        pe, can, cox = P[R == "pe"], P[R == "canela"], P[R == "coxa"]
        if len(pe) < 20 or len(can) < 20 or len(cox) < 20:
            continue
        um = lambda v: v[((v - v.mean(0)) @ lado) > 0] if ((((v - v.mean(0)) @ lado) > 0).sum() > 10) else v
        pe1, can1, cox1 = um(pe), um(can), um(cox)
        chao = A[:, 1].min()                                   # base do assento = chão
        tri = juiz.tampo(A, AT)
        tampo = float(np.mean([t[:, 1].mean() for t in tri])) - chao
        sola = float(pe[:, 1].min() - chao)
        e = eixo(can1); incl = math.degrees(math.acos(min(1.0, abs(e[1]))))
        canela = float(((can1 - can1.mean(0)) @ e).max() - ((can1 - can1.mean(0)) @ e).min())
        pe_len = float((pe1 @ fr).max() - (pe1 @ fr).min()); Lb = 0.62 * pe_len
        T = float((cox1 @ fr).max() - (cox1 @ fr).min())
        falta0 = sola - canela * (1 - math.cos(math.radians(incl)))
        falta = max(0.0, falta0); phi = theta = 0.0; senta = "meio do tampo"
        if falta > 0:
            sp = min(math.sin(math.radians(33)), falta / Lb); phi = math.degrees(math.asin(sp)); falta -= Lb * sp
        if falta > 0.0005:
            senta = "na borda"
            st = min(math.sin(math.radians(25)), falta / T); theta = math.degrees(math.asin(st)); falta -= T * st
        res = max(0.0, falta)
        fora = sum([not (0 <= 90 - theta <= 140), not (-20 <= 90 - theta <= 125), phi > 35])
        n = nome.encode("ascii", "replace").decode()
        toque = "pe plano" if phi < 1 else "so a ponta do pe"
        print(f"{tag} | {n} | {tampo*1000:.0f} | {canela*1000:.0f} / {pe_len*1000:.0f} / {T*1000:.0f} | {sola*1000:+.0f} | {falta0*1000:+.0f} | {phi:.0f} | {senta} | {theta:.0f} | {90-theta:.0f} | {phi:.0f} | {res*1000:.0f} mm ({toque}) | {fora} fora")

# o começo do sentar no banco: quanto o clipe cadeira_sentar anda sozinho nos primeiros 0,25 s (RootT.z, em unidades de humanScale)
import io, re
s = io.open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/cadeira_sentar.anim", encoding="utf-8", errors="replace").read()
i = s.find("attribute: RootT.z\n"); b = s[s.rfind("curve:", 0, i):i]
t = np.array([float(x) for x in re.findall(r"\n\s+time: ([-\d.e]+)", b)]); z = np.array([float(x) for x in re.findall(r"\n\s+value: ([-\d.e]+)", b)])
for lim in (0.25, 0.5):
    print(f"clipe cadeira_sentar: RootT.z anda {abs(np.interp(lim, t, z) - z[0])*100:.1f} cm x humanScale nos primeiros {lim:.2f} s (total {abs(z[-1]-z[0])*100:.1f} cm x humanScale em {t[-1]:.2f} s)")
