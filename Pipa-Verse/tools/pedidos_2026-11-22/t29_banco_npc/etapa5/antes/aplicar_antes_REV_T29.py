# -*- coding: utf-8 -*-
"""
23/11/2026 (T29 etapa 5, PREP_b18): NPC sentado no banco. Parte do código ATUAL do Assets (o "antigo", que dá 0 vértices no Malandro
no Banco_026, prova "volta" 13:05). Só LugaresCidade.cs muda: PesNoChaoNpc, AgendaNpc e OcupanteCenario ficam como estão.

CAUSA (linhas AGENDA de medidas/e4_log.txt e volta_log.txt):
  - Banco_026 (Malandro, passa): quadril 0,182 m atrás da borda da frente (borda z 70,412 x assento z 70,23) e na altura do topo do
    assento medido (0,580 = 0,580), assento 0,46 m acima do chão (chegada 0,120). A animação de sentar foi feita para isso.
  - Banco_passeio_013 (morador 01): sem encosto, 0,83 m de fundo; o código põe o quadril no MEIO + 5 cm = 0,226 m atrás da borda e
    3 cm ACIMA do topo medido (0,63 x 0,600). É outra geometria e o código não mede nada.
  - Banco_025 (morador 11): mesma malha do 026, mas a chegada no NavMesh está em 0,434 (assento só 0,146 m acima dela). A etapa 4
    tirou só o lugar #1 (sem caminho) e o #0 ficou: o 11 voltou a ele e não sentou.
CORREÇÃO (LugaresCidade.Banco):
  - Ponto de sentar de cada lugar pela borda da frente e pelo topo medidos (raios para baixo de 1 em 1 cm ao longo da frente):
    quadril = borda − 0,182 m (a folga do 026) na direção do olhar, y = topo medido 3 cm atrás da borda. Se o ponto novo fica a menos
    de 2 cm (horizontal) e 1 cm (altura) do antigo, o antigo é mantido EXATO (o Banco_026 do Malandro não muda).
  - Banco INTEIRO fora da lista se em QUALQUER lugar: (topo − chão real sob a chegada) fora de 0,42…0,50 m, ou chegada do NavMesh a
    mais de 8 cm do chão real (raio para baixo). Vai para LugaresCidade.BancosRejeitados com o motivo. Continua obstáculo do NavMesh.
  - Campos novos no Lugar (para a prova): borda, alturaAssento, encosto (NaN = não medido).
  - Morador 11: com o Banco_025 fora, a prova manda o 11 para o 2º lugar do Banco_026 (banco válido, ao lado do Malandro) e o 01 para
    o Banco_passeio_013 (confere a borda no banco sem encosto). No jogo a AgendaNpc já escolhe só lugares da lista.
Prova: etapa5/t29_banco5.cs (cópia da t29_banco4 + tornozelo medido, ver PROVA.txt) -> copiada para tools/ue/rs/.

Uso (Unity fora do Play, trava pega: mkdir tools/.trava_unity):
    python aplicar.py --conferir   # confere que todos os trechos batem 1 vez (não grava)
    python aplicar.py              # cópias datadas em etapa5/antes/ e grava
    python aplicar.py --desfazer   # volta etapa5/antes/*_2026-11-23_antes_b18.cs
"""
import os, sys, io, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {"Lugares": os.path.join(S, r"Mundo\LugaresCidade.cs")}
PROVA_SRC = os.path.join(AQUI, "t29_banco5.cs")
PROVA_DST = os.path.join(RAIZ, r"tools\ue\rs\t29_banco5.cs")
E = []

E.append(("Lugares",
"""            public Tipo tipo; public Vector3 pos; public Vector3 olhar; public Vector3 chegada; public int cap = 1, ocupado; public string nome;
            public bool Livre => ocupado < cap;""",
"""            public Tipo tipo; public Vector3 pos; public Vector3 olhar; public Vector3 chegada; public int cap = 1, ocupado; public string nome;
            public bool Livre => ocupado < cap;
            /// <summary>23/11/2026 (T29 etapa 5): banco — borda da frente do assento medida (NaN = não medida), topo do assento (y do
            /// mundo) medido 3 cm atrás dela e m até o encosto (NaN = não medido).</summary>
            public Vector3 borda = new Vector3(float.NaN, float.NaN, float.NaN);
            public float alturaAssento = float.NaN, encosto = float.NaN;"""))

E.append(("Lugares",
"""        public static LugaresCidade Instancia;
        public readonly List<Lugar> lugares = new List<Lugar>();""",
"""        public static LugaresCidade Instancia;
        public readonly List<Lugar> lugares = new List<Lugar>();
        /// <summary>23/11/2026 (T29 etapa 5): bancos tirados INTEIROS da lista ("nome#lugar: motivo"): assento fora de 0,42…0,50 m do
        /// chão real ou chegada do NavMesh fora do chão.</summary>
        public static readonly List<string> BancosRejeitados = new List<string>();
        /// <summary>23/11/2026 (T29 etapa 5): m da borda da frente até o quadril (medido no Banco_026, onde a animação de sentar passa).</summary>
        const float BANCO_RECUO = 0.182f;
        const float BANCO_ALT_MIN = 0.42f, BANCO_ALT_MAX = 0.50f, BANCO_CHEGADA_CHAO = 0.08f;"""))

E.append(("Lugares",
"""            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("LugaresCidade").AddComponent<LugaresCidade>();""",
"""            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            BancosRejeitados.Clear();
            new GameObject("LugaresCidade").AddComponent<LugaresCidade>();"""))

E.append(("Lugares",
"""            int cap = Mathf.Clamp(Mathf.FloorToInt(comp / 0.65f), 1, 4);
            for (int k = 0; k < cap; k++)
            {
                var s = b.center + eixo * ((k + 0.5f) / cap - 0.5f) * comp * 0.85f;
                var pos = new Vector3(s.x, chao, s.z) + frente * 0.05f;
                var chegada = pos + frente * (larg * 0.5f + 0.45f);
                if (!NoNavMesh(chegada, out var cq, 0.8f)) continue;
                lugares.Add(new Lugar { tipo = Tipo.Banco, pos = pos + Vector3.up * assento, olhar = frente, chegada = cq, nome = nome });
            }
            ObstaculoBanco(nome, b);
            return true;""",
"""            int cap = Mathf.Clamp(Mathf.FloorToInt(comp / 0.65f), 1, 4);
            var novos = new List<Lugar>(); string motivo = null;
            for (int k = 0; k < cap; k++)
            {
                var s = b.center + eixo * ((k + 0.5f) / cap - 0.5f) * comp * 0.85f;
                var pos = new Vector3(s.x, chao, s.z) + frente * 0.05f;
                var chegada = pos + frente * (larg * 0.5f + 0.45f);
                if (!NoNavMesh(chegada, out var cq, 0.8f)) continue;
                var lb = new Lugar { tipo = Tipo.Banco, pos = pos + Vector3.up * assento, olhar = frente, chegada = cq, nome = nome };
                // 23/11/2026 (T29 etapa 5): ponto de sentar pela borda e pelo topo medidos, com o recuo do Banco_026
                if (BordaAssento(s, frente, b, chao, larg, out var bordaP, out var topo))
                {
                    lb.borda = bordaP; lb.alturaAssento = topo;
                    var novo = new Vector3(bordaP.x, topo, bordaP.z) - frente * BANCO_RECUO;
                    var dh = novo - lb.pos; dh.y = 0f;
                    if (dh.magnitude >= 0.02f || Mathf.Abs(novo.y - lb.pos.y) >= 0.01f) lb.pos = novo;   // < 2 cm / 1 cm: mantém o antigo
                }
                // 23/11/2026 (T29 etapa 5): altura do assento sobre o CHÃO REAL da chegada e chegada no chão (senão o banco inteiro sai)
                float chaoReal = Chao(cq, 0.6f);
                float alt = lb.pos.y - (float.IsNaN(chaoReal) ? cq.y : chaoReal);
                if (float.IsNaN(chaoReal) || Mathf.Abs(cq.y - chaoReal) > BANCO_CHEGADA_CHAO)
                    motivo = motivo ?? $"{nome}#{k}: chegada do NavMesh a {(float.IsNaN(chaoReal) ? "?" : ((cq.y - chaoReal) * 100f).ToString("0"))} cm do chão real";
                else if (alt < BANCO_ALT_MIN || alt > BANCO_ALT_MAX)
                    motivo = motivo ?? $"{nome}#{k}: assento {alt:0.000} m acima do chão real (fora de {BANCO_ALT_MIN:0.00}…{BANCO_ALT_MAX:0.00})";
                novos.Add(lb);
            }
            if (motivo != null) { BancosRejeitados.Add(motivo); Debug.Log("[Lugares] banco fora da lista: " + motivo); }
            else lugares.AddRange(novos);
            ObstaculoBanco(nome, b);
            return true;
        }

        /// <summary>
        /// 23/11/2026 (T29 etapa 5): borda da frente do assento na linha do lugar <paramref name="s"/>: raios para baixo de 1 em 1 cm de
        /// trás para a frente ao longo de <paramref name="frente"/>; a borda é o último ponto com o topo na altura de assento (0,30…0,62 m
        /// acima de <paramref name="chao"/>) antes de cair. <paramref name="topo"/> = y do topo 3 cm atrás da borda. False = não achou.
        /// </summary>
        static bool BordaAssento(Vector3 s, Vector3 frente, Bounds b, float chao, float larg, out Vector3 borda, out float topo)
        {
            borda = Vector3.zero; topo = float.NaN;
            float ultimo = float.NaN; bool viu = false;
            for (float t = -larg * 0.5f; t <= larg * 0.5f + 0.1f; t += 0.01f)
            {
                var q = s + frente * t;
                bool ok = Physics.Raycast(new Vector3(q.x, b.max.y + 0.2f, q.z), Vector3.down, out var h, b.size.y + 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                          && h.point.y - chao > 0.3f && h.point.y - chao < 0.62f;
                if (ok) { ultimo = t; viu = true; }
                else if (viu && t - ultimo > 0.015f) break;   // caiu: passou da borda
            }
            if (!viu) return false;
            var pb = s + frente * ultimo;
            borda = new Vector3(pb.x, chao, pb.z);
            var pt = pb - frente * 0.03f;
            if (!Physics.Raycast(new Vector3(pt.x, b.max.y + 0.2f, pt.z), Vector3.down, out var ht, b.size.y + 0.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            topo = ht.point.y; borda.y = topo;
            return topo - chao > 0.3f && topo - chao < 0.62f;"""))


def ler(p):
    s = io.open(p, encoding="utf-8", newline="").read()
    nl = "\r\n" if "\r\n" in s else "\n"
    return s.replace("\r\n", "\n"), nl


def novos():
    out = {k: ler(p) for k, p in ARQ.items()}
    ok = True
    for k, a, d in E:
        n = out[k][0].count(a)
        if n != 1:
            print("NAO BATE", k, n, repr(a[:100])); ok = False; continue
        out[k] = (out[k][0].replace(a, d), out[k][1])
    return out, ok


def copia(p):
    return os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-23_antes_b18.cs")


def main():
    if "--desfazer" in sys.argv:
        for k, p in ARQ.items():
            if os.path.exists(copia(p)): shutil.copy2(copia(p), p); print("voltou", p)
        if os.path.exists(PROVA_DST): os.remove(PROVA_DST); print("apagado", PROVA_DST)
        return
    out, ok = novos()
    if not ok: sys.exit(1)
    if "--conferir" in sys.argv:
        print("ok: %d trechos batem 1 vez (nada gravado)" % len(E)); return
    os.makedirs(ANTES, exist_ok=True)
    for k, p in ARQ.items():
        if not os.path.exists(copia(p)): shutil.copy2(p, copia(p))
    for k, p in ARQ.items():
        s, nl = out[k]
        if nl == "\r\n": s = s.replace("\n", "\r\n")
        io.open(p, "w", encoding="utf-8", newline="").write(s); print("gravado", p)
    shutil.copy2(PROVA_SRC, PROVA_DST); print("prova copiada", PROVA_DST)


if __name__ == "__main__":
    main()
