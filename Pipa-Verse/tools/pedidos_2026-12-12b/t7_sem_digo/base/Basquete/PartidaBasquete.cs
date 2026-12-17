using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PipaVerse.Quadras
{
    /// <summary>
    /// Os moradores que jogam na quadra da Praça do Vento (16/10/2026, Eduardo: "quando estivermos uma quadra de distância da praça
    /// os NPCs que ficam jogando aparecem; quando chegarmos na quadra aparece a opção de jogar com os NPCs").
    /// - A ~110 m da quadra (de dia) até 6 moradores Genies jogam entre si (meia quadra, regra de rua) e até 2 torcem no banco.
    /// - Entrando na quadra: painel com 3×3 até 21, 2×2 até 15, 1×1 até 11, treinar sozinho (eles seguem na outra cesta) e só assistir.
    /// - Regras (3×3 FIBA/rua): cesta de dentro = 1, de trás da linha = 2; posse de 12 s; depois de cesta, rebote de defesa ou roubo a
    ///   bola tem que ir para trás da linha de 3 antes do arremesso; falta na infiltração errada = lance livre.
    /// - IA: com a bola infiltra, arremessa aberto, passa para quem está livre, dribla/protege/finta pressionado; sem a bola vai para os
    ///   pontos (alas, cantos, cabeça), pede a bola, faz corta-luz e vai para o rebote; na defesa marca entre o homem e a cesta, contesta,
    ///   dá toco, tenta roubo e faz box out. Todas as 49 animações aprovadas entram (comemorar, bate-mão, lamentar, torcer, cair na falta…).
    /// </summary>
    public class PartidaBasquete : MonoBehaviour
    {
        enum Modo { Nada, Ambiente, Treino, Assistir, Jogo }
        enum Fase { Posicionar, Jogando, Lance, Fim }

        class Recruta
        {
            public Morador m; public Avatares.AvatarJogador av; public CorpoNpcBasquete corpo; public Atleta a; public IA ia;
            public bool agenda, vida, gestos, nav, cc, rota; public Vector3 pos0; public float yaw0;
            public bool torcida;
        }
        class IA
        {
            public float prox, trocaSpot, telaAte, pedirEm, reagiuEm = -9f; public int spot; public bool mordeu, boxOut;
            public Vector3 alvo; public bool correr; public string plano; public float planoAte;
        }

        const float RAIO_APARECER = 110f, RAIO_SUMIR = 170f, POSSE = 12f;
        static readonly string[] Arremessos = { "arremesso", "arremesso_3", "lance_livre", "bandeja", "euro_step", "gancho", "fadeaway", "step_back", "enterrada_1mao", "enterrada_2maos" };
        static readonly Vector2[] Pontos = { new Vector2(0f, 7.4f), new Vector2(-5.0f, 5.4f), new Vector2(5.0f, 5.4f), new Vector2(-6.9f, 1.2f), new Vector2(6.9f, 1.2f),
                                             new Vector2(-2.5f, 4.4f), new Vector2(2.5f, 4.4f), new Vector2(-2.0f, 1.0f), new Vector2(2.0f, 1.0f) };

        Basquete jog; QuadraBasquete Q;
        readonly List<Recruta> npcs = new List<Recruta>();
        readonly List<Atleta>[] times = { new List<Atleta>(), new List<Atleta>() };
        Modo modo = Modo.Nada; Fase fase;
        Cesta cesta; Bola bolaJogo, bolaTreino;
        int posse = -1; float cestaEm = -9f; float relogio = POSSE; readonly bool[] levar = new bool[2]; readonly int[] placar = new int[2]; int alvoPontos = 21; int tamanho;
        bool levarNoArremesso; float faseAte, proximoRecrutar, inicioFase;
        Atleta faltaEm; float faltaHora; Atleta lanceDe; int pontosTreino; bool painelVisita;
        readonly Dictionary<Atleta, string> proximo = new Dictionary<Atleta, string>();
        readonly HashSet<Atleta> tocoDe = new HashSet<Atleta>();
        Transform banco;

        public bool PainelAberto { get; private set; }
        public bool Assistindo => modo == Modo.Assistir;
        public bool EmPartida => modo == Modo.Jogo;
        public string Texto => modo == Modo.Jogo ? $"Você {placar[0]} × {placar[1]} Eles  ·  até {alvoPontos}  ·  X sai" + (posse >= 0 ? $"  ·  posse {Mathf.CeilToInt(relogio)} s" : "") +
                                                   (posse == 0 && levar[0] ? "  ·  LEVE PARA TRÁS DA LINHA" : "") + "  ·  " :
                               modo == Modo.Treino || modo == Modo.Nada ? $"Treino  ·  {pontosTreino} pontos  ·  " : "";

        public void Ligar(Basquete b, QuadraBasquete q)
        {
            jog = b; Q = q; Q.AoCesta += AoCesta;
            if (b.Eu != null) { b.Eu.AoSoltar = AoSoltar; b.Eu.AoToque = AoToque; b.Eu.AoFimClipe = AoFimClipe; }
        }
        void OnDestroy() { if (Q != null) Q.AoCesta -= AoCesta; Encerrar(); }

        static Vector3 H(Vector3 v) { v.y = 0f; return v; }
        Vector3 CentroQuadra => Q.Chao(0f, 0f);
        Vector3 Aro => cesta.Mundo(Q.quadra);
        Vector3 AroChao { get { var a = Aro; a.y = CentroQuadra.y; return a; } }
        float DArc(Vector3 p) => H(p - Aro).magnitude;
        Vector3 Ponto(int i) { var p = Pontos[i % Pontos.Length]; return Q.DaCesta(cesta, p.x, p.y); }
        IEnumerable<Atleta> Todos => times[0].Concat(times[1]);
        List<Atleta> Adv(Atleta a) => a.time == 0 ? times[1] : times[0];
        List<Atleta> Comp(Atleta a) => a.time == 0 ? times[0] : times[1];
        Recruta R(Atleta a) { foreach (var r in npcs) if (r.a == a) return r; return null; }
        static bool EhArremesso(Acao a) => a != null && System.Array.IndexOf(Arremessos, a.nome) >= 0;
        float Abertura(Atleta a) { float d = 99f; foreach (var o in Adv(a)) d = Mathf.Min(d, H(o.Pos - a.Pos).magnitude); return d; }
        bool LinhaLivre(Vector3 p0, Vector3 p1, List<Atleta> contra, float folga = 0.6f)
        {
            p0.y = p1.y = 0f; var d = p1 - p0; float L = d.magnitude; if (L < 0.1f) return true; d /= L;
            foreach (var o in contra) { var v = H(o.Pos) - p0; float t = Mathf.Clamp(Vector3.Dot(v, d), 0f, L); if ((v - d * t).magnitude < folga && t > 0.4f) return false; }
            return true;
        }

        // ================================================================== laço
        void Update()
        {
            if (jog == null || Q == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            float dc = H(jog.transform.position - CentroQuadra).magnitude;
            bool dia = CicloDiaNoite.Instancia == null || CicloDiaNoite.Noite < 0.5f;
            if (modo == Modo.Nada && dc < RAIO_APARECER && dia && Time.time >= proximoRecrutar) { proximoRecrutar = Time.time + 3f; ComecarAmbiente(); }
            if (modo != Modo.Nada && (dc > RAIO_SUMIR || (!dia && modo == Modo.Ambiente))) Encerrar();
            if (npcs.Count == 0 && modo != Modo.Jogo) { if (modo == Modo.Ambiente || modo == Modo.Assistir) modo = Modo.Nada; }

            if (cesta != null && (modo == Modo.Ambiente || modo == Modo.Jogo || modo == Modo.Treino || modo == Modo.Assistir)) Regras(dt);
            foreach (var r in npcs.ToArray())
            {
                if (r.m == null || !r.corpo.Pronto) { Soltar(r); npcs.Remove(r); continue; }
                var cmd = r.torcida ? new Cmd() : Pensar(r, dt);
                r.a.Passo(dt, cmd);
            }
            Separar();
            ConferirPasses();
            ConferirFalta();
        }

        // ================================================================== moradores
        List<(Morador m, Avatares.AvatarJogador av, float nota)> Candidatos()
        {
            var cands = new List<(Morador, Avatares.AvatarJogador, float)>();
            var centro = CentroQuadra;
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                if (m == null || m.info == null || m.info.kind != "pedestre" || m.NoBanco || m.rotaPropria) continue;
                if (npcs.Any(r => r.m == m)) continue;
                var av = m.GetComponent<Avatares.AvatarJogador>(); if (av == null || !av.Pronto || av.Raiz == null) continue;
                if (m.GetComponent<GrupoNpc>() != null) continue;
                var ag = m.GetComponent<AgendaNpc>(); if (ag != null && (ag.Escondido || ag.Sentado)) continue;
                if ((m.GetComponent<ReacaoNpc>() is ReacaoNpc rc && rc.Ativo) || (m.GetComponent<RevideNpc>() is RevideNpc rv && rv.Ativo)) continue;
                float dist = Vector3.Distance(m.transform.position, centro); if (dist > 260f) continue;
                var f = m.GetComponent<VidaNpc>()?.ficha;
                if (f != null && f.ene <= 0.3f) continue;                       // idoso não joga (mesma regra da AgendaNpc)
                if (m.name.ToLowerInvariant().Contains("idos")) continue;
                float h = av.alturaAlvo > 0.5f ? av.alturaAlvo : 1.6f;
                float nota = (h >= 1.45f ? 60f : 20f) + (f != null ? f.ene * 30f + f.cor * 10f : 15f) - dist * 0.1f;
                cands.Add((m, av, nota));
            }
            return cands.OrderByDescending(c => c.Item3).ToList();
        }

        Recruta Recrutar(Morador m, Avatares.AvatarJogador av)
        {
            var r = new Recruta { m = m, av = av, pos0 = m.transform.position, yaw0 = m.Yaw, rota = m.rotaPropria };
            var ag = m.GetComponent<AgendaNpc>(); var vi = m.GetComponent<VidaNpc>(); var ge = m.GetComponent<GestosNpc>(); var na = m.GetComponent<NavegacaoNpc>(); var cc = m.GetComponent<CharacterController>();
            r.agenda = ag != null && ag.enabled; r.vida = vi != null && vi.enabled; r.gestos = ge != null && ge.enabled; r.nav = na != null && na.enabled; r.cc = cc != null && cc.enabled;
            if (ge != null) { ge.Parar(); ge.enabled = false; }
            if (ag != null) ag.enabled = false;
            if (vi != null) vi.enabled = false;
            if (na != null) { na.Suspender(true); na.enabled = false; }
            if (cc != null) cc.enabled = false;
            m.rotaPropria = true;
            r.corpo = m.GetComponent<CorpoNpcBasquete>() ?? m.gameObject.AddComponent<CorpoNpcBasquete>(); r.corpo.Iniciar(m);
            if (m.TryGetComponent<Personagem>(out var pgB)) pgB.NovoDono();   // 04/12/2026 (N5): dono novo para a guarda
            var f = vi?.ficha;
            r.a = new Atleta(r.corpo, false, m.name) { habilidade = Mathf.Clamp01(0.35f + (f != null ? f.cor * 0.25f + f.cur * 0.2f + f.ene * 0.2f : 0.3f)), rapidez = Mathf.Lerp(0.85f, 1.12f, f?.ene ?? 0.5f) };
            r.ia = new IA { spot = npcs.Count };
            r.a.AoSoltar = AoSoltar; r.a.AoToque = AoToque; r.a.AoFimClipe = AoFimClipe;
            npcs.Add(r);
            return r;
        }

        void Soltar(Recruta r)
        {
            if (r.a != null) { if (r.a.bola != null) { r.a.bola.dono = null; r.a.PerdeuBola(); } r.a.PararTudo(); }
            if (r.m == null) return;
            r.corpo?.Parar();
            var ag = r.m.GetComponent<AgendaNpc>(); var vi = r.m.GetComponent<VidaNpc>(); var ge = r.m.GetComponent<GestosNpc>(); var na = r.m.GetComponent<NavegacaoNpc>(); var cc = r.m.GetComponent<CharacterController>();
            r.m.rotaPropria = r.rota;
            if (cc != null) cc.enabled = r.cc;
            if (na != null) { na.enabled = r.nav; if (r.nav) na.Suspender(false); }
            if (vi != null) vi.enabled = r.vida;
            if (ge != null) ge.enabled = r.gestos;
            if (ag != null) ag.enabled = r.agenda;
            try { r.m.GetComponent<Personagem>()?.Tocar("idle_peso", 0.3f); } catch (System.Exception) { }
        }

        void ComecarAmbiente()
        {
            var c = Candidatos();
            if (npcs.Count + c.Count < 2) return;
            foreach (var x in c.Take(8 - npcs.Count)) Recrutar(x.m, x.av);
            // cesta do jogo deles: a mais longe do jogador (ele chega pela outra metade)
            var c0 = Q.CestaDoLado(1); var c1 = Q.CestaDoLado(-1);
            cesta = c0 == null ? c1 : c1 == null ? c0 : (DistMundo(c0) > DistMundo(c1) ? c0 : c1);
            modo = Modo.Ambiente; painelVisita = false;
            MontarTimes(null, 3);
            foreach (var r in npcs) if (!r.torcida) r.corpo.Colocar(Ponto(r.ia.spot) + Random.insideUnitSphere.WithY(0f) * 0.5f, Tri.YawDe(H(Aro - Ponto(r.ia.spot))));
            bolaJogo = bolaJogo ?? Q.NovaBola(Ponto(0) + Vector3.up * 1f);
            Comecar(21);
            Debug.Log($"[Basquete] moradores jogando: {string.Join(", ", npcs.Select(r => r.m.name + (r.torcida ? " (torcida)" : "")))}");
        }
        float DistMundo(Cesta c) => H(c.Mundo(Q.quadra) - jog.transform.position).magnitude;

        /// <summary>Times: com o jogador (k contra k) ou só moradores (até 3×3); quem sobra vai torcer no banco.</summary>
        void MontarTimes(Atleta eu, int k)
        {
            times[0].Clear(); times[1].Clear();
            var livres = npcs.ToList();
            foreach (var r in npcs) { if (r.torcida) r.a.PararTudo(); r.torcida = false; r.a.time = -1; }
            if (eu != null) { eu.time = 0; times[0].Add(eu); livres = livres.OrderBy(r => H(r.a.Pos - eu.Pos).magnitude).ToList(); }
            int n = eu != null ? k : Mathf.Min(3, livres.Count / 2);
            int i = 0;
            foreach (var r in livres)
            {
                int t = eu != null ? (times[0].Count < n ? 0 : 1) : (i % 2);
                if (times[t].Count >= n) t = 1 - t;
                if (times[t].Count >= n) { r.torcida = true; continue; }
                r.a.time = t; times[t].Add(r.a); r.ia.spot = times[t].Count; i++;
            }
            int lugar = 0;
            foreach (var r in npcs) if (r.torcida) Torcer(r, lugar++);
            tamanho = n;
        }

        void Torcer(Recruta r, int i)
        {
            r.a.PararTudo(); if (r.a.bola != null) { r.a.bola.dono = null; r.a.PerdeuBola(); }
            CriarBanco();
            bool sentado = i % 2 == 0;
            float z = (i / 2) * 0.9f - 0.45f + (sentado ? 0f : 0.2f);
            var p = Q.Chao(8.3f + (sentado ? 0f : 0.5f), z); float yaw = Tri.YawDe(H(Q.Chao(0f, z) - p));
            r.a.Ficar(sentado ? "torcer_sentado" : "torcer_em_pe", p, yaw);
        }

        void CriarBanco()
        {
            if (banco != null) return;
            // assento a 0,42 m na escala do Blender (0,32 m), atrás de quem senta (o quadril fica 5 cm atrás da origem do clipe)
            float alt = 0.42f * (Dados.AltAro / 3.05f);
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Banco_torcida_basquete";
            banco = g.transform; banco.SetParent(Q.quadra, false);
            banco.localPosition = new Vector3(8.42f, Q.chaoLocal + alt / 2f, 0f); banco.localScale = new Vector3(0.34f, alt, 2.6f);
            g.GetComponent<Renderer>().sharedMaterial = QuadraBasquete.Material(new Color(0.55f, 0.38f, 0.22f));
        }

        public void Encerrar()
        {
            foreach (var r in npcs.ToArray()) Soltar(r);
            npcs.Clear(); times[0].Clear(); times[1].Clear(); proximo.Clear();
            if (jog != null && jog.Eu != null) jog.Eu.time = -1;
            if (bolaJogo != null && Q != null) { Q.RemoverBola(bolaJogo); bolaJogo = null; }
            modo = Modo.Nada; PainelAberto = false; posse = -1;
        }

        // ================================================================== painel
        public void JogadorEntrou() { if ((modo == Modo.Ambiente) && !painelVisita) AbrirPainel(); }

        public void JogadorSaiu()
        {
            painelVisita = false;
            if (modo == Modo.Jogo) { jog.Aviso("Você saiu da quadra: partida encerrada", "ruim"); VoltarAoAmbiente(); }
            if (modo == Modo.Treino || modo == Modo.Assistir) VoltarAoAmbiente();
            if (bolaTreino != null) { Q.RemoverBola(bolaTreino); bolaTreino = null; }
        }

        void VoltarAoAmbiente()
        {
            if (npcs.Count < 2) { modo = Modo.Nada; return; }
            if (jog.Eu != null) { jog.Eu.time = -1; if (jog.Eu.bola == bolaJogo && bolaJogo != null) { bolaJogo.dono = null; jog.Eu.PerdeuBola(); } }
            modo = Modo.Ambiente; MontarTimes(null, 3); Comecar(21);
        }

        /// <summary>X: sai da partida no meio (os moradores voltam a jogar entre eles).</summary>
        public void SairDoJogo()
        {
            if (modo != Modo.Jogo) return;
            jog.Aviso("Você saiu do jogo", "neutro"); VoltarAoAmbiente(); modo = npcs.Count > 0 ? Modo.Assistir : Modo.Nada;
        }

        public void AbrirPainel()
        {
            if (PainelAberto || jog.Perguntar == null) return;
            int n = npcs.Count;
            string Op(string t, int precisa) => n >= precisa ? t : $"{t} (faltam {precisa - n})";
            var ops = new[] { Op("3×3 até 21", 5), Op("2×2 até 15", 3), Op("1×1 até 11", 1), "Treinar sozinho", n > 0 ? "Só assistir" : "Agora não" };
            PainelAberto = true; painelVisita = true;
            jog.Perguntar(n > 0 ? "Tem gente jogando aqui. Bora?" : "Ninguém jogando agora. Quer treinar?", ops, Escolheu);
        }

        void Escolheu(int k)
        {
            PainelAberto = false;
            int[] precisa = { 5, 3, 1 }; int[] tam = { 3, 2, 1 }; int[] alvo = { 21, 15, 11 };
            if (k <= 2)
            {
                if (npcs.Count < precisa[k]) { jog.Aviso($"Não tem gente suficiente para {tam[k]}×{tam[k]} agora", "ruim"); modo = npcs.Count > 0 ? Modo.Assistir : Modo.Nada; return; }
                if (bolaTreino != null) { Q.RemoverBola(bolaTreino); bolaTreino = null; }
                if (cesta == null) cesta = Q.CestaDoLado(1);
                modo = Modo.Jogo; MontarTimes(jog.Eu, tam[k]);
                if (bolaJogo == null) bolaJogo = Q.NovaBola(Ponto(0) + Vector3.up);
                Comecar(alvo[k]);
                jog.Aviso($"{tam[k]}×{tam[k]} até {alvo[k]}: cesta 1, de trás da linha 2", "bom");
            }
            else if (k == 3)
            {
                modo = npcs.Count > 1 ? Modo.Treino : Modo.Nada;
                if (bolaTreino == null) bolaTreino = Q.NovaBola(jog.transform.position + Tri.Frente(jog.Eu.Yaw) * 0.8f + Vector3.up * 0.5f);
                pontosTreino = 0;
            }
            else modo = npcs.Count > 0 ? Modo.Assistir : Modo.Nada;
        }

        // ================================================================== consultas do jogador
        public Bola BolaParaMim(Atleta eu)
        {
            if (modo == Modo.Jogo) return bolaJogo;
            if (modo == Modo.Assistir || modo == Modo.Ambiente && painelVisita == false) return null;
            if (bolaTreino == null) bolaTreino = Q.NovaBola(jog.transform.position + Tri.Frente(eu.Yaw) * 0.8f + Vector3.up * 0.5f);
            return bolaTreino;
        }

        public Cesta CestaPara(Atleta a)
        {
            if (modo == Modo.Jogo && cesta != null) return cesta;
            Cesta melhor = null; float d = 99f;
            foreach (var c in Q.cestas) { if (c.baixa) continue; float x = H(c.Mundo(Q.quadra) - a.Pos).magnitude; if (x < d) { d = x; melhor = c; } }
            return melhor;
        }

        public Atleta CompanheiroPara(Atleta a)
        {
            if (modo != Modo.Jogo || a.time < 0) return null;
            Atleta melhor = null; float nota = -99f; var f = Tri.Frente(a.Yaw);
            foreach (var c in Comp(a))
            {
                if (c == a) continue;
                var d = H(c.Pos - a.Pos); float n = Abertura(c) * 1.5f + Vector3.Dot(d.normalized, f) * 2f - d.magnitude * 0.15f;
                if (n > nota) { nota = n; melhor = c; }
            }
            return melhor;
        }

        public float Contestacao(Atleta a)
        {
            if (a.time < 0) return 0f;
            return 1f - Mathf.Clamp01((Abertura(a) - 0.6f) / 1.4f);
        }

        public void Arremessou(Atleta a, string nome)
        {
            if (a.time >= 0) { relogio = POSSE; levarNoArremesso = levar[a.time]; }
            if (modo == Modo.Jogo && (nome == "bandeja" || nome == "euro_step" || nome == "gancho") && Abertura(a) < 0.7f && Random.value < 0.15f)
            { faltaEm = a; faltaHora = Time.time; }
        }

        public void Fintou(Atleta a)
        {
            foreach (var o in Adv(a))
            {
                var r = R(o); if (r == null || H(o.Pos - a.Pos).magnitude > 1.8f || o.Ocupado) continue;
                if (Random.value < 0.55f - r.a.habilidade * 0.3f) { o.Unico("contestar", Atleta.Fim.Livre); r.ia.mordeu = true; }
            }
        }

        public void TentouToco(Atleta a) { tocoDe.Add(a); }

        public void PediuBola(Atleta a)
        {
            if (modo != Modo.Jogo) return;
            foreach (var c in Comp(a)) { var r = R(c); if (r != null && c.TemBola) r.ia.pedirEm = Time.time; }
        }

        // ================================================================== regras
        void Comecar(int alvo)
        {
            alvoPontos = alvo; placar[0] = placar[1] = 0; fase = Fase.Posicionar; faseAte = Time.time + 2.5f; inicioFase = Time.time;
            posse = -1; levar[0] = levar[1] = false; faltaEm = null; lanceDe = null;
            if (bolaJogo != null && bolaJogo.dono != null) { bolaJogo.dono.PerdeuBola(); bolaJogo.dono = null; }
            if (bolaJogo != null) { bolaJogo.t.position = Ponto(0) + Vector3.up * 0.3f; bolaJogo.v = Vector3.zero; }
        }

        void Regras(float dt)
        {
            if (bolaJogo == null || (modo != Modo.Jogo && modo != Modo.Ambiente && modo != Modo.Treino && modo != Modo.Assistir)) return;
            if (times[0].Count == 0 || times[1].Count == 0) return;
            switch (fase)
            {
                case Fase.Posicionar:
                    if (Time.time >= faseAte) Inicio();
                    return;
                case Fase.Fim:
                    if (Time.time >= faseAte)
                    {
                        if (modo == Modo.Jogo) FimDeJogoPainel(); else Comecar(alvoPontos);
                    }
                    return;
            }
            var b = bolaJogo;
            if (b.dono != null && b.dono.time >= 0)
            {
                int t = b.dono.time;
                if (t != posse) { TrocaPosse(t, true); }
                if (levar[t] && DArc(b.dono.Pos) > QuadraBasquete.TRES + 0.15f) levar[t] = false;
            }
            if (posse >= 0 && !(b.Solta && b.emArremesso))
            {
                relogio -= dt;
                if (relogio <= 0f)
                {
                    Aviso("Estourou o tempo de posse!", posse == 0 && modo == Modo.Jogo ? "ruim" : "neutro");
                    if (b.dono != null) { var d = b.dono; d.PerdeuBola(); b.dono = null; b.v = Vector3.up * 1.5f; }
                    TrocaPosse(1 - posse, true);
                }
            }
        }

        void Aviso(string t, string k) { if (modo == Modo.Jogo) jog.Aviso(t, k); }

        void TrocaPosse(int t, bool levarAtras) { posse = t; relogio = POSSE; levar[t] = levarAtras && DArcBola() < QuadraBasquete.TRES + 0.15f; levar[1 - t] = false; }
        float DArcBola() => bolaJogo != null ? DArc(bolaJogo.Pos) : 99f;

        void Inicio()
        {
            fase = Fase.Jogando;
            // bola ao alto entre dois moradores (um de cada time); sem morador num dos times, sorteio e a bola vai para a cabeça
            var j0 = times[0].FirstOrDefault(x => !x.humano); var j1 = times[1].FirstOrDefault(x => !x.humano);
            var top = Ponto(0);
            if (j0 != null && j1 != null && (tamanho >= 2 || modo != Modo.Jogo))
            {
                var dirC = H(Aro - top).normalized; var lado = Vector3.Cross(Vector3.up, dirC);
                float yaw0 = Tri.YawDe(-lado), yaw1 = Tri.YawDe(lado);
                j0.PararTudo(); j1.PararTudo();
                j0.corpo.Colocar(top + lado * 0.55f, yaw0); j1.corpo.Colocar(top - lado * 0.55f, yaw1);
                var vence = Random.value < 0.5f + (j0.habilidade - j1.habilidade) * 0.5f ? j0 : j1; var perde = vence == j0 ? j1 : j0;
                vence.DarBola(bolaJogo); vence.Unico("disputa_salto", Atleta.Fim.Livre, 0f, vence == j0 ? yaw0 : yaw1, vence.Pos);
                perde.Unico("disputa_salto", Atleta.Fim.Livre, 0f, perde == j0 ? yaw0 : yaw1, perde.Pos);
                posse = vence.time; relogio = POSSE; levar[0] = levar[1] = false;
            }
            else
            {
                int t = Random.value < 0.5f ? 0 : 1; var quem = times[t][0];
                if (quem.humano) { bolaJogo.t.position = quem.Pos + Tri.Frente(quem.Yaw) * 0.7f + Vector3.up * 0.3f; bolaJogo.v = Vector3.zero; Aviso("A bola é sua! Pega e leva", "bom"); }
                else quem.DarBola(bolaJogo);
                posse = t; relogio = POSSE; levar[0] = levar[1] = false;
                if (t == 1 && modo == Modo.Jogo) Aviso("A bola começa com eles", "neutro");
            }
        }

        void AoCesta(Cesta c, Bola b)
        {
            if (b == bolaTreino || (modo != Modo.Jogo && b != bolaJogo))
            {
                if (b == bolaTreino) { int p = c.baixa ? 2 : (b.distArremesso >= QuadraBasquete.TRES ? 3 : 2); pontosTreino += p; jog.Aviso(c.baixa ? $"ENTERROU! +{p}" : p == 3 ? "CESTA DE TRÊS! +3" : "Cesta! +2", "bom"); if (b.arremessou != null && !b.arremessou.Ocupado && (p == 3 || c.baixa)) b.arremessou.Unico("comemorar_cesta", Atleta.Fim.Livre); }
                return;
            }
            if (b != bolaJogo || c != cesta || fase != Fase.Jogando) return;
            var quem = b.arremessou; if (quem == null || quem.time < 0) return;
            int t = quem.time;
            if (b.distArremesso < 0f) { placar[t] += 1; Aviso($"Lance livre! +1   {placar[0]} × {placar[1]}", t == 0 ? "bom" : "neutro"); }
            else if (levarNoArremesso) { Aviso("Não valeu: tinha que levar a bola para trás da linha", "ruim"); }
            else
            {
                int pts = b.distArremesso >= QuadraBasquete.TRES ? 2 : 1;
                placar[t] += pts;
                if (faltaEm == quem) faltaEm = null;
                if (modo == Modo.Jogo) jog.Aviso((t == 0 ? (quem.humano ? "Sua cesta" : "Cesta do seu time") : "Cesta deles") + $" +{pts}   {placar[0]} × {placar[1]}", t == 0 ? "bom" : "ruim");
                Comemorar(quem, pts);
            }
            b.arremessou = null; cestaEm = Time.time;
            if (placar[t] >= alvoPontos) { FimDeJogo(t); return; }
            TrocaPosse(1 - t, true);
        }

        void Comemorar(Atleta quem, int pts)
        {
            var rq = R(quem);
            if (rq != null && pts == 2) proximo[quem] = "comemorar_cesta";
            // bate-mão com o companheiro mais perto (morador)
            foreach (var c in Comp(quem))
            {
                if (c == quem || c.humano || c.Ocupado) continue;
                if (H(c.Pos - quem.Pos).magnitude < 3.5f) { c.Unico("bate_mao", Atleta.Fim.Livre, 0f, Tri.YawDe(H(quem.Pos - c.Pos))); break; }
            }
        }

        void FimDeJogo(int vencedor)
        {
            fase = Fase.Fim; faseAte = Time.time + 4.5f;
            if (modo == Modo.Jogo) jog.Aviso(vencedor == 0 ? $"VITÓRIA!  {placar[0]} × {placar[1]}" : $"Eles venceram  {placar[0]} × {placar[1]}", vencedor == 0 ? "bom" : "ruim");
            foreach (var a in Todos)
            {
                if (a.humano) continue;
                if (a.bola != null) { a.bola.dono = null; a.PerdeuBola(); }
                a.PararTudo();
                a.Unico(a.time == vencedor ? "comemorar_cesta" : "lamentar", Atleta.Fim.Livre);
            }
        }

        void FimDeJogoPainel()
        {
            fase = Fase.Posicionar; faseAte = float.MaxValue;
            if (jog.Perguntar == null) { VoltarAoAmbiente(); return; }
            PainelAberto = true;
            jog.Perguntar("Fim de jogo", new[] { "Jogar de novo", "Escolher outro jogo", "Parar" }, k =>
            {
                PainelAberto = false;
                if (k == 0) { MontarTimes(jog.Eu, tamanho); Comecar(alvoPontos); }
                else if (k == 1) { VoltarAoAmbiente(); AbrirPainel(); }
                else { VoltarAoAmbiente(); modo = npcs.Count > 0 ? Modo.Assistir : Modo.Nada; }
            });
        }

        // ================================================================== eventos dos atletas
        void AoSoltar(Atleta a, Acao ac)
        {
            var b = bolaJogo;
            if (ac.nome == "lance_livre" && lanceDe == a && b != null) { b.distArremesso = -1f; lanceDe = null; return; }
            if (ac.nome == "disputa_salto" && b != null)
            {   // o tapa da bola ao alto vai para o companheiro mais perto
                Atleta para = null; float d = 99f;
                foreach (var c in Comp(a)) { if (c == a) continue; float x = H(c.Pos - a.Pos).magnitude; if (x < d) { d = x; para = c; } }
                var alvo = para != null ? para.Pos + Vector3.up * 1.0f : a.Pos + Tri.Frente(a.Yaw) * 2.5f + Vector3.up;
                Q.Lancar(b, alvo, 0.55f); b.passePara = para; b.passeDe = a;
                return;
            }
            if (EhArremesso(ac) && b != null && b.Solta)
            {   // toco: defensor perto no meio do toco/contestar e a sorte dele
                foreach (var o in Adv(a))
                {
                    bool tentou = o.Ocupado && o.Atual != null && (o.Atual.nome == "toco" || o.Atual.nome == "contestar");
                    if (!tentou || H(o.Pos - a.Pos).magnitude > 1.25f) continue;
                    float chance = (o.Atual != null && o.Atual.nome == "toco" ? 0.38f : 0.12f) * (0.5f + o.habilidade);
                    if (Random.value < chance)
                    {
                        var lado = Vector3.Cross(Vector3.up, H(Aro - a.Pos).normalized) * (Random.value < 0.5f ? -1f : 1f);
                        b.v = lado * 3f - H(Aro - a.Pos).normalized * 2f + Vector3.up * 1f; b.emArremesso = false; b.desviada = true; b.arremessou = null;
                        Aviso(o.humano ? "TOCO!" : (o.time == 0 ? "Toco do seu time!" : "Levou toco!"), o.time == 0 ? "bom" : "ruim");
                        break;
                    }
                }
                tocoDe.Clear();
            }
        }

        void AoToque(Atleta a, Acao ac)
        {
            if (ac.nome != "roubo" || bolaJogo == null) return;
            var b = bolaJogo; var dono = b.dono;
            if (dono == null || dono.time == a.time || H(dono.Pos - a.Pos).magnitude > 1.25f) return;
            float chance = (a.humano ? 0.35f : 0.25f) * (0.6f + a.habilidade) * (dono.est == Atleta.Est.Drible ? 1f : 0.4f);
            if (Random.value < chance)
            {
                dono.PerdeuBola(); b.dono = null;
                b.v = H(a.Pos - dono.Pos).normalized * 2.2f + Vector3.up * 0.8f;
                if (!dono.Ocupado) dono.Unico("perder_bola", Atleta.Fim.Livre);
                Aviso(a.humano ? "Roubou!" : a.time == 0 ? "Roubada do seu time!" : "Roubaram a bola!", a.time == 0 ? "bom" : "ruim");
            }
        }

        void AoFimClipe(Atleta a, Acao ac)
        {
            if (proximo.TryGetValue(a, out var nome)) { proximo.Remove(a); a.Unico(nome, Atleta.Fim.Livre); return; }
            if (ac.nome == "levantar" && faltaEm == a) { faltaEm = null; IniciarLance(a); }
        }

        void ConferirFalta()
        {
            if (faltaEm == null || fase != Fase.Jogando) return;
            if (Time.time - faltaHora < 2.6f || faltaEm.Ocupado) return;
            var a = faltaEm;
            if (a.humano) { faltaEm = null; IniciarLance(a); return; }                 // o jogador não cai sozinho: vai direto para a linha
            a.Unico("cair_falta", Atleta.Fim.Livre); proximo[a] = "levantar";
            Aviso("Falta!", "neutro");
        }

        void IniciarLance(Atleta a)
        {
            if (bolaJogo == null || cesta == null) return;
            var linha = Q.DaCesta(cesta, 0f, QuadraBasquete.LANCE); float yaw = Tri.YawDe(H(Aro - linha));
            if (bolaJogo.dono != null) { bolaJogo.dono.PerdeuBola(); bolaJogo.dono = null; }
            a.PararTudo(); a.corpo.Colocar(linha, yaw);
            // os outros nas laterais do garrafão
            int i = 0;
            foreach (var o in Todos)
            {
                if (o == a || o.humano) continue;
                float x = (i % 2 == 0 ? -1f : 1f) * 2.3f, d = 1.2f + (i / 2) * 1.0f; i++;
                var p = Q.DaCesta(cesta, x, d); o.PararTudo(); o.corpo.Colocar(p, Tri.YawDe(H(Aro - p)));
            }
            a.DarBola(bolaJogo); lanceDe = a; posse = a.time; relogio = POSSE; levar[a.time] = false;
            var ra = R(a); if (ra != null) ra.ia.prox = Time.time + 1.2f;
            Aviso(a.humano ? "Lance livre: segure e solte o clique na linha" : "Lance livre", "neutro");
        }

        void ConferirPasses()
        {
            foreach (var b in Q.bolas)
            {
                if (!b.Solta || b.passePara == null || b != bolaJogo) continue;
                if (Time.time > b.chegaEm + 0.8f) { b.passePara = null; continue; }
                foreach (var o in Adv(b.passePara))
                {
                    if (o.Ocupado || b.Pos.y - o.Pos.y > 2.0f) continue;
                    if (H(b.Pos - o.Pos).magnitude < 0.45f && Random.value < 0.08f * (0.5f + o.habilidade))
                    {
                        b.v = new Vector3(-b.v.x * 0.3f, 1.2f, -b.v.z * 0.3f); b.passePara = null;
                        Aviso(o.time == 0 ? "Cortou o passe!" : "Interceptaram o passe", o.time == 0 ? "bom" : "ruim");
                        break;
                    }
                }
            }
        }

        void Separar()
        {
            var lista = Todos.Where(a => !a.Ocupado).ToList();
            for (int i = 0; i < lista.Count; i++)
                for (int k = i + 1; k < lista.Count; k++)
                {
                    var a = lista[i]; var c = lista[k]; var d = H(c.Pos - a.Pos); float m = d.magnitude;
                    if (m > 0.55f || m < 1e-4f) continue;
                    var emp = d / m * (0.55f - m);
                    if (!c.humano) c.corpo.Mover(emp * 0.5f / Time.deltaTime * (a.humano ? 2f : 1f), Time.deltaTime);
                    if (!a.humano) a.corpo.Mover(-emp * 0.5f / Time.deltaTime * (c.humano ? 2f : 1f), Time.deltaTime);
                }
        }

        // ================================================================== IA dos moradores
        Cmd Pensar(Recruta r, float dt)
        {
            var a = r.a; var ia = r.ia; var cmd = new Cmd { forca = 1f };
            if (cesta == null || a.time < 0 || bolaJogo == null) return cmd;
            if (fase == Fase.Posicionar || fase == Fase.Fim) { IrPara(a, Inicial(a), ref cmd, 0.6f); return cmd; }
            if (lanceDe != null) { cmd.forca = 0f; cmd.olhar = Tri.YawDe(H(Aro - a.Pos)); if (lanceDe == a && a.TemBola && !a.Ocupado && Time.time > ia.prox) { ia.prox = Time.time + 1f; ChutarIA(a, "lance_livre"); } return cmd; }
            if (a.Ocupado) return cmd;
            var b = bolaJogo; bool ataque = posse == a.time;

            // passe vindo para mim
            var rec = Dados.Pegar("receber");
            if (b.Solta && b.passePara == a)
            {
                cmd.forca = 0f; cmd.olhar = Tri.YawDe(H(b.Pos - a.Pos));
                if (b.chegaEm - Time.time <= rec.pega / 30f) a.Pegar("receber", b);
                return cmd;
            }
            // bola solta (rebote, toco, roubo, bola perdida): os 2 mais perto vão nela
            if (b.Solta && b.passePara == null && !(b.emArremesso && b.v.y > 0f))
            {
                var onde = b.emArremesso ? AroChao + H(a.Pos - AroChao).normalized * 1.1f : H(b.Pos) + Vector3.up * CentroQuadra.y + H(b.v) * 0.35f;
                var perto = Todos.Where(x => Time.time - cestaEm > 3f || x.time == posse).OrderBy(x => H(x.Pos - b.Pos).magnitude).Take(2).ToList();
                if (Time.time - cestaEm < 3f && a.time != posse) { DefesaIA(r, ref cmd); return cmd; }
                if (perto.Contains(a) || !b.emArremesso)
                {
                    if (b.emArremesso && !ataque && !ia.boxOut)
                    {   // box out no homem antes do rebote
                        var hm = Marcado(a);
                        if (hm != null && H(hm.Pos - a.Pos).magnitude < 1.3f && Random.value < 0.5f) { ia.boxOut = true; a.Unico("box_out", Atleta.Fim.Livre, 0f, Tri.YawDe(H(Aro - a.Pos))); return cmd; }
                    }
                    float db = H(b.Pos - a.Pos).magnitude, hb = b.Pos.y - a.Pos.y;
                    if (db < 1.4f && hb > 1.15f && b.v.y < 0.5f && !b.emArremesso) { a.Pegar("rebote", b); return cmd; }
                    if (db < 1.4f && hb > 1.15f && b.v.y < 0f && b.emArremesso && b.Pos.y < Aro.y) { a.Pegar("rebote", b); return cmd; }
                    if (db < 1.0f && hb <= 1.15f && hb > 0.45f) { a.Pegar("receber", b); return cmd; }
                    if (db < 0.9f && hb <= 0.45f && H(b.v).magnitude < 1.5f) { PegarDoChao(a, b); return cmd; }
                    IrPara(a, perto.Contains(a) ? onde : H(b.Pos) + Vector3.up * CentroQuadra.y, ref cmd, 1f, true);
                    return cmd;
                }
            }
            if (!b.emArremesso) ia.boxOut = false;

            if (a.TemBola) { ComBolaIA(r, ref cmd); return cmd; }
            if (ataque) SemBolaAtaque(r, ref cmd); else DefesaIA(r, ref cmd);
            return cmd;
        }

        Vector3 Inicial(Atleta a)
        {
            int i = Comp(a).IndexOf(a);
            if (fase == Fase.Posicionar && i == Comp(a).FindIndex(x => !x.humano))
            {   // quem vai para a bola ao alto já espera no lugar dela
                var top = Ponto(0); var lado = Vector3.Cross(Vector3.up, H(Aro - top).normalized);
                return top + lado * (a.time == 0 ? 0.55f : -0.55f);
            }
            if (posse < 0 || a.time == posse || fase == Fase.Posicionar) return Ponto(a.time == 0 ? i * 2 + 2 : i * 2 + 3);
            var hm = Marcado(a); return hm != null ? hm.Pos + H(Aro - hm.Pos).normalized * 1.2f : Ponto(i);
        }

        Atleta Marcado(Atleta a)
        {
            var adv = Adv(a); if (adv.Count == 0) return null;
            int i = Comp(a).IndexOf(a); return adv[Mathf.Clamp(i, 0, adv.Count - 1)];
        }

        void IrPara(Atleta a, Vector3 alvo, ref Cmd cmd, float forca, bool correr = false)
        {
            var d = H(alvo - a.Pos); float m = d.magnitude;
            if (m < 0.3f) { cmd.dir = Vector3.zero; cmd.forca = 0f; return; }
            cmd.dir = d / m; cmd.forca = Mathf.Clamp01(forca * Mathf.Clamp01(m / 1.5f + 0.3f)); cmd.correr = correr || m > 4f;
            if (a.est == Atleta.Est.Defesa && m > 2.2f) a.SairDefesa();
        }

        void PegarDoChao(Atleta a, Bola b)
        {
            var ac = Dados.Pegar("pegar_do_chao"); float yaw = Tri.YawDe(H(b.Pos - a.Pos));
            b.v = Vector3.zero;
            var alvo = b.Pos - Tri.Rot(yaw) * ac.Bola(ac.pega); alvo.y = a.Pos.y;
            if (H(alvo - a.Pos).magnitude > 0.6f) alvo = a.Pos + H(alvo - a.Pos).normalized * 0.6f;
            a.Pegar("pegar_do_chao", b, alvo);
        }

        void ComBolaIA(Recruta r, ref Cmd cmd)
        {
            var a = r.a; var ia = r.ia; float d = DArc(a.Pos); float aberto = Abertura(a);
            var rumoCesta = H(AroChao - a.Pos).normalized;
            cmd.olhar = Tri.YawDe(rumoCesta);
            // levar para trás da linha
            if (levar[a.time] && d < QuadraBasquete.TRES + 0.3f)
            {
                var fora = AroChao + H(a.Pos - AroChao).normalized * 7.6f;
                IrPara(a, fora, ref cmd, 1f, d < 5f); cmd.proteger = false; return;
            }
            if (Time.time < ia.prox) { Seguir(a, ia, ref cmd); return; }
            ia.prox = Time.time + Random.Range(0.25f, 0.45f) / (0.6f + a.habilidade);
            var comp = Comp(a); var adv = Adv(a);
            bool pediram = Time.time - ia.pedirEm < 2f;
            Atleta livre = null; float melhor = 0f;
            foreach (var c in comp) { if (c == a) continue; float o = Abertura(c) + (c.humano && pediram ? 2f : 0f); if (o > melhor && LinhaLivre(a.Pos, c.Pos, adv, 0.55f)) { melhor = o; livre = c; } }

            if (relogio < 2.5f) { ChutarIA(a, null); return; }
            if (pediram && livre != null && livre.humano) { PassarIA(a, livre); return; }
            if (d < 1.5f) { ChutarIA(a, "gancho"); return; }
            if (d < 4.2f && aberto > 0.9f && LinhaLivre(a.Pos, AroChao, adv, 0.7f))
            {
                if (d < 3.4f) { bool euro = adv.Any(o => H(o.Pos - (a.Pos + AroChao) / 2f).magnitude < 1.4f); ChutarIA(a, euro ? "euro_step" : "bandeja"); return; }
                ia.plano = "infiltrar"; ia.planoAte = Time.time + 1.2f; ia.alvo = AroChao; ia.correr = true; Seguir(a, ia, ref cmd); return;
            }
            if (aberto > 1.8f && d < 7.6f && Random.value < 0.25f + a.habilidade * 0.45f)
            {
                if (a.Velocidade.magnitude > 1.5f && d > 4f) { a.Unico("parada_brusca", Atleta.Fim.Tripla); r.ia.plano = "chutar"; r.ia.planoAte = Time.time + 1.5f; return; }
                ChutarIA(a, null); return;
            }
            if (aberto < 1.2f)
            {
                float x = Random.value;
                if (x < 0.22f) { string[] mv = { "crossover", "entre_pernas", "por_tras", "hesitacao", "giro_spin" }; a.Drible(mv[Random.Range(0, mv.Length)]); return; }
                if (x < 0.5f && livre != null && melhor > 1.6f) { PassarIA(a, livre); return; }
                if (x < 0.62f && d < 7.2f) { ChutarIA(a, Random.value < 0.5f ? "step_back" : "fadeaway"); return; }
                if (x < 0.72f) { a.Unico("finta_arremesso", Atleta.Fim.Tripla, 0f, Tri.YawDe(rumoCesta)); Fintou(a); return; }
                ia.plano = "proteger"; ia.planoAte = Time.time + 1f; Seguir(a, ia, ref cmd); return;
            }
            if (livre != null && melhor > 2.2f && Random.value < 0.3f) { PassarIA(a, livre); return; }
            // infiltração com o drible, puxando para um lado
            var lado = Vector3.Cross(Vector3.up, rumoCesta) * (Random.value < 0.5f ? -1f : 1f);
            ia.plano = "driblar"; ia.planoAte = Time.time + Random.Range(0.8f, 1.6f); ia.alvo = AroChao - rumoCesta * Random.Range(2.5f, 5f) + lado * Random.Range(0.5f, 2.5f); ia.correr = Random.value < 0.4f;
            Seguir(a, ia, ref cmd);
        }

        void Seguir(Atleta a, IA ia, ref Cmd cmd)
        {
            if (ia.plano == "chutar" && a.est == Atleta.Est.Tripla) { ia.plano = null; ChutarIA(a, null); return; }
            if (Time.time > ia.planoAte) ia.plano = null;
            if (ia.plano == "proteger") { cmd.proteger = true; cmd.forca = 0f; return; }
            if (ia.plano == "infiltrar" || ia.plano == "driblar") { IrPara(a, ia.alvo, ref cmd, 1f, ia.correr); return; }
            cmd.forca = 0f;
        }

        void ChutarIA(Atleta a, string tipo)
        {
            if (!a.TemBola) return;
            var aro = Aro; float d = H(aro - a.Pos).magnitude;
            if (tipo == null) tipo = d >= QuadraBasquete.TRES ? "arremesso_3" : d < 2.5f ? "gancho" : "arremesso";
            float erro = 0.02f + 0.012f * d + (1f - a.habilidade) * 0.18f + Contestacao(a) * 0.3f + (tipo == "fadeaway" || tipo == "step_back" ? 0.05f : 0f);
            var desvio = Random.insideUnitCircle * erro;
            float T = tipo == "bandeja" || tipo == "euro_step" ? 0.45f : tipo == "gancho" ? 0.6f : Mathf.Clamp(0.55f + 0.06f * d, 0.6f, 1.25f);
            // defensores reagem (contestar/toco) depois do tempo de reação
            foreach (var o in Adv(a))
            {
                var ro = R(o); if (ro == null || o.Ocupado) continue; float dd = H(o.Pos - a.Pos).magnitude;
                if (dd < 1.6f && Random.value < 0.4f + o.habilidade * 0.4f) o.Unico(d < 3f && dd < 1.2f && Random.value < 0.6f ? "toco" : "contestar", Atleta.Fim.Livre, 0f, Tri.YawDe(H(a.Pos - o.Pos)));
            }
            a.Arremessar(tipo, aro, aro + new Vector3(desvio.x, 0f, desvio.y), T, d);
            Arremessou(a, tipo);
        }

        void PassarIA(Atleta a, Atleta para)
        {
            var pp = para.Pos + para.Velocidade * 0.5f; var d = H(pp - a.Pos).magnitude; var adv = Adv(a);
            string tipo = d > 7f ? "passe_cima" : !LinhaLivre(a.Pos, pp, adv, 0.8f) ? "passe_quicado" : a.Velocidade.magnitude > 1f ? "passe_uma_mao" : "passe_peito";
            Vector3 alvo; float T;
            if (tipo == "passe_quicado") { alvo = a.Pos + H(pp - a.Pos) * 0.62f + Vector3.up * Dados.RaioBola; T = 0.32f + d * 0.02f; }
            else { alvo = pp + Vector3.up * 1.0f; T = Mathf.Clamp(0.25f + d * 0.06f, 0.35f, 0.8f); }
            a.Passar(tipo, para, alvo, T);
        }

        void SemBolaAtaque(Recruta r, ref Cmd cmd)
        {
            var a = r.a; var ia = r.ia; var dono = bolaJogo.dono;
            cmd.olhar = dono != null ? Tri.YawDe(H(dono.Pos - a.Pos)) : Tri.YawDe(H(Aro - a.Pos));
            // corta-luz no marcador de quem está com a bola
            if (dono != null && dono != a && ia.telaAte > Time.time)
            {
                var m = Marcado(dono); if (m == null) { ia.telaAte = 0f; return; }
                var ponto = m.Pos + H(AroChao - m.Pos).normalized * 0.5f + Vector3.Cross(Vector3.up, H(dono.Pos - m.Pos).normalized) * 0.55f;
                if (H(ponto - a.Pos).magnitude < 0.4f)
                {
                    ia.telaAte = 0f; a.Unico("corta_luz", Atleta.Fim.Livre, 0f, Tri.YawDe(H(m.Pos - a.Pos)));
                    if (!m.Ocupado && H(m.Pos - a.Pos).magnitude < 1.0f) m.Unico("sofrer_contato", Atleta.Fim.Livre, 0f, Tri.YawDe(H(a.Pos - m.Pos)));
                    return;
                }
                IrPara(a, ponto, ref cmd, 1f); return;
            }
            // vai para o ponto; troca de tempos em tempos (corte)
            if (Time.time > ia.trocaSpot)
            {
                ia.trocaSpot = Time.time + Random.Range(3f, 6f);
                if (dono != null && Random.value < 0.18f) { ia.telaAte = Time.time + 3f; return; }
                ia.spot = Random.Range(0, Pontos.Length);
            }
            var alvo = Ponto(ia.spot);
            if (dono != null && H(alvo - dono.Pos).magnitude < 2.5f) alvo = Ponto(ia.spot + 3);
            // arremesso no ar: vai para o rebote
            if (bolaJogo.Solta && bolaJogo.emArremesso && DArc(a.Pos) < 5f) alvo = AroChao + H(a.Pos - AroChao).normalized * 1.3f;
            IrPara(a, alvo, ref cmd, 0.8f);
            if (cmd.forca < 0.05f && dono != null && Abertura(a) > 2.5f && Time.time - ia.pedirEm > 6f && Random.value < 0.01f)
            { ia.pedirEm = Time.time; a.Unico("pedir_bola", Atleta.Fim.Livre, 0f, Tri.YawDe(H(dono.Pos - a.Pos))); }
        }

        void DefesaIA(Recruta r, ref Cmd cmd)
        {
            var a = r.a; var ia = r.ia; var hm = Marcado(a); if (hm == null) return;
            var dono = bolaJogo.dono;
            Vector3 alvo;
            if (hm == dono) alvo = hm.Pos + H(AroChao - hm.Pos).normalized * 1.0f;
            else
            {
                var bp = dono != null ? dono.Pos : bolaJogo.Pos;
                alvo = hm.Pos + H(AroChao - hm.Pos).normalized * 0.9f + H(bp - hm.Pos).normalized * 0.7f;
            }
            float d = H(alvo - a.Pos).magnitude;
            cmd.olhar = Tri.YawDe(H(hm.Pos - a.Pos));
            if (d > 2.2f) { IrPara(a, alvo, ref cmd, 1f, d > 4f); return; }
            if (a.est != Atleta.Est.Defesa) a.EntrarDefesa();
            cmd.dir = d > 0.25f ? H(alvo - a.Pos).normalized : Vector3.zero; cmd.forca = 1f;
            // roubo no drible
            if (hm == dono && hm.est == Atleta.Est.Drible && H(hm.Pos - a.Pos).magnitude < 1.0f && Time.time > ia.prox)
            {
                ia.prox = Time.time + 0.4f;
                if (Random.value < 0.06f * (0.5f + a.habilidade)) { a.Unico("roubo", Atleta.Fim.Livre, 0f, Tri.YawDe(H(hm.Pos - a.Pos))); return; }
            }
        }
    }

    static class ExtVetor { public static Vector3 WithY(this Vector3 v, float y) { v.y = y; return v; } }
}
