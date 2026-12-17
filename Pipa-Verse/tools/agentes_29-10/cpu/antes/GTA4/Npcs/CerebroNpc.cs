using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    // NPC-01 / EXE-01: o ciclo do GTA IV — percebe (EventosUrbanos) → prioridade → decisor do arquétipo (.ped) → personalidade →
    // tarefa (simples/complexa, com ID). Componente ADICIONAL ao VidaNpc (não o reescreve): o VidaNpc continua cuidando de
    // cumprimentar, conversar, provocação/irritação e revide; o cérebro cuida das reações ao que acontece no mundo.
    // Roda depois do VidaNpc (ordem 50) para poder sobrepor o olhar da cabeça durante uma reação.
    [DefaultExecutionOrder(50)]
    public class CerebroNpc : MonoBehaviour
    {
        [Tooltip("Enquanto o Golpes.cs chamar VidaNpc.ViuViolencia, deixa a briga PERTO (≤ raio) com o VidaNpc (evita reação dupla). " +
                 "Desligue depois de aplicar a alteração do Golpes.cs descrita em importar/03_npcs.md.")]
        public bool violenciaPertoFicaComVidaNpc = false;   // 16/10 (Eduardo): briga perto também pelo sistema novo
        public float raioViolenciaVidaNpc = 12f;
        [Tooltip("Mostra no console cada decisão (evento → tarefa).")] public bool depurar;

        public static readonly List<CerebroNpc> Todos = new List<CerebroNpc>();
        public static CerebroNpc De(GameObject go) => go != null ? go.GetComponent<CerebroNpc>() : null;

        ContextoNpc c; TarefaNpc atual; ReacaoNpc reacao; RevideNpc revide;
        readonly List<EventoPercebido> percebidos = new List<EventoPercebido>(16);
        readonly HashSet<int> jaReagiu = new HashSet<int>(); readonly Queue<int> ordemReagiu = new Queue<int>();
        float proxPercepcao, ultimoPanico = -99f, proxGrupo;
        bool eraAtingido, eraCaido, temPendente;
        IdTarefa pendTarefa; EventoUrbano pendEvento; float pendQuando, pendTempo; int pendPrioridade;

        public Personalidade Personalidade => c?.pers;
        public ContextoNpc Contexto => c;
        public TarefaNpc Atual => atual;
        public bool Ocupado => atual != null || temPendente;
        // Livre para cenário/ambiente: sem reação, sem conversa, sem irritação, sem briga.
        public bool Livre => c != null && !Ocupado && !(c.vida != null && (c.vida.Conversando || c.vida.Irritacao >= 0.3f || VidaFugindo()))
                             && !(reacao != null && reacao.Ativo) && !(revide != null && revide.Ativo);

        void OnEnable() { Todos.Add(this); }
        void OnDisable()
        {
            Todos.Remove(this);
            if (atual != null && c != null) { atual.Terminar(c); c.Restaurar(); atual = null; }
            RelacoesGrupos.Esquecer(gameObject);
        }

        bool Preparar()
        {
            if (c != null) return true;
            var vida = GetComponent<VidaNpc>();
            if (vida == null || vida.ficha == null) return false;
            var av = GetComponent<Avatares.AvatarJogador>();
            var pers = Personalidade.DaFicha(vida.ficha, av != null ? av.alturaAlvo : 0f);
            TabelaPersonalidades.Aplicar(pers);
            c = new ContextoNpc
            {
                go = gameObject, t = transform, m = GetComponent<Morador>(), p = GetComponent<Personagem>(), nav = GetComponent<NavegacaoNpc>(),
                vida = vida, gestos = GetComponent<GestosNpc>(), agenda = GetComponent<AgendaNpc>(), ag = GetComponent<NavMeshAgent>(),
                pers = pers, par = ParametrosIaNpc.Atual, rnd = new System.Random(gameObject.GetInstanceID() ^ (int)(Time.realtimeSinceStartup * 1000f))
            };
            RelacoesGrupos.Registrar(gameObject, pers.grupo);
            proxPercepcao = Time.time + (float)c.rnd.NextDouble() * c.par.intervaloPercepcao;   // espalha os NPCs pelos quadros
            return true;
        }

        void AtualizarGrupo()
        {
            if (Time.time < proxGrupo) return;
            proxGrupo = Time.time + 2f;
            c.grupo = GetComponent<GrupoNpc>();
            bool chefe = false;
            if (c.nav != null) foreach (var g in GrupoNpc.todos) if (g != null && g.chefe == c.nav) { chefe = true; break; }
            c.Ligar(chefe);
            if (c.agenda == null) c.agenda = GetComponent<AgendaNpc>();
            if (c.nav == null) c.nav = GetComponent<NavegacaoNpc>();
            if (c.ag == null) c.ag = GetComponent<NavMeshAgent>();
        }

        static System.Reflection.FieldInfo campoFugindo;
        bool VidaFugindo()
        {
            if (c?.vida == null) return false;
            if (campoFugindo == null) campoFugindo = typeof(VidaNpc).GetField("fugindo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return campoFugindo != null && (bool)campoFugindo.GetValue(c.vida);
        }

        void Update()
        {
            if (!Preparar()) return;
            AtualizarGrupo();
            if (reacao == null) reacao = GetComponent<ReacaoNpc>();
            if (revide == null) revide = GetComponent<RevideNpc>();
            MonitorarCorpo();

            // o corpo está com a ReacaoNpc/RevideNpc (apanhando/brigando): larga a reação atual
            if ((reacao != null && reacao.Ativo) || (revide != null && revide.Ativo))
            {
                if (atual != null) { atual.Terminar(c); c.Restaurar(); atual = null; }
                temPendente = false;
                return;
            }

            if (Time.time >= proxPercepcao) { proxPercepcao = Time.time + c.par.intervaloPercepcao; Perceber(); }
            if (temPendente && Time.time >= pendQuando) { temPendente = false; Comecar(pendTarefa, pendEvento, pendTempo, pendPrioridade); }

            if (atual != null)
            {
                if (atual.Atualizar(c, Time.deltaTime) == EstadoTarefa.Concluida) { atual.Terminar(c); c.Restaurar(); atual = null; }
                else if (c.olharPara.HasValue && c.p != null) c.p.alvoOlhar = c.olharPara;   // sobrepõe o olhar do VidaNpc
            }
        }

        // Anuncia o que acontece com o próprio corpo (sem precisar mexer no Golpes.cs/ReacaoNpc.cs).
        void MonitorarCorpo()
        {
            bool at = reacao != null && reacao.Ativo, caido = reacao != null && reacao.Caido;
            if (at && !eraAtingido)
            {
                var jog = FindJogador();
                EventosUrbanos.Anunciar(TipoEvento.GolpeVisto, transform.position, jog, gameObject);
                RelacoesGrupos.MudarReputacao(c.pers.slug, -0.25f);       // NPC-15 bônus: apanhar do Digo derruba a relação
            }
            if (caido && !eraCaido) EventosUrbanos.Anunciar(TipoEvento.Ferido, transform.position, null, gameObject);   // NPC-19
            eraAtingido = at; eraCaido = caido;
        }

        static Jogador jogCache;
        static GameObject FindJogador() { if (jogCache == null) jogCache = FindFirstObjectByType<Jogador>(); return jogCache != null ? jogCache.gameObject : null; }

        void Lembrar(int id)
        {
            if (!jaReagiu.Add(id)) return;
            ordemReagiu.Enqueue(id);
            while (ordemReagiu.Count > 48) jaReagiu.Remove(ordemReagiu.Dequeue());
        }

        void Perceber()
        {
            var olhos = transform.position + Vector3.up * c.par.alturaOlhos;
            var frente = c.m != null ? Tri.Frente(c.m.Yaw) : transform.forward;
            int n = EventosUrbanos.Perceber(gameObject, olhos, frente, c.par.campoVisao, Tri.MascaraCenario, percebidos);
            if (n == 0) return;
            bool policial = c.pers.arquetipo == ArquetipoNpc.Policial;
            int melhor = -1;
            for (int i = 0; i < n; i++)
            {
                var e = percebidos[i].evento;
                if (e.crime) Testemunhas.Viu(e, gameObject, policial);                 // POL-03
                if (jaReagiu.Contains(e.id)) continue;
                if (e.vitima == gameObject && (e.tipo == TipoEvento.GolpeVisto || e.tipo == TipoEvento.Ferido || e.tipo == TipoEvento.LevouGolpe) && c.vida != null) continue;   // apanhar/cair: VidaNpc.DepoisDeApanhar decide
                if (melhor < 0 || EventosUrbanos.Vence(e, percebidos[melhor].evento)) melhor = i;
            }
            if (melhor < 0) return;
            var ev = percebidos[melhor].evento; float dist = percebidos[melhor].distancia;
            Lembrar(ev.id);

            int prioAtual = atual != null ? atual.prioridade : temPendente ? pendPrioridade : -1;
            if (prioAtual >= 0 && ev.prioridade <= prioAtual) return;                     // NPC-03: só maior interrompe
            if (ev.vitima != gameObject && violenciaPertoFicaComVidaNpc && (ev.tipo == TipoEvento.Briga || ev.tipo == TipoEvento.GolpeVisto) && dist <= raioViolenciaVidaNpc) return;
            if (c.vida != null && c.vida.Conversando && ev.prioridade < 40) return;
            if (VidaFugindo() && ev.prioridade < 60) return;
            Decidir(ev);
        }

        void Decidir(in EventoUrbano e)
        {
            var slug = c.pers.slug;
            var relAutor = e.autor != null ? RelacoesGrupos.Relacao(gameObject, e.autor, slug) : NivelRelacao.Neutro;
            int evGta = Decisores.EventoGta(e.tipo);
            bool testemunha = e.vitima != gameObject && !TabelaEventos.EhDireto(e.tipo);
            bool membro = c.grupo != null && c.grupo.isActiveAndEnabled;
            IdTarefa tarefa = IdTarefa.Nada; bool decidiu = false; float tempo = 0f;

            if (testemunha && (evGta == Decisores.EvBriga || evGta == Decisores.EvAgressao || evGta == Decisores.EvCorpo || evGta == Decisores.EvArmaApontada))
            {
                // [inferido] o .ped de agressão/corpo vale quando a VÍTIMA é conhecida (gosta/respeita): defende o amigo, socorre o conhecido.
                var relVitima = e.vitima != null ? RelacoesGrupos.Relacao(gameObject, e.vitima, slug) : NivelRelacao.Neutro;
                bool conhecido = relVitima == NivelRelacao.Gosta || relVitima == NivelRelacao.Respeito;
                if (conhecido && evGta != Decisores.EvArmaApontada)
                    decidiu = Decisores.Decidir(c.pers, evGta, evGta == Decisores.EvCorpo ? relVitima : relAutor, true, membro, c.rnd, out tarefa);
            }
            else if (evGta >= 0) decidiu = Decisores.Decidir(c.pers, evGta, relAutor, true, membro, c.rnd, out tarefa);

            if (decidiu && (tarefa == IdTarefa.ContornarFogo || tarefa == IdTarefa.ContornarCarro || tarefa == IdTarefa.ContornarObjeto || tarefa == IdTarefa.DesviarPedestre))
                decidiu = false;                                                          // desvio fica com o NavMesh; o choque decide o resto
            var choque = TabelaEventos.Choque(e.tipo);
            tempo = Mathf.Lerp(choque.assistirMin, choque.assistirMax, (float)c.rnd.NextDouble());
            if (!decidiu)
            {
                bool autorJogador = e.autor != null && RelacoesGrupos.GrupoDe(e.autor) == GrupoPed.Jogador;
                tarefa = Decisores.DecidirChoque(c.pers, e.tipo, autorJogador, false, c.rnd, out tempo);
            }

            // NPC-08: membro de grupo repassa ao líder
            if (tarefa == IdTarefa.RepassarLider)
            {
                var lider = c.grupo != null && c.grupo.chefe != null ? c.grupo.chefe.GetComponent<CerebroNpc>() : null;
                if (lider != null) lider.ReceberDoGrupo(e);
                else tarefa = IdTarefa.SairApressado;
                if (lider != null) return;
            }

            // NPC-11/29: quem tem o estilo "ligar pra alguém" troca olhar/assistir/sair por ligar — P = soc·(1−cor)·0,5 (x2: só quem tem o estilo)
            if (e.crime && c.pers.Tem(ReacaoCrime.LigarPraAlguem) && !Testemunhas.FoiDenunciado(e.id) && c.gestos != null &&
                (tarefa == IdTarefa.Olhar || tarefa == IdTarefa.Assistir || tarefa == IdTarefa.SairApressado || tarefa == IdTarefa.IrVer) &&
                c.rnd.NextDouble() < c.pers.soc * (1f - c.pers.cor))
                tarefa = IdTarefa.ChamarPolicia;

            if (c.Sentado && tarefa != IdTarefa.Nada) tarefa = IdTarefa.Olhar;          // sentado/em casa: só vira a cabeça (levantar = outra animação)
            if (depurar) Debug.Log($"[Cérebro] {name}: {e.tipo} (prio {e.prioridade}, rel {relAutor}) → {tarefa}");
            if (tarefa == IdTarefa.Nada) return;

            bool fuga = tarefa == IdTarefa.FugirChoque || tarefa == IdTarefa.FugirEntidade || tarefa == IdTarefa.FugirPonto;
            Agendar(tarefa, e, tempo, e.prioridade, fuga ? c.par.atrasoFuga : c.par.atrasoReacao);   // NPC-13: 0,5 s (fuga 0,25 s)
        }

        void Agendar(IdTarefa t, in EventoUrbano e, float tempo, int prioridade, float atraso)
        {
            temPendente = true; pendTarefa = t; pendEvento = e; pendTempo = tempo; pendPrioridade = prioridade;
            pendQuando = Time.time + atraso * (0.8f + (float)c.rnd.NextDouble() * 0.4f);
        }

        void Comecar(IdTarefa id, in EventoUrbano e, float tempo, int prioridade)
        {
            var nova = FabricaTarefas.Criar(id, c, e, tempo);
            if (nova == null) return;
            nova.prioridade = prioridade; nova.evento = e;
            Forcar(nova);
            bool fuga = id == IdTarefa.FugirChoque || id == IdTarefa.FugirEntidade || id == IdTarefa.FugirPonto;
            // NPC-13 multidão em camadas: quem foge vira um evento "viu alguém em pânico" (ev 65, prioridade 13) para os vizinhos
            if (fuga && Time.time - ultimoPanico > c.par.intervaloPanico)
            {
                ultimoPanico = Time.time;
                EventosUrbanos.Anunciar(TipoEvento.Panico, transform.position, gameObject, null);
            }
            // NPC-08: o líder leva o grupo junto (foge, sai, encara)
            if (fuga || id == IdTarefa.SairApressado || id == IdTarefa.Revidar || id == IdTarefa.SacudirPunho || id == IdTarefa.IrVer)
                foreach (var g in GrupoNpc.todos)
                    if (g != null && c.nav != null && g.chefe == c.nav && g.GetComponent<CerebroNpc>() is CerebroNpc cb && cb != this)
                        cb.AplicarDoLider(id == IdTarefa.Revidar ? IdTarefa.SacudirPunho : id, e, tempo);
        }

        /// <summary>Põe uma tarefa no lugar da atual (DesvioNpc, PontoCenario, AmbienteNpc e outras frentes usam).</summary>
        public void Forcar(TarefaNpc nova)
        {
            if (c == null || nova == null) return;
            if (atual != null) { atual.Terminar(c); c.Restaurar(); }
            atual = nova;
            atual.Iniciar(c);
        }

        /// <summary>Tenta pôr uma tarefa respeitando a prioridade (só entra se vencer a atual).</summary>
        public bool Tentar(TarefaNpc nova, int prioridade)
        {
            if (c == null || nova == null) return false;
            if (atual != null && !atual.PodeAbortar(prioridade)) return false;
            if (temPendente && pendPrioridade >= prioridade) return false;
            nova.prioridade = prioridade; Forcar(nova); return true;
        }

        /// <summary>NPC-08: um membro do grupo repassou o evento; o líder decide como se fosse com ele.</summary>
        public void ReceberDoGrupo(EventoUrbano e)
        {
            if (c == null) return;
            if (atual != null && !atual.PodeAbortar(e.prioridade)) return;
            Lembrar(e.id);
            Decidir(e);
        }

        /// <summary>NPC-08: o líder decidiu; o membro faz o mesmo (com o seu próprio atraso).</summary>
        public void AplicarDoLider(IdTarefa id, EventoUrbano e, float tempo)
        {
            if (c == null) return;
            if (atual != null && !atual.PodeAbortar(e.prioridade)) return;
            Lembrar(e.id);
            Agendar(id, e, tempo, e.prioridade, c.par.atrasoReacao);
        }
    }
}
