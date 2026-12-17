# L08 (02/12/2026): monta FiosLod_novo.cs a partir da cópia de antes (edições pontuais, cada trecho tem de existir 1 vez)
import os
AQUI = os.path.dirname(os.path.abspath(__file__))
s = open(os.path.join(AQUI, "antes/FiosLod_disco_antes_L08_1000.cs"), encoding="utf-8").read()
def rep(a, b):
    global s
    assert s.count(a) == 1, ("trecho não único", a[:80])
    s = s.replace(a, b)

rep("// Sem cena editada. Chave da prova:",
"""// L08 (02/12/2026, item 8 "fiação bugada"): o cabo NUNCA vive mais que o poste nem que o anel MÉDIO. O fim deixa de ser 200 m fixos:
// FimEfetivo = min(200; 0,95·D_poste; Medio − 20), D_poste = 9,3·lodBias/(2·0,04·tan(fov/2)) (poste RE com o fuste no LOD, T30 corrigido)
// e Medio = StreamingSetores.Medio (110/150/170 m; −20 m = meio vão máximo: a célula do poste da ponta está carregada). Recalcula quando
// o lodBias, o fov ou o anel mudam (na próxima cena carregada ou no Ligar). Antes: fio de 60 a 200 m sem poste (PcFraco) = riscos no céu.
// Sem cena editada. Chave da prova:""")

rep("""        /// <summary>Distância (m) além da qual o cabo some.</summary>
        public const float FimVisivel = 200f;
""", """        /// <summary>Distância (m) além da qual o cabo some, no máximo (o fim de verdade é <see cref="FimEfetivo"/>).</summary>
        public const float FimVisivel = 200f;
        /// <summary>L08 (02/12): altura (m) do poste RE inteiro (fuste 0–9,3 m) = tamanho do LODGroup do poste com o T30 corrigido.</summary>
        public const float PosteTamanho = 9.3f;
        /// <summary>L08 (02/12): altura relativa de tela em que o poste RE some (último LOD do t07q_aplicar.cs).</summary>
        public const float PosteCorte = 0.04f;
        /// <summary>L08 (02/12): folga (m) antes do fim do anel MÉDIO = meio vão máximo (40 m): a célula do poste da ponta está carregada.</summary>
        public const float FolgaAnel = 20f;
        /// <summary>L08 (02/12): fração da distância de corte do poste até onde o cabo aparece (o cabo some antes do poste).</summary>
        public const float FracaoPoste = 0.95f;

        /// <summary>L08 (02/12): onde o cabo some (m) = min(200; 0,95·D_poste; Medio − 20). Nunca fio sem o poste ou fora do anel.</summary>
        public static float FimEfetivo(float tanMeio, float bias)
        {
            float dPoste = PosteTamanho * bias / (2f * PosteCorte * tanMeio);
            return Mathf.Min(FimVisivel, FracaoPoste * dPoste, PipaVerse.Mundo.StreamingSetores.Medio - FolgaAnel);
        }

        /// <summary>L08 (02/12): início da faixa i (m), sempre antes do fim efetivo (as faixas só encolhem se o fim ficar abaixo de ~120 m).</summary>
        static float InicioFaixa(int i, float fim) => Mathf.Min(Faixa[i], fim * (0.5f + 0.1f * i));
        static float fimUsado = -1f, biasUsado = -1f, tanUsado = -1f;
        /// <summary>L08: último fim efetivo aplicado (m), para o log.</summary>
        public static float FimAtual => fimUsado;
""")

rep("""        static readonly List<(LODGroup lg, LOD[] antes, LOD[] novos, Renderer[] longe)> grupos = new List<(LODGroup, LOD[], LOD[], Renderer[])>();
""", """        static readonly List<(LODGroup lg, LOD[] antes, LOD[] novos, Renderer[] longe)> grupos = new List<(LODGroup, LOD[], LOD[], Renderer[])>();
        // L08: renderizador fino de cada grupo (mesma ordem de grupos), para refazer os limiares quando o lodBias/anel muda
        static readonly List<Renderer> finos = new List<Renderer>();
""")

rep("""ms | ligado {Ligado} | desenhados agora:""", """ms | ligado {Ligado} | fim {fimUsado:F0} m | desenhados agora:""")

rep("""            float bias = Mathf.Max(QualitySettings.lodBias, 0.01f);
            foreach (var raiz in s.GetRootGameObjects())""", """            float bias = Mathf.Max(QualitySettings.lodBias, 0.01f);
            float fim = FimEfetivo(tanMeio, bias);
            // L08: lodBias/fov/anel mudaram desde a última cena → os grupos já montados passam ao fim novo
            if (grupos.Count > 0 && (Mathf.Abs(fim - fimUsado) > 0.5f || Mathf.Abs(bias - biasUsado) > 0.001f || Mathf.Abs(tanMeio - tanUsado) > 0.001f)) Recalcular(tanMeio, bias, fim);
            fimUsado = fim; biasUsado = bias; tanUsado = tanMeio;
            foreach (var raiz in s.GetRootGameObjects())""")


rep("""                    var tt = new float[Faixa.Length + 1];
                    for (int i = 0; i < Faixa.Length; i++) tt[i] = Altura(size, Faixa[i], tanMeio, bias);
                    tt[Faixa.Length] = Mathf.Max(Altura(size, FimVisivel, tanMeio, bias), corteAntes);
                    for (int i = 0; i < tt.Length; i++) tt[i] = Mathf.Clamp(tt[i], 0.00002f * (tt.Length - i), 0.98f - 0.01f * i);
                    for (int i = 1; i < tt.Length; i++) if (tt[i] >= tt[i - 1]) tt[i] = tt[i - 1] * 0.9f;
                    var novos = new LOD[Faixa.Length + 1];
                    novos[0] = new LOD(tt[0], new Renderer[] { mr });
                    for (int i = 0; i < Faixa.Length; i++) novos[i + 1] = new LOD(tt[i + 1], new Renderer[] { longe[i] });
                    if (Ligado) lg.SetLODs(novos);""", """                    var novos = Niveis(size, mr, longe, tanMeio, bias, fim, corteAntes);
                    if (Ligado) lg.SetLODs(novos);""")
rep("""                    grupos.Add((lg, antes, novos, longe)); Cabos++;""", """                    grupos.Add((lg, antes, novos, longe)); finos.Add(mr); Cabos++;""")
# ramo dos pulados (bug 6): o corte vai para o fim efetivo e a conta vira função (Recalcular usa)
rep("""                        var curto = (LOD[])antes.Clone();
                        int u = curto.Length - 1;
                        if (u >= 0)
                        {
                            curto[u].screenRelativeTransitionHeight = Mathf.Clamp(Mathf.Max(curto[u].screenRelativeTransitionHeight, Altura(size, FimVisivel, tanMeio, bias)), 0.00002f, 0.97f);
                            for (int i = u - 1; i >= 0; i--)
                                if (curto[i].screenRelativeTransitionHeight <= curto[i + 1].screenRelativeTransitionHeight)
                                    curto[i].screenRelativeTransitionHeight = Mathf.Min(0.99f - 0.005f * i, curto[i + 1].screenRelativeTransitionHeight * 1.1f + 0.001f);
                            if (Ligado) lg.SetLODs(curto);
                            grupos.Add((lg, antes, curto, new Renderer[0])); Cortados++;
                        }""", """                        if (antes.Length > 0)
                        {   // L08 (02/12): o corte vai até o fim efetivo (não 200 m fixos), como os cabos engrossados
                            var curto = Curto(antes, size, tanMeio, bias, fim);
                            if (Ligado) lg.SetLODs(curto);
                            grupos.Add((lg, antes, curto, new Renderer[0])); finos.Add(mr); Cortados++;
                        }""")
rep("""        /// <summary>Filho "_longeN" """, """        /// <summary>Níveis do cabo: fino até a 1ª faixa, malhas grossas por faixa e some em <paramref name="fim"/>. L08: o corte não fica mais
        /// em 200 m fixos, que deixava o cabo além do poste.</summary>
        static LOD[] Niveis(float size, Renderer mr, Renderer[] longe, float tanMeio, float bias, float fim, float corteAntes)
        {
            var tt = new float[Faixa.Length + 1];
            for (int i = 0; i < Faixa.Length; i++) tt[i] = Altura(size, InicioFaixa(i, fim), tanMeio, bias);
            tt[Faixa.Length] = Mathf.Max(Altura(size, fim, tanMeio, bias), corteAntes);   // o corte de antes, se for mais cedo, continua
            for (int i = 0; i < tt.Length; i++) tt[i] = Mathf.Clamp(tt[i], 0.00002f * (tt.Length - i), 0.98f - 0.01f * i);
            for (int i = 1; i < tt.Length; i++) if (tt[i] >= tt[i - 1]) tt[i] = tt[i - 1] * 0.9f;
            var novos = new LOD[Faixa.Length + 1];
            novos[0] = new LOD(tt[0], new Renderer[] { mr });
            for (int i = 0; i < Faixa.Length; i++) novos[i + 1] = new LOD(tt[i + 1], new Renderer[] { longe[i] });
            return novos;
        }

        /// <summary>Cabo com malha sem Read/Write (bug 6, 01/12): os níveis de antes, com o último corte subido até a altura de tela do
        /// <paramref name="fim"/> (L08: fim efetivo, não 200 m fixos).</summary>
        static LOD[] Curto(LOD[] antes, float size, float tanMeio, float bias, float fim)
        {
            var curto = (LOD[])antes.Clone();
            int u = curto.Length - 1;
            curto[u].screenRelativeTransitionHeight = Mathf.Clamp(Mathf.Max(curto[u].screenRelativeTransitionHeight, Altura(size, fim, tanMeio, bias)), 0.00002f, 0.97f);
            for (int i = u - 1; i >= 0; i--)
                if (curto[i].screenRelativeTransitionHeight <= curto[i + 1].screenRelativeTransitionHeight)
                    curto[i].screenRelativeTransitionHeight = Mathf.Min(0.99f - 0.005f * i, curto[i + 1].screenRelativeTransitionHeight * 1.1f + 0.001f);
            return curto;
        }

        /// <summary>L08 (02/12): refaz os níveis de todos os cabos já montados com o lodBias/fov/anel de agora.</summary>
        static void Recalcular(float tanMeio, float bias, float fim)
        {
            for (int k = 0; k < grupos.Count; k++)
            {
                var (lg, antes, _, longe) = grupos[k];
                if (lg == null || finos[k] == null) continue;
                var novos = longe.Length == 0 ? Curto(antes, lg.size, tanMeio, bias, fim)   // cortado (malha sem Read/Write)
                    : Niveis(lg.size, finos[k], longe, tanMeio, bias, fim, antes.Length > 0 ? antes[antes.Length - 1].screenRelativeTransitionHeight : 0f);
                grupos[k] = (lg, antes, novos, longe);
                if (Ligado) lg.SetLODs(novos);
            }
            fimUsado = fim; biasUsado = bias; tanUsado = tanMeio;
        }

        /// <summary>Filho "_longeN" """)

rep("""            Ligado = ligar;
            grupos.RemoveAll(x => x.lg == null);
            foreach (var (lg, antes, novos, longe) in grupos)""", """            Ligado = ligar;
            for (int k = grupos.Count - 1; k >= 0; k--) if (grupos[k].lg == null) { grupos.RemoveAt(k); finos.RemoveAt(k); }
            if (ligar && grupos.Count > 0)
            {   // L08: liga sempre com o fim de agora (lodBias/anel podem ter mudado)
                float tanMeio = Mathf.Tan(0.5f * Mathf.Deg2Rad * (Camera.main ? Camera.main.fieldOfView : 60f));
                float bias = Mathf.Max(QualitySettings.lodBias, 0.01f);
                Recalcular(tanMeio, bias, FimEfetivo(tanMeio, bias));
            }
            foreach (var (lg, antes, novos, longe) in grupos)""")

open(os.path.join(AQUI, "FiosLod_novo.cs"), "w", encoding="utf-8", newline="").write(s)
print("ok", len(s))
