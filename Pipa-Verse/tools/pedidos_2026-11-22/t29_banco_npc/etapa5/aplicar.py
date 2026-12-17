# -*- coding: utf-8 -*-
"""
23/11/2026 (T29 etapa 5, REVISADA por REV_T29): NPC sentado no banco. Só LugaresCidade.cs muda (4 trechos) + tabela nova em
Resources/bancos_cidade.json. PesNoChaoNpc, AgendaNpc e OcupanteCenario ficam como estão.

O QUE A REVISÃO ACHOU (números em PROVA.txt e em geometria/*.txt):
  1. A base antiga da etapa 5 era falsa: a prova "volta" não leu a malha (pé "?" em todas as amostras). Com o mesmo código e a malha
     lida, o Malandro no Banco_026 tem 1117 + 130 vértices dentro (medidas/solido_log.txt linha 664).
  2. AgendaNpc usa só x/z do lugar (y = chegada.y): a "altura do topo" do lugar não muda a pose.
  3. 47 dos 67 bancos de sentar estão GIRADOS (2,5…45°) e o código usa a caixa alinhada aos eixos: 100 de 134 lugares caem errados
     (quadril no encosto, na quina, ou corpo torto). O Banco_passeio_013 do morador 01 é o MESMO modelo do 026, girado 12° (por isso a
     caixa 0,83 m e o falso "sem encosto").
  4. Todos os bancos são um modelo só: assento a 0,46–0,49 m do chão, fundo 0,42 m, encosto. Os moradores 11 e 01 são crianças
     (1,45 m e 1,31 m, NpcsGenies.Extras): sentados sem entrar no assento, o pé fica 121–175 mm acima do chão mesmo na ponta
     (geometria/perna.txt). Para o Malandro (1,80 m) a conta dá 36–66 mm, dentro do erro do modelo. Falta decisão (PROVA.txt item 1).
CORREÇÃO DESTE aplicar.py (o que é certo com qualquer decisão sobre a altura):
  - Banco medido na MALHA fora do Play (geometria/tabela.py -> bancos_cidade.json): borda da frente, frente real, topo, fundo.
    Quadril = borda - 0,187 m na frente real (nos bancos alinhados é o ponto de hoje, a 3 mm). Conferido na malha: 134 de 134 lugares
    caem no assento, a 238 mm do encosto (geometria/conferir_lugares.txt).
  - Lugar sai da lista se a chegada do NavMesh fica a mais de 8 cm do chão real, ou se o assento fica fora de altMin…altMax (da
    tabela; hoje 0,40…0,52 m) acima desse chão. Banco_025#0 sai (chegada 0,31 m acima do chão). Banco fora da tabela: regra antiga.
  - Campos novos no Lugar: borda, alturaAssento, encosto. LugaresCidade.BancosRejeitados / BancosPelaMalha / BancosPelaCaixa.
Prova: etapa5/t29_banco5.cs -> copiada para tools/ue/rs/.

Uso (Unity fora do Play, trava pega: mkdir tools/.trava_unity):
    python aplicar.py --conferir   # confere que todos os trechos batem 1 vez (não grava)
    python aplicar.py              # cópias datadas em etapa5/antes/, grava LugaresCidade.cs e copia a tabela para Resources
    python aplicar.py --desfazer   # volta etapa5/antes/*_2026-11-23_antes_b18.cs e apaga a tabela (e o .meta) e a prova
"""
import os, sys, io, shutil

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
ARQ = {"Lugares": os.path.join(S, r"Mundo\LugaresCidade.cs")}
PROVA_SRC = os.path.join(AQUI, "t29_banco5.cs")
PROVA_DST = os.path.join(RAIZ, r"tools\ue\rs\t29_banco5.cs")
JSON_SRC = os.path.join(AQUI, "bancos_cidade.json")
JSON_DST = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Resources\bancos_cidade.json")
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
        const float BANCO_RECUO = 0.187f;
        const float BANCO_CHEGADA_CHAO = 0.08f;
        /// <summary>Altura de assento aceita (m acima do chão real da chegada). Vem de Resources/bancos_cidade.json (altMin/altMax),
        /// para acompanhar o modelo do banco sem mexer no código; sem a tabela vale 0,40…0,52.</summary>
        static float BANCO_ALT_MIN = 0.40f, BANCO_ALT_MAX = 0.52f;
        /// <summary>23/11/2026 (T29 etapa 5, revisão): banco medido na MALHA fora do Play (Resources/bancos_cidade.json, gerado por
        /// tools/pedidos_2026-11-22/t29_banco_npc/etapa5/geometria/tabela.py): meio da borda da frente do assento (bx, bz), frente
        /// (fx, fz; para fora do encosto), y do topo do assento, comprimento e fundo do assento. 47 dos 67 bancos da cidade estão
        /// girados (2,5–45°) e a caixa alinhada aos eixos punha o quadril no encosto, na quina ou torto.</summary>
        [System.Serializable] class BancoMedido { public string nome; public float bx, bz, fx, fz, topo, comp, fundo; }
        [System.Serializable] class BancosMedidos { public BancoMedido[] bancos; public float altMin, altMax; }
        static Dictionary<string, BancoMedido> bancosMedidos;
        /// <summary>Quantos bancos usaram a medida da malha e quantos caíram na caixa alinhada (fora da tabela) — para a prova.</summary>
        public static int BancosPelaMalha, BancosPelaCaixa;
        static BancoMedido BancoMedidoDe(string nome)
        {
            if (bancosMedidos == null)
            {
                bancosMedidos = new Dictionary<string, BancoMedido>();
                var ta = Resources.Load<TextAsset>("bancos_cidade");
                if (ta != null)
                {
                    var js = JsonUtility.FromJson<BancosMedidos>(ta.text); Resources.UnloadAsset(ta);
                    if (js != null && js.altMax > js.altMin && js.altMin > 0.05f) { BANCO_ALT_MIN = js.altMin; BANCO_ALT_MAX = js.altMax; }
                    if (js != null && js.bancos != null) foreach (var bj in js.bancos) if (bj != null && !string.IsNullOrEmpty(bj.nome)) bancosMedidos[bj.nome] = bj;
                }
            }
            return bancosMedidos.TryGetValue(nome, out var m) ? m : null;
        }"""))

E.append(("Lugares",
"""            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            new GameObject("LugaresCidade").AddComponent<LugaresCidade>();""",
"""            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            BancosRejeitados.Clear(); BancosPelaMalha = 0; BancosPelaCaixa = 0;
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
            // 23/11/2026 (T29 etapa 5, revisão): banco da tabela medida na malha -> frente, eixo e borda REAIS (banco girado)
            var bm = BancoMedidoDe(nome);
            if (bm != null)
            {
                frente = new Vector3(bm.fx, 0f, bm.fz).normalized; eixo = new Vector3(frente.z, 0f, -frente.x);
                comp = bm.comp; cap = Mathf.Clamp(Mathf.FloorToInt(comp / 0.65f), 1, 4); BancosPelaMalha++;
            }
            else BancosPelaCaixa++;
            for (int k = 0; k < cap; k++)
            {
                Lugar lb;
                if (bm != null)
                {
                    // borda da frente do assento neste lugar; quadril BANCO_RECUO atrás dela (o mesmo ponto de hoje nos bancos alinhados)
                    var bk = new Vector3(bm.bx, bm.topo, bm.bz) + eixo * ((k + 0.5f) / cap - 0.5f) * comp * 0.85f;
                    var chegadaM = new Vector3(bk.x, chao, bk.z) + frente * 0.45f;
                    if (!NoNavMesh(chegadaM, out var cqm, 0.8f)) continue;
                    lb = new Lugar { tipo = Tipo.Banco, pos = bk - frente * BANCO_RECUO, olhar = frente, chegada = cqm, nome = nome, borda = bk, alturaAssento = bm.topo, encosto = bm.fundo };
                }
                else
                {
                    var s = b.center + eixo * ((k + 0.5f) / cap - 0.5f) * comp * 0.85f;
                    var pos = new Vector3(s.x, chao, s.z) + frente * 0.05f;
                    var chegada = pos + frente * (larg * 0.5f + 0.45f);
                    if (!NoNavMesh(chegada, out var cq, 0.8f)) continue;
                    lb = new Lugar { tipo = Tipo.Banco, pos = pos + Vector3.up * assento, olhar = frente, chegada = cq, nome = nome };
                }
                // chegada no chão real e assento a altura de sentar sobre ele; senão ESTE lugar sai (Banco_025: chegada 0,31 m acima do chão)
                float chaoReal = Chao(lb.chegada, 0.6f);
                if (float.IsNaN(chaoReal) || Mathf.Abs(lb.chegada.y - chaoReal) > BANCO_CHEGADA_CHAO)
                { RejeitarBanco($"{nome}#{k}: chegada do NavMesh a {(float.IsNaN(chaoReal) ? "?" : ((lb.chegada.y - chaoReal) * 100f).ToString("0"))} cm do chão real"); continue; }
                float alt = lb.pos.y - chaoReal;
                if (alt < BANCO_ALT_MIN || alt > BANCO_ALT_MAX)
                { RejeitarBanco($"{nome}#{k}: assento {alt:0.000} m acima do chão real (fora de {BANCO_ALT_MIN:0.00}…{BANCO_ALT_MAX:0.00})"); continue; }
                lugares.Add(lb);
            }
            ObstaculoBanco(nome, b);
            return true;
        }

        /// <summary>23/11/2026 (T29 etapa 5): lugar de banco tirado da lista do jogo, com o motivo (lido pela prova).</summary>
        static void RejeitarBanco(string motivo)
        {
            BancosRejeitados.Add(motivo); Debug.Log("[Lugares] lugar de banco fora da lista: " + motivo);"""))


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
        for q in (PROVA_DST, JSON_DST, JSON_DST + ".meta"):
            if os.path.exists(q): os.remove(q); print("apagado", q)
        return
    out, ok = novos()
    if not ok: sys.exit(1)
    if not os.path.exists(JSON_SRC): print("FALTA", JSON_SRC); sys.exit(1)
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
    shutil.copy2(JSON_SRC, JSON_DST); print("tabela dos bancos copiada", JSON_DST)


if __name__ == "__main__":
    main()
