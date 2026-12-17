using UnityEngine;

namespace PipaVerse.Quadras
{
    /// <summary>Quem toca as animações de um atleta: o Jogador (PoseCena) ou um morador (CorpoNpcBasquete, IFontePose).</summary>
    public interface ICorpo
    {
        Transform T { get; }
        /// <summary>Anda na quadra (o jogador pelo CharacterController; o morador direto).</summary>
        void Mover(Vector3 vel, float dt);
        void Colocar(Vector3 pos, float yaw);
        void Pose(string clipe, float q, Vector3 origem, Quaternion rot, string anterior, float qAnterior, float pesoAnterior, float peso);
        void SemPose();
        float YawLivre { get; }
    }

    /// <summary>Comando de um quadro (teclas do jogador ou decisão da IA).</summary>
    public struct Cmd
    {
        public Vector3 dir; public bool correr, proteger;
        /// <summary>Olhar fixo na defesa / parado (radianos, convenção do Tri); null = para onde anda.</summary>
        public float? olhar;
        /// <summary>Velocidade pedida (0..1 da máxima) — a IA anda devagar para se posicionar.</summary>
        public float forca;
    }

    /// <summary>
    /// Um atleta de basquete (16/10/2026): toca as 49 animações APROVADAS no Blender com a bola presa à trilha medida (na mão) e passa
    /// para a física da quadra na soltura medida (mãos na bola por quadro, índice exportado). Estados: Livre (jogador: locomoção normal;
    /// morador: correr/base de defesa), Tripla (bola nas mãos, base de ataque), Drible (laços de drible; troca só na pegada), Defesa
    /// (base, desliza, recua) e Clipe (uma animação inteira: arremesso, passe, pegar, toco…). O mesmo para o jogador e para os moradores.
    /// </summary>
    public class Atleta
    {
        public enum Est { Livre, Clipe, Tripla, Drible, Defesa }
        public enum Fim { Livre, Tripla, Drible }
        const float FPS = 30f, TRANS = 0.15f, CORRER_NPC = 1.7537f;

        public readonly ICorpo corpo; public readonly bool humano; public string nome;
        public int time = -1; public float habilidade = 0.6f, rapidez = 1f;
        public Bola bola;
        public Est est = Est.Livre;
        public bool TemBola => bola != null && bola.dono == this;
        public bool Ocupado => est == Est.Clipe;
        public Acao Atual => atual;
        public float QuadroAtual => q;
        public Vector3 Pos => corpo.T.position;
        public float Yaw => yawPose;
        /// <summary>Contato de um clipe sem bola (roubo, toco…) no quadro medido; soltou a bola; terminou o clipe.</summary>
        public System.Action<Atleta, Acao> AoToque, AoSoltar, AoFimClipe;
        public System.Action<Atleta, Bola> AoPegar;

        Acao atual, anterior; float q, qAnt, transT = 1f, rate = 1f, pesoEntrada = 1f;
        Vector3 O, O0, Oalvo; float Ot = 1f, yawPose, yawAlvo, yawMov; bool poseLigada;
        Fim aoFim; bool soltarNoQuadro, toqueNoQuadro, trilho, repetir; System.Action aoSoltar; Acao voltarDrible, movePendente;
        Bola pegarBola; float pegarEm = -1f;
        Vector3 bolaDe; float bolaBlendT = 1f, bolaBlendDur = 0.15f;
        Vector3 velAtual;

        public Atleta(ICorpo c, bool humano, string nome) { corpo = c; this.humano = humano; this.nome = nome; yawPose = yawAlvo = c.YawLivre; }

        public static Acao A(string n) => Dados.Pegar(n);
        static Vector3 H(Vector3 v) { v.y = 0f; return v; }
        public Vector3 Velocidade => velAtual;

        // ------------------------------------------------------------------ tocar clipes
        void Tocar(Acao a, float q0)
        {
            if (a == null) return;
            if (!poseLigada) { poseLigada = true; yawPose = yawAlvo = corpo.YawLivre; anterior = null; transT = 1f; pesoEntrada = 0f; O = corpo.T.position; }
            else if (atual != null) { anterior = atual; qAnt = q; transT = 0f; }
            atual = a; q = q0;
        }

        /// <summary>Uma animação inteira. 'origem' = onde o corpo chega nos primeiros 0,2 s (alinhar com bola/aro).</summary>
        public void Unico(string nome, Fim fim, float q0 = 0f, float? yaw = null, Vector3? origem = null)
        {
            var a = A(nome); if (a == null) return;
            Tocar(a, q0); est = Est.Clipe; aoFim = fim; aoSoltar = null; rate = 1f; movePendente = null; repetir = false;
            soltarNoQuadro = TemBola && a.Solta; toqueNoQuadro = !TemBola && a.pega >= 0;
            pegarBola = null; trilho = TemBola;
            if (yaw.HasValue) yawAlvo = yaw.Value;
            O0 = O = corpo.T.position; Oalvo = origem ?? corpo.T.position; Ot = 0f;
            if (TemBola) BlendBola();
        }

        /// <summary>Fica num laço (torcida no banco/em pé) no lugar e direção dados, até outra ação.</summary>
        public void Ficar(string nome, Vector3 pos, float yaw)
        {
            corpo.Colocar(pos, yaw);
            Unico(nome, Fim.Livre, Random.Range(0f, 20f), yaw, pos); repetir = true; yawPose = yaw; O0 = O = Oalvo = pos;
        }

        public void PararTudo()
        {
            est = Est.Livre; movePendente = null; aoSoltar = null; pegarBola = null;
            if (poseLigada) { poseLigada = false; atual = null; anterior = null; corpo.SemPose(); }
        }

        /// <summary>A bola foi tirada (roubo, passe, fim): solta a referência; fora de clipe volta ao livre.</summary>
        public void PerdeuBola()
        {
            bola = null; trilho = false;
            if (est == Est.Tripla || est == Est.Drible) est = Est.Livre;
        }

        /// <summary>Bola entregue na mão (reposição/conferência): fica em base de ataque.</summary>
        public void DarBola(Bola b)
        {
            if (b.dono != null && b.dono != this) b.dono.PerdeuBola();
            b.dono = this; bola = b; b.v = Vector3.zero; b.emArremesso = false; b.passePara = null;
            if (est == Est.Clipe) { trilho = true; BlendBola(); return; }
            Tocar(A("base_atacante"), 0f); est = Est.Tripla; trilho = true; BlendBola(0.25f);
        }

        void BlendBola(float t = 0.15f) { if (bola != null) { bolaDe = bola.Pos; bolaBlendT = 0f; bolaBlendDur = Mathf.Max(0.01f, t); } }

        // ------------------------------------------------------------------ ações
        public void Drible(string nome) { if (est == Est.Tripla || est == Est.Drible) movePendente = A(nome); }

        public void EntrarDefesa() { if (est == Est.Livre) { est = Est.Defesa; yawMov = poseLigada ? yawPose : corpo.YawLivre; Tocar(A("base_defesa"), 0f); } }
        public void SairDefesa() { if (est == Est.Defesa) { est = Est.Livre; if (humano) PararTudo(); } }

        /// <summary>Arremesso: 'nome' é o tipo (arremesso, arremesso_3, bandeja, gancho…); a bola sai na soltura medida e vai até 'alvo' em T.</summary>
        public void Arremessar(string nome, Vector3 aro, Vector3 alvo, float T, float dist)
        {
            if (!TemBola) return;
            var b = bola; float yaw = Tri.YawDe(H(aro - Pos));
            Unico(nome, Fim.Livre, 0f, yaw, Pos);
            b.emArremesso = true; b.arremessou = this; b.distArremesso = dist; b.desviada = false;
            aoSoltar = () => { var Q = QuadraBasquete.Instancia; if (Q != null) Q.Lancar(b, alvo, T); b.emArremesso = true; b.arremessou = this; };
        }

        /// <summary>Enterrada: o corpo se alinha para o aro da animação cair no aro de verdade; a bola segue a trilha até o fim.</summary>
        public void Enterrar(Cesta c, bool umaMao)
        {
            var Q = QuadraBasquete.Instancia; if (!TemBola || Q == null) return;
            var ac = A(umaMao ? "enterrada_1mao" : "enterrada_2maos"); var w = c.Mundo(Q.quadra); var ah = new Vector3(ac.aro.x, 0f, ac.aro.z);
            float yaw = Tri.YawDe(H(w - Pos)) - Tri.YawDe(ah);
            var alvo = w - Tri.Rot(yaw) * ah; alvo.y = Pos.y;
            var b = bola; b.emArremesso = true; b.arremessou = this; b.distArremesso = 0f;
            Unico(ac.nome, Fim.Livre, 0f, yaw, alvo);
            soltarNoQuadro = false;                                              // a bola fica na trilha até o fim (passa pelo aro)
        }

        public void Passar(string nome, Atleta para, Vector3 alvo, float T)
        {
            if (!TemBola) return;
            var b = bola; float yaw = Tri.YawDe(H(alvo - Pos));
            Unico(nome, Fim.Livre, 0f, yaw, Pos);
            aoSoltar = () =>
            {
                var Q = QuadraBasquete.Instancia; if (Q == null) return;
                Q.Lancar(b, alvo, T); b.passeDe = this; b.passePara = para; b.emArremesso = false;
            };
        }

        /// <summary>Pegar a bola (do chão, no ar, rebote): a bola entra na mão no quadro medido; 'quando' = segundos até a pegada.</summary>
        public void Pegar(string nome, Bola b, Vector3? origem = null)
        {
            var a = A(nome); if (a == null || b == null) return;
            float yaw = Tri.YawDe(H(b.Pos - Pos));
            Unico(nome, Fim.Tripla, 0f, yaw, origem ?? Pos);
            toqueNoQuadro = false; pegarBola = b;
        }

        // ------------------------------------------------------------------ passo
        public void Passo(float dt, Cmd c)
        {
            switch (est)
            {
                case Est.Livre: if (!humano) Locomocao(dt, c); else if (poseLigada) PararTudo(); break;
                case Est.Defesa: Defesa(dt, c); break;
                case Est.Tripla: case Est.Drible: ComBola(dt, c); break;
                case Est.Clipe: PassoClipe(dt); break;
            }
            if (poseLigada) AplicarPose(dt);
            if (TemBola && trilho) BolaNoTrilho(dt);
        }

        void Locomocao(float dt, Cmd c)
        {
            var dir = H(c.dir); float f = Mathf.Clamp01(c.forca <= 0f ? 1f : c.forca);
            bool mov = dir.sqrMagnitude > 0.01f && f > 0.05f;
            var alvo = mov ? A("correr") : A("base_defesa");
            if (alvo != atual) Tocar(alvo, 0f);
            if (mov)
            {
                float vel = CORRER_NPC * Mathf.Lerp(0.55f, c.correr ? 1.55f : 1.15f, f) * rapidez;
                rate = vel / CORRER_NPC;
                yawMov = Tri.YawDe(dir.normalized);
                yawPose = yawAlvo = Mathf.MoveTowardsAngle(yawPose * Mathf.Rad2Deg, yawMov * Mathf.Rad2Deg, 420f * dt) * Mathf.Deg2Rad;
                var v = Tri.Frente(yawPose) * vel * Mathf.Clamp01(Vector3.Dot(Tri.Frente(yawPose), dir.normalized) * 0.5f + 0.5f);
                corpo.Mover(v, dt); velAtual = v;
            }
            else
            {
                rate = 1f; velAtual = Vector3.zero;
                if (c.olhar.HasValue) yawPose = yawAlvo = Mathf.MoveTowardsAngle(yawPose * Mathf.Rad2Deg, c.olhar.Value * Mathf.Rad2Deg, 300f * dt) * Mathf.Deg2Rad;
            }
            q += dt * FPS * rate; if (q >= atual.periodo) q -= atual.periodo;
            O = corpo.T.position;
        }

        void Defesa(float dt, Cmd c)
        {
            if (c.olhar.HasValue) yawMov = Mathf.MoveTowardsAngle(yawMov * Mathf.Rad2Deg, c.olhar.Value * Mathf.Rad2Deg, 360f * dt) * Mathf.Deg2Rad;
            var R0 = Tri.Rot(yawMov); var loc = Quaternion.Inverse(R0) * H(c.dir);
            Acao des = A("deslize_lateral"), rec = A("recuar_defesa"), bas = A("base_defesa");
            Acao alvo = Mathf.Abs(loc.x) > 0.3f ? des : Mathf.Abs(loc.z) > 0.3f ? rec : bas;
            if (alvo != atual) Tocar(alvo, 0f);
            float sentido = alvo == des ? Mathf.Sign(loc.x) : alvo == rec ? -Mathf.Sign(loc.z) : 1f;
            var vel = alvo == des ? R0 * Vector3.right * (des.estL * sentido * rapidez) : alvo == rec ? R0 * Vector3.forward * (rec.estF * sentido * rapidez) : Vector3.zero;
            corpo.Mover(vel, dt); velAtual = vel; yawPose = yawAlvo = yawMov;
            q += dt * FPS * sentido * rapidez;
            O = corpo.T.position;
        }

        bool NaPegada(Acao a, float qq)
        {
            if (a == null || a.pegadas.Count == 0) return true;
            foreach (var p in a.pegadas) if (Mathf.Abs(Mathf.DeltaAngle(qq / a.periodo * 360f, p / (float)a.periodo * 360f)) < 1.2f / a.periodo * 360f) return true;
            return false;
        }

        void ComBola(float dt, Cmd c)
        {
            var dir = H(c.dir); bool mov = dir.sqrMagnitude > 0.04f && (c.forca <= 0f || c.forca > 0.05f);
            Acao dAlvo; float r = 1f;
            if (c.proteger) dAlvo = A("drible_protegido");
            else if (mov) { dAlvo = c.correr ? A("drible_correndo") : A("drible_andando"); r = c.correr ? 1.25f * rapidez : 1.5f; }
            else dAlvo = est == Est.Tripla ? A("base_atacante") : A("drible_parado");
            rate = r;
            bool tripla = atual == A("base_atacante");
            bool naPegada = NaPegada(atual, q);
            if (movePendente != null && (naPegada || tripla))
            {
                voltarDrible = tripla ? A("drible_parado") : atual; var mv = movePendente; movePendente = null;
                Unico(mv.nome, Fim.Drible, mv.pegadas.Count > 0 ? mv.pegadas[0] : 0); return;
            }
            if (dAlvo != atual && (naPegada || tripla))
            { Tocar(dAlvo, dAlvo.pegadas.Count > 0 ? dAlvo.pegadas[0] : 0f); BlendBola(); est = dAlvo == A("base_atacante") ? Est.Tripla : Est.Drible; }
            if (mov) { yawMov = Tri.YawDe(dir.normalized); yawPose = Mathf.MoveTowardsAngle(yawPose * Mathf.Rad2Deg, yawMov * Mathf.Rad2Deg, 300f * dt) * Mathf.Deg2Rad; }
            else if (c.olhar.HasValue) yawPose = Mathf.MoveTowardsAngle(yawPose * Mathf.Rad2Deg, c.olhar.Value * Mathf.Rad2Deg, 300f * dt) * Mathf.Deg2Rad;
            yawAlvo = yawPose;
            var v = Tri.Frente(yawPose) * (atual.estF * rate * (mov ? 1f : 0f));
            corpo.Mover(v, dt); velAtual = v;
            O = corpo.T.position;
            q += dt * FPS * rate;
            if (atual.laco && q >= atual.periodo) q -= atual.periodo;
        }

        void PassoClipe(float dt)
        {
            float q1 = q + dt * FPS * rate;
            Ot = Mathf.Min(1f, Ot + dt / 0.2f); O = Vector3.Lerp(O0, Oalvo, Tri.Smooth(Ot)); velAtual = Vector3.zero;
            if (soltarNoQuadro && q < atual.solta + 0.5f && q1 >= atual.solta + 0.5f)
            {
                soltarNoQuadro = false;
                if (TemBola) { BolaNoTrilho(0f); var b = bola; trilho = false; aoSoltar?.Invoke(); aoSoltar = null; AoSoltar?.Invoke(this, atual); if (b.dono == this) { b.dono = null; bola = null; } }
            }
            if (toqueNoQuadro && q < atual.pega && q1 >= atual.pega) { toqueNoQuadro = false; AoToque?.Invoke(this, atual); }
            if (pegarBola != null && q1 >= atual.pega - 2f)
            {
                var b = pegarBola; pegarBola = null;
                if (b.t != null && (b.dono == null || b.dono == this) && Vector3.Distance(b.Pos, Pos + Vector3.up * 1.0f) < 2.6f)
                { b.dono = this; bola = b; b.v = Vector3.zero; b.passePara = null; b.emArremesso = false; trilho = true; BlendBola(0.1f); AoPegar?.Invoke(this, b); }
            }
            q = q1;
            if (repetir) { if (q >= atual.periodo) q -= atual.periodo; return; }
            if (q >= atual.quadros - 1)
            {
                // fim: o corpo fica onde a animação terminou (pés andaram / corpo girou)
                var R0 = Tri.Rot(yawPose); var fimPos = O + R0 * new Vector3(atual.fimDesloc.x, 0f, atual.fimDesloc.y);
                yawPose -= atual.fimGiro * Mathf.Deg2Rad; yawAlvo = yawPose;
                corpo.Colocar(fimPos, yawPose); O = fimPos;
                var fez = atual;
                if (TemBola && atual.Solta && trilho)
                {                                                                // enterrada: a bola segue a trilha até o fim e continua na física
                    var b = bola; b.v = Tri.Rot(yawPose) * (atual.Bola(atual.quadros - 1) - atual.Bola(atual.quadros - 2)) * FPS;
                    b.dono = null; bola = null; trilho = false;
                }
                if (!TemBola || aoFim == Fim.Livre)
                {
                    est = Est.Livre; if (humano) PararTudo();
                    AoFimClipe?.Invoke(this, fez); return;
                }
                var vd = voltarDrible ?? A("drible_parado"); voltarDrible = null;
                if (aoFim == Fim.Tripla) { Tocar(A("base_atacante"), 0f); est = Est.Tripla; }
                else { Tocar(vd, vd.pegadas.Count > 0 ? vd.pegadas[0] : 0f); est = Est.Drible; }
                BlendBola();
                AoFimClipe?.Invoke(this, fez);
            }
        }

        void BolaNoTrilho(float dt)
        {
            if (bola == null || atual == null || !atual.temBola || bola.t == null) return;
            var p = O + Tri.Rot(yawPose) * atual.Bola(atual.laco ? Mathf.Repeat(q, atual.periodo) : Mathf.Min(q, atual.quadros - 1));
            bolaBlendT = Mathf.Min(1f, bolaBlendT + dt / bolaBlendDur);
            bola.t.position = bolaBlendT < 1f ? Vector3.Lerp(bolaDe, p, Tri.Smooth(bolaBlendT)) : p;
            bola.v = Vector3.zero;
        }

        void AplicarPose(float dt)
        {
            if (atual == null) return;
            yawPose = Mathf.MoveTowardsAngle(yawPose * Mathf.Rad2Deg, yawAlvo * Mathf.Rad2Deg, 540f * dt) * Mathf.Deg2Rad;
            var R = Tri.Rot(yawPose);
            transT = Mathf.Min(1f, transT + dt / TRANS); pesoEntrada = Mathf.Min(1f, pesoEntrada + dt / TRANS);
            float qq = atual.laco ? Mathf.Repeat(q, atual.periodo) : Mathf.Min(q, atual.quadros - 1);
            if (anterior != null && transT < 1f)
            {
                float qa = anterior.laco ? Mathf.Repeat(qAnt, anterior.periodo) : Mathf.Min(qAnt, anterior.quadros - 1);
                corpo.Pose(atual.clipe, qq, O, R, anterior.clipe, qa, 1f - Tri.Smooth(transT), Tri.Smooth(pesoEntrada));
            }
            else corpo.Pose(atual.clipe, qq, O, R, null, 0f, 0f, Tri.Smooth(pesoEntrada));
        }
    }
}
