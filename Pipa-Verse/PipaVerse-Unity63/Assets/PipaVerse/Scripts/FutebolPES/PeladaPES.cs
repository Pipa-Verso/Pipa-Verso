using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.FutebolPES
{
    /// <summary>
    /// Pelada 3 contra 3 (2 de linha + goleiro-linha) no campinho da Vila — plano_esportes_npcs.html, bloco 6 (15/10/2026).
    ///  • Campo medido na cena: as traves Trave_1/Trave_2 (gol 5,0 × 2,14 m, 30 m entre as linhas) e o gramado (largura útil 28 m).
    ///  • Jogadores = moradores Genies que JÁ existem (crianças/adolescentes primeiro, pela ficha da VidaNpc): nenhum avatar novo, então
    ///    o teto de ~120 avatares não muda. Enquanto jogam, agenda/vida/gestos/navegação deles ficam parados; ao terminar, tudo volta.
    ///  • Liga quando o jogador ENTRA NA VILA (de dia) e desliga quando ele sai dela (ou anoitece) — 15/10, pedido do Eduardo. A área da
    ///    Vila é a mesma caixa do PovoarCidade/ZonasCidade (centro (0, −50), meia-medida 150 × 180 m); para sair é preciso passar 10 m da borda.
    ///  • Simulação a 60 Hz SÓ aqui (acumulador próprio; o fixedDeltaTime do jogo não muda): PeladaIA_PES decide, MotorPES executa com a
    ///    bola (BolaPES), chute/passe (ChutePES) e locomoção/condução/domínio (MovimentoPES) portados do PES 2013.
    ///  • Animação: TocadorPES com os 112 clipes do PES aprovados no Blender; mapa ação → clipe de relatorios/movimentos.md §9 (+ correções
    ///    do INDICE.md de 15/10: chute de frente 0xEE). O Golpe do motor sai no quadro de CONTATO do clipe escolhido (PreparoDoClipe).
    ///  • Andar/correr para a frente sem bola usa as animações aprovadas do Personagem (andar/correr): os clipes 0x6AB/0x60F/0x6A5/0x606
    ///    do PES ainda não foram refeitos no Blender.
    /// Eixos: IA x = comprimento (de Trave_1 para Trave_2), y = largura; mundo = centro + ex·x + ez·y. PES: (x, z)/256 m, y para cima negativo.
    /// </summary>
    public class PeladaPES : MonoBehaviour
    {
        public static bool Ativo = true;
        public static PeladaPES Instancia { get; private set; }
        /// <summary>Teste: liga mesmo de noite / longe (o script de teste em Play põe true).</summary>
        public static bool ForcarLigar;
        public static System.Action<string> Registro;

        /// <summary>Folga (m) além da borda da Vila antes de desligar (evita liga/desliga na divisa).</summary>
        public float FolgaSaida = 10f;

        /// <summary>Jogador dentro da caixa da Vila (GTA4.ZonasCidade = PovoarCidade.Bairros), alargada por 'folga' metros.</summary>
        public static bool NaVila(Vector3 p, float folga = 0f)
        {
            foreach (var z in GTA4.ZonasCidade.zonas)
                if (z.bairro == GTA4.BairroPop.Vila && p.x >= z.min.x - folga && p.x <= z.max.x + folga && p.z >= z.min.z - folga && p.z <= z.max.z + folga) return true;
            return false;
        }
        const float DT = 1f / 60f;

        // ---------------- campo
        public bool CampoOk { get; private set; }
        Vector3 centro, ex, ez; float yChao;
        public float L = 30f, W = 28f, LarguraGol = 5f, AlturaGol = 2.14f;
        const float RAIO_TRAVE = 0.06f;   // meia espessura do poste (medida da Trave_1)

        // ---------------- jogo
        public Mundo W_ { get; private set; }
        PeladaIA_PES ia; public MotorPES Motor { get; private set; }
        public bool Jogando => W_ != null;
        public class Vaga
        {
            public Jogador j; public Morador m; public Personagem p; public TocadorPES toc; public Avatares.AvatarJogador av;
            public Vector3 posAnt, pos; public float yawAnt, yaw;
            /// <summary>Posição do corpo na tela: segue o motor; num salto (reinício de jogo, mergulho) vai correndo até lá.</summary>
            public Vector3 vis; public bool alcancando;
            public bool umaVez; public EstadoJog estAnt; public EstadoGK gkAnt; public float proxPedir;
            // agendado: começa o clipe num quadro futuro (defesa planejada antes do alcance do clipe)
            public ClipePES pendente; public int pendTick; public float pendQ0;
            public int tickGolpeEsperado = -1;
            // estado salvo do morador
            public bool agenda, vida, gestos, nav, cc, rotaPropria; public Vector3 posOriginal; public float yawOriginal;
            public string animLoco;
            /// <summary>Caminho a pé até o lugar dele no campo, entrando pela passagem do muro (21/10/2026, T04).</summary>
            public List<Vector3> rota;
            public Vaga Copia() => (Vaga)MemberwiseClone();
        }

        // ---------------- 21/10/2026 (T04_muros): o muro do campinho é sólido (colisor) e tem duas passagens abertas.
        // Os moradores ENTRAM a pé pela passagem mais perto (antes eram postos dentro do campo) e, no Terminar(), SAEM a pé por ela
        // antes de voltar para a vida deles (antes ficavam presos lá dentro). Passagens = objetos "Passagem_Campinho_*" da cena
        // (posição no meio do vão, frente = para fora); área murada = "Campinho_Interior" (posição = centro, escala = medida interna).
        readonly List<(Vector3 dentro, Vector3 fora, Vector3 saida)> passagens = new List<(Vector3, Vector3, Vector3)>();
        Vector3 areaCentro, areaMeia; Quaternion areaRot = Quaternion.identity; bool temArea;
        class Saida { public Vaga v; public List<Vector3> rota; }
        readonly List<Saida> saidas = new List<Saida>();
        bool entrando; float entrandoDesde;
        const float VEL_ENTRA = 3.0f, VEL_SAI = 1.35f;
        public readonly List<Vaga> Vagas = new List<Vaga>();
        GameObject bola; float raioBolaVisual = 0.11f; Vector3 bolaAnt, bolaPos; Quaternion bolaRot = Quaternion.identity;
        float acc, proxChecagem; int ultimoFaltando = -1;
        public int Ticks { get; private set; }

        // ---------------- medidas para o teste em Play
        public int ContatosClipe, GolpesMotor, DesvioContatoMax, GolpesNoContato, PreparosCancelados;
        public readonly Dictionary<string, int> Eventos = new Dictionary<string, int>();
        public readonly Dictionary<int, int> ClipesUsados = new Dictionary<int, int>();
        public int TravesBatidas;

        // ---------------- 16/10/2026 (Eduardo): ao chegar no campinho aparece "Jogar com eles"; o jogador entra no lugar de um de linha do
        // time A (o morador volta para a vida dele) e comanda pelo motor do PES (linhas [HUMANO]); X sai e a pelada recomeça com moradores.
        /// <summary>Painel de escolha e avisos (o Jogo liga ao EscolhaUI e à HUD no visual Pipaverso).</summary>
        public static System.Action<string, string[], System.Action<int>> Perguntar;
        public static System.Action<string, string> Avisar;
        /// <summary>Fecha o painel de escolha aberto (o jogador saiu do campo sem responder).</summary>
        public static System.Action CancelarPergunta;
        public Vaga Humana { get; private set; }
        public bool HumanoAtivo => Humana != null;
        public string Dica { get; private set; } = "";
        PipaVerse.Jogador jogH; bool painelVisto, painelAberto; float barraIni = -1f, ordemEm = -9f;

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() => CargaCidade.Sempre("PeladaPES.Iniciar", IniciarNaCarga);
        static void IniciarNaCarga()
        {
            if (!Ativo || SceneManager.GetActiveScene().name != "ReeloCity" || Instancia != null) return;
            new GameObject("PeladaPES_Vila").AddComponent<PeladaPES>();
        }

        void Awake()
        {
            Instancia = this; MedirCampo();
            // 06/11/2026 (agente WW): com os marcos do pacote o campo é medido sem as traves carregadas; o chão (raios) só existe
            // quando a célula do campinho chega — então mede de novo a cada cena perto que chega, até o raio achar o chão
            if (PipaVerse.Mundo.DadosSetoresCidade.TemMarcos) PipaVerse.Mundo.ObjetosSetor.AoCarregarCena(this, s => { if (!chaoMedido && !Jogando && CampoOk && PipaVerse.Mundo.StreamingSetores.ProntoEm(centro, 10f)) MedirCampo(); });
            AwakeResto();
        }
        /// <summary>06/11/2026 (agente WW): o raio do centro do campo achou o chão (a célula do campinho estava carregada).</summary>
        bool chaoMedido;
        void AwakeResto() { useGUILayout = false; /* 06/11/2026 (agente KK): OnGUI só com GUI.*, sem GUILayout — pula a passada de Layout do IMGUI a cada quadro */ }
        void OnDestroy() { if (Instancia == this) Instancia = null; }

        void Log(string s) { Debug.Log("[PeladaPES] " + s); Registro?.Invoke(s); }

        // =============================================================================== campo
        void MedirCampo()
        {
            // 06/11/2026 (agente WW): traves pelos marcos do pacote (DadosSetoresCidade); sem pacote, procura na cena como antes
            Bounds b1, b2;
            bool dados = PipaVerse.Mundo.DadosSetoresCidade.TemMarcos;
            if (dados)
            {
                if (!PipaVerse.Mundo.DadosSetoresCidade.Marco("Trave_1", out var m1) || !PipaVerse.Mundo.DadosSetoresCidade.Marco("Trave_2", out var m2) || !m1.temCaixa || !m2.temCaixa)
                { Log("traves Trave_1/Trave_2 não estão no pacote: pelada desligada"); return; }
                b1 = m1.caixa; b2 = m2.caixa;
            }
            else
            {
                var t1 = GameObject.Find("Trave_1"); var t2 = GameObject.Find("Trave_2");
                var r1 = t1 != null ? t1.GetComponent<Renderer>() : null; var r2 = t2 != null ? t2.GetComponent<Renderer>() : null;
                if (r1 == null || r2 == null) { Log("traves Trave_1/Trave_2 não achadas: pelada desligada"); return; }
                b1 = r1.bounds; b2 = r2.bounds;
            }
            var c1 = b1.center; var c2 = b2.center; c1.y = c2.y = 0f;
            ex = (c2 - c1); L = ex.magnitude; ex /= L; ez = Vector3.Cross(Vector3.up, ex).normalized;   // ez = esquerda de quem olha +ex
            yChao = b1.min.y;
            chaoMedido = false;
            if (Physics.Raycast((c1 + c2) * 0.5f + Vector3.up * (b1.max.y + 5f), Vector3.down, out var h, 30f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) { yChao = h.point.y; chaoMedido = true; }
            centro = (c1 + c2) * 0.5f; centro.y = yChao;
            float larg = Mathf.Abs(Vector3.Dot(b1.size, ez)); LarguraGol = Mathf.Max(2f, larg - 2f * RAIO_TRAVE);
            AlturaGol = Mathf.Max(1.5f, b1.max.y - yChao - RAIO_TRAVE);
            // largura útil: o gramado do campinho (o maior piso "grama" que contém o centro), 1 m de folga de cada lado
            float largura = 28f;
            if (dados)
            {
                var gs = new List<PipaVerse.Mundo.MarcoSetor>(); PipaVerse.Mundo.DadosSetoresCidade.Gramados(gs);
                foreach (var g in gs)
                {
                    var b = g.caixa; if (!b.Contains(new Vector3(centro.x, b.center.y, centro.z)) || b.size.x > 80f || b.size.z > 80f) continue;
                    largura = Mathf.Abs(Vector3.Dot(b.size, ez)) - 2f; break;
                }
            }
            else
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.name.ToLowerInvariant().Contains("grama")) continue;
                var b = r.bounds; if (!b.Contains(new Vector3(centro.x, b.center.y, centro.z)) || b.size.x > 80f || b.size.z > 80f) continue;
                largura = Mathf.Abs(Vector3.Dot(b.size, ez)) - 2f; break;
            }
            W = Mathf.Clamp(largura, 12f, 40f);
            MedirPassagens();
            CampoOk = true;
            Log($"campo: centro {centro:F2}, comprimento {L:F2} m, largura útil {W:F1} m, gol {LarguraGol:F2} × {AlturaGol:F2} m, chão y {yChao:F2}");
        }

        // =============================================================================== muro e passagens (21/10/2026, T04)
        void MedirPassagens()
        {
            passagens.Clear(); temArea = false;
            // 06/11/2026 (agente WW): área murada e passagens pelos marcos do pacote; sem pacote, na cena como antes
            if (PipaVerse.Mundo.DadosSetoresCidade.TemMarcos)
            {
                if (PipaVerse.Mundo.DadosSetoresCidade.Marco("Campinho_Interior", out var ma))
                { areaCentro = ma.p; areaMeia = ma.escala * 0.5f; areaRot = ma.rot; temArea = true; }
                var ps = new List<PipaVerse.Mundo.MarcoSetor>(); PipaVerse.Mundo.DadosSetoresCidade.Marcos("Passagem_Campinho", ps);
                foreach (var mp in ps)
                {
                    var f = mp.rot * Vector3.forward; f.y = 0f; f.Normalize();
                    passagens.Add((Chao(mp.p - f * 1.2f), Chao(mp.p + f * 1.2f), Chao(mp.p + f * 3.0f)));
                }
                Log($"muro do campinho (pacote): área murada {(temArea ? "ok" : "não achada")}, {passagens.Count} passagens");
                return;
            }
            var area = GameObject.Find("Campinho_Interior");
            if (area != null) { areaCentro = area.transform.position; areaMeia = area.transform.lossyScale * 0.5f; areaRot = area.transform.rotation; temArea = true; }
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("Passagem_Campinho")) continue;
                var f = t.forward; f.y = 0f; f.Normalize();
                passagens.Add((Chao(t.position - f * 1.2f), Chao(t.position + f * 1.2f), Chao(t.position + f * 3.0f)));
            }
            Log($"muro do campinho: área murada {(temArea ? "ok" : "não achada")}, {passagens.Count} passagens");
        }

        /// <summary>Dentro da área murada do campinho.</summary>
        bool Dentro(Vector3 p)
        {
            if (!temArea) return false;
            var l = Quaternion.Inverse(areaRot) * (p - areaCentro);
            return Mathf.Abs(l.x) < areaMeia.x && Mathf.Abs(l.z) < areaMeia.z && l.y > -2f && l.y < 4f;
        }

        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;
        }

        /// <summary>De fora até o lugar no campo: NavMesh até a frente da passagem mais perto, atravessa o vão e vai ao lugar.</summary>
        List<Vector3> RotaEntrada(Vector3 de, Vector3 lugar)
        {
            if (!temArea || passagens.Count == 0 || Dentro(de)) return null;
            var ps = passagens.OrderBy(q => Vector3.Distance(de, q.saida) + Vector3.Distance(q.dentro, lugar)).First();
            var r = new List<Vector3>();
            var cam = new UnityEngine.AI.NavMeshPath();
            if (UnityEngine.AI.NavMesh.SamplePosition(de, out var a, 2f, UnityEngine.AI.NavMesh.AllAreas) && UnityEngine.AI.NavMesh.SamplePosition(ps.saida, out var b, 2f, UnityEngine.AI.NavMesh.AllAreas)
                && UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, cam) && cam.status == UnityEngine.AI.NavMeshPathStatus.PathComplete)
                r.AddRange(cam.corners.Skip(1));
            r.Add(ps.saida); r.Add(ps.fora); r.Add(ps.dentro); r.Add(lugar);
            return r;
        }

        /// <summary>De dentro do campo até fora do muro, pela passagem mais perto.</summary>
        List<Vector3> RotaSaida(Vector3 de)
        {
            if (!temArea || passagens.Count == 0 || !Dentro(de)) return null;
            var ps = passagens.OrderBy(q => Vector3.Distance(de, q.dentro)).First();
            return new List<Vector3> { ps.dentro, ps.fora, ps.saida };
        }

        /// <summary>Anda o corpo pela rota (velocidade v, animação a do Personagem). Devolve true quando chega no fim.</summary>
        bool Andar(Morador m, Personagem p, List<Vector3> rota, float vel, string a, float dt)
        {
            if (m == null || rota == null || rota.Count == 0) return true;
            var pos = m.transform.position; float passo = vel * dt; float yaw = m.Yaw;
            while (rota.Count > 0 && passo > 0f)
            {
                var d = rota[0] - pos; d.y = 0f; float dist = d.magnitude;
                if (dist <= passo) { pos = new Vector3(rota[0].x, pos.y, rota[0].z); passo -= dist; rota.RemoveAt(0); continue; }
                pos += d / dist * passo; yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Tri.YawDe(d) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 10f)) * Mathf.Deg2Rad; passo = 0f;
            }
            pos = Chao(pos);
            m.Reposicionar(pos, yaw);
            // 04/12/2026 (ninguém desliza): era o clipe pedido com ritmo preso em 0,6…1,6 — entrando a 3,0 m/s no "correr" o pé ia a
            // 0,6 × 6,2 = 3,72 m/s (adulto), e saindo a 1,35 m/s no andar_natural (0,88) o teto 1,6 deixava o pé a 1,41 com o corpo a 1,35
            // só por sorte. Agora o caminho único do Personagem escolhe andar/correr pelo que os clipes cobrem sem escorregar (correr a partir
            // de 0,6 × v_nat_correr) e o ritmo é vel / v_natural. Quem pede "correr" pede o correr o quanto antes (mínimo 0).
            if (p != null) { if (rota.Count > 0) p.TocarLocomocao(vel, 0f, "andar", "correr", a == "correr" ? 0f : 3.2f, 0.25f, 0.25f); else p.Tocar("idle_peso", 0.25f); }
            return rota.Count == 0;
        }

        /// <summary>Início da pelada: os 6 entram a pé pela passagem; o jogo só começa quando todos chegaram (limite de 90 s).</summary>
        void AndarEntrada(float dt)
        {
            bool todos = true;
            foreach (var v in Vagas)
            {
                if (v.m == null || v.rota == null) continue;
                if (Andar(v.m, v.p, v.rota, VEL_ENTRA, "correr", dt)) { v.rota = null; v.vis = v.posAnt = v.m.transform.position; v.alcancando = true; }
                else todos = false;
            }
            if (todos || UnityEngine.Time.time - entrandoDesde > 90f)
            {
                foreach (var v in Vagas) if (v.m != null && v.rota != null) { v.rota = null; v.vis = v.posAnt = v.m.transform.position; v.alcancando = true; }
                entrando = false; acc = 0f;
            }
        }

        /// <summary>Fim da pelada: quem está dentro do muro sai andando pela passagem e só então volta para a vida dele.</summary>
        void AndarSaidas(float dt)
        {
            for (int i = saidas.Count - 1; i >= 0; i--)
            {
                var s = saidas[i];
                if (s.v.m == null) { saidas.RemoveAt(i); continue; }
                if (Andar(s.v.m, s.v.p, s.rota, VEL_SAI, "andar", dt)) { DevolverMorador(s.v); saidas.RemoveAt(i); }
            }
        }

        public Vector3 Mundo(Vector2 p) => centro + ex * p.x + ez * p.y;
        public Vector2 Ia(Vector3 m) { var d = m - centro; return new Vector2(Vector3.Dot(d, ex), Vector3.Dot(d, ez)); }
        Vector3 Dir(float grausIa) { float a = grausIa * Mathf.Deg2Rad; return ex * Mathf.Cos(a) + ez * Mathf.Sin(a); }
        public Vector3 BolaMundo
        {
            get { var b = W_.Bola.M.b; return centro + ex * (b.x / 256f) + ez * (b.z / 256f) + Vector3.up * (-b.y / 256f); }
        }

        // =============================================================================== ligar / desligar
        void Update()
        {
            if (!CampoOk) return;
            if (UnityEngine.Time.time >= proxChecagem)
            {
                proxChecagem = UnityEngine.Time.time + 1f;
                var jog = PipaVerse.Jogador.Atual;
                bool dia = CicloDiaNoite.Noite < 0.5f;
                if (!Jogando && (ForcarLigar || (dia && jog != null && NaVila(jog.Posicao)))) Comecar();
                else if (Jogando && !ForcarLigar && (jog == null || !NaVila(jog.Posicao, FolgaSaida) || !dia)) Terminar();
            }
            if (saidas.Count > 0) AndarSaidas(Mathf.Min(UnityEngine.Time.deltaTime, 0.1f));
            if (!Jogando) { Humano(); return; }
            Humano(); if (!Jogando) return;
            if (entrando) { AndarEntrada(Mathf.Min(UnityEngine.Time.deltaTime, 0.1f)); if (entrando) return; }
            // 60 Hz só na pelada
            acc += Mathf.Min(UnityEngine.Time.deltaTime, 0.1f);
            while (acc >= DT) { acc -= DT; Tick(); }
            Renderizar(acc / DT);
        }

        // =============================================================================== o jogador na pelada (16/10/2026)
        void Humano()
        {
            if (jogH == null) jogH = PipaVerse.Jogador.Atual;
            if (jogH == null) return;
            var pi = Ia(jogH.Posicao); bool noCampo = Mathf.Abs(pi.x) < L / 2f + 3f && Mathf.Abs(pi.y) < W / 2f + 3f;
            PipaVerse.EsporteTeclas.Futebol = HumanoAtivo;
            if (!HumanoAtivo)
            {
                Dica = "";
                // 22/10/2026: saiu do campo sem responder -> o painel "Bora entrar?" fecha (antes ficava na tela pelo mapa todo)
                // 06/12/2026 (Eduardo, item 3): "tira esse modo de jogar bola, deixa só os NPC jogando" -> o painel "Bora entrar?"
                // não abre mais; a pelada dos moradores segue sozinha. Se um painel antigo estiver aberto, fecha.
                if (painelAberto) { painelAberto = false; CancelarPergunta?.Invoke(); }
                if (noCampo && !painelVisto) { painelVisto = true; UnityEngine.Debug.Log("[Pelada] jogador no campinho: modo jogar desligado, só os moradores jogam"); }
                if (!noCampo) painelVisto = false;
                return;
            }
            ComandosHumano();
        }

        /// <summary>O jogador assume o de linha do time A mais perto dele; o morador volta para a vida dele.</summary>
        void Entrar()
        {
            if (!Jogando || HumanoAtivo || jogH == null) return;
            var jogo = FindFirstObjectByType<PipaVerse.Jogo>(); var go = jogo != null ? jogo.gameObject : null;
            var av = go != null ? go.GetComponent<Avatares.AvatarJogador>() : null;
            if (av == null || !av.Pronto) { Avisar?.Invoke("O seu avatar ainda está carregando", "ruim"); return; }
            var pIa = Ia(jogH.Posicao);
            Vaga v = null; float melhor = 999f;
            foreach (var x in Vagas) { if (x.j.Time != W_.A || x.j.EhGoleiro || x.m == null) continue; float d = Vector2.Distance(x.j.Pos, pIa); if (d < melhor) { melhor = d; v = x; } }
            if (v == null) return;
            var rs = RotaSaida(v.m.transform.position);                       // 21/10 (T04): o morador que cede a vaga sai andando pela passagem
            if (rs != null) { v.toc.Soltar(1f); v.toc.Passo60(); v.toc.enabled = false; saidas.Add(new Saida { v = v.Copia(), rota = rs }); }
            else DevolverMorador(v);
            v.m = null; v.p = jogH.personagem; v.av = av;
            v.toc = go.GetComponent<TocadorPES>() ?? go.AddComponent<TocadorPES>(); v.toc.enabled = true; v.toc.AoContato = (t, c) => AoContatoClipe(v, c);
            v.j.Humano = true; v.j.Ordem = Ordem.Nenhuma; v.j.Pos = pIa; v.j.Alvo = pIa; v.j.VelAlvoU = -1; v.j.BarraHumano = -1;
            Motor.PrepararJogador(v.j);
            v.pos = v.vis = v.posAnt = NoChao(jogH.Posicao); v.alcancando = false; v.umaVez = false; v.animLoco = null;
            jogH.congelado = true;
            Humana = v; PipaVerse.EsporteTeclas.Futebol = true;
            Avisar?.Invoke("Você entrou no time! Clique passa, segure o direito e solte para chutar, X sai", "bom");
        }

        void DevolverMorador(Vaga v)
        {
            if (v.m == null) return;
            v.toc.Soltar(1f); v.toc.Passo60(); v.toc.enabled = false;
            var ag = v.m.GetComponent<AgendaNpc>(); var vi = v.m.GetComponent<VidaNpc>(); var ge = v.m.GetComponent<GestosNpc>(); var na = v.m.GetComponent<NavegacaoNpc>(); var cc = v.m.GetComponent<CharacterController>();
            v.m.rotaPropria = v.rotaPropria;
            if (cc != null) cc.enabled = v.cc;
            if (na != null) { na.enabled = v.nav; if (v.nav) na.Suspender(false); }
            if (vi != null) vi.enabled = v.vida;
            if (ge != null) ge.enabled = v.gestos;
            if (ag != null) ag.enabled = v.agenda;
            if (!saindo) try { v.p?.Tocar("idle_peso", 0.3f); } catch (System.Exception) { }
        }

        void SoltarHumano()
        {
            if (Humana == null) return;
            var v = Humana; Humana = null; PipaVerse.EsporteTeclas.Futebol = false; Dica = "";
            if (!saindo) try { v.toc.Soltar(1f); v.toc.Passo60(); } catch (System.Exception) { }
            v.toc.enabled = false;
            if (jogH != null) { jogH.congelado = false; jogH.poseFixa = null; }
        }

        /// <summary>X (ou fim da pelada): o jogador sai; a pelada recomeça com 6 moradores na próxima checagem.</summary>
        void SairDaPelada(string msg)
        {
            SoltarHumano(); Terminar(); painelVisto = true;
            Avisar?.Invoke(msg, "neutro");
        }

        void PorJogador(Vector3 p, float yaw)
        {
            if (jogH == null) return;
            var cc = jogH.GetComponent<CharacterController>(); bool on = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            jogH.transform.position = p; jogH.transform.rotation = Tri.Rot(yaw); jogH.facing = yaw;
            if (cc != null) cc.enabled = on;
        }

        void ComandosHumano()
        {
            var v = Humana; var j = v.j; var B = W_.Bola;
            var kb = PipaVerse.Entrada.Digitando ? null : UnityEngine.InputSystem.Keyboard.current; var ms = UnityEngine.InputSystem.Mouse.current;
            if (kb != null && kb.xKey.wasPressedThisFrame) { SairDaPelada("Você saiu da pelada"); return; }
            bool travado = Cursor.lockState == CursorLockMode.Locked;
            var dir = jogH.UltimaIntencao != null ? jogH.UltimaIntencao.dir : Vector3.zero; dir.y = 0f; if (dir.sqrMagnitude > 1f) dir.Normalize();
            var d = new Vector2(Vector3.Dot(dir, ex), Vector3.Dot(dir, ez));
            bool corre = kb != null && kb.leftShiftKey.isPressed;
            j.DirHumano = d; j.CorreHumano = corre; j.VelAlvoU = -1;
            j.Alvo = d.sqrMagnitude > 0.0025f ? j.Pos + d.normalized * 3f : j.Pos;
            j.Passo = corre ? 3 : d.magnitude > 0.5f ? 2 : 1;
            bool comBola = B.Dono == j;
            bool clique = travado && ms != null && ms.leftButton.wasPressedThisFrame;
            bool dirIni = travado && ms != null && ms.rightButton.wasPressedThisFrame, dirSolta = ms != null && ms.rightButton.wasReleasedThisFrame;
            float agora = UnityEngine.Time.time;
            // 03/11/2026 (Eduardo: "não consigo chutar andando/correndo"): bola SOLTA ao alcance (empurrada na corrida, rebote, dividida que
            // sobrou) conta como dele para segurar/soltar o direito — ao soltar ele ganha a posse (MotorPES.DarPosse) e o chute sai.
            bool bolaPerto = !comBola && B.Dono == null && B.Altura <= ALTURA_BOLA_SOLTA && Vector2.Distance(j.Pos, B.Pos) <= AlcanceBolaSolta(j);
            if (bolaPerto && (dirIni || (dirSolta && barraIni >= 0f))) { Motor.DarPosse(j); comBola = true; }
            // a ordem vale mais tempo em movimento: correndo, a bola vai à frente e o toque só sai quando o pé a alcança de novo
            float validade = j.Speed > VEL_ANDANDO ? ORDEM_VALIDADE_MOVENDO : ORDEM_VALIDADE_PARADO;
            if (j.Ordem != Ordem.Nenhuma && j.Ordem != Ordem.Proteger && j.Preparo == 0 && (!comBola || agora - ordemEm > validade)) j.Ordem = Ordem.Nenhuma;
            if (comBola)
            {
                if (clique) { j.AlvoJog = Companheiro(j, d); j.Ordem = Ordem.Passe; ordemEm = agora; }
                else if (kb != null && kb.qKey.wasPressedThisFrame) { j.AlvoJog = Companheiro(j, d); j.Ordem = Ordem.Enfiada; ordemEm = agora; }
                else if (kb != null && kb.eKey.wasPressedThisFrame) { j.AlvoJog = Companheiro(j, d); j.Ordem = Ordem.EnfiadaAlta; ordemEm = agora; }
                if (dirIni) barraIni = agora;
                if (dirSolta && barraIni >= 0f)
                {
                    j.BarraHumano = Mathf.RoundToInt(Mathf.Clamp01((agora - barraIni) / 1f) * 128f);
                    j.Ordem = kb != null && kb.leftCtrlKey.isPressed ? Ordem.Cavadinha : Ordem.Chute; ordemEm = agora; barraIni = -1f;
                }
                bool prot = kb != null && kb.cKey.isPressed;
                if (prot && j.Ordem == Ordem.Nenhuma) j.Ordem = Ordem.Proteger; else if (!prot && j.Ordem == Ordem.Proteger) j.Ordem = Ordem.Nenhuma;
            }
            else
            {
                // segurando o direito sem a bola: a barra continua enchendo enquanto a bola estiver solta e não muito longe (correndo atrás dela)
                bool carrega = B.Dono == null && Vector2.Distance(j.Pos, B.Pos) <= ALCANCE_CARREGAR && ms != null && ms.rightButton.isPressed;
                if (dirIni && carrega) barraIni = agora;
                if (!carrega) barraIni = -1f;
                if (j.Ordem == Ordem.Proteger) j.Ordem = Ordem.Nenhuma;
                if (clique) ia.BoteHumano(j);
            }
            Dica = $"Pelada  ·  Seu time {W_.A.Gols} × {W_.B.Gols} Eles  ·  " +
                   (comBola ? "clique passa  ·  segure o direito e solte chuta (Ctrl = cavadinha)  ·  Q enfiada  ·  E lançamento  ·  C protege" : "clique dá o bote  ·  Shift corre") +
                   "  ·  X sai";
        }

        // ---------------- 03/11/2026: chute andando/correndo do jogador (ajustes; m, s, m/s)
        /// <summary>Validade (s) da ordem de chute/passe parado (era fixa em 1,2 s).</summary>
        public static float ORDEM_VALIDADE_PARADO = 1.2f;
        /// <summary>Validade (s) da ordem em movimento: correndo com a bola à frente, espera o próximo alcance do pé.</summary>
        public static float ORDEM_VALIDADE_MOVENDO = 3.0f;
        /// <summary>Acima disto (m/s, velocidade do motor) o jogador está andando/correndo.</summary>
        public static float VEL_ANDANDO = 0.5f;
        /// <summary>Bola solta ao alcance do pé: base (m) + por m/s de velocidade (a passada é mais longa correndo), com teto.</summary>
        public static float ALCANCE_BOLA_SOLTA = 0.9f, ALCANCE_BOLA_SOLTA_POR_MS = 0.1f, ALCANCE_BOLA_SOLTA_MAX = 1.4f;
        /// <summary>Altura máxima (m) da bola solta para pegar a posse no chute.</summary>
        public static float ALTURA_BOLA_SOLTA = 0.5f;
        /// <summary>Distância (m) da bola solta em que a barra do chute continua enchendo.</summary>
        public static float ALCANCE_CARREGAR = 4f;
        static float AlcanceBolaSolta(Jogador j) => Mathf.Min(ALCANCE_BOLA_SOLTA_MAX, ALCANCE_BOLA_SOLTA + ALCANCE_BOLA_SOLTA_POR_MS * j.Speed);

        /// <summary>Companheiro na direção apontada (ou da frente): o mais alinhado e mais perto; goleiro só se não tiver outro.</summary>
        Jogador Companheiro(Jogador j, Vector2 d)
        {
            var f = d.sqrMagnitude > 0.01f ? d.normalized : new Vector2(Mathf.Cos(j.Frente * Mathf.Deg2Rad), Mathf.Sin(j.Frente * Mathf.Deg2Rad));
            Jogador m = null; float nota = -99f;
            foreach (var o in j.Time.Js)
            {
                if (o == j) continue; var dv = o.Pos - j.Pos;
                float n = Vector2.Dot(dv.normalized, f) * 3f - dv.magnitude * 0.08f - (o.EhGoleiro ? 1.5f : 0f);
                if (n > nota) { nota = n; m = o; }
            }
            return m;
        }

        void OnGUI()
        {
            if (!HumanoAtivo || barraIni < 0f) return;
            // 08/12/2026 (pente fino de design): medidas em unidades da tela de referência 1280×720, na mesma escala do Canvas
            // (EscalaResponsiva: largura abaixo de 16:9, altura acima) — em pixels fixos a barra ficava minúscula em 1440p/4K
            float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float w = 260f * s, h = 16f * s, b = 3f * s, x = (Screen.width - w) / 2f, y = Screen.height * 0.72f, c = Mathf.Clamp01((UnityEngine.Time.time - barraIni) / 1f);
            var c0 = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(new Rect(x - b, y - b, w + 2f * b, h + 2f * b), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.55f, 0.1f, 1f); GUI.DrawTexture(new Rect(x, y, w * c, h), Texture2D.whiteTexture);
            GUI.color = c0;
        }

        // saindo do Play/descarregando a cena: os grafos de animação já foram destruídos — devolve os moradores sem tocar animação (15/10:
        // Personagem.Tocar no OnDisable dava "PlayableGraph is invalid")
        bool saindo;
        void OnApplicationQuit() { saindo = true; }
        void OnDisable()
        {
            if (Jogando) { saindo = true; Terminar(); }
            if (saidas.Count > 0) { saindo = true; foreach (var s in saidas) DevolverMorador(s.v); saidas.Clear(); }
        }

        /// <summary>Escolhe 6 moradores Genies prontos (crianças e adolescentes primeiro) e começa o jogo.</summary>
        public bool Comecar()
        {
            if (Jogando || !CampoOk) return false;
            var cands = new List<(Morador m, Avatares.AvatarJogador av, float nota)>();
            foreach (var m in FindObjectsByType<Morador>(FindObjectsSortMode.None))
            {
                if (m == null || m.info == null || m.info.kind != "pedestre" || m.NoBanco) continue;
                var av = m.GetComponent<Avatares.AvatarJogador>(); if (av == null || !av.Pronto || av.Raiz == null) continue;
                if (m.GetComponent<GrupoNpc>() != null) continue;
                if (saidas.Any(s => s.v.m == m)) continue;                    // ainda saindo do campinho da partida anterior
                var ag = m.GetComponent<AgendaNpc>(); if (ag != null && (ag.Escondido || ag.Sentado)) continue;
                if ((m.GetComponent<ReacaoNpc>() is ReacaoNpc r && r.Ativo) || (m.GetComponent<RevideNpc>() is RevideNpc rv && rv.Ativo)) continue;
                float dist = Vector3.Distance(m.transform.position, centro); if (dist > 260f) continue;
                var f = m.GetComponent<VidaNpc>()?.ficha;
                if (f != null && f.ene <= 0.3f) continue;                     // idoso (mesma regra da AgendaNpc) não entra na pelada
                if (m.name.ToLowerInvariant().Contains("idos")) continue;
                float h = Altura(av);
                float nota = (h < 1.5f ? 100f : h < 1.68f ? 50f : 0f) + (f != null ? f.ene * 20f : 10f) - dist * 0.1f;
                cands.Add((m, av, nota));
            }
            if (cands.Count < 6) { if (cands.Count != ultimoFaltando) Log($"só {cands.Count} moradores Genies prontos por perto: pelada não começa"); ultimoFaltando = cands.Count; return false; }
            ultimoFaltando = -1;
            var esc = cands.OrderByDescending(c => c.nota).Take(6).ToList();

            W_ = new Mundo { L = L, W = W, LarguraGol = LarguraGol, AlturaGol = AlturaGol, Dificuldade = 3 };
            W_.A = new Time { S = 1 }; W_.B = new Time { S = -1 };
            Vagas.Clear();
            // goleiro-linha de cada time = o de menos energia (fica no gol); os de linha alternados
            var timeA = new List<(Morador m, Avatares.AvatarJogador av, float nota)>(); var timeB = new List<(Morador m, Avatares.AvatarJogador av, float nota)>();
            for (int i = 0; i < esc.Count; i++) (i % 2 == 0 ? timeA : timeB).Add(esc[i]);
            int id = 0;
            foreach (var (t, lista) in new[] { (W_.A, timeA), (W_.B, timeB) })
            {
                var ord = lista.OrderBy(x => x.m.GetComponent<VidaNpc>()?.ficha?.ene ?? 0.5f).ToList();
                for (int i = 0; i < ord.Count; i++)
                {
                    var (m, av, _) = ord[i];
                    var j = new Jogador { Id = id++, Time = t, EhGoleiro = i == 0, F = FichaDe(m, av, i == 0) };
                    j.Pos = new Vector2(-t.S * (i == 0 ? L / 2f - 0.5f : 5f), i == 2 ? 4f : -4f);
                    j.Frente = t.S > 0 ? 0f : 180f; j.Alvo = j.Pos;
                    t.Js.Add(j);
                    Vagas.Add(Recrutar(m, av, j));
                }
            }
            ia = new PeladaIA_PES(W_);
            Motor = new MotorPES(W_, ia, 2013 + System.DateTime.Now.Second);
            Motor.Evento = AoEvento; Motor.PreparoDoClipe = Preparo; Motor.PosPassoBola = LimitarBola;   // trave, travessão e rede: o próprio MotorPES (MedidaGol do campinho)
            W_.Estado = EstadoJogo.SaidaDeBola; W_.TimeQueRepoe = W_.A;
            entrando = false; entrandoDesde = UnityEngine.Time.time;
            foreach (var v in Vagas)
            {
                v.pos = v.posAnt = v.vis = NoChao(Mundo(v.j.Pos)); v.yaw = v.yawAnt = Tri.YawDe(Dir(v.j.Frente));
                v.rota = RotaEntrada(v.m.transform.position, v.pos);          // 21/10 (T04): entra a pé pela passagem do muro
                if (v.rota != null) { entrando = true; v.vis = v.posAnt = v.m.transform.position; v.p?.Tocar("idle_peso", 0.2f); }
                else if (Dentro(v.m.transform.position)) { v.vis = v.posAnt = v.m.transform.position; v.alcancando = true; }   // já dentro: vai correndo
                else v.m.Reposicionar(v.pos, v.yaw);
            }
            CriarBola();
            acc = 0f; Ticks = 0; ContatosClipe = GolpesMotor = DesvioContatoMax = GolpesNoContato = PreparosCancelados = TravesBatidas = BolaLimitada = 0; Eventos.Clear(); ClipesUsados.Clear();
            Log($"começou: {string.Join(", ", Vagas.Select(v => v.m.name + (v.j.EhGoleiro ? " (gol)" : "") + (v.j.Time == W_.A ? " A" : " B") + $" {Altura(v.av):0.00} m"))}; {ClipesPES.Relato}");
            return true;
        }

        static float Altura(Avatares.AvatarJogador av) => av.alturaAlvo > 0.5f ? av.alturaAlvo : 1.6f;

        /// <summary>Ficha do PES pela ficha do morador (VidaNpc): energia → velocidade/explosão, coragem → defesa/equilíbrio, curiosidade → drible…</summary>
        static Ficha FichaDe(Morador m, Avatares.AvatarJogador av, bool goleiro)
        {
            var f = m.GetComponent<VidaNpc>()?.ficha;
            float ene = f?.ene ?? 0.5f, cor = f?.cor ?? 0.5f, cur = f?.cur ?? 0.5f, soc = f?.soc ?? 0.5f, pav = f?.pav ?? 0.5f, sim = f?.sim ?? 0.5f;
            int V(float x, int b = 58, int k = 30) => Mathf.Clamp(b + Mathf.RoundToInt(x * k), 40, 95);
            int hash = 0; foreach (var c in m.name) hash = hash * 31 + c;
            return new Ficha
            {
                VelocidadeMaxima = V(ene), Explosao = V(ene, 60, 25), Resposta = V((ene + cur) * 0.5f), Equilibrio = V(cor, 55),
                Defesa = V(cor * 0.7f + (1f - pav) * 0.3f, 55), DriblePrecisao = V(cur), DribleVelocidade = V((cur + ene) * 0.5f),
                DominioDeBola = V((cur + sim) * 0.5f), PasseCurtoPrecisao = V(soc, 60, 25), PasseCurtoVelocidade = V(soc, 60, 20),
                PasseLongoPrecisao = V(soc, 55, 25), PasseLongoVelocidade = V(soc, 55, 20), ChutePrecisao = V(cor, 55, 30), ForcaChute = V(ene, 55, 30),
                Efeito = V(cur, 55, 25), HabilidadeGoleiro = goleiro ? V(1f - pav, 60, 25) : 50, AlturaCm = Mathf.RoundToInt(Altura(av) * 100f),
                PePreferido = (hash & 3) == 0 ? 1 : 0, TendenciaATQ = Mathf.Clamp(Mathf.RoundToInt(cor * 2f), 0, 2),
            };
        }

        Vaga Recrutar(Morador m, Avatares.AvatarJogador av, Jogador j)
        {
            var v = new Vaga { j = j, m = m, av = av, p = m.GetComponent<Personagem>(), posOriginal = m.transform.position, yawOriginal = m.Yaw };
            var ag = m.GetComponent<AgendaNpc>(); var vi = m.GetComponent<VidaNpc>(); var ge = m.GetComponent<GestosNpc>(); var na = m.GetComponent<NavegacaoNpc>(); var cc = m.GetComponent<CharacterController>();
            v.agenda = ag != null && ag.enabled; v.vida = vi != null && vi.enabled; v.gestos = ge != null && ge.enabled; v.nav = na != null && na.enabled; v.cc = cc != null && cc.enabled; v.rotaPropria = m.rotaPropria;
            if (ge != null) { ge.Parar(); ge.enabled = false; }
            if (ag != null) ag.enabled = false;
            if (vi != null) vi.enabled = false;
            if (na != null) { na.Suspender(true); na.enabled = false; }
            if (v.p != null) v.p.NovoDono();   // 04/12/2026 (N5): TocadorPES no corpo — a guarda do Personagem procura os donos de novo
            if (cc != null) cc.enabled = false;
            m.rotaPropria = true;
            v.toc = m.GetComponent<TocadorPES>() ?? m.gameObject.AddComponent<TocadorPES>();
            v.toc.enabled = true; v.toc.AoContato = (t, c) => AoContatoClipe(v, c);
            return v;
        }

        /// <summary>Fim do jogo: cada morador volta para a vida dele (agenda, navegação, conversa).</summary>
        public void Terminar()
        {
            if (!Jogando) return;
            SoltarHumano();
            Log($"terminou após {Ticks / 60f:0.0} s: {Motor.Est.Texto()}");
            foreach (var v in Vagas)
            {
                if (v.m == null) continue;
                // 21/10 (T04): dentro do muro, sai andando pela passagem (AndarSaidas) e só lá fora volta para a vida dele
                var rs = saindo ? null : RotaSaida(v.m.transform.position);
                if (rs != null) { v.toc.Soltar(1f); v.toc.Passo60(); v.toc.enabled = false; saidas.Add(new Saida { v = v, rota = rs }); continue; }
                DevolverMorador(v);
            }
            Vagas.Clear(); W_ = null; ia = null; Motor = null; entrando = false;
            if (bola != null) Destroy(bola);
        }

        // =============================================================================== passo de 60 Hz
        void Tick()
        {
            foreach (var v in Vagas) { v.posAnt = v.vis; v.yawAnt = v.yaw; }
            bolaAnt = bolaPos;
            Motor.Quadro();
            Ticks++;
            if (W_.Bola.M.ultimoEvento != 0) { TravesBatidas++; Contar(W_.Bola.M.ultimoEvento <= 2 ? "trave" : "armacao"); }
            foreach (var v in Vagas)
            {
                v.pos = NoChao(Mundo(v.j.Pos));
                v.yaw = Tri.YawDe(Dir(v.j.Frente));
                // o PES corta a cena nos reinícios (a IA põe cada um no lugar da cobrança de uma vez); aqui o corpo vai correndo
                var falta = v.pos - v.vis; falta.y = 0f; float df = falta.magnitude;
                if (df > 0.6f) v.alcancando = true;
                if (v.alcancando)
                {
                    float vmax = (v.j.EhGoleiro && v.toc.Atual != null && (v.toc.Atual.pasta ?? "").Contains("ponte")) ? 12f : 7.5f;
                    if (df <= vmax * DT + 0.05f) { v.vis = v.pos; v.alcancando = false; }
                    else { v.vis += falta / df * vmax * DT; v.vis.y = v.pos.y; if (v.toc.Livre || !v.umaVez) v.yaw = Tri.YawDe(falta); }
                }
                else v.vis = v.pos;
                if (v.tickGolpeEsperado >= 0 && W_.Quadro > v.tickGolpeEsperado + 1) { PreparosCancelados++; v.tickGolpeEsperado = -1; }
                if (v.pendente != null && W_.Quadro >= v.pendTick) { Tocar(v, v.pendente, v.pendQ0, true); v.pendente = null; }
                Animar(v);
                v.toc.Passo60();
            }
            bolaPos = BolaMundo;
            var mov = bolaPos - bolaAnt; mov.y = 0f;
            if (mov.sqrMagnitude > 1e-8f && W_.Bola.M.b.estado != 3)
                bolaRot = Quaternion.AngleAxis(mov.magnitude / raioBolaVisual * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, mov.normalized)) * bolaRot;
        }

        Vector3 NoChao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, yChao + 2f, p.z), Vector3.down, out var h, 4f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            else p.y = yChao;
            return p;
        }

        void Renderizar(float a)
        {
            foreach (var v in Vagas)
            {
                if (v.m == null && v != Humana) continue;
                var p = Vector3.Lerp(v.posAnt, v.vis, a);
                float y = Mathf.LerpAngle(v.yawAnt * Mathf.Rad2Deg, v.yaw * Mathf.Rad2Deg, a) * Mathf.Deg2Rad;
                if (v.m != null) v.m.Reposicionar(p, y); else PorJogador(p, y);
                v.toc.Alfa = a;
            }
            if (bola != null) { bola.transform.position = Vector3.Lerp(bolaAnt, bolaPos, a); bola.transform.rotation = bolaRot; }
        }

        void CriarBola()
        {
            var pf = Resources.Load<GameObject>("FutebolPES_Unity/BolaFutebol");
            bola = pf != null ? Instantiate(pf) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bola.name = "Bola_PeladaPES";
            foreach (var c in bola.GetComponentsInChildren<Collider>()) Destroy(c);
            bola.transform.localScale = Vector3.one;
            var rs = bola.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float diam = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (diam > 1e-4f) bola.transform.localScale = Vector3.one * (0.22f / diam);
            }
            raioBolaVisual = 0.11f;
            bolaPos = bolaAnt = BolaMundo;
        }

        // =============================================================================== proteção da bola
        /// <summary>
        /// Proteção (15/10, achado no teste): um toque de condução numa bola no ALTO (CondutorPES com a bola a 2–3 m) saía com
        /// vy de até 87 m/s para baixo e o quique devolvia para cima (bola a 60 m de altura). Enquanto a frente do PES não corrige
        /// o CondutorPES: |vel| ≤ 0x9FFF (teto de 135 km/h do PES), |vy| ≤ 15 m/s e vel nunca negativa.
        /// </summary>
        public int BolaLimitada;
        bool LimitarBola(MundoBola m)
        {
            var b = m.b; bool mexeu = false; const int TETO = 0x9FFF;
            if (b.vel < 0) { b.vel = -b.vel; b.ang = (b.ang + 0x8000) & 0xffff; mexeu = true; }
            if (b.vel > TETO) { b.vel = TETO; mexeu = true; }
            const int VY = 16384;   // 15 m/s na vertical (nos testes .NET sem o defeito a bola nunca passou de 2,5 m de altura)
            if (b.vy > VY) { b.vy = VY; mexeu = true; }
            if (b.vy < -VY) { b.vy = -VY; mexeu = true; }
            if (mexeu) { BolaLimitada++; Contar("bola_limitada"); }
            return false;
        }

        // =============================================================================== animação: ação → clipe (movimentos.md §9)
        void Contar(string k) { Eventos[k] = (Eventos.TryGetValue(k, out int n) ? n : 0) + 1; }

        Vaga VagaDe(Jogador j) { foreach (var v in Vagas) if (v.j == j) return v; return null; }

        void Tocar(Vaga v, ClipePES c, float q0, bool umaVez, float ritmo = 1f)
        {
            if (c == null) return;
            v.toc.Tocar(c, q0, ritmo);
            v.umaVez = umaVez;
            if (umaVez || v.animLoco != "pes") ClipesUsados[c.id] = (ClipesUsados.TryGetValue(c.id, out int n) ? n : 0) + 1;
            v.animLoco = "pes";
        }

        /// <summary>Quadro inicial para que o contato do clipe caia exatamente daqui a P passos de 60 Hz (P ≤ 2·contato − 0,5).</summary>
        static float Q0Contato(ClipePES c, int P) => Mathf.Max(0f, c.contato - 0.5f * (P + 1) + 0.25f);
        static int PMax(ClipePES c) => Mathf.Max(1, Mathf.FloorToInt(2f * c.contato - 0.5f));

        // ------------------------------------------------------------------ pedidos de clipe (SeletorClipesPES) e reservas
        /// <summary>Todo ID pedido pelo motor/seletor (para o teste) e os que não existem em Resources/FutebolPES.</summary>
        public readonly Dictionary<int, int> Pedidos = new Dictionary<int, int>(), Faltando = new Dictionary<int, int>();

        /// <summary>Pega o clipe pedido; se ele ainda não foi refeito/exportado, conta em Faltando e devolve null (quem chama usa a reserva).</summary>
        ClipePES Pedir(int id, bool espelho)
        {
            if (id < 0) return null;
            Pedidos[id] = (Pedidos.TryGetValue(id, out int n) ? n : 0) + 1;
            var c = ClipesPES.Pegar(id, espelho);
            if (c == null) Faltando[id] = (Faltando.TryGetValue(id, out int f) ? f : 0) + 1;
            return c;
        }

        bool AEsquerda(Vaga v, Vector3 alvo) => SeletorClipesPES.AEsquerda(v.j.Frente, v.j.Pos, Ia(alvo));

        /// <summary>Chute/passe/cabeceio: clipe do SeletorClipesPES; devolve quantos passos faltam até o CONTATO dele (o motor dá o Golpe nesse passo).</summary>
        int Preparo(Jogador j, Ordem o, ChutePES.Toque t)
        {
            var v = VagaDe(j); if (v == null) return 0;
            int id = SeletorClipesPES.Golpe(j, W_, o);
            var c = Pedir(id, j.F.PePreferido == 1) ?? ClipesPES.Pegar(o == Ordem.Chute ? 0x0EE : 0x790, j.F.PePreferido == 1);
            if (c == null || c.contato < 0) return 0;
            int P = Mathf.Clamp(PMax(c), 2, 14);
            Tocar(v, c, Q0Contato(c, P), true);
            v.tickGolpeEsperado = W_.Quadro + P;
            return P;
        }

        void AoContatoClipe(Vaga v, ClipePES c) { ContatosClipe++; }

        void UmaVez(Vaga v, int id, bool espelho, int reserva = -1, bool noContato = true)
        {
            var c = Pedir(id, espelho) ?? (reserva >= 0 ? ClipesPES.Pegar(reserva, espelho) : null);
            if (c != null) Tocar(v, c, noContato ? Mathf.Max(0f, (c.contato >= 0 ? c.contato : 0) - 0.25f) : 0f, true);
        }

        void AoEvento(Jogador j, string tipo, int clipe)
        {
            Contar(tipo);
            var v = VagaDe(j);
            switch (tipo)
            {
                case "chute": case "passe": case "afastar":
                    GolpesMotor++;
                    if (v != null && v.tickGolpeEsperado >= 0)
                    {   // o Golpe do motor tem de cair no passo do quadro de contato do clipe
                        int dv = Mathf.Abs(W_.Quadro - v.tickGolpeEsperado);
                        DesvioContatoMax = Mathf.Max(DesvioContatoMax, dv); if (dv == 0) GolpesNoContato++;
                        v.tickGolpeEsperado = -1;
                    }
                    break;
                case "furada": if (v != null) v.tickGolpeEsperado = -1; break;
                case "dominio": if (v != null) UmaVez(v, clipe >= 0 ? clipe : 0x637, AEsquerda(v, BolaMundo), 0x637); break;
                case "bote": if (v != null) UmaVez(v, PeladaIA_PES.ClipeBote(j.Speed, Vector2.Distance(j.Pos, W_.Bola.Pos)), AEsquerda(v, BolaMundo), 0x41E); break;
                case "pegou": case "defesa_agarra": case "defesa_espalma":
                    if (v == null || (v.umaVez && !v.toc.Livre && v.toc.Atual != null && (v.toc.Atual.pasta ?? "").Contains("goleiro_"))) break;
                    { var p = SeletorClipesPES.DefesaPrevista(j, W_, 0); UmaVez(v, p.id, p.espelho, 0x23E); }
                    break;
                case "reposicao": if (v != null) UmaVez(v, SeletorClipesPES.Reposicao(W_.Bola.M.b.vy < -100), false, 0x5D1); break;
                case "soltar": if (v != null) UmaVez(v, SeletorClipesPES.SoltarBola, false); break;
                case "gol_A": case "gol_B":
                    {
                        var marcou = tipo == "gol_A" ? W_.A : W_.B; int k = 0;
                        foreach (var x in Vagas)
                        {
                            bool festa = x.j.Time == marcou;
                            UmaVez(x, SeletorClipesPES.Gol(festa, x.j.EhGoleiro, festa ? k++ : 0), false, festa ? 0xA39 : 0x8D3, false);
                            if (festa && !x.j.EhGoleiro && x.m != null) Balao.Mostrar(x.m.transform, k == 1 ? "GOOOL!" : "É nóis!", 2.2f);
                        }
                        Log($"GOL do time {(marcou == W_.A ? "A" : "B")} ({W_.A.Gols} x {W_.B.Gols}) no passo {Ticks}");
                        if (HumanoAtivo) Avisar?.Invoke(marcou == W_.A ? $"GOOOL do seu time!  {W_.A.Gols} × {W_.B.Gols}" : $"Gol deles  {W_.A.Gols} × {W_.B.Gols}", marcou == W_.A ? "bom" : "ruim");
                    }
                    break;
            }
        }

        /// <summary>Laço de locomoção no ritmo da velocidade do motor: ritmo = v / velocidade da raiz do clipe (o pé não escorrega).</summary>
        void Laco(Vaga v, ClipePES c, float vel)
        {
            if (c == null) return;
            float r = c.velRaiz > 0.2f && vel > 0.1f ? Mathf.Clamp(vel / c.velRaiz, 0.5f, 1.8f) : 1f;
            Tocar(v, c, 0f, false, r);
        }

        /// <summary>
        /// Toca um pedido contínuo (locomoção, condução, base). Condução: o quadro é o do CondutorPES (QClipe/2), sincronizado a cada passo.
        /// Se o clipe ainda não existe em Resources/FutebolPES (andar/trote/corrida/sprint/frear 0x6AB/0x60F/0x6A5/0x606/…, parado neutro
        /// 0x1BF, bola na mão 0x158 — referências 23..30 ainda não exportadas), usa a animação aprovada do Personagem (andar/correr/idle).
        /// </summary>
        /// <summary>26/11/2026 (ANDAR_NPCS, ordem do dono: ninguém desliza; usar nos NPCs as animações do jogador): fora dos lances de bola, o recruta que
        /// se desloca a mais de 0,35 m/s anda/corre com o andar/correr do jogador (ritmo = velocidade ÷ velocidade natural × escala do corpo), no lugar
        /// do laço de locomoção do PES. Chute, domínio, condução (quadro do motor) e o parado continuam com os clipes do futebol.</summary>
        public static bool LocomocaoDoJogador = false;
        void Continuo(Vaga v, SeletorClipesPES.Pedido p)
        {
            var c = Pedir(p.id, p.espelho);
            if (c != null && !(LocomocaoDoJogador && v != Humana && c.laco && p.quadroMotor < 0f && p.vel > 0.35f))
            {
                if (p.quadroMotor >= 0f) { if (v.toc.Atual == c) v.toc.Sincronizar(p.quadroMotor); else Tocar(v, c, p.quadroMotor, false); v.animLoco = "pes"; }
                else if (c.laco && p.vel > 0.1f) Laco(v, c, p.vel);
                else Tocar(v, c, 0f, false);
                return;
            }
            // reserva: base atenta parado; senão andar/correr do Personagem
            if (p.vel < 0.35f) { var b = ClipesPES.Pegar(v.j.EhGoleiro ? 0x1A7 : 0x019); if (b != null) { Tocar(v, b, 0f, false); return; } }
            // 04/12/2026 (item 8): o correr começava em 1,9 m/s fixo — no piso 0,6 o pé ia a 0,6 × 6,2 = 3,72 m/s com o corpo a 1,9 (1,8 m/s
            // de escorregão), e o andar tinha teto 1,8. Agora: em movimento, o caminho único do Personagem (correr com histerese entre
            // 0,6 × v_nat_correr e 2,2 × v_nat_andar; ritmo = vel / v_natural); o rótulo (para o TocadorPES soltar) sai do clipe que ficou.
            if (p.vel <= 0.35f || v.p == null)
            {
                if (v.animLoco != "idle_peso") { v.toc.Soltar(); v.animLoco = "idle_peso"; }
                if (v == Humana && jogH != null) { jogH.poseFixa = "idle_peso"; return; }
                v.p?.Tocar("idle_peso", 0.2f, 1f);
                return;
            }
            if (v == Humana && jogH != null)
            {
                // o jogador congelado só toca andar/correr pela pose fixa: o mesmo limiar de entrada do Personagem dele
                // 04/12/2026 (N4): com a histerese do Personagem (LimitesCorrer): correndo, continua até cair abaixo da saída; andando, só
                // passa a correr acima da entrada (adulto: sai 3,72 / entra 4,12) — sem tremor andar↔correr no limite
                v.p.LimitesCorrer("andar", "correr", 0f, out float saiH, out float entraH);
                string ah = v.animLoco == "correr" ? (p.vel >= saiH ? "correr" : "andar") : (p.vel > entraH ? "correr" : "andar");
                if (v.animLoco != ah) { v.toc.Soltar(); v.animLoco = ah; }
                jogH.poseFixa = ah; return;
            }
            v.p.TocarLocomocao(p.vel, 0f, "andar", "correr", 0f, 0.2f, 0.2f);
            string a = v.p.ClipeReal != null && v.p.ClipeReal.StartsWith("corr") ? "correr" : "andar";
            if (v.animLoco != a) { v.toc.Soltar(); v.animLoco = a; }
        }

        void Animar(Vaga v)
        {
            var j = v.j; var t = v.toc;
            // defesa planejada pelo goleiro: o clipe começa a tempo de o contato (mãos, q8) cair no quadro da defesa
            if (j.EhGoleiro && j.EstadoGK == EstadoGK.Defesa && v.gkAnt != EstadoGK.Defesa && j.DefesaOk)
            {
                int P = j.DefesaQuadro - W_.Quadro;
                var pd = SeletorClipesPES.DefesaPrevista(j, W_, P);
                var c = Pedir(pd.id, pd.espelho);
                if (c != null && c.contato >= 0)
                {
                    int pm = PMax(c);
                    if (P <= pm) Tocar(v, c, Q0Contato(c, Mathf.Max(P, 0)), true);
                    else { v.pendente = c; v.pendTick = j.DefesaQuadro - pm; v.pendQ0 = Q0Contato(c, pm); }
                }
            }
            v.gkAnt = j.EstadoGK;
            bool entrouCarrinho = j.Estado == EstadoJog.Carrinho && v.estAnt != EstadoJog.Carrinho;
            bool caiu = j.Estado == EstadoJog.Caido && v.estAnt != EstadoJog.Caido;
            v.estAnt = j.Estado;
            if (entrouCarrinho) { UmaVez(v, SeletorClipesPES.Carrinho(j.Speed, Vector2.Distance(j.Pos, W_.Bola.Pos), j.F.Defesa), AEsquerda(v, BolaMundo), 0x62C, false); return; }
            if (caiu)
            {   // perdeu a disputa: 0x6E6 (referência 29); enquanto não existir, a reação aprovada do Personagem
                var c = Pedir(SeletorClipesPES.PerdeuDisputa, false);
                if (c != null) Tocar(v, c, 0f, true);
                else { t.Soltar(); v.p?.Tocar("reacao_cambalear", 0.15f); v.animLoco = "reacao_cambalear"; v.umaVez = false; }
                return;
            }
            if (j.Estado == EstadoJog.Caido) return;
            if (v.umaVez && !t.Livre) return;              // golpe/defesa/comemoração em andamento
            if (v.alcancando) { v.umaVez = false; Continuo(v, new SeletorClipesPES.Pedido { id = 0x606, vel = 7.5f, quadroMotor = -1f }); return; }
            v.umaVez = false;
            if (v.pendente != null) { Continuo(v, SeletorClipesPES.SemBola(j, W_)); return; }

            var B = W_.Bola;
            if (B.Dono == j && B.M.b.estado != 3) { Continuo(v, SeletorClipesPES.ComBola(j, W_)); return; }
            if (j.EhGoleiro && B.Dono == j) { Continuo(v, SeletorClipesPES.GoleiroComBola(j, W_)); return; }
            // pedir a bola (0x185, sorteio enquanto espera o passe — FUN_00f30ce0)
            if (!j.EhGoleiro && B.Dono != null && B.Dono.Time == j.Time && B.Dono != j && j.Papel == Papel.Apoio && j.Speed < 4f
                && UnityEngine.Time.time > v.proxPedir && UnityEngine.Random.value < 0.004f)
            {
                v.proxPedir = UnityEngine.Time.time + 5f;
                UmaVez(v, SeletorClipesPES.PedirBola, AEsquerda(v, Mundo(B.Dono.Pos)), -1, false); return;
            }
            Continuo(v, SeletorClipesPES.SemBola(j, W_));
        }
    }
}
