# Rotas de tráfego da Laje Nova (05/10/2026) para o Unity, a partir das linhas de rua do gerador (tools/energia/ln_ruas.json,
# exportadas de tools/laje_nova/ln_ruas.todas_linhas()). Coordenadas Unity = (x - 10, z + 0,25 + 0,03, y + 290) (Empty
# Bairro_LajeNova; Blender (x,y,z) -> Unity (x,z,y)). Mão direita (Brasil): faixa a 1/4 da largura à direita do eixo.
# Saída: Assets/PipaVerse/Resources/Trafego/rotas_laje_nova.json  {rotas: [{nome, p: [x,y,z, x,y,z ...], vmax: [m/s...]}]}
import json, math, os
R = json.load(open(os.path.join(os.path.dirname(__file__), "..", "energia", "ln_ruas.json")))
OUT = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Trafego\rotas_laje_nova.json"
V_RETA, A_LAT = 30 / 3.6, 2.2

def u(p): return [p[0] - 10.0, p[2] + 0.28, p[1] + 323.0]   # 07/10: Laje Nova +33 z
def dist(a, b): return math.hypot(a[0] - b[0], a[2] - b[2])
def mais_perto(pts, q): return min(range(len(pts)), key=lambda i: dist(pts[i], q))
def reamostra(pts, passo=1.0):
    out = [pts[0]]; resto = 0.0
    for a, b in zip(pts, pts[1:]):
        L = dist(a, b); t = passo - resto
        while t <= L:
            f = t / L; out.append([a[k] + (b[k] - a[k]) * f for k in range(3)]); t += passo
        resto = L - (t - passo)
    if dist(out[-1], pts[-1]) > 0.3: out.append(pts[-1])
    return out
def faixa(pts, larg):
    """desloca para a direita do sentido de marcha (Unity: direita de (dx,dz) = (dz, -dx))"""
    out = []
    for i, p in enumerate(pts):
        a = pts[max(i - 1, 0)]; b = pts[min(i + 1, len(pts) - 1)]
        dx, dz = b[0] - a[0], b[2] - a[2]; L = math.hypot(dx, dz) or 1.0
        out.append([p[0] + dz / L * larg / 4, p[1], p[2] - dx / L * larg / 4])
    return out
def vmax(pts):
    vs = []
    for i in range(len(pts)):
        a = pts[max(i - 3, 0)]; b = pts[i]; c = pts[min(i + 3, len(pts) - 1)]
        h1 = math.atan2(b[0] - a[0], b[2] - a[2]); h2 = math.atan2(c[0] - b[0], c[2] - b[2])
        dh = abs((h2 - h1 + math.pi) % (2 * math.pi) - math.pi); s = dist(a, b) + dist(b, c)
        k = dh / s if s > 0 else 0
        vs.append(round(min(V_RETA, math.sqrt(A_LAT / k)) if k > 1e-4 else V_RETA, 2))
    return vs

L = {n: [u(p) for p in r["pts"]] for n, r in R.items()}
W = {n: r["larg"] for n, r in R.items()}
rotas = []
def rota(nome, trechos):
    """trechos: [(rua, i0, i1)] em ordem de marcha (i1 < i0 = sentido inverso); largura da 1ª rua de cada trecho"""
    pts = []
    for rua, i0, i1 in trechos:
        seg = L[rua][i0:i1 + 1] if i1 >= i0 else L[rua][i1:i0 + 1][::-1]
        seg = faixa(reamostra(seg), W[rua])
        if pts:
            # emenda entre ruas: corta CORTE m do fim do trecho anterior e do começo do novo e liga com uma curva
            # de Bézier quadrática pelo cruzamento das tangentes (sem o "dente" para trás que a troca de faixa criava)
            CORTE = 10.0
            a_fim = pts[-1 - int(CORTE)] if len(pts) > CORTE + 2 else pts[-1]
            a_tan = pts[-1 - int(CORTE)] if len(pts) > CORTE + 2 else pts[-1]
            a_ant = pts[-3 - int(CORTE)] if len(pts) > CORTE + 4 else pts[0]
            del pts[len(pts) - int(CORTE):]
            b_ini = seg[int(CORTE)] if len(seg) > CORTE + 2 else seg[0]; b_seg = seg[int(CORTE) + 2] if len(seg) > CORTE + 4 else seg[-1]
            seg = seg[int(CORTE):]
            # Bézier CÚBICA com as tangentes das duas ruas (sempre suave, mesmo em conversão fechada)
            ta = [a_tan[0] - a_ant[0], a_tan[2] - a_ant[2]]; tb = [b_seg[0] - b_ini[0], b_seg[2] - b_ini[2]]
            la = math.hypot(*ta) or 1.0; lb = math.hypot(*tb) or 1.0; k_ = 0.55 * dist(a_fim, b_ini)
            c1 = [a_fim[0] + ta[0] / la * k_, a_fim[1], a_fim[2] + ta[1] / la * k_]
            c2 = [b_ini[0] - tb[0] / lb * k_, b_ini[1], b_ini[2] - tb[1] / lb * k_]
            n = max(6, int(dist(a_fim, b_ini) * 3))
            for k in range(1, n):
                u_ = k / n; w = ((1 - u_) ** 3, 3 * (1 - u_) ** 2 * u_, 3 * (1 - u_) * u_ ** 2, u_ ** 3)
                pts.append([w[0] * a_fim[c] + w[1] * c1[c] + w[2] * c2[c] + w[3] * b_ini[c] for c in range(3)])
        pts += seg
    pts = reamostra(pts)
    pts = pts[3:-3]                     # pontas sem saída: 3 m de cada lado ficam fora (a faixa encostava no piso vizinho)
    rotas.append({"nome": nome, "p": [round(c, 3) for p in pts for c in p], "vmax": vmax(pts)})   # p = x,y,z planos (JsonUtility)
    print(nome, len(pts), "pontos, %.0f m" % sum(dist(a, b) for a, b in zip(pts, pts[1:])))

nb = len(L["Rua_Baixa"]) - 1
rota("Baixa_leste", [("Rua_Baixa", 0, nb)])
rota("Baixa_oeste", [("Rua_Baixa", nb, 0)])
# 06/10: a rampa agora se junta à Rua Média como alça, já no sentido oeste (antes: curva de ~135°, fora das rotas).
nm_ = len(L["Rua_Media"]) - 1; ib = mais_perto(L["Rua_Baixa"], L["Rua_Media"][-1]); na = len(L["Rua_Alta"]) - 1
nr = len(L["Rampa_S"]) - 1
ia = mais_perto(L["Rua_Alta"], L["Rampa_S"][0]); im = mais_perto(L["Rua_Media"], L["Rampa_S"][-1])
rota("Media_desce", [("Rua_Media", 0, nm_), ("Rua_Baixa", ib, 0)])
rota("Baixa_media_sobe", [("Rua_Baixa", 0, ib), ("Rua_Media", nm_, 0)])
rota("Alta_leste", [("Rua_Alta", 0, na)])
rota("Alta_oeste", [("Rua_Alta", na, 0)])
# a rampa sai da Rua Alta apontando para oeste: quem desce vem do leste da Rua Alta (do fim, junto ao morro)
rota("Alta_rampa_desce", [("Rua_Alta", na, ia), ("Rampa_S", 0, nr - 3), ("Rua_Media", im, nm_), ("Rua_Baixa", ib, 0)])
# subir pela alça exigiria meia-volta na Rua Média: a rampa é mão única de descida (como alça de verdade)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump({"rotas": rotas}, open(OUT, "w"), separators=(",", ":"))
print("ok", OUT)
