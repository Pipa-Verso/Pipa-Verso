using PipaVerse.Quadras;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PipaVerse
{
    /// <summary>
    /// Basquete do jogador na quadra da Praça do Vento (16/10/2026; Eduardo: jogável, cesta proporcional ao Genies, controles do plano
    /// basquete_jogo_completo.md, partidas com os moradores). O corpo é um <see cref="Atleta"/> (o mesmo dos moradores) tocado pelo
    /// PoseCena do Jogador; a quadra, as bolas e a física ficam no <see cref="QuadraBasquete"/>; os moradores, as regras e o painel
    /// de botões no <see cref="PartidaBasquete"/>.
    /// Controles (só dentro da quadra): sem bola — clique pega a bola perto; Espaço rebote/toco; clique direito pede a bola; C segurado
    /// defesa (A/D desliza, S recua, Espaço contesta, clique rouba); E abre o painel de jogo. Com bola — WASD dribla (Shift correndo);
    /// segurar e soltar o clique arremessa (solte no verde); toque rápido = finta; correndo perto = bandeja (Ctrl = euro step); S =
    /// fadeaway; Ctrl = step back; perto = gancho; na linha = lance livre; na cesta baixa = enterrada (Shift = 1 mão). Clique direito
    /// passa (Shift por cima, Ctrl uma mão), Q quicado. Ctrl+A crossover, Ctrl+D entre as pernas, Ctrl+S por trás, Ctrl+W hesitação,
    /// E giro, C segurado protege.
    /// </summary>
    public class Basquete : MonoBehaviour
    {
        /// <summary>Corpo do jogador: PoseCena do Jogador + CharacterController.</summary>
        class CorpoJogador : ICorpo
        {
            readonly Jogador j; readonly CharacterController cc;
            public CorpoJogador(Jogador j) { this.j = j; cc = j.GetComponent<CharacterController>(); }
            public Transform T => j.transform;
            public float YawLivre => j.facing;
            public void Mover(Vector3 vel, float dt)
            {
                if (cc != null && cc.enabled) cc.Move(new Vector3(vel.x, -1f, vel.z) * dt); else j.transform.position += vel * dt;
            }
            public void Colocar(Vector3 pos, float yaw)
            {
                bool on = cc != null && cc.enabled; if (cc != null) cc.enabled = false;
                j.transform.position = pos; j.facing = yaw; j.transform.rotation = Tri.Rot(yaw);
                if (cc != null) cc.enabled = on;
            }
            public void Pose(string c, float q, Vector3 o, Quaternion r, string ant, float qAnt, float pesoAnt, float peso)
            {
                if (ant != null && pesoAnt > 0.001f) j.PoseCenaTransicao(c, q, o, r, ant, qAnt, pesoAnt); else j.PoseCena(c, q, o, r);
                j.PesoCena = peso; j.PesoPernas = 1f; j.congelado = true;
                j.facing = Tri.YawDe(r * Vector3.forward); j.transform.rotation = r;
            }
            public void SemPose() { j.FimPoseCena(); j.PesoCena = 1f; j.PesoPernas = 1f; j.congelado = false; }
        }

        Jogador j; QuadraBasquete Q; PartidaBasquete P;
        public Atleta Eu { get; private set; }
        bool carregando; float carga, carregouEm;

        /// <summary>O basquete está com os controles (jogador dentro da quadra, a pé).</summary>
        public bool Controla { get; private set; }
        public string Dica { get; private set; } = "";
        /// <summary>Painel de escolha (o Jogo liga ao EscolhaUI no visual Pipaverso): pergunta, respostas, resposta escolhida.</summary>
        public System.Action<string, string[], System.Action<int>> Perguntar;
        public System.Action<string, string> Avisar;

        void Awake() { j = GetComponent<Jogador>(); useGUILayout = false; /* 06/11/2026 (agente KK): OnGUI só com GUI.*, sem GUILayout — pula a passada de Layout do IMGUI a cada quadro */ }

        bool OutroModo()
        {
            if (j == null || j.Nadando) return true;
            if (GetComponent<Pedalar>() is Pedalar p && p.Ativo) return true;
            if (GetComponent<Skate>() is Skate s && s.Ativo) return true;
            if (GetComponent<SkateCarregar>() is SkateCarregar sc && sc.Ocupado) return true;
            if (GetComponent<BikeEmpurrar>() is BikeEmpurrar be && be.Ocupado) return true;
            return false;
        }

        public void Aviso(string texto, string tipo = "neutro")
        {
            if (Avisar != null) { Avisar(texto, tipo); return; }
            var hud = FindFirstObjectByType<HudUI>(); if (hud != null) hud.Toast(texto, tipo);
        }

        void Update()
        {
            if (Q == null) { Q = QuadraBasquete.Obter(); if (Q == null) { Controla = false; return; } }
            if (Eu == null) Eu = new Atleta(new CorpoJogador(j), true, "Você") { habilidade = 0.7f };
            if (P == null) { P = Q.GetComponent<PartidaBasquete>() ?? Q.gameObject.AddComponent<PartidaBasquete>(); P.Ligar(this, Q); }
            float dt = Mathf.Min(Time.deltaTime, 0.05f); if (dt <= 0f) return;
            bool dentro = Q.Dentro(transform.position, 0f) && !OutroModo();
            if (!dentro)
            {
                if (Controla) { Eu.PararTudo(); if (Eu.bola != null) { Eu.bola.dono = null; Eu.PerdeuBola(); } carregando = false; P.JogadorSaiu(); }
                Controla = false; Dica = ""; EsporteTeclas.Basquete = false; return;
            }
            if (!Controla) P.JogadorEntrou();
            Controla = true; EsporteTeclas.Basquete = true;
            if (P.PainelAberto) { Dica = ""; return; }

            var kb = Entrada.Digitando ? null : Keyboard.current; var ms = Mouse.current;
            bool travado = Cursor.lockState == CursorLockMode.Locked;
            bool clique = travado && ms != null && ms.leftButton.wasPressedThisFrame, segura = travado && ms != null && ms.leftButton.isPressed;
            bool solta = ms != null && ms.leftButton.wasReleasedThisFrame, direito = travado && ms != null && ms.rightButton.wasPressedThisFrame;
            bool shift = kb != null && kb.leftShiftKey.isPressed, ctrl = kb != null && kb.leftCtrlKey.isPressed, cSeg = kb != null && kb.cKey.isPressed;
            bool espaco = kb != null && kb.spaceKey.wasPressedThisFrame, qT = kb != null && kb.qKey.wasPressedThisFrame, eT = kb != null && kb.eKey.wasPressedThisFrame;
            var dir = j.UltimaIntencao != null ? j.UltimaIntencao.dir : Vector3.zero; dir.y = 0f; if (dir.sqrMagnitude > 1f) dir.Normalize();
            var cmd = new Cmd { dir = dir, correr = shift, proteger = cSeg, forca = 1f };
            if (P.EmPartida && kb != null && kb.xKey.wasPressedThisFrame) { P.SairDoJogo(); return; }

            // passe chegando para mim: a pegada (receber) começa no tempo certo
            var rec = Dados.Pegar("receber");
            if (!Eu.TemBola && !Eu.Ocupado && rec != null)
                foreach (var b in Q.bolas)
                    if (b.Solta && b.passePara == Eu && b.chegaEm - Time.time <= rec.pega / 30f) { Eu.Pegar("receber", b); break; }

            switch (Eu.est)
            {
                case Atleta.Est.Livre:
                {
                    if (P.Assistindo) { if (eT) P.AbrirPainel(); Dica = "Assistindo  ·  E  jogar com eles"; break; }
                    var b = P.BolaParaMim(Eu);
                    float db = b != null ? H(b.Pos - transform.position).magnitude : 99f, hb = b != null ? b.Pos.y - transform.position.y : 0f;
                    if (clique && b != null && b.Solta && db < 1.1f) { if (hb < 0.45f) PegarDoChao(b); else if (hb < 1.7f) Eu.Pegar("receber", b); }
                    else if (espaco) { if (b != null && b.Solta && db < 1.8f && hb > 1.1f) Eu.Pegar("rebote", b); else { Eu.Unico("toco", Atleta.Fim.Livre); P.TentouToco(Eu); } }
                    else if (direito) { Eu.Unico("pedir_bola", Atleta.Fim.Livre); P.PediuBola(Eu); }
                    else if (cSeg) Eu.EntrarDefesa();
                    else if (eT) P.AbrirPainel();
                    Dica = b != null && b.Solta && db < 1.1f ? "Clique  pegar a bola" : b != null && b.Solta && db < 1.8f && hb > 1.1f ? "Espaço  rebote" :
                           P.Texto + "C defesa  ·  Espaço toco  ·  clique direito pede a bola  ·  E jogar";
                    break;
                }
                case Atleta.Est.Defesa:
                    if (!cSeg) { Eu.SairDefesa(); break; }
                    if (espaco) { Eu.Unico("contestar", Atleta.Fim.Livre); P.TentouToco(Eu); break; }
                    if (clique) { Eu.Unico("roubo", Atleta.Fim.Livre); break; }
                    Dica = P.Texto + "Defesa  ·  A/D desliza  ·  S recua  ·  Espaço contesta  ·  clique rouba";
                    break;
                case Atleta.Est.Tripla:
                case Atleta.Est.Drible:
                    if (clique) { carregando = true; carga = 0f; carregouEm = Time.time; }
                    if (carregando && segura) carga = Mathf.Min(1.15f, carga + dt);
                    if (carregando && solta) { carregando = false; Arremessar(Time.time - carregouEm < 0.18f, shift, ctrl, kb != null && kb.sKey.isPressed); break; }
                    if (!carregando)
                    {
                        if (direito) { Passar(shift ? "passe_cima" : ctrl ? "passe_uma_mao" : "passe_peito"); break; }
                        if (qT) { Passar("passe_quicado"); break; }
                    }
                    if (kb != null && ctrl)
                    {
                        if (kb.aKey.wasPressedThisFrame) Eu.Drible("crossover");
                        else if (kb.dKey.wasPressedThisFrame) Eu.Drible("entre_pernas");
                        else if (kb.sKey.wasPressedThisFrame) Eu.Drible("por_tras");
                        else if (kb.wKey.wasPressedThisFrame) Eu.Drible("hesitacao");
                    }
                    if (eT) Eu.Drible("giro_spin");
                    Dica = carregando ? "Solte o clique no VERDE" : P.Texto +
                           "Segure e solte o clique  arremessa  ·  clique direito passa  ·  Q quicado  ·  Ctrl+A/D/S/W dribles  ·  E giro  ·  C protege" +
                           (PertoCestaBaixa(out _) ? "  ·  CLIQUE = ENTERRAR" : "");
                    break;
            }
            if (!carregando || Eu.est == Atleta.Est.Clipe) Eu.Passo(dt, cmd);
            else Eu.Passo(dt, new Cmd { forca = 0f });                           // carregando o arremesso: para (base de ataque/drible parado)
        }

        static Vector3 H(Vector3 v) { v.y = 0f; return v; }

        void PegarDoChao(Bola b)
        {
            var a = Dados.Pegar("pegar_do_chao"); float yaw = Tri.YawDe(H(b.Pos - transform.position));
            b.v = Vector3.zero;
            var alvo = b.Pos - Tri.Rot(yaw) * a.Bola(a.pega); alvo.y = transform.position.y;
            if (H(alvo - transform.position).magnitude > 0.6f) alvo = transform.position + H(alvo - transform.position).normalized * 0.6f;
            Eu.Pegar("pegar_do_chao", b, alvo);
        }

        bool PertoCestaBaixa(out Cesta cb)
        {
            cb = P != null && P.EmPartida ? null : Q.CestaBaixa;
            return cb != null && H(cb.Mundo(Q.quadra) - transform.position).magnitude < 1.4f;
        }

        void Arremessar(bool rapido, bool shift, bool ctrl, bool tras)
        {
            if (rapido) { Eu.Unico("finta_arremesso", Atleta.Fim.Tripla); P.Fintou(Eu); return; }
            if (PertoCestaBaixa(out var cb)) { Eu.Enterrar(cb, shift); return; }
            var c = P.CestaPara(Eu); if (c == null) return;
            var aro = c.Mundo(Q.quadra); float d = H(aro - transform.position).magnitude;
            string nome;
            var lance = Q.DaCesta(c, 0f, QuadraBasquete.LANCE);
            if (shift && d < 4.5f && d > 1.2f) nome = ctrl ? "euro_step" : "bandeja";
            else if (tras) nome = "fadeaway";
            else if (ctrl) nome = "step_back";
            else if (d < 2.5f) nome = "gancho";
            else if (H(transform.position - lance).magnitude < 0.6f) nome = "lance_livre";
            else if (d >= QuadraBasquete.TRES) nome = "arremesso_3";
            else nome = "arremesso";
            float qual = carga >= 0.72f && carga <= 0.86f ? 1f : Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(carga - 0.72f), Mathf.Abs(carga - 0.86f)) * 3f);
            float erro = 0.02f + 0.012f * d + (1f - qual) * 0.45f + P.Contestacao(Eu) * 0.25f;
            var desvio = Random.insideUnitCircle * erro;
            float T = nome == "bandeja" || nome == "euro_step" ? 0.45f : nome == "gancho" ? 0.6f : Mathf.Clamp(0.55f + 0.06f * d, 0.6f, 1.25f);
            Eu.Arremessar(nome, aro, aro + new Vector3(desvio.x, 0f, desvio.y), T, d);
            P.Arremessou(Eu, nome);
        }

        void Passar(string nome)
        {
            var para = P.CompanheiroPara(Eu);
            Vector3 alvo; float T;
            if (para != null)
            {
                var pp = para.Pos + para.Velocidade * 0.5f; float d = H(pp - transform.position).magnitude;
                if (nome == "passe_quicado") { alvo = transform.position + H(pp - transform.position) * 0.62f + Vector3.up * Dados.RaioBola; T = 0.32f + d * 0.02f; }
                else { alvo = pp + Vector3.up * 1.0f; T = Mathf.Clamp(0.25f + d * 0.06f, 0.35f, 0.8f); }
            }
            else
            {
                var f = Tri.Frente(j.facing);
                if (nome == "passe_quicado") { alvo = transform.position + f * 4.5f + Vector3.up * Dados.RaioBola; T = 0.38f; }
                else { alvo = transform.position + f * (nome == "passe_cima" ? 8f : 7f) + Vector3.up * 1.0f; T = nome == "passe_cima" ? 0.6f : 0.5f; }
            }
            Eu.Passar(nome, para, alvo, T);
        }

        void OnDisable() { if (Eu != null) Eu.PararTudo(); Controla = false; EsporteTeclas.Basquete = false; }

        /// <summary>Barra do arremesso (soltar no verde).</summary>
        void OnGUI()
        {
            if (!carregando || !Controla) return;
            // 08/12/2026 (pente fino de design): medidas em unidades da tela de referência 1280×720, na mesma escala do Canvas
            // (EscalaResponsiva: largura abaixo de 16:9, altura acima) — em pixels fixos a barra ficava minúscula em 1440p/4K
            float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float w = 260f * s, h = 16f * s, b = 3f * s, x = (Screen.width - w) / 2f, y = Screen.height * 0.72f;
            var c0 = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(new Rect(x - b, y - b, w + 2f * b, h + 2f * b), Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.8f, 0.35f, 0.9f); GUI.DrawTexture(new Rect(x + w * 0.72f / 1.15f, y, w * 0.14f / 1.15f, h), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.55f, 0.1f, 1f); GUI.DrawTexture(new Rect(x, y, w * Mathf.Min(carga, 1.15f) / 1.15f, h), Texture2D.whiteTexture);
            GUI.color = c0;
        }
    }
}
