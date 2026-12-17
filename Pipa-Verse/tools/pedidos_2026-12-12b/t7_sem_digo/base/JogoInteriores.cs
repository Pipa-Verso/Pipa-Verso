using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse
{
    /// <summary>
    /// Interiores das lojas: pela porta da fachada o jogador entra (escurece, aparece
    /// dentro da sala, que fica fora do mapa — Editor/ConstruirInteriores), compra no
    /// balcão (ou na cadeira do barbeiro) e sai pela porta de volta para a calçada.
    /// Enquanto está dentro: a câmera chega mais perto, o minimapa some, a pipa fica
    /// guardada e o vendedor da loja sai da calçada e vai para trás do balcão.
    /// A decoração que depende do catálogo (pipas, carretéis, rabiolas, bonés,
    /// mochilas) é montada na primeira entrada, escondida pelo escurecimento.
    /// 11/11/2026 (Eduardo, item 12): as lojas no mapa (Reelo Pipas, Reelo Wear, Barbearia) não usam mais porta com E nem
    /// escurecimento: a porta de vidro fica aberta e o jogador entra/sai andando (<see cref="LojasAndando"/>). A sala fora do
    /// mapa (casa do jogador) continua com <see cref="EntrarInterior"/>/<see cref="SairInterior"/>.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Vendedor de cada loja (nome do morador no manifesto).</summary>
        static readonly Dictionary<string, string> VendedorDa = new Dictionary<string, string>
        {
            { "pipas", "Vendedor da loja de pipas" },
            { "roupas", "Vendedora da loja de roupas" },
        };

        string interiorAtual;
        bool interioresProntos, emTransicao;
        // loja que fica no próprio mapa (atrás da vitrine de vidro): a rua aparece pelo vidro, então o sol e o céu ficam
        bool salaNoMapa;
        Vector3 voltaPes;
        // 04/12/2026 (Eduardo travado ao sair do quarto pelo Continuar): começava em 0 e só o Prólogo/interiores punham 5,5; na cidade
        // carregada pela porta do quarto, ColocarNaCalcadaDeCasa fazia rig.distancia = 0 e a câmera virava NaN (CameraRig: dir / 0)
        float distanciaFora = 5.5f;
        Morador vendedorDentro;
        Vector3 vendedorPos;
        float vendedorYaw;
        Light sol;
        // luz ambiente de fora (céu), guardada ao entrar e devolvida ao sair
        UnityEngine.Rendering.AmbientMode ambienteModo;
        Color ambienteCeu, ambienteMeio, ambienteChao;
        Image escurecer;
        readonly Dictionary<string, Transform> salas = new Dictionary<string, Transform>();
        // 20/10/2026 (Eduardo: avatar travado depois do E): nas lojas de vitrine os alcances do "entrar" (fachada) e do "sair"/"comprar"
        // (dentro) passavam pelo vidro — de dentro o E reentrava (estragava a câmera e a volta do vendedor), de fora mostrava "sair" sem
        // efeito. Agora o "sair"/"comprar" só valem dentro e o "entrar" da fachada só fora.
        readonly List<Interativo> interativosDentro = new List<Interativo>();
        readonly List<Interativo> interativosFachada = new List<Interativo>();
        void InterativosDaLoja(bool dentro)
        {
            foreach (var i in interativosDentro) if (i != null) i.ativo = dentro;
            foreach (var i in interativosFachada) if (i != null) i.ativo = !dentro;
        }

        public bool DentroDeLoja => interiorAtual != null;

        /// <summary>Porta da fachada: entra na loja (a mesma checagem de antes: só depois da intro).</summary>
        void EntrarInterior(string loja)
        {
            // já dentro: não reentra; corpo reagindo a uma batida (congelado): o E espera — senão o corpo puxava o jogador de volta
            if (emTransicao || DentroDeLoja || jogador.congelado) return;
            if (!estado.introConcluida && loja != "casa")   // a própria casa abre sempre (16/10/2026)
            {
                hud.Toast("Primeiro fala com o Digo, ele tá te esperando!", "neutro", 2f);
                return;
            }
            if (!interioresProntos) PrepararInteriores();
            if (!salas.TryGetValue(loja, out var sala)) { AbrirLoja(loja); return; } // sem sala: painel direto
            // volta: na calçada, em frente à porta
            var porta = PosicaoPortaFora(loja);
            voltaPes = porta + new Vector3(0f, 0f, 1.4f);
            StartCoroutine(Transicao(() =>
            {
                interiorAtual = loja;
                InterativosDaLoja(true);
                // só a sala da vez fica ligada (OtimizarCena desliga todas)
                sala.gameObject.SetActive(true);
                salaNoMapa = sala.Find("no_mapa") != null;
                // 20/10/2026 (Eduardo: "não podemos ver a parte de fora do mapa dentro de algum lugar"): câmera presa no cômodo;
                // sala fora do mapa também só desenha o cômodo, com fundo escuro no lugar do céu (loja de vitrine: só a colisão)
                CameraInterior.Entrar(rig.camera, sala, !salaNoMapa);
                foreach (var sonda in sala.GetComponentsInChildren<ReflectionProbe>()) sonda.RenderProbe();
                pipa.Guardar();
                var entrada = sala.Find("entrada");
                jogador.Teleportar(entrada.position);
                jogador.transform.rotation = Quaternion.LookRotation(entrada.forward);
                distanciaFora = rig.distancia;
                rig.distancia = 2.4f;
                rig.yaw = Mathf.Atan2(entrada.forward.x, -entrada.forward.z);
                rig.pitch = 0.1f;
                gps.MostrarMini(false);
                // lá dentro não se vê a rua: sem sol (evita luz vazando pelas emendas da sala) — exceto loja no mapa
                if (!salaNoMapa) {
                if (sol == null) sol = RenderSettings.sun;
                if (sol == null)
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (l.type == LightType.Directional) { sol = l; break; }
                if (sol != null) sol.enabled = false;
                // dentro, a luz que rebate nas paredes brancas deixa tudo claro por igual: ambiente
                // branco quente no lugar do céu azulado de fora (que deixava o branco cinza)
                ambienteModo = RenderSettings.ambientMode;
                ambienteCeu = RenderSettings.ambientSkyColor;
                ambienteMeio = RenderSettings.ambientEquatorColor;
                ambienteChao = RenderSettings.ambientGroundColor;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.66f, 0.64f, 0.6f);
                RenderSettings.ambientEquatorColor = new Color(0.58f, 0.56f, 0.52f);
                RenderSettings.ambientGroundColor = new Color(0.42f, 0.4f, 0.37f);
                }
                LevarVendedor(loja, sala);
                if (loja == "barbearia") PrepararCapaBarbeiro(sala);   // 21/10/2026: capa ajustada antes de sentar (não pisca)
                hud.Toast(NomeDaLoja(loja), "neutro", 1.6f);
            }));
        }

        void SairInterior()
        {
            if (emTransicao || interiorAtual == null) return;
            if (inventario.Aberto) inventario.Fechar();
            StartCoroutine(Transicao(() =>
            {
                DevolverVendedor();
                CameraInterior.Sair();   // 20/10/2026: devolve corte distante, céu e limites da câmera
                jogador.Teleportar(voltaPes);
                jogador.Virar(Tri.YawDe(Vector3.forward));   // de frente para a rua (16/10/2026: só o transform era desfeito pelo facing)
                rig.distancia = distanciaFora;
                rig.yaw = Mathf.Atan2(0f, -1f);
                gps.MostrarMini(true);
                if (!salaNoMapa)
                {
                    if (sol != null) sol.enabled = true;
                    RenderSettings.ambientMode = ambienteModo;
                    RenderSettings.ambientSkyColor = ambienteCeu;
                    RenderSettings.ambientEquatorColor = ambienteMeio;
                    RenderSettings.ambientGroundColor = ambienteChao;
                }
                if (salas.TryGetValue(interiorAtual, out var s0)) s0.gameObject.SetActive(false);
                interiorAtual = null;
                InterativosDaLoja(false);
            }));
        }

        // casa (16/10/2026): calçada em frente ao portão da garagem da G131; a volta soma 1,4 m em z
        Vector3 PosicaoPortaFora(string loja) => loja == "casa" ? new Vector3(-39.69f, 0.16f, 55.6f) : loja == "pipas" ? lojaPipas : loja == "roupas" ? lojaRoupas : barbearia;

        static string NomeDaLoja(string loja) => loja == "casa" ? "Sua casa" : loja == "pipas" ? "Reelo Pipas" : loja == "roupas" ? "Reelo Wear" : "Barbearia da Quebrada";

        // ------------------------------------------------------------ lojas de porta aberta (11/11/2026, item 12)
        // Eduardo: "as portas das lojas ficam SEMPRE abertas; o jogador entra andando e lá dentro aperta E só para comprar".
        // Reelo Pipas, Reelo Wear e Barbearia da Quebrada são salas no próprio mapa (Interior_* com "no_mapa", atrás da vitrine):
        // perto da loja a sala liga (colisão do piso/paredes, decoração, vendedor atrás do balcão); passou da linha da porta para
        // dentro = está na loja (mesmo estado do antigo EntrarInterior, sem escurecer nem teleporte); voltou para a calçada = saiu.

        /// <summary>Raio (m) em que a sala da loja liga / desliga (folga entre os dois para não piscar).</summary>
        const float LOJA_LIGAR = 30f, LOJA_DESLIGAR = 40f;
        /// <summary>Para fora da linha da porta (m) que conta como "saiu" (para dentro já conta na linha).</summary>
        const float LOJA_FOLGA_SAIDA = 0.25f;
        /// <summary>Distância da câmera dentro da loja (a mesma do antigo EntrarInterior) e velocidade da troca (m/s).</summary>
        const float LOJA_DIST_CAMERA = 2.4f, LOJA_VEL_CAMERA = 3f;

        sealed class LojaAndando
        {
            public string id; public Transform sala, porta; public Bounds piso; public bool ligada;
            public Morador vendedor; public Vector3 vendedorPos; public float vendedorYaw;
            /// <summary>26/11/2026 (t07): quando conferir de novo a passagem da porta (PassagemLojas).</summary>
            public float proxPassagem;
        }
        readonly List<LojaAndando> lojasAndando = new List<LojaAndando>();
        bool avisoIntroLoja;
        float? distCameraAlvo;
        /// <summary>26/11/2026 (t07): s entre as conferências da passagem da porta com a loja ligada (colisores que chegam com o setor).</summary>
        const float LOJA_PASSAGEM_S = 2f;
        CharacterController ccJogador;
        // 26/11/2026 (t07): loja de vitrine (Reelo Bikes/Skate) com a câmera presa no cômodo agora, e a distância da câmera lá fora
        LojaVitrineRodas camVitrine;
        bool vitrinePrendeu;
        float distanciaForaVitrine;

        void RegistrarLojaAndando(string id, Transform sala)
        {
            var porta = sala.Find("porta");
            var chao = sala.Find("colisao/chao");
            var bc = chao != null ? chao.GetComponent<BoxCollider>() : null;
            if (porta == null || bc == null) { Debug.LogWarning($"[Lojas] {sala.name} sem porta/colisao/chao: fica sem entrada andando"); return; }
            // caixa do piso pelo colisor (a sala está desligada: bounds do colisor viriam vazios)
            var b = new Bounds(bc.transform.TransformPoint(bc.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(bc.transform.TransformPoint(bc.center + Vector3.Scale(bc.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            lojasAndando.Add(new LojaAndando { id = id, sala = sala, porta = porta, piso = b, ligada = sala.gameObject.activeSelf });
        }

        /// <summary>Chamado todo quadro (Atalhos): liga as salas perto, entra/sai da loja andando e ajusta a câmera.</summary>
        void LojasAndando()
        {
            if (jogador == null || estado == null) return;
            CameraLojaVitrine();   // 26/11/2026 (t07): Reelo Bikes/Skate não têm sala em Interiores: vem antes da espera por ela
            if (!interioresProntos) { if (GameObject.Find("Interiores") == null) return; PrepararInteriores(); }
            if (distCameraAlvo.HasValue)
            {
                rig.distancia = Mathf.MoveTowards(rig.distancia, distCameraAlvo.Value, Time.deltaTime * LOJA_VEL_CAMERA);
                if (Mathf.Approximately(rig.distancia, distCameraAlvo.Value)) distCameraAlvo = null;
            }
            var p = jogador.Posicao;
            LojaAndando dentroDe = null;
            if (ccJogador == null) ccJogador = jogador.GetComponent<CharacterController>();
            bool naFrenteDeLoja = false;
            foreach (var l in lojasAndando)
            {
                if (l.sala == null) continue;
                float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(l.piso.center.x, 0f, l.piso.center.z));
                if (!l.ligada && d < LOJA_LIGAR) LigarLojaAndando(l, true);
                else if (l.ligada && d > LOJA_DESLIGAR && interiorAtual != l.id) LigarLojaAndando(l, false);
                // 26/11/2026 (t07, "na porta da Reelo Pipas a personagem trava e é empurrada para fora"): loja perto = fachada com a colisão de
                // passagem (PassagemLojas; refeito de tempos em tempos: setor que chega depois) e, na frente dela, o degrau automático da
                // cápsula limitado ao teto (a verga/vidraça a 2,05 m barrava o passo quando a cápsula subia os 0,2 m do degrau)
                if (l.ligada && Time.time >= l.proxPassagem)
                {
                    l.proxPassagem = Time.time + LOJA_PASSAGEM_S;
                    PipaVerse.Mundo.PassagemLojas.Liberar(l.sala, l.porta);
                }
                if (l.ligada && PipaVerse.Mundo.PassagemLojas.NaFrente(l.porta, p)) naFrenteDeLoja = true;
                if (l.ligada && NaLoja(l, p, interiorAtual == l.id)) dentroDe = l;
            }
            PipaVerse.Mundo.PassagemLojas.AjustarDegrau(ccJogador, naFrenteDeLoja);
            // durante escurecimento, cena da loja (cadeira do barbeiro), corpo congelado ou fora do jogo: não troca de estado
            if (emTransicao || cenaLoja != null || jogador.congelado || tela != TelaDemo.Jogo) return;
            bool numaLojaAndando = interiorAtual != null && lojasAndando.Exists(l => l.id == interiorAtual);
            if (numaLojaAndando && (dentroDe == null || dentroDe.id != interiorAtual)) SairLojaAndando();
            else if (interiorAtual == null && dentroDe != null)
            {
                if (estado.introConcluida) EntrarLojaAndando(dentroDe);
                else if (!avisoIntroLoja) { avisoIntroLoja = true; hud.Toast("Primeiro fala com o Digo, ele tá te esperando!", "neutro", 2f); }
            }
            if (dentroDe == null) avisoIntroLoja = false;
        }

        /// <summary>
        /// 26/11/2026 (t07, Eduardo, vídeo "Vendedores dentro das lojas flutuando": dentro da Reelo Skate, ao girar, a câmera passava a
        /// parede e mostrava o lado de fora). As lojas de vitrine Reelo Bikes/Reelo Skate nunca prendiam a câmera (só as salas de
        /// Interiores chamavam a CameraInterior). Agora, com o jogador dentro de uma (LojaVitrineRodas.ComJogador), a câmera fica presa
        /// na caixa do cômodo (piso, paredes, vidro da frente, pé-direito) e chega a LOJA_DIST_CAMERA, como nas lojas de sala; ao sair, volta.
        /// </summary>
        void CameraLojaVitrine()
        {
            var v = LojaVitrineRodas.ComJogador;
            if (v == camVitrine) return;
            if (vitrinePrendeu)
            {
                vitrinePrendeu = false;
                if (camVitrine != null && CameraInterior.SalaAtual == camVitrine.transform) CameraInterior.Sair();
                if (interiorAtual == null) distCameraAlvo = distanciaForaVitrine;
            }
            camVitrine = v;
            if (v != null && interiorAtual == null && !CameraInterior.Ativo)
            {
                CameraInterior.Entrar(rig.camera, v.transform, false, v.CaixaCamera());
                distanciaForaVitrine = distCameraAlvo ?? rig.distancia;
                distCameraAlvo = LOJA_DIST_CAMERA;
                vitrinePrendeu = true;
            }
        }

        /// <summary>Pés dentro da loja: no piso da sala e da linha da porta para dentro (quem já está dentro só sai passando a folga).</summary>
        static bool NaLoja(LojaAndando l, Vector3 p, bool jaDentro)
        {
            var b = l.piso;
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.y < b.max.y - 0.6f || p.y > b.max.y + 2.6f) return false;
            float fora = Vector3.Dot(p - l.porta.position, l.porta.forward);   // + = para a rua
            return fora < (jaDentro ? LOJA_FOLGA_SAIDA : 0f);
        }

        void LigarLojaAndando(LojaAndando l, bool ligar)
        {
            l.ligada = ligar;
            l.sala.gameObject.SetActive(ligar);
            if (ligar)
            {
                // vendedor da calçada para trás do balcão enquanto a loja está perto (antes ia no escuro da porta)
                var ponto = l.sala.Find("vendedor");
                if (ponto == null || !VendedorDa.TryGetValue(l.id, out var nome)) return;
                foreach (var m in moradores)
                {
                    if (m == null || m.name != nome) continue;
                    l.vendedor = m; l.vendedorPos = m.BasePos; l.vendedorYaw = m.Guinada;
                    // 25/11/2026 (P04 FIX7): o pé no piso REAL da sala (colisao/chao), não na altura do ponto (vendedora +156 mm sobre o piso)
                    var alvoV = ponto.position; var pisoV = l.sala.Find("colisao/chao"); var colV = pisoV != null ? pisoV.GetComponent<Collider>() : null;
                    if (colV != null) { Physics.SyncTransforms(); if (colV.Raycast(new Ray(alvoV + Vector3.up * 1.5f, Vector3.down), out var hV, 4f)) alvoV.y = hV.point.y; }
                    m.Reposicionar(alvoV, Tri.YawDe(ponto.forward));
                    break;
                }
            }
            else if (l.vendedor != null) { l.vendedor.Reposicionar(l.vendedorPos, l.vendedorYaw); l.vendedor = null; }
        }

        void EntrarLojaAndando(LojaAndando l)
        {
            interiorAtual = l.id;
            salaNoMapa = true;
            InterativosDaLoja(true);
            CameraInterior.Entrar(rig.camera, l.sala, false);   // vitrine para a rua: só a colisão da câmera no cômodo
            foreach (var sonda in l.sala.GetComponentsInChildren<ReflectionProbe>()) sonda.RenderProbe();
            if (pipa != null) pipa.Guardar();
            distanciaFora = distCameraAlvo ?? rig.distancia;
            distCameraAlvo = LOJA_DIST_CAMERA;
            gps.MostrarMini(false);
            if (l.id == "barbearia") PrepararCapaBarbeiro(l.sala);
            hud.Toast(NomeDaLoja(l.id), "neutro", 1.6f);
        }

        void SairLojaAndando()
        {
            if (inventario.Aberto) inventario.Fechar();
            CameraInterior.Sair();
            distCameraAlvo = distanciaFora;
            gps.MostrarMini(true);
            interiorAtual = null;
            InterativosDaLoja(false);
        }

        // ------------------------------------------------------------ transição
        IEnumerator Transicao(System.Action meio)
        {
            emTransicao = true;
            if (escurecer == null) CriarEscurecer();
            // 07/12/2026 (teleporte2): uma transição que começa durante o escuro de um salto (EscuroDoSalto) continua dele, sem piscar
            if (escuroSalto != null) { StopCoroutine(escuroSalto); escuroSalto = null; }
            float a0 = escurecer.gameObject.activeSelf ? escurecer.color.a : 0f;
            escurecer.gameObject.SetActive(true);
            for (float t = a0; t < 1f; t += Time.unscaledDeltaTime / 0.28f) { escurecer.color = new Color(0, 0, 0, t); yield return null; }
            escurecer.color = Color.black;
            // 21/10/2026: um erro no meio (ex.: Digo sem NavMeshAgent na porta do Hall) deixava a tela preta para sempre
            try { meio(); } catch (System.Exception ex) { Debug.LogException(ex); }
            // dois quadros no escuro: câmera, sombras e animações assentam no lugar novo
            yield return null;
            yield return null;
#if GENIES_SDK
            // 07/12/2026 (teleporte): o Jogador.Teleportar do meio (salto grande) mandou montar já os corpos dos NPCs em volta do destino;
            // a tela só clareia com eles prontos (ou Avatares.NpcsGenies.ESPERA_TELA_S no máximo) — antes eles apareciam do nada na tela
            for (float t = 0f; !Avatares.NpcsGenies.DestinoPronto && t < Avatares.NpcsGenies.ESPERA_TELA_S; t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;   // teleporte3: quadro travado conta no máx. 0,1 s
#endif
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.32f) { escurecer.color = new Color(0, 0, 0, t); yield return null; }
            escurecer.gameObject.SetActive(false);
            emTransicao = false;
        }

        // ------------------------------------------------------------ 07/12/2026 (teleporte2): tela escura em todo salto grande
        // Medido no Play (commit e20c3212e): teleporte de 810 m sem tela escura (Jogador.Teleportar direto) → 10 NPCs apareceram na tela a
        // ≤ 60 m entre 0,58 e 3,42 s; outro de 832 m → 4 entre 1,3 e 2,2 s. Decisão (Eduardo: nada aparecendo do nada): todo salto maior que
        // Jogador.SALTO_AVISO_M (40 m) ganha a MESMA tela escura das lojas/missões (o mesmo "Escurecer"). Ela fica preta NO MESMO QUADRO do
        // salto — o primeiro quadro desenhado no destino já sai escuro, então o salto e os corpos montando nunca aparecem (escurecer aos
        // poucos ANTES exigiria atrasar o salto, e quem chama o Teleportar conta com o jogador já no destino na linha seguinte) — e clareia
        // em 0,32 s (igual à Transicao) quando os corpos a ≤ 70 m do destino ficam prontos (Avatares.NpcsGenies.DestinoPronto, montagem
        // prioritária) ou em ESPERA_SALTO_S. Sem tela dupla: não escurece de novo se já há transição (lojas, Hall, elevador, renascer, quarto,
        // branco do Prólogo: emTransicao), tela de carregamento aberta, fora do jogo (menu/criação), na revisão por fotos (-revisao) nem
        // na conferência por fotos (ConferirPor).
        /// <summary>Limite (s) do escuro de um salto sem tela própria (a montagem medida levou até 3,4 s para 10 corpos).</summary>
        public const float ESPERA_SALTO_S = 3f;
        Coroutine escuroSalto;
        /// <summary>Teleportes de teste/fotos que não podem escurecer (ConferirPor).</summary>
        bool saltoSemTela;

        void OnEnable()
        {
            Jogador.AoTeleportar += SaltoComTela;
#if GENIES_SDK
            Avatares.NpcsGenies.TelaCoberta = TelaCobertaAgora;   // 07/12/2026 (teleporte3): corpo montado atrás da tela coberta não se esconde
#endif
        }
        void OnDisable()
        {
            Jogador.AoTeleportar -= SaltoComTela;
#if GENIES_SDK
            if (Avatares.NpcsGenies.TelaCoberta == (System.Func<bool>)TelaCobertaAgora) Avatares.NpcsGenies.TelaCoberta = null;
#endif
        }

        /// <summary>Tela coberta agora: escuro de transição/salto quase opaco ou tela de carregamento aberta.</summary>
        bool TelaCobertaAgora() => (escurecer != null && escurecer.gameObject.activeInHierarchy && escurecer.color.a > 0.9f) || (telaCarregando != null && telaCarregando.Aberta);

        void SaltoComTela(Vector3 de, Vector3 para)
        {
            if (!isActiveAndEnabled || emTransicao || saltoSemTela || revisaoFotos || tela != TelaDemo.Jogo) return;
            if (telaCarregando != null && telaCarregando.Aberta) return;
            if (escuroSalto != null) StopCoroutine(escuroSalto);   // outro salto no escuro: a espera recomeça pelo destino novo
            escuroSalto = StartCoroutine(EscuroDoSalto());
        }

        IEnumerator EscuroDoSalto()
        {
            if (escurecer == null) CriarEscurecer();
            escurecer.gameObject.SetActive(true);
            escurecer.color = Color.black;
            // dois quadros no escuro (como a Transicao): câmera, sombras e animações assentam no lugar novo
            yield return null;
            yield return null;
#if GENIES_SDK
            for (float t = 0f; !Avatares.NpcsGenies.DestinoPronto && t < ESPERA_SALTO_S; t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;   // teleporte3: quadro travado conta no máx. 0,1 s
#endif
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.32f) { escurecer.color = new Color(0, 0, 0, t); yield return null; }
            escurecer.gameObject.SetActive(false);
            escuroSalto = null;
        }

        void CriarEscurecer()
        {
            var go = new GameObject("Escurecer", typeof(Canvas));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 60;
            var img = new GameObject("preto", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            escurecer = img.GetComponent<Image>();
            escurecer.raycastTarget = false;
            escurecer.color = new Color(0, 0, 0, 0);
            img.SetActive(false);
            escurecer = img.GetComponent<Image>();
        }

        // ------------------------------------------------------------ vendedor
        void LevarVendedor(string loja, Transform sala)
        {
            vendedorDentro = null;
            var ponto = sala.Find("vendedor");
            if (ponto == null || !VendedorDa.TryGetValue(loja, out var nome)) return;
            foreach (var m in moradores)
            {
                if (m == null || m.name != nome) continue;
                vendedorDentro = m;
                vendedorPos = m.BasePos;
                vendedorYaw = m.Guinada;
                m.Reposicionar(ponto.position, Tri.YawDe(ponto.forward));
                break;
            }
        }

        void DevolverVendedor()
        {
            if (vendedorDentro == null) return;
            vendedorDentro.Reposicionar(vendedorPos, vendedorYaw);
            vendedorDentro = null;
        }

        // ------------------------------------------------------------ preparo (na primeira entrada)
        void PrepararInteriores()
        {
            interioresProntos = true;
            var raiz = GameObject.Find("Interiores");
            if (raiz == null) return;
            foreach (Transform sala in raiz.transform)
            {
                var id = sala.name.Replace("Interior_", "");
                salas[id] = sala;
                // 18/11/2026 (T14): as peças desta sala que o gerador de setores levou para as cenas perto ligam/desligam com ela
                PipaVerse.Mundo.PecasDaSala.Registrar(sala, sala.Find("no_mapa") != null ? PipaVerse.Mundo.PecasDaSala.CaixaDoPiso(sala) : null);
                if (id.StartsWith("prologo_")) continue;
                if (id == "casa") { PrepararCasa(sala); continue; }   // casa do jogador (16/10/2026): baú, porta e portão   // quartos do Prólogo (15/10/2026): sem porta de loja nem decoração
                var porta = sala.Find("porta");
                var balcao = sala.Find("balcao");
                if (id == "barbearia" && balcao == null)
                {
                    balcao = sala.Find("cena");
                }
                // 11/11/2026 (item 12): loja no mapa = porta sempre aberta, sai andando (sem "E sair"); ver LojasAndando
                bool noMapa = sala.Find("no_mapa") != null;
                if (noMapa) RegistrarLojaAndando(id, sala);
                if (porta != null && !noMapa) { var sx = Interativos.Criar($"sair_{id}", porta.position, "sair para a rua", 1.6f, SairInterior); sx.ativo = false; interativosDentro.Add(sx); }
                string rotulo = id == "barbearia" ? "sentar na cadeira do barbeiro" : id == "pipas" ? "comprar no balcão" : "ver as roupas no balcão";
                var loja = id;
                if (balcao != null) { var cx = Interativos.Criar($"comprar_{id}", balcao.position, rotulo, 1.8f, () => AbrirLoja(loja)); cx.ativo = false; interativosDentro.Add(cx); }
                try { DecorarInteriores(id, sala); }
                catch (System.Exception e) { Debug.LogWarning($"Decoração da loja {id}: {e.Message}"); }
            }
        }

        void DecorarInteriores(string id, Transform sala)
        {
            if (sala.Find("no_mapa") != null) { DecorarLojaNoMapa(id, sala); return; }
            Letreiro(sala, id);
            if (id == "pipas")
            {
                // pipas na parede do fundo, nas cores do catálogo e mais algumas
                var cores = new List<Color>();
                var expostas = new List<Catalogo.Item>();   // 18/10: as skins (papel, plástico e tecido) com o material de cada uma
                foreach (var it in Catalogo.Itens) if (it.tipo == "skin" && string.IsNullOrEmpty(it.modeloRef) && !Historia.RodaVila.EhEstampa(it.id)) { cores.Add(it.cor); expostas.Add(it); }   // 09/12/2026: a estampa da roda é prêmio da M03, não fica na loja
                // 28/10/2026: as pipas-modelo aprovadas (49) na parede, no teto e nas prateleiras, cada uma uma vez (28 lugares)
                var modelos = new List<Catalogo.Item>();
                foreach (var it in Catalogo.Itens) if (!string.IsNullOrEmpty(it.modeloRef)) modelos.Add(it);
                int prox = 0;
                GameObject Modelo(float escala)
                {
                    if (prox >= modelos.Count) return null;
                    var it = modelos[prox++];
                    var g = Pipa.ConstruirMalha(Color.white, vitrine: true, modeloRef: it.modeloRef);
                    g.transform.localScale = Vector3.one * escala * PipasModelos.FatorVitrine(it.modeloRef);
                    return g;
                }
                cores.AddRange(new[] { new Color(0.6f, 0.3f, 0.85f), new Color(1f, 0.55f, 0.15f), new Color(0.15f, 0.6f, 0.55f), new Color(0.95f, 0.4f, 0.65f), new Color(0.2f, 0.35f, 0.8f) });
                var fundo = sala.Find("parede_fundo");
                int n = 0;
                for (int linha = 0; linha < 2; linha++)
                    for (int col = 0; col < 5; col++, n++)
                    {
                        var sk = n % cores.Count < expostas.Count ? expostas[n % cores.Count] : null;
                        var km = Modelo(0.62f);
                        var k = km != null ? km : sk != null ? Pipa.ConstruirMalha(sk.cor, baixo: sk.CorBaixo, material: sk.material) : Pipa.ConstruirMalha(cores[n % cores.Count]);
                        var esc = k.transform.localScale;
                        k.transform.SetParent(sala, true);
                        k.transform.localScale = km != null ? esc : Vector3.one * 0.62f;
                        k.transform.position = fundo.position + new Vector3((col - 2) * 1.15f, 1.45f + linha * 0.78f, -0.1f); // na frente do painel perfurado
                        k.transform.rotation = Quaternion.Euler(0f, 180f, (col + linha) % 2 == 0 ? 6f : -6f);
                        foreach (var t in k.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
                        if (km == null && (sk == null || sk.material == MaterialPipa.Papel)) Saturar(k, cores[n % cores.Count]);
                    }
                // pipas penduradas no teto, com rabiola, viradas para quem entra
                var teto = new[] { new Vector3(-1.6f, 2.5f, -1.2f), new Vector3(1.4f, 2.55f, -0.4f), new Vector3(-0.4f, 2.55f, 0.8f) };
                for (int i = 0; i < teto.Length; i++)
                {
                    var cor = cores[(i * 3 + 1) % cores.Count];
                    var km = Modelo(0.55f);
                    var k = km != null ? km : Pipa.ConstruirMalha(cor);
                    var esc = k.transform.localScale;
                    k.transform.SetParent(sala, false);
                    k.transform.localScale = km != null ? esc : Vector3.one * 0.55f;
                    k.transform.localPosition = teto[i];
                    k.transform.localRotation = Quaternion.Euler(8f, 180f + (i % 2 == 0 ? 20f : -15f), i % 2 == 0 ? 10f : -8f);
                    foreach (var t in k.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
                    if (km == null) Saturar(k, cor);
                    var fio = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(fio.GetComponent<Collider>());
                    fio.transform.SetParent(sala, false);
                    fio.transform.localScale = new Vector3(0.006f, 3.1f - teto[i].y - 0.3f, 0.006f);
                    fio.transform.localPosition = teto[i] + Vector3.up * (0.3f + fio.transform.localScale.y / 2f);
                    fio.GetComponent<MeshRenderer>().sharedMaterial = Pipa.MaterialLit(new Color(0.2f, 0.18f, 0.16f));
                    PendurarRabiola(sala, sala.TransformPoint(teto[i] - Vector3.up * 0.3f), 4, i + 1);
                }
                // rabiolas penduradas na frente da parede esquerda (longe das prateleiras)
                var esq = sala.Find("prateleira_esq");
                for (int i = 0; i < 4; i++) PendurarRabiola(sala, esq.position + new Vector3(0.05f, 2.95f, -4.0f + i * 0.6f), 11, i);
                // pipas pequenas encostadas nas prateleiras da esquerda
                for (int nivel = 0; nivel < 3; nivel++)
                    for (int i = 0; i < 5; i++)
                    {
                        var cor = cores[(i + nivel * 2) % cores.Count];
                        var km = Modelo(0.3f);
                        var k = km != null ? km : Pipa.ConstruirMalha(cor);
                        var esc = k.transform.localScale;
                        k.transform.SetParent(sala, true);
                        k.transform.localScale = km != null ? esc : Vector3.one * 0.3f;
                        k.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-14f, 0f, 0f);
                        k.transform.position = esq.position + new Vector3(0.1f, 0.92f + nivel * 0.5f + 0.2f, -1.2f + i * 0.62f);
                        foreach (var t in k.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
                        if (km == null) Saturar(k, cor);
                    }
                // carretéis no balcão e na prateleira direita
                var b = sala.Find("balcao");
                // 18/11/2026 (T5): latinha, garrafa PET e lata de leite (CarreteisQuebrada) no lugar do carretel antigo, em tamanho real
                if (CarreteisQuebrada.Prefab(1) != null)
                {
                    for (int i = 0; i < 3; i++) Expor(CarreteisQuebrada.Prefab(1 + i), sala, b.position + new Vector3(-1.1f + i * 0.35f, 1.045f, 1.0f), 0.2f, Quaternion.Euler(0, 20f * i, 0));
                    var dir = sala.Find("prateleira_dir");
                    for (int nivel = 0; nivel < 2; nivel++) // a de cima tem cones de linha, seda e rádio
                        for (int i = 0; i < 6; i++)
                            Expor(CarreteisQuebrada.Prefab(1 + i % 3), sala, dir.position + new Vector3(-0.02f, 0.92f + nivel * 0.5f, -0.9f + i * 0.5f), 0.2f, Quaternion.Euler(0, 90f, 0));
                }
            }
            else if (id == "roupas")
            {
                var esq = sala.Find("prateleira_esq");
                var dir = sala.Find("prateleira_dir");
                var bones = new List<AcessorioDef>();
                var bags = new List<AcessorioDef>();
                foreach (var a in acessorios) { if (a == null || a.prefab == null) continue; if (a.tipo == "cabeca") bones.Add(a); else bags.Add(a); }
                // bonés na prateleira direita (3 níveis), mochilas na esquerda
                for (int nivel = 0; nivel < 3; nivel++)
                    for (int i = 0; i < bones.Count; i++)
                        Expor(bones[i].prefab, sala, dir.position + new Vector3(-0.02f, 0.92f + nivel * 0.5f, -1.1f + i * 0.72f), 0.26f, Quaternion.Euler(0, -90f, 0));
                for (int nivel = 0; nivel < 2; nivel++)
                    for (int i = 0; i < Mathf.Min(4, bags.Count); i++)
                        Expor(bags[(i + nivel * 4) % bags.Count].prefab, sala, esq.position + new Vector3(0.02f, 0.92f + nivel * 0.5f, -1.1f + i * 0.72f), 0.42f, Quaternion.Euler(0, 90f, 0));
                // no balcão, um boné e uma mochila em destaque
                var b = sala.Find("balcao");
                if (bones.Count > 0) Expor(bones[0].prefab, sala, b.position + new Vector3(-0.8f, 1.045f, 1.0f), 0.28f, Quaternion.Euler(0, 180f, 0));
                if (bags.Count > 0) Expor(bags[0].prefab, sala, b.position + new Vector3(0.3f, 1.045f, 1.0f), 0.45f, Quaternion.Euler(0, 180f, 0));
            }
        }

        /// <summary>
        /// Loja no mapa (07/10/2026, fachadas novas): a sala já vem modelada como foi aprovada no Blender; aqui só entram os
        /// acessórios do Genies da Reelo Wear — bonés nos pinos do mural ("expor_bone_N") e mochilas no balcão ("expor_bag_N").
        /// </summary>
        void DecorarLojaNoMapa(string id, Transform sala)
        {
            if (id != "roupas") return;
            var bones = new List<AcessorioDef>();
            var bags = new List<AcessorioDef>();
            foreach (var a in acessorios) { if (a == null || a.prefab == null) continue; if (a.tipo == "cabeca") bones.Add(a); else bags.Add(a); }
            int nb = 0, nm = 0;
            foreach (Transform t in sala)
            {
                if (t.name.StartsWith("expor_bone_") && bones.Count > 0) Expor(bones[nb++ % bones.Count].prefab, sala, t.position, 0.26f, t.rotation);
                else if (t.name.StartsWith("expor_bag_") && bags.Count > 0) Expor(bags[nm++ % bags.Count].prefab, sala, t.position, 0.42f, t.rotation);
            }
        }

        /// <summary>Nome da loja pintado na parede (tela no mundo com o texto do jogo).</summary>
        static void Letreiro(Transform sala, string id)
        {
            var ponto = sala.Find("letreiro");
            if (ponto == null) return;
            var go = new GameObject("letreiro_pintado", typeof(Canvas));
            go.transform.SetParent(sala, false);
            go.transform.SetPositionAndRotation(ponto.position, ponto.rotation * Quaternion.Euler(0f, 180f, 0f));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(600, 90);
            rt.localScale = Vector3.one * (id == "barbearia" ? 0.0042f : 0.006f);
            var tgo = new GameObject("texto", typeof(RectTransform), typeof(Text), typeof(Outline));
            tgo.transform.SetParent(go.transform, false);
            var trt = (RectTransform)tgo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            var t = tgo.GetComponent<Text>();
            t.font = UI.UIUtil.Fonte;
            t.fontSize = 64;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.text = id == "pipas" ? "REELO PIPAS" : id == "roupas" ? "REELO WEAR" : "BARBEARIA DA QUEBRADA";
            // letra pintada em cor forte sobre a parede branca (sem contorno)
            t.color = id == "pipas" ? new Color(0.85f, 0.29f, 0.06f) : id == "roupas" ? new Color(0.13f, 0.13f, 0.15f) : new Color(0.7f, 0.12f, 0.1f);
            tgo.GetComponent<Outline>().enabled = false;
        }

        /// <summary>Tira o brilho próprio da vela (na loja a luz é de teto; a cor fica forte).</summary>
        static void Saturar(GameObject pipa, Color cor)
        {
            foreach (var r in pipa.GetComponentsInChildren<MeshRenderer>())
                if (r.name == "Vela") { r.material.SetColor("_EmissionColor", cor * 0.04f); r.material.SetColor("_BaseColor", cor); }
        }

        /// <summary>Instancia um objeto de vitrine com o maior lado = tamanho, apoiado em "apoio".</summary>
        static GameObject Expor(GameObject prefab, Transform pai, Vector3 apoio, float tamanho, Quaternion rot)
        {
            var g = Instantiate(prefab, pai);
            g.transform.rotation = rot * g.transform.rotation;
            g.transform.position = Vector3.zero;
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return g;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float maior = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maior > 1e-4f) g.transform.localScale *= tamanho / maior;
            b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            g.transform.position += apoio - new Vector3(b.center.x, b.min.y, b.center.z);
            foreach (var r in rs) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        /// <summary>Rabiola parada, pendurada: laços alternando cores, de cima para baixo.</summary>
        static void PendurarRabiola(Transform pai, Vector3 topo, int lacos, int semente)
        {
            var g = new GameObject("rabiola_exposta");
            g.transform.SetParent(pai, true);
            var cores = new[] { new Color(1f, 0.82f, 0.25f), new Color(0.2f, 0.55f, 0.95f), new Color(0.9f, 0.22f, 0.27f), new Color(0.96f, 0.95f, 0.92f), new Color(0.35f, 0.8f, 0.45f) };
            // 26/11/2026 (T05, Eduardo: "nas lojas [...] o que vai variar nas rabiolas das lojas são as cores"): a rabiola de FITAS
            // pendurada do mesmo ponto e do mesmo comprimento (os laços iam a cada 0,2 m), nas duas cores desta (alternadas a cada 0,5 m)
            g.transform.position = topo;
            var rf = PipaVerse.RabiolaFitas.Criar(g.transform, cores[semente % cores.Length], lacos * 0.2f + 0.2f);
            if (rf != null)
            {
                rf.Cores(cores[semente % cores.Length], cores[(semente + 2) % cores.Length]);
                rf.Pendurada(Mathf.Max(0.2f, (lacos - 1) * 0.2f + 0.15f));
                return;
            }
            Debug.LogError("[Rabiola] rabiola exposta sem o modelo de fitas (Rabiola_Fitas sem Read/Write?)");   // 03/12/2026: laços antigos apagados
        }
    }
}
