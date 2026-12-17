using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// A SALA DO QUARTO DO JOGADOR na cena <c>Quarto</c> (sala <c>Interiores/Interior_prologo_crianca</c>: o nome do objeto vem do
    /// Blender) e a ida do quarto para a calçada da G131. 12/12/2026 (Eduardo: "pode tirar todos os capítulos, essas missões não vão
    /// mais existir, tudo o que tiver de capítulo é pra tirar fora"): o Prólogo (JogoPrologo.cs) foi APAGADO; o que ele tinha e o
    /// quarto do jogador usa (JogoQuartoDoJogador.cs) ficou aqui, sem mudar a lógica.
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Vento do jogo (folhas que voam com o vento: FolhasNoVento).</summary>
        public Vento VentoAtual => vento;
        Transform salaQuarto;
        readonly List<Interativo> interativosQuarto = new List<Interativo>();

        // ================================================================ cena própria do quarto (06/11/2026, agente PP)
        // LEI do Eduardo (06/11/2026): "a cena do quarto abre SÓ o quarto". O quarto (a sala, o jogador, a câmera, a luz e o pós) é a
        // cena Quarto, com este mesmo Jogo. Ao sair pela porta o quarto sai da memória e a cidade carrega com a tela de carregamento.

        /// <summary>Este Jogo está na cena do quarto (sem a cidade).</summary>
        bool NoQuarto => gameObject.scene.name == TelaAbertura.QUARTO;
        /// <summary>O estado do jogo que sai do quarto pela porta (nome, apelido, avatar, roupas) e entra na cidade sem passar pelo disco.</summary>
        static EstadoDemo estadoDoQuarto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarQuarto() { estadoDoQuarto = null; }

        /// <summary>Ponto de entrada do quarto (o jogador fica no chão do quarto enquanto a cena carrega).</summary>
        static Vector3? EntradaDoQuarto()
        {
            var raiz = GameObject.Find("Interiores");
            var sala = raiz != null ? raiz.transform.Find("Interior_prologo_crianca") : null;
            var e = sala != null ? sala.Find("entrada") : null;
            return e != null ? e.position : (Vector3?)null;
        }

        /// <summary>
        /// 11/11/2026 (Eduardo, item 10): dentro do quarto não há pulo. Pular junto à parede achava o telhado da sala como topo de laje
        /// (EscaladaLaje) e o jogador saía do quarto por cima do teto. Vale na cena do quarto, na sala do quarto ligada e nas salas
        /// fechadas (Interior_* fora do mapa, ex.: o quarto da casa); lojas de vitrine no mapa e a rua continuam com pulo.
        /// </summary>
        // 11/11/2026 (Eduardo): "o pulo é só fora dos estabelecimentos" — dentro de qualquer loja (vitrine no mapa ou sala fechada) também sem pulo
        internal bool SemPuloNoQuarto => NoQuarto || (salaQuarto != null && salaQuarto.gameObject.activeInHierarchy) || DentroDeLoja || DentroDeSalaFechada;

        /// <summary>
        /// Na cidade estes sistemas também agiam dentro do quarto e fazem parte do que se vê e se ouve nele: o ciclo de dia e noite
        /// (luz ambiente, reflexo, exposição e balanço de branco do pós), os sons (ambiente e passos pelo chão) e a montagem do
        /// jogador/câmera do GTA4 (tremor, desfoque, clima, movimento). Na cena do quarto eles nascem aqui, iguais, uma vez.
        /// </summary>
        void SistemasDoQuarto()
        {
            if (CicloDiaNoite.Instancia == null) new GameObject("CicloDiaNoite").AddComponent<CicloDiaNoite>();
            if (FindFirstObjectByType<Audio.SonsCidade>() == null && Audio.BancoSons.Atual != null) new GameObject("SonsCidade").AddComponent<Audio.SonsCidade>();
            if (GTA4.MontagemJogadorMundo.Ligado && FindFirstObjectByType<GTA4.MontagemJogadorMundo>() == null) new GameObject("GTA4_JogadorMundo").AddComponent<GTA4.MontagemJogadorMundo>();
        }

        /// <summary>Estado levado do quarto para a cidade (uma vez; depois null).</summary>
        static EstadoDemo TomarEstadoDoQuarto() { var e = estadoDoQuarto; estadoDoQuarto = null; return e; }

        /// <summary>
        /// Saiu pela porta do quarto: escurece, grava, e a cidade carrega por cima da tela de carregamento (o quarto sai antes).
        /// 02/12/2026 (item 4): a cidade continua o save na calçada da G131 (<see cref="TelaAbertura.Escolha.SaiuDoQuarto"/>).
        /// </summary>
        IEnumerator IrParaCidadeDoQuarto(TelaAbertura.Escolha destino)
        {
            emTransicao = true;
            if (escurecer == null) CriarEscurecer();
            escurecer.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.28f) { escurecer.color = new Color(0, 0, 0, t); yield return null; }
            escurecer.color = Color.black;
            estado.Salvar();
            estadoDoQuarto = estado;
            Debug.Log("[Quarto] saiu do quarto: carregando a cidade (o quarto sai da memória antes)");
            if (!TelaAbertura.Passar(TelaAbertura.CIDADE, destino)) { estadoDoQuarto = null; emTransicao = false; }
        }

        /// <summary>Liga a sala (fora do mapa), põe o jogador na entrada e troca a luz de fora pela de dentro.</summary>
        void EntrarSalaQuarto(string id)
        {
            if (salaQuarto != null) salaQuarto.gameObject.SetActive(false);
            var raiz = GameObject.Find("Interiores");
            salaQuarto = raiz != null ? raiz.transform.Find("Interior_" + id) : null;
            if (salaQuarto == null) { CameraInterior.Sair(); Debug.LogError($"[Quarto] sala {id} não está na cena"); return; }
            salaQuarto.gameObject.SetActive(true);
            // 20/10/2026: quarto fora do mapa: câmera presa no cômodo e só ele aparece (fundo escuro no lugar do céu e da cidade)
            CameraInterior.Entrar(rig.camera, salaQuarto, true);
            Debug.Log($"[Quarto] sala {salaQuarto.name}");
            var e = salaQuarto.Find("entrada");
            jogador.Teleportar(e.position);
            jogador.transform.rotation = Quaternion.LookRotation(e.forward);
            rig.yaw = Mathf.Atan2(e.forward.x, -e.forward.z);
            rig.pitch = 0.25f;     // 3ª pessoa: câmera na altura do ombro, sem colar no teto
            distanciaFora = 5.5f;
            rig.distancia = 2.0f;
            LuzDeDentro(true);
            AbaixarBrilhoLampadas(salaQuarto);
            LigarEspelhos(salaQuarto);
            ColocarFotoEquipe(salaQuarto);
        }

        /// <summary>
        /// Fotografia da caixa (16/10/2026, aprovada pelo Eduardo), que fica no quarto: a imagem vai numa folha fina por cima da
        /// caixinha "Foto_Equipe" que veio do Blender.
        /// </summary>
        static void ColocarFotoEquipe(Transform sala)
        {
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != "Foto_Equipe" || r.transform.Find("imagem") != null) continue;
                var tex = Resources.Load<Texture2D>("Quarto/foto_equipe");
                var mf = r.GetComponent<MeshFilter>();
                if (tex == null || mf == null || mf.sharedMesh == null) return;
                var b = mf.sharedMesh.bounds; var s = b.size;
                int fino = s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2;   // eixo da espessura (a face larga é a da foto)
                int a1 = fino == 0 ? 1 : 0, a2 = fino == 2 ? 1 : 2;
                if (s[a1] < s[a2]) { var t = a1; a1 = a2; a2 = t; }            // a1 = lado comprido (largura da foto)
                Vector3 E(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                var normal = E(fino);
                // a face de cima é a que olha para cima no mundo
                if (Vector3.Dot(r.transform.TransformDirection(normal), Vector3.up) < 0f) normal = -normal;
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "imagem";
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(r.transform, false);
                go.transform.localPosition = b.center + normal * (s[fino] * 0.5f + 0.0004f);
                go.transform.localRotation = Quaternion.LookRotation(-normal, E(a2));    // o quad mostra a frente para −Z local
                // 05/11/2026 (BB, mão para cima): imagem girada 180° no chão — a mão pega a borda de longe, que é a de BAIXO da imagem,
                // e a foto sobe de pé e direita, presa por baixo entre o polegar (frente) e o indicador/médio (atrás)
                go.transform.localScale = new Vector3(s[a1], s[a2], 1f);
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { mainTexture = tex };
                m.SetFloat("_Smoothness", 0.35f);
                go.GetComponent<Renderer>().sharedMaterial = m;
                go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>16/10/2026: o vidro do espelho reflete de verdade (EspelhoPlanar) — o jogador se vê no espelho.</summary>
        static void LigarEspelhos(Transform sala)
        {
            var e = sala.Find("entrada");
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
                if (r.name == "Espelho") EspelhoPlanar.Ligar(r, e != null ? e.position : sala.position);
        }

        /// <summary>O vidro da lâmpada vem do Blender com brilho forte; no Unity ele estoura a tela (bloom). Baixa para 12 %.</summary>
        static void AbaixarBrilhoLampadas(Transform sala)
        {
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials)
                    if (m != null && m.name.StartsWith("Lampada") && m.HasProperty("_EmissionColor"))
                        m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 0.03f);
        }

        void LuzDeDentro(bool dentro)
        {
            if (dentro)
            {
                if (sol == null) sol = RenderSettings.sun;
                if (sol == null)
                    foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (l.type == LightType.Directional) { sol = l; break; }
                if (sol != null && sol.enabled)
                {
                    sol.enabled = false;
                    ambienteModo = RenderSettings.ambientMode;
                    ambienteCeu = RenderSettings.ambientSkyColor;
                    ambienteMeio = RenderSettings.ambientEquatorColor;
                    ambienteChao = RenderSettings.ambientGroundColor;
                }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.5f, 0.48f, 0.46f);
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.4f, 0.38f);
                RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.26f);
            }
            else if (sol != null && !sol.enabled)
            {
                sol.enabled = true;
                RenderSettings.ambientMode = ambienteModo;
                RenderSettings.ambientSkyColor = ambienteCeu;
                RenderSettings.ambientEquatorColor = ambienteMeio;
                RenderSettings.ambientGroundColor = ambienteChao;
                mapCaptures = 0; mapCaptureAt = 0.5f;   // 29/10/2026: a foto aérea do mapa saiu sem sol (tirada dentro do quarto): refaz com o sol
            }
        }

        /// <summary>Objeto do quarto pelo nome (o .glb guarda os nomes do Blender).</summary>
        Transform PecaDaSala(string comeco)
        {
            if (salaQuarto == null) return null;
            // 10/11/2026: o nome exato primeiro — "Espelho" também é o começo de "Espelho_Moldura", e qual dos dois vinha antes
            // dependia da ordem dos filhos (no editor, o vidro; na build podia ser a moldura, e o ponto de E saía em outro lugar)
            var todos = salaQuarto.GetComponentsInChildren<Transform>(true);
            foreach (var t in todos) if (t.name == comeco) return t;
            foreach (var t in todos) if (t.name.StartsWith(comeco)) return t;
            return null;
        }

        /// <summary>Ponto de interação na altura do chão, debaixo do centro do objeto.</summary>
        Interativo InterativoEm(string peca, string rotulo, float alcance, System.Action ao)
        {
            var t = PecaDaSala(peca);
            if (t == null) { Debug.LogWarning($"[Quarto] peça {peca} não encontrada"); return null; }
            var r = t.GetComponentInChildren<Renderer>();
            var c = r != null ? r.bounds.center : t.position;
            var i = Interativos.Criar("quarto_" + peca, new Vector3(c.x, salaQuarto.position.y + 0.3f, c.z), rotulo, alcance, ao);
            interativosQuarto.Add(i);
            return i;
        }

        void LimparInterativos()
        {
            foreach (var i in interativosQuarto) if (i != null) Destroy(i.gameObject);
            interativosQuarto.Clear();
        }


        /// <summary>
        /// Na calçada da porta da G131, de lado para a rua, câmera de fora. 02/12/2026 (item 4): é onde o jogador sai do quarto
        /// (JogoDemo.ContinuarExplorando). Devolve a porta e o lado de fora.
        /// </summary>
        Vector3 ColocarNaCalcadaDeCasa(out Vector3 fora)
        {
            Vector3 porta = PortaCasaJogador(out fora);
            if (salaQuarto != null) salaQuarto.gameObject.SetActive(false);
            salaQuarto = null;
            CameraInterior.Sair();   // 20/10/2026: na rua volta o céu, o corte distante e a câmera solta
            LuzDeDentro(false);
            rig.distancia = distanciaFora;
            gps.MostrarMini(true);
            // na calçada, além do toldo da porta (1,8 m), de lado para a rua; a câmera fica atrás do jogador, na calçada (fora do toldo)
            var rua = Vector3.Cross(Vector3.up, fora);
            jogador.Teleportar(porta + fora * 2.6f);
            jogador.transform.rotation = Quaternion.LookRotation(rua);
            rig.yaw = Mathf.Atan2(rua.x, -rua.z);
            rig.pitch = 0.12f;
            return porta;
        }

        /// <summary>Porta da casa do jogador e o lado de fora. 16/10/2026: G131 (a G129 é a oficina — escolha corrigida pelo Eduardo).</summary>
        Vector3 PortaCasaJogador(out Vector3 fora)
        {
            fora = Vector3.forward;
            Bounds? paredes = null, porta = null;
            // 06/11/2026 (agente WW): as caixas das peças da G131 vêm do pacote (DadosSetoresCidade, marcos Casa_G131_ medidos no
            // pipeline) — a casa pode estar numa célula que ainda não chegou e o nome não a prende mais no núcleo. Sem pacote: como antes.
            Transform casas = null;
            if (Mundo.DadosSetoresCidade.TemMarcos)
            {
                var ms = new System.Collections.Generic.List<Mundo.MarcoSetor>();
                Mundo.DadosSetoresCidade.Marcos(CASA_JOGADOR + "_", ms);
                foreach (var m in ms)
                {
                    if (m.pai != "Vila_Casas" || !m.temCaixa) continue;
                    if (m.nome.Contains("Paredes")) paredes = m.caixa;
                    if (m.nome == PORTA_CASA_JOGADOR) porta = m.caixa;
                }
            }
            else
            {
                var vila = GameObject.Find("ReeloCityBairros");
                casas = vila != null ? vila.transform.Find("Bairro_Vila/Vila_Casas") : null;
            }
            if (casas != null)
                foreach (Transform t in casas)
                {
                    if (!t.name.StartsWith(CASA_JOGADOR + "_")) continue;
                    var r = t.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    if (t.name.Contains("Paredes")) paredes = r.bounds;
                    if (t.name == PORTA_CASA_JOGADOR) porta = r.bounds;
                }
            if (porta == null) { Debug.LogWarning($"[Quarto] porta {PORTA_CASA_JOGADOR} não encontrada"); return spawn; }
            var pb = porta.Value;
            // a porta é fina: o lado fino diz para onde ela abre; o sinal é o lado oposto ao miolo da casa
            var miolo = paredes.HasValue ? paredes.Value.center : pb.center;
            fora = pb.size.x < pb.size.z ? new Vector3(Mathf.Sign(pb.center.x - miolo.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(pb.center.z - miolo.z));
            var p = new Vector3(pb.center.x, pb.min.y, pb.center.z);
            // chão logo na frente da porta (raio começando abaixo de toldos e marquises)
            var q = p + fora * 1.0f;
            if (Physics.Raycast(q + Vector3.up * 0.8f, Vector3.down, out var h, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
            return p;
        }
    }
}
