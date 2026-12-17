# -*- coding: utf-8 -*-
"""P07, 2ª passada (23/11 23:40), correções do que o Play mostrou na rodada provocada:
 1) descendo pela linha, a pipa batia nos fios de baixo (fiação em várias alturas) e soltava/caía: agora ela engancha no fio de
    baixo (nada atravessa) e o dono continua puxando dali (até 6 vezes; depois, se ainda bloquear, solta);
 2) depois de tirar a pipa do fio, 2 de 7 crianças ficaram sem lugar no céu (esperarCeu para sempre): agora tenta de novo a cada
    15 s, com a linha a 10 m, depois 6 m, depois só céu livre (o lugar planejado de antes) — ela SEMPRE volta a empinar;
 3) quem corria atrás da pipa caída num lugar que o NavMesh não alcança ficava preso na aproximação fina para sempre (Vitor):
    passados 45 s a aproximação fina não segura mais (a desistência de 45 s que já existia vale).
Edições pontuais, cópia datada em antes/. SÓ com a tools/.trava_unity na mão e fora do Play.
"""
import os, sys, shutil, datetime
S = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
AQUI = os.path.dirname(os.path.abspath(__file__)); ANTES = os.path.join(AQUI, "antes")
SECO = "--seco" in sys.argv; CARIMBO = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
E = {}
def ed(a, v, n): E.setdefault(a, []).append((v, n))

# 1) PipaDesenroscar.cs: fio/poste no caminho = engancha nele e segue puxando
ed("PipaDesenroscar.cs",
"""                if (Physics.Linecast(P, novo, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return Puxada.Soltou;
                if (ObstaculosPipa.Toca(P, novo, 0.02f, out _, out _)) return Puxada.Soltou;
                var baixo = position + (novo - P);
                if (ObstaculosPipa.Toca(position, baixo, RAIO_DESCENDO, out _, out _)) return Puxada.Soltou;
                if (Physics.CheckSphere(baixo, RAIO_DESCENDO, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return Puxada.Soltou;
""",
"""                if (Physics.Linecast(P, novo, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return Puxada.Soltou;
                var baixo = position + (novo - P);
                if (Physics.CheckSphere(baixo, RAIO_DESCENDO, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return Puxada.Soltou;
                // 23/11 (P07, 2ª): outro fio/poste no caminho (fiação em várias alturas): a linha (ou a pipa) engancha nele — nada
                // atravessa — e o dono segue puxando dali; depois de REENGANCHES_MAX vezes, solta e cai
                bool porLinha = ObstaculosPipa.Toca(P, novo, 0.02f, out var gl, out var el);
                if (porLinha || ObstaculosPipa.Toca(position, baixo, RAIO_DESCENDO, out gl, out el))
                {
                    if (Reenganches >= REENGANCHES_MAX) return Puxada.Soltou;
                    Reenganches++;
                    noFixo = gl; eixoFixo = el.sqrMagnitude > 1e-6f ? el.normalized : eixoFixo;
                    chaoSob = Physics.Raycast(gl + Vector3.up * 0.2f, Vector3.down, out var hc, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hc.point.y : gl.y - 8f;
                    desceuDoFio = 0f;
                    return Puxada.Puxando;
                }
""")
ed("PipaDesenroscar.cs",
"""        const float RAIO_DESCENDO = 0.35f;
""",
"""        const float RAIO_DESCENDO = 0.35f;
        /// <summary>23/11 (P07, 2ª): quantas vezes, descendo, ela enganchou noutro fio/poste (medição) e o máximo antes de soltar.</summary>
        public int Reenganches { get; private set; }
        const int REENGANCHES_MAX = 6;
""")

# 2) Missao.cs: replanejar até achar (10 m → 6 m → só céu livre), de 15 em 15 s
ed("Demo/Missao.cs",
"""            var b = praca_[i].bot;
            var aFavor = vento.DirecaoBase();
            var mao = pipasNoCeu[i].mao;
            var r = new EspacoPipas.Escolha { alcance = b.alcance, altura = b.altura, desvio = b.desvio };
            var it = EspacoPipas.EscolherAosPoucos(mao, aFavor, pipasNoCeu, 977 * (i + 1) + 31 * b.Enroscos, r, i, MS_CEU_POR_QUADRO, gancho);
            while (it.MoveNext()) yield return null;
            var lugar = EspacoPipas.Alvo(mao, aFavor, r.alcance, r.altura, r.desvio);
            bool livre = r.folga >= 0f && EspacoPipas.CeuLivre(mao, lugar) && EspacoPipas.DistPontoCurva(gancho, mao, lugar) >= EspacoPipas.LONGE_DO_FIO_PRESO;
            if (livre) { b.alcance = r.alcance; b.altura = r.altura; b.desvio = r.desvio; b.fase = EspacoPipas.FaseOnda(lugar, aFavor); }
            else SemCeuDepoisDoFio++;
            b.esperarCeu = !livre;
""",
"""            var b = praca_[i].bot;
            var aFavor = vento.DirecaoBase();
            var mao = pipasNoCeu[i].mao;
            // 23/11 (P07, 2ª): medido no Play, 2 de 7 ficavam sem lugar para sempre. Tenta com a linha a 10 m do fio em que prendeu,
            // depois 6 m, depois só céu livre (o mesmo critério do planejamento de sempre), de 15 em 15 s: ela sempre volta a empinar
            float[] longe = { EspacoPipas.LONGE_DO_FIO_PRESO, 6f, 0f };
            for (int tent = 0; tent < longe.Length; tent++)
            {
                var r = new EspacoPipas.Escolha { alcance = b.alcance, altura = b.altura, desvio = b.desvio };
                var it = EspacoPipas.EscolherAosPoucos(mao, aFavor, pipasNoCeu, 977 * (i + 1) + 31 * b.Enroscos + 7 * tent, r, i, MS_CEU_POR_QUADRO,
                    longe[tent] > 0f ? gancho : (Vector3?)null, longe[tent]);
                while (it.MoveNext()) yield return null;
                var lugar = EspacoPipas.Alvo(mao, aFavor, r.alcance, r.altura, r.desvio);
                bool livre = r.folga >= 0f && EspacoPipas.CeuLivre(mao, lugar) && (longe[tent] <= 0f || EspacoPipas.DistPontoCurva(gancho, mao, lugar) >= longe[tent]);
                if (livre)
                {
                    b.alcance = r.alcance; b.altura = r.altura; b.desvio = r.desvio; b.fase = EspacoPipas.FaseOnda(lugar, aFavor);
                    b.esperarCeu = false;
                    yield break;
                }
                SemCeuDepoisDoFio++;
                yield return new WaitForSeconds(15f);
            }
            b.esperarCeu = false;   // nada passou nem sem o fio: volta ao lugar de antes (o desvio do fio cuida do resto)
""")
ed("Demo/EspacoPipas.cs",
"            Escolha r, int substituir, float msPorQuadro, Vector3? evitar = null)",
"            Escolha r, int substituir, float msPorQuadro, Vector3? evitar = null, float longeDoEvitar = LONGE_DO_FIO_PRESO)")
ed("Demo/EspacoPipas.cs",
"                if (evitar.HasValue && DistPontoCurva(evitar.Value, mao, alvo) < LONGE_DO_FIO_PRESO) continue;   // 23/11 (P07)\n",
"                if (evitar.HasValue && DistPontoCurva(evitar.Value, mao, alvo) < longeDoEvitar) continue;   // 23/11 (P07)\n")

# 3) Missao.cs: aproximação fina não segura depois de 45 s
ed("Demo/Missao.cs",
"""                if (pousou && d < 3.5f && v.p.Tem("pegar_chao") && v.pegandoDur == 0f)
""",
"""                // 23/11 (P07, 2ª): passados 45 s (pipa num lugar que o NavMesh não alcança) a aproximação fina não segura mais: a
                // desistência de 45 s logo abaixo vale (Vitor ficou preso aqui > 3 min no Play)
                if (pousou && d < 3.5f && v.p.Tem("pegar_chao") && v.pegandoDur == 0f && v.perseguindo <= 45f)
""")

def main():
    os.makedirs(ANTES, exist_ok=True); erros = []; novos = {}
    for arq, lst in E.items():
        cam = S + arq; raw = open(cam, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"
        txt = raw.decode("utf-8-sig"); crlf = "\r\n" in txt; t = txt.replace("\r\n", "\n")
        for v, n in lst:
            c = t.count(v)
            if c != 1: erros.append(f"{arq}: ancora {c}x: {v[:80]!r}"); continue
            t = t.replace(v, n)
        if crlf: t = t.replace("\n", "\r\n")
        novos[arq] = (cam, t, bom)
    if erros: print("NADA GRAVADO:\n" + "\n".join(erros)); sys.exit(1)
    for arq, (cam, t, bom) in novos.items():
        dst = os.path.join(ANTES, os.path.basename(arq).replace(".cs", f"_antes_aplicar2_{CARIMBO}.cs"))
        if not SECO:
            shutil.copy2(cam, dst)
            with open(cam, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as f: f.write(t)
        print(("[seco] " if SECO else "") + f"ok {arq} ({len(E[arq])}) copia {dst}")

if __name__ == "__main__": main()
