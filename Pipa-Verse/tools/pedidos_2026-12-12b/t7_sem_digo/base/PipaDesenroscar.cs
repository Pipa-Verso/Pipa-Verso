using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (P07, Eduardo: "se um NPC deixa a pipa grudar no fio ele precisa tirar ela de lá e voltar a empinar a pipa, e não
    /// tirar uma pipa do nada e voltar a empinar e deixar a que ficou presa no fio; isso gera um looping infinito de perder a pipa no
    /// fio, empinar outra e perder de novo; um monte de pipa fica presa no fio e trava o jogo").
    /// Antes: a pipa de NPC que enroscava virava uma cópia pendurada no fio (PipasEnroscadas, até 40) e, 15 s depois, o mesmo NPC
    /// soltava "outra" (a dele, que tinha voltado para a mão) no mesmo lugar, enroscava de novo e o maço crescia no mesmo ponto.
    /// Agora o dono (Rival.PassoDesenroscar) puxa a linha da MESMA pipa: pela linha, a pipa sobe até o cabo, a linha passa por cima
    /// dele e a pipa vem descendo pela linha até a mão; pela rabiola, a rabiola desenrola e a pipa vem. Só depois de ela chegar (ou
    /// de ele desistir, ela sumindo do fio) ele empina de novo — a mesma pipa, num lugar do céu longe daquele fio.
    /// </summary>
    public partial class Pipa
    {
        /// <summary>23/11/2026 (P07): pipa de NPC (Rival). A enroscada dela é tirada do fio pelo próprio dono; a do jogador continua
        /// esperando o resgate no pé do poste / o réu.</summary>
        public bool donoNpc;
        /// <summary>23/11/2026 (P07): Time.time em que ficou presa no fio (PipasEnroscadas).</summary>
        public float PresaDesde { get; internal set; } = -999f;
        /// <summary>23/11/2026 (P07): Time.time da última puxada do dono (PipasEnroscadas tira a de NPC abandonada).</summary>
        public float PuxadaEm { get; private set; } = -999f;

        /// <summary>Linha que sobra (m) entre o nó e a pipa quando ela chega ao cabo (pela linha) e enquanto vem descendo.</summary>
        const float CORDA_PUXADA = 0.7f;
        /// <summary>O nó chegou a esta distância (m) da mão: a pipa está na mão do dono.</summary>
        const float CHEGOU_NA_MAO = 2.2f;

        /// <summary>Mão de quem puxa a linha da enroscada (nulo = ninguém puxando: a sobra arrebentada pende do nó).</summary>
        Vector3? maoPuxando;

        /// <summary>Resultado de <see cref="PuxarPeloDono"/>.</summary>
        public enum Puxada { Puxando, NaMao, Soltou }

        /// <summary>Distância (m) que o nó já desceu pela linha (o cabo de onde saiu não conta como obstáculo antes disto).</summary>
        float desceuDoFio;
        /// <summary>O nó desceu até a linha sair do cabo de onde saiu (m); só daí poste/fio/cenário no caminho contam.</summary>
        const float SAIU_DO_CABO = 1f;
        /// <summary>Raio (m) do corpo da pipa pendurada para não atravessar fio/poste/cenário descendo.</summary>
        const float RAIO_DESCENDO = 0.35f;
        /// <summary>23/11 (P07, 2ª): quantas vezes, descendo, ela enganchou noutro fio/poste (medição) e o máximo antes de soltar.</summary>
        public int Reenganches { get; private set; }
        const int REENGANCHES_MAX = 6;

        /// <summary>
        /// 23/11/2026 (P07): o dono puxa a linha desta enroscada com a mão em <paramref name="mao"/>, a <paramref name="vel"/> m/s
        /// (já com o ritmo das puxadas). NaMao = chegou à mão (o dono chama <see cref="Resgatar"/>). Soltou = o caminho até a mão
        /// passa por outro fio, poste, telhado ou parede: nada atravessa nada, então a pipa escapa da linha ali e cai solta
        /// (<see cref="SoltarDoFioPara"/>); o dono vai buscar no chão.
        /// </summary>
        public Puxada PuxarPeloDono(Vector3 mao, float dt, float vel)
        {
            if (!Enroscada) return Puxada.NaMao;
            maoPuxando = mao;
            PuxadaEm = Time.time;
            var P = noFixo.Value;
            // 1) pendurada pela linha: puxando, a linha encurta e a pipa sobe até o cabo
            // (a física da pendurada leva a corda de verdade até cordaAlvo a 4 m/s, mais rápido que isto)
            if (enroscadaPelaLinha && cordaAlvo > CORDA_PUXADA + 0.01f)
            {
                cordaAlvo = Mathf.MoveTowards(cordaAlvo, CORDA_PUXADA, vel * 0.6f * dt);
                return Puxada.Puxando;
            }
            // 2) a linha passou por cima do cabo (ou a rabiola desenrolou): o nó desce pela linha até a mão, a pipa pendurada nele
            var d = mao - P; float L = d.magnitude;
            if (L <= CHEGOU_NA_MAO) return Puxada.NaMao;
            float passo = Mathf.Min(L, vel * dt);
            var novo = P + d / L * passo;
            if (desceuDoFio > SAIU_DO_CABO && L > CHEGOU_NA_MAO + 2f)
            {
                // nada atravessa nada: o nó (linha) e o corpo pendurado não passam por fio, poste, telhado ou parede
                if (Physics.Linecast(P, novo, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return Puxada.Soltou;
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
            }
            desceuDoFio += passo;
            PuxarNoPreso(novo, enroscadaPelaLinha ? CORDA_PUXADA : cordaAlvo);
            return Puxada.Puxando;
        }

        /// <summary>
        /// 23/11/2026 (P07): a enroscada escapou da linha no caminho (Puxada.Soltou): esta cópia sai do fio e a pipa do dono
        /// (<paramref name="dona"/>, a mesma) começa a cair solta dali, avoada (desce devagar com o vento e pousa sem entrar em nada,
        /// PipaParede), para o dono correr e pegar como a cortada.
        /// </summary>
        public void SoltarDoFioPara(Pipa dona)
        {
            var p = position; var v = velocity;
            Resgatar();
            if (dona == null || dona == this) return;
            dona.SoltarEngate();
            dona.position = dona.prev = p;
            dona.velocity = v;
            dona.sobraComp = 0f; dona.podeEnganchar = false; dona.tempoEnganche = 0f; dona.cortadaT = 0f; dona.tumble = 0f;
            dona.state = EstadoPipa.Cortada;
            dona.rabiola.Reset(p);
            dona.SetVisible(true);
            if (dona.lineObj != null) dona.lineObj.enabled = false;
        }

        /// <summary>Ponto <paramref name="t"/> (0 = ponta, 1 = nó <paramref name="P"/>) da linha que sai do nó: a sobra arrebentada
        /// pendurada ou, com o dono puxando, a linha esticada até a mão dele.</summary>
        Vector3 SobraOuMao(Vector3 P, float t)
        {
            if (!maoPuxando.HasValue) return Sobra(P, 1f - t);
            return LinhaPuxada(maoPuxando.Value, P, t);
        }

        /// <summary>Ponto <paramref name="s"/> (0 = cabresto, 1 = ponta) da linha que sai da pipa presa pela rabiola: a sobra
        /// arrebentada pendurada ou, com o dono puxando, a linha esticada até a mão dele.</summary>
        Vector3 SobraDaPipaOuMao(float s)
        {
            if (!maoPuxando.HasValue) return Sobra(position, s);
            return LinhaPuxada(maoPuxando.Value, position, 1f - s);
        }

        /// <summary>Linha puxada (esticada, com a barriga pequena de linha tensa) da mão (t = 0) até <paramref name="ate"/> (t = 1).</summary>
        static Vector3 LinhaPuxada(Vector3 mao, Vector3 ate, float t)
        {
            var p = Vector3.Lerp(mao, ate, t);
            p.y -= Vector3.Distance(mao, ate) * 0.015f * 4f * t * (1f - t);
            return p;
        }
    }
}
