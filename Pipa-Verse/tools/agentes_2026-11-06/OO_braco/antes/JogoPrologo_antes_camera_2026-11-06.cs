using System.Collections;
using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;
#if GENIES_SDK
using Cysharp.Threading.Tasks;
#endif

namespace PipaVerse
{
    /// <summary>
    /// PRÓLOGO · A CAIXA (Bíblia Mestra P1, 15/10/2026). Jogo novo começa aqui:
    ///  Cena 1 — o adulto (1ª pessoa, sem rosto) no quarto do presente: caixa, foto apagada, telefone ignorado, carretel girado.
    ///  Cena 2 — criação da criança por fragmentos de memória no antigo quarto: espelho (corpo/pele/cabelo/rosto),
    ///           guarda-roupa (roupas; as roupas sobre a cama foram retiradas a pedido do Eduardo), caderno (nome) e a voz
    ///           de fora perguntando o apelido. Alguém bate no portão.
    ///  Cena 3 — o reencontro: o Digo no portão da casa do jogador (G131, Vila do Alto), escolha da reação, os dois correm
    ///           pela rua e surge o título. Depois, o Digo pergunta tutorial × explorar (regra da Bíblia: tutorial opcional).
    /// Falas entre aspas na Bíblia estão ao pé da letra; as narrações e as reações do Digo marcadas "(proposta)" são minhas.
    /// </summary>
    public partial class Jogo
    {
        bool emPrologo;
        public bool EmPrologo => emPrologo;
        /// <summary>Vento do jogo (pistas do vento da Pracinha, leitura do vento do Capítulo 1).</summary>
        public Vento VentoAtual => vento;
        CampoTextoUI campoTexto;
        Transform salaPrologo;
        readonly List<Interativo> interativosPrologo = new List<Interativo>();
        bool fragEspelho, fragRoupa, fragCaderno, vozChamou;
        /// <summary>03/11/2026: o apelido já foi dito e a porta do quarto está liberada (o CriarFragmentos a recria junto).</summary>
        bool portaLiberada;
        Coroutine vibracoes;
        AudioSource somPrologo;

        static Dialogo.Fala N(string texto) => Dialogo.F("", texto);   // narração (cartão de baixo, sem nome)

        // ================================================================ início
        void IniciarPrologo()
        {
            menu.Mostrar(false);
            estado.Resetar();
            estado.Salvar();
            emPrologo = true;
            MotorHistoria.EmCena = true;   // campanha: sem briga
            fragEspelho = fragRoupa = fragCaderno = vozChamou = portaLiberada = false;
            EncerrarPassosQuarto();
            if (campoTexto == null) { campoTexto = gameObject.AddComponent<CampoTextoUI>(); campoTexto.Configurar(hud.canvas, entrada); }
            if (somPrologo == null) { somPrologo = gameObject.AddComponent<AudioSource>(); somPrologo.playOnAwake = false; somPrologo.spatialBlend = 0f; }
#if GENIES_SDK
            AplicarModelo(Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1)));
            if (!avatarJogador.Pronto) avatarJogador.Carregar(estado.avatarGenies).Forget();
#endif
            EntrarNoJogo();
            pipa.Guardar();
            gps.MostrarMini(false);
            HudDoMundo(false);
            hud.Objetivo("");
            StartCoroutine(Transicao(() =>
            {
                EntrarSalaPrologo("prologo_adulto");
                rig.primeiraPessoa = true;
                rig.pitch = -0.6f;   // olhando para baixo: a caixa no chão aparece logo de cara
            }));
            Invoke(nameof(Cena1), 1.0f);
        }

        /// <summary>Liga a sala (fora do mapa), põe o jogador na entrada e troca a luz de fora pela de dentro.</summary>
        void EntrarSalaPrologo(string id)
        {
            if (salaPrologo != null) salaPrologo.gameObject.SetActive(false);
            var raiz = GameObject.Find("Interiores");
            salaPrologo = raiz != null ? raiz.transform.Find("Interior_" + id) : null;
            if (salaPrologo == null) { CameraInterior.Sair(); Debug.LogError($"[Prologo] sala {id} não está na cena"); return; }
            salaPrologo.gameObject.SetActive(true);
            // 20/10/2026: quarto fora do mapa: câmera presa no cômodo e só ele aparece (fundo escuro no lugar do céu e da cidade);
            // trocar de quarto (adulto → criança) troca a caixa
            CameraInterior.Entrar(rig.camera, salaPrologo, true);
            var e = salaPrologo.Find("entrada");
            jogador.Teleportar(e.position);
            jogador.transform.rotation = Quaternion.LookRotation(e.forward);
            rig.yaw = Mathf.Atan2(e.forward.x, -e.forward.z);
            rig.pitch = 0.25f;     // 3ª pessoa: câmera na altura do ombro, sem colar no teto
            distanciaFora = 5.5f;
            rig.distancia = 2.0f;
            LuzDeDentro(true);
            AbaixarBrilhoLampadas(salaPrologo);
            LigarEspelhos(salaPrologo);
            ColocarFotoEquipe(salaPrologo);
        }

        /// <summary>
        /// Fotografia da caixa (16/10/2026, aprovada pelo Eduardo): Digo criança com a bandeira da equipe e o rosto do jogador
        /// apagado pela luz (Bíblia P1). A imagem vai numa folha fina por cima da caixinha "Foto_Equipe" que veio do Blender.
        /// </summary>
        // ---------------- a foto na mão (16/10/2026, segurar_foto_APROVADA): o adulto pega a foto e olha para ela com o braço
        // estendido, segurando pelo canto de cima entre a polpa do polegar (frente) e a do indicador (atrás). Em primeira pessoa
        // o corpo aparece (só se vê o braço e a mão) e a câmera olha para a foto, centralizada e de frente.
        const string CLIPE_FOTO = "pose_segurar_foto";
        // 21/10/2026 (T01, pegar_foto_chao_APROVADA): antes a foto subia sozinha até a mão. Agora o jogador vai ao lugar,
        // abaixa, a mão desce até a foto NO CHÃO, pega pelo canto e sobe com ela; o último quadro emenda no quadro 0 do ciclo
        // aprovado pose_segurar_foto (mesmo referencial origem/rot).
        const string CLIPE_PEGAR = "pose_pegar_foto_chao";
        [System.Serializable] class DadosPegar { public int quadros; public float d, e, psi; public float[] q; }
        DadosPegar pegar;
        Vector3? olhoLocal;
        Renderer fotoNoChao;
        float[] fotoQuadros; int fotoN;
        bool segurandoFoto;
        /// <summary>Corpo visível em primeira pessoa enquanto segura a foto (o Jogo lê isto na visibilidade do corpo).</summary>
        public bool CorpoNaFoto => segurandoFoto || CorpoNoCarretel;   // 21/10/2026 (T02): girando o carretel o corpo também aparece
        /// <summary>Marca no save: o jogador já soltou uma pipa (o aviso "F soltar a pipa" passa a aparecer).</summary>
        public const string JA_SOLTOU_PIPA = "ja_soltou_pipa";
        float nearAntes = -1f;
        Transform fotoNaMao, cabecaFoto;
        // 17/10/2026: com a câmera nos olhos, olhos/cílios/sobrancelha/cabelo/rosto apareciam como arcos escuros nos cantos da
        // tela (Eduardo). Enquanto segura a foto, tudo o que está na cabeça fica fora da câmera; o braço e a mão continuam.
        readonly System.Collections.Generic.List<Renderer> CabecaEscondida = new System.Collections.Generic.List<Renderer>();
        void EsconderCabeca()
        {
            if (CabecaEscondida.Count > 0 || cabecaFoto == null) return;
            foreach (var r in cabecaFoto.root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r.forceRenderingOff) continue;
                var b = r.bounds; bool naCabeca = (b.center - cabecaFoto.position).sqrMagnitude < 0.25f * 0.25f && b.extents.y < 0.25f;
                // 21/10/2026 (T01): agachado para pegar a foto do chão, a câmera dos olhos entra na mochila (alças vistas por dentro)
                if (r.name.IndexOf("mochila", System.StringComparison.OrdinalIgnoreCase) >= 0) naCabeca = true;
                if (!naCabeca && r is SkinnedMeshRenderer sk && sk.sharedMesh != null && sk.sharedMesh.blendShapeCount > 0 && sk.sharedMesh.GetBlendShapeIndex("EYES_CLOSED_L") >= 0 && b.extents.y < 0.3f) naCabeca = true;
                if (naCabeca) { r.forceRenderingOff = true; CabecaEscondida.Add(r); }
            }
        }
        void MostrarCabeca() { foreach (var r in CabecaEscondida) if (r != null) r.forceRenderingOff = false; CabecaEscondida.Clear(); }

        /// <summary>
        /// Câmera nos OLHOS do personagem olhando para o centro da foto (chamado no lugar da câmera da cena enquanto ele segura a
        /// foto): em primeira pessoa normal a câmera fica atrás da cabeça, e com o corpo visível a nuca tampava a visão.
        /// </summary>
        bool CameraNaFoto()
        {
            if (CameraNoCarretel()) return true;   // 21/10/2026 (T02): girando o carretel, câmera nos olhos olhando para ele
            if (!segurandoFoto || fotoNaMao == null) return false;
            if (cabecaFoto == null)
                foreach (var a in jogador.GetComponentsInChildren<Animator>())
                    if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.Head) is Transform h) { cabecaFoto = h; break; }
            if (cabecaFoto == null) return false;
            // olhos no referencial da CABEÇA (medido em pé no começo da pega): agachado, com a cabeça inclinada, o ponto
            // "cabeça + cima + frente horizontal" ficava atrás do rosto
            if (olhoLocal == null) olhoLocal = cabecaFoto.InverseTransformDirection(Vector3.up * 0.075f + Tri.Frente(jogador.facing) * 0.11f);
            var olhos = cabecaFoto.position + cabecaFoto.TransformDirection(olhoLocal.Value);
            var cam = rig.camera;
            if (nearAntes < 0f) nearAntes = cam.nearClipPlane;
            cam.nearClipPlane = 0.08f;   // 22/10/2026: 0,02 deixava ver por dentro a gola da regata ao olhar para baixo (mão/foto/carretel ficam a > 25 cm)
            cam.transform.SetPositionAndRotation(olhos, Quaternion.LookRotation(fotoNaMao.position - olhos, Vector3.up));
            EsconderCabeca();
            return true;
        }

        Transform PegarFoto()
        {
            if (salaPrologo == null) return null;
            Transform img = null;
            foreach (var r in salaPrologo.GetComponentsInChildren<Renderer>(true)) if (r.name == "Foto_Equipe") { img = r.transform.Find("imagem"); fotoNoChao = r; }
            if (img == null) return null;
            if (fotoQuadros == null)
            {
                var ta = Resources.Load<TextAsset>("foto_na_mao_quadros");
                if (ta != null) { var d = JsonUtility.FromJson<DadosFotoNaMao>(ta.text); fotoQuadros = d.q; fotoN = d.quadros; }
            }
            if (pegar == null)
            {
                var ta = Resources.Load<TextAsset>("pegar_foto_chao_quadros");
                if (ta != null) pegar = JsonUtility.FromJson<DadosPegar>(ta.text);
            }
            if (fotoQuadros == null || PoseCalculadaGenies.Quadros(CLIPE_FOTO) == 0) return null;
            if (pegar == null || pegar.q == null || PoseCalculadaGenies.Quadros(CLIPE_PEGAR) == 0) return null;
            // a foto: um quadro de papel com a imagem; na exportação a frente da imagem é +Y local e o cima é −Z local
            var raiz = new GameObject("foto_na_mao").transform;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(raiz, false);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(0.15f, 0.15f * 920f / 1280f, 1f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { mainTexture = img.GetComponent<Renderer>().sharedMaterial.mainTexture };
            mat.mainTextureScale = new Vector2(-1f, -1f); mat.mainTextureOffset = new Vector2(1f, 1f);
            mat.color = new Color(0.92f, 0.9f, 0.86f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fotoNoChao.enabled = false; img.gameObject.SetActive(false);
            segurandoFoto = true; fotoNaMao = raiz; cabecaFoto = null; olhoLocal = null;
            StartCoroutine(SegurarFoto(raiz));   // roda até o 1º yield neste quadro: a quad já nasce deitada no lugar da foto
            return raiz;
        }

        IEnumerator SegurarFoto(Transform foto)
        {
            int nq = PoseCalculadaGenies.Quadros(CLIPE_FOTO), np = PoseCalculadaGenies.Quadros(CLIPE_PEGAR);
            // lugar dos pés: d m antes da borda de baixo da imagem e e m para o lado, de frente para o topo da imagem girado psi
            // (valores medidos no Blender junto com a animação aprovada)
            var tf = fotoNoChao.transform;
            Vector3 topo = -tf.forward; topo.y = 0f; topo.Normalize();
            Vector3 lado = -tf.right; lado.y = 0f; lado.Normalize();
            Vector3 frente = Quaternion.Euler(0f, pegar.psi, 0f) * topo;
            var origem = tf.position - topo * pegar.d + lado * pegar.e; origem.y = tf.position.y;
            float yaw1 = Mathf.Atan2(-frente.x, frente.z);
            var rot = Tri.Rot(yaw1);
            var p0 = jogador.transform.position; float yaw0 = jogador.facing;
            jogador.congelado = true; jogador.poseFixa = "idle";
            float t = 0f; const float IR = 0.45f;   // vai ao lugar (desliza e gira) enquanto a pose entra
            while (segurandoFoto && foto != null)
            {
                float w = Mathf.SmoothStep(0f, 1f, t / IR);
                jogador.Teleportar(Vector3.Lerp(p0, origem, w));
                jogador.facing = Mathf.LerpAngle(yaw0 * Mathf.Rad2Deg, yaw1 * Mathf.Rad2Deg, w) * Mathf.Deg2Rad;
                jogador.PesoCena = w;
                float qp = t * 30f;
                if (qp < np - 1)
                {   // pegando do chão: pose e foto do mesmo quadro (a foto fica no chão até a pinça fechar)
                    jogador.PoseCena(CLIPE_PEGAR, qp, origem, rot);
                    foto.SetPositionAndRotation(origem + rot * PV(pegar.q, pegar.quadros, qp), rot * PQ(pegar.q, pegar.quadros, qp));
                }
                else
                {   // segurando: ciclo aprovado no mesmo referencial (o último quadro do pegar = quadro 0 do aprovado)
                    float qd = ((t - (np - 1) / 30f) * 30f) % nq;
                    jogador.PoseCena(CLIPE_FOTO, qd, origem, rot);
                    foto.SetPositionAndRotation(origem + rot * PV(fotoQuadros, fotoN, qd, true), rot * PQ(fotoQuadros, fotoN, qd, true));
                }
                yield return null;
                t += Time.unscaledDeltaTime;   // tempo real: o jogo pode estar pausado na fala
            }
        }

        /// <summary>Posição da foto no quadro fracionário qd de uma tabela [x,y,z,qx,qy,qz,qw] por quadro.</summary>
        static Vector3 PV(float[] q, int n, float qd, bool ciclo = false)
        {
            int a = Mathf.FloorToInt(qd) % n, b = ciclo ? (a + 1) % n : Mathf.Min(a + 1, n - 1); float w = qd - Mathf.Floor(qd);
            return Vector3.Lerp(new Vector3(q[7 * a], q[7 * a + 1], q[7 * a + 2]), new Vector3(q[7 * b], q[7 * b + 1], q[7 * b + 2]), w);
        }

        /// <summary>Rotação da foto no quadro fracionário qd (mesma tabela de PV).</summary>
        static Quaternion PQ(float[] q, int n, float qd, bool ciclo = false)
        {
            int a = Mathf.FloorToInt(qd) % n, b = ciclo ? (a + 1) % n : Mathf.Min(a + 1, n - 1); float w = qd - Mathf.Floor(qd);
            return Quaternion.Slerp(new Quaternion(q[7 * a + 3], q[7 * a + 4], q[7 * a + 5], q[7 * a + 6]), new Quaternion(q[7 * b + 3], q[7 * b + 4], q[7 * b + 5], q[7 * b + 6]), w);
        }

        /// <summary>Fim das falas: o adulto solta a foto, que volta para o chão.</summary>
        IEnumerator SoltarFoto(Transform t)
        {
            segurandoFoto = false;
            MostrarCabeca();
            yield return null;
            if (t != null) Destroy(t.gameObject);
            fotoNaMao = null;
            if (nearAntes > 0f) { rig.camera.nearClipPlane = nearAntes; nearAntes = -1f; }
            jogador.FimPoseCena(); jogador.PesoCena = 1f; jogador.poseFixa = null; jogador.congelado = false;
            if (fotoNoChao != null) { fotoNoChao.enabled = true; var img = fotoNoChao.transform.Find("imagem"); if (img != null) img.gameObject.SetActive(true); }
        }

        [System.Serializable] class DadosFotoNaMao { public int quadros; public float[] q; }

        static void ColocarFotoEquipe(Transform sala)
        {
            foreach (var r in sala.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != "Foto_Equipe" || r.transform.Find("imagem") != null) continue;
                var tex = Resources.Load<Texture2D>("Prologo/foto_equipe");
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
                    if (m != null && (m.name.StartsWith("Lampada") || m.name.StartsWith("Tela_Notificacao")) && m.HasProperty("_EmissionColor"))
                        m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 0.03f);
        }

        GameObject[] hudMundo;
        /// <summary>Moedas, vento e relógio somem no Prólogo (a cena é narrativa; o relógio do mundo não vale dentro dela).</summary>
        void HudDoMundo(bool v)
        {
            if (hudMundo == null)
            {
                var lista = new List<GameObject>();
                foreach (var t in hud.canvas.GetComponentsInChildren<Transform>(true))
                    if (t.name == "status" || t.name == "wind") lista.Add(t.gameObject);   // 16/10/2026: "status" (retrato, vida, Coin, Rubi) substituiu "moedas"
                // há mais de um objeto "Relogio" na cena: pega o canvas do relógio do ciclo dia/noite
                foreach (var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (cv.name == "Relogio") lista.Add(cv.gameObject);
                hudMundo = lista.ToArray();
            }
            foreach (var g in hudMundo) if (g != null) g.SetActive(v);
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
            if (salaPrologo == null) return null;
            foreach (var t in salaPrologo.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(comeco)) return t;
            return null;
        }

        /// <summary>Ponto de interação na altura do chão, debaixo do centro do objeto.</summary>
        Interativo InterativoEm(string peca, string rotulo, float alcance, System.Action ao)
        {
            var t = PecaDaSala(peca);
            if (t == null) { Debug.LogWarning($"[Prologo] peça {peca} não encontrada"); return null; }
            var r = t.GetComponentInChildren<Renderer>();
            var c = r != null ? r.bounds.center : t.position;
            var i = Interativos.Criar("prologo_" + peca, new Vector3(c.x, salaPrologo.position.y + 0.3f, c.z), rotulo, alcance, ao);
            interativosPrologo.Add(i);
            return i;
        }

        void LimparInterativos()
        {
            foreach (var i in interativosPrologo) if (i != null) Destroy(i.gameObject);
            interativosPrologo.Clear();
        }

        // ================================================================ cena 1 — o adulto
        void Cena1()
        {
            MostrarInstrucaoEnredo();   // 29/10/2026 (item 2): qual tecla/botão segue o enredo (JogoPrologoInstrucao.cs)
            dialogo.Falar(() =>
            {
                hud.Objetivo("Mexa nas coisas do quarto");
                InterativoEm("Caixa_Fundo", "abrir a caixa antiga", 1.6f, AbrirCaixa);
                vibracoes = StartCoroutine(Vibracoes());
            },
                N("O barulho some. Sem saber como, você está no seu quarto."),   // 16/10: o escritório agora é a Cutscene 1
                N("Procurando outra coisa, você acha uma caixa antiga no fundo do armário."));
        }

        IEnumerator Vibracoes()
        {
            while (emPrologo && salaPrologo != null && salaPrologo.name.EndsWith("adulto"))
            {
                yield return new WaitForSeconds(9f);
                if (!dialogo.Ativo) Tocar(SomVibrar());   // 16/10/2026 (Eduardo): só o som, sem o texto "O telefone vibra."
            }
        }

        void AbrirCaixa()
        {
            LimparInterativos();
            dialogo.Falar(() =>
            {
                hud.Objetivo("Olhe a fotografia");
                InterativoEm("Foto_Equipe", "olhar a fotografia", 1.4f, OlharFoto);
            },
                N("Lembra na outra temporada de pipas, foi dahora."),   // 29/10/2026 (Eduardo, item 1): troca do texto das fotografias
                N("Veja essa foto que tiramos, lembra mano?"),
                N("E um carretel riscado, com duas iniciais: a sua e a do Digo."));
        }

        void OlharFoto()
        {
            LimparInterativos();
            var segurando = PegarFoto();   // 16/10/2026 (Eduardo): o jogador pega a foto e olha para ela meio de longe
            // 16/10/2026 (Eduardo): sem as falas "O telefone vibra. Você ignora." e o objetivo "Gire o carretel" — fica o som e o E no carretel
            dialogo.Falar(() =>
            {
                if (segurando != null) StartCoroutine(SoltarFoto(segurando));
                Tocar(SomVibrar());
                InterativoEm("Carretel_v3", "girar o carretel", 1.4f, GirarCarretel);   // 21/10 (T02): o carretel novo, o mesmo da animação
            },
                N("Na fotografia, o seu rosto está apagado pela luz."),
                N("Ao lado, o Digo criança segura a bandeira de uma equipe cujo nome não dá mais pra ler."));
        }

        void GirarCarretel()
        {
            LimparInterativos();
            if (vibracoes != null) StopCoroutine(vibracoes);
            hud.Objetivo("");
            // 21/10/2026 (T02, girar_carretel): o jogador pega o carretel do chão e gira com o polegar (JogoPrologoCarretel.cs);
            // o som da linha toca no 1º empurrão e o branco começa depois do 3º, com o carretel ainda girando
            System.Action branco = () => StartCoroutine(FadeBranco(() =>
            {
                SoltarCarretel();
                EntrarSalaPrologo("prologo_crianca");
                rig.primeiraPessoa = false;
            }, Cena2));
            if (!GirarCarretelNaMao(branco)) { Tocar(SomLinha()); branco(); }   // sem a animação no jogo: como era antes
        }

        IEnumerator FadeBranco(System.Action meio, System.Action depois)
        {
            emTransicao = true;
            if (escurecer == null) CriarEscurecer();
            escurecer.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 2.6f) { escurecer.color = new Color(1, 1, 1, t * t); yield return null; }
            escurecer.color = Color.white;
            meio();
            yield return new WaitForSecondsRealtime(0.8f);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 1.6f) { escurecer.color = new Color(1, 1, 1, t); yield return null; }
            escurecer.gameObject.SetActive(false);
            emTransicao = false;
            depois?.Invoke();
        }

        // ================================================================ cena 2 — a criança (criação por fragmentos)
        void Cena2()
        {
            dialogo.Falar(() =>
            {
                hud.Objetivo("Lembre quem você era: o espelho, o guarda-roupa e o caderno");
                legendaQuarto = true;   // 03/11/2026: a legenda de passos começa aqui (CriarFragmentos → AtualizarPassosQuarto)
                CriarFragmentos();
            }, N("Você abre os olhos no seu antigo quarto."));
        }

        /// <summary>
        /// Interativos do quarto da criança. 03/11/2026 (Eduardo, vídeo do guarda-roupa: "deu confirmar sem querer… não deixa trocar
        /// roupa, só deixa sair do quarto"): o espelho e o guarda-roupa NÃO somem depois de feitos — viram "mudar o visual no
        /// espelho" e "trocar de roupa" e reabrem quantas vezes quiser até sair pela porta; depois do apelido a porta entra junto.
        /// </summary>
        void CriarFragmentos()
        {
            LimparInterativos();
            // 03/11/2026: os rótulos do E saem da mesma tabela da legenda de passos (PassosQuarto), para dizerem a mesma coisa
            InterativoEm(PassoDoQuarto("espelho").peca, fragEspelho ? PassoDoQuarto("espelho").rotuloRefazer : PassoDoQuarto("espelho").rotulo, alcanceEspelho, () => Fragmento(false));
            InterativoEm(PassoDoQuarto("guarda_roupa").peca, fragRoupa ? PassoDoQuarto("guarda_roupa").rotuloRefazer : PassoDoQuarto("guarda_roupa").rotulo, alcanceGuardaRoupa, () => Fragmento(true));
            if (!fragCaderno) InterativoEm(PassoDoQuarto("caderno").peca, PassoDoQuarto("caderno").rotulo, 1.5f, EscreverNome);
            if (portaLiberada) InterativoEm(PassoDoQuarto("porta").peca, PassoDoQuarto("porta").rotulo, 1.8f, SairParaORua);
            AtualizarPassosQuarto();
        }

        /// <summary>
        /// Espelho (corpo, pele, cabelo, rosto) ou guarda-roupa (roupas). 03/11/2026: abre pelo AbrirGuardaRoupa (JogoGuardaRoupa.cs),
        /// que tem "Voltar (Esc)" — desfaz o que mudou e devolve o controle sem marcar o fragmento — e sempre devolve a tela de jogo
        /// e o mouse ao fechar. Reaberto depois do apelido, confirmar grava o personagem de novo.
        /// </summary>
        void Fragmento(bool roupas)
        {
            LimparInterativos();
            bool abriu = AbrirGuardaRoupa(roupas, () =>
            {
                if (roupas) fragRoupa = true; else fragEspelho = true;
                if (portaLiberada) SalvarCriacaoPrologo();   // já gravado uma vez: a troca nova também fica
                FragmentoFeito();
            }, CriarFragmentos);
            if (!abriu) CriarFragmentos();   // avatar ainda montando: os interativos voltam (antes sumiam até reiniciar)
        }

        void EscreverNome()
        {
            LimparInterativos();
            campoTexto.Perguntar("O caderno da escola", "Seu nome", "Pipeiro", n =>
            {
                estado.nome = n;
                fragCaderno = true;
                FragmentoFeito();
            });
        }

        void FragmentoFeito()
        {
            if (!(fragEspelho && fragRoupa && fragCaderno)) { CriarFragmentos(); return; }
            if (vozChamou) { CriarFragmentos(); return; }   // 03/11/2026: reaberto o espelho/guarda-roupa depois da voz: tudo volta
            vozChamou = true;
            hud.Objetivo("");
            AtualizarPassosQuarto();   // 03/11/2026: o caderno/espelho/guarda-roupa que faltava conta já (o "feito" aparece depois da voz)
            dialogo.Falar(() => campoTexto.Perguntar("Como a rua te chama?", "Seu apelido", estado.nome, a =>
            {
                estado.apelido = a;
                SalvarCriacaoPrologo();
                Tocar(SomBater());
                dialogo.Falar(() =>
                {
                    hud.Objetivo("Abra a porta");
                    portaLiberada = true;
                    CriarFragmentos();   // porta + espelho + guarda-roupa
                }, N("Alguém bate no portão."));
            }), Dialogo.F("Voz lá de fora", "Ô! Como é que a molecada da rua te chama mesmo?"));
        }

        /// <summary>Grava o personagem como a criação antiga gravava (sem apagar o progresso nem chamar a missão da demo).</summary>
        void SalvarCriacaoPrologo()
        {
            int modelo = Mathf.Clamp(estado.modelo, 0, Mathf.Max(0, jogaveis.Length - 1));
            estado.modelo = modelo;
#if GENIES_SDK
            estado.avatarGenies = avatarJogador != null ? avatarJogador.Definicao() : "";
            estado.roupaCima = criacaoGenies.RoupaCimaLocal;
            estado.roupaBaixo = criacaoGenies.RoupaBaixoLocal;
#endif
            foreach (var roupa in new[] { estado.roupaCima, estado.roupaBaixo })
                if (!string.IsNullOrEmpty(roupa) && !estado.Tem(roupa)) estado.itens.Add(roupa);
            if (!estado.Tem("visual_" + modelo)) estado.itens.Add("visual_" + modelo);
            estado.bag = "mochila_azul_laranja";
            if (!estado.Tem(estado.bag)) estado.itens.Add(estado.bag);
            estado.Salvar();
            AplicarEquipamento();
        }

        // ================================================================ legenda de passos do quarto (03/11/2026)
        // Eduardo: "na primeira missão dentro do quarto tem que ter uma legenda falando cada passo que o jogador tem que fazer,
        // porque está muito vago e o jogador não sabe que tem que ir no caderno, ou no guarda-roupa, ou sair do quarto".
        // A missão aceita espelho, guarda-roupa e caderno em QUALQUER ordem (FragmentoFeito só pede os três); feitos os três, a
        // voz de fora pergunta o apelido e só então a porta entra (portaLiberada). A legenda sugere a ordem desta tabela e mostra
        // sempre o primeiro que falta; o contador é "feitos + 1" de 4. Trocar a ordem ou os textos é só mexer aqui.

        /// <summary>Um passo do quarto da criança: peça do .glb, rótulo do E (primeira vez / reabrir) e a linha da legenda.</summary>
        struct PassoQuarto
        {
            public string id, peca, rotulo, rotuloRefazer, legenda;
            public PassoQuarto(string id, string peca, string rotulo, string rotuloRefazer, string legenda)
            { this.id = id; this.peca = peca; this.rotulo = rotulo; this.rotuloRefazer = rotuloRefazer; this.legenda = legenda; }
        }

        /// <summary>Passos na ordem sugerida (a mesma do objetivo da Cena 2 e da Bíblia P1). "(E)" vira "(Interagir)" no celular.</summary>
        static readonly PassoQuarto[] PassosQuarto =
        {
            new PassoQuarto("espelho", "Espelho", "olhar no espelho", "mudar o visual no espelho", "Olhe no espelho e monte o seu visual (E)"),
            new PassoQuarto("guarda_roupa", "GuardaRoupa_Divisao", "abrir o guarda-roupa", "trocar de roupa", "Abra o guarda-roupa e escolha sua roupa (E)"),
            new PassoQuarto("caderno", "Caderno_Capa", "escrever o nome no caderno", "escrever o nome no caderno", "Vá até o caderno e escreva o seu nome (E)"),
            new PassoQuarto("porta", "Porta", "abrir a porta", "abrir a porta", "Saia do quarto pela porta (E)"),
        };

        /// <summary>Altura da seta acima do topo do objeto do passo (m).</summary>
        const float SETA_PASSO_ACIMA = 0.3f;

        ObjetivoPassos passosQuartoUI;
        /// <summary>A legenda vale (do começo da Cena 2 até abrir a porta).</summary>
        bool legendaQuarto;
        /// <summary>Para teste por script: a legenda de passos do quarto (null antes da Cena 2).</summary>
        public ObjetivoPassos PassosDoQuarto => passosQuartoUI;

        static PassoQuarto PassoDoQuarto(string id)
        {
            foreach (var p in PassosQuarto) if (p.id == id) return p;
            Debug.LogError($"[Prologo] passo {id} não está na tabela PassosQuarto");
            return new PassoQuarto(id, id, id, id, id);
        }

        bool PassoQuartoFeito(string id)
        {
            switch (id)
            {
                case "espelho": return fragEspelho;
                case "guarda_roupa": return fragRoupa;
                case "caderno": return fragCaderno;
                default: return false;   // a porta só acaba saindo do quarto (EncerrarPassosQuarto)
            }
        }

        /// <summary>Recalcula o passo atual e manda para a legenda (chamado a cada CriarFragmentos e ao completar os três).</summary>
        void AtualizarPassosQuarto()
        {
            if (!legendaQuarto || !emPrologo) return;
            if (passosQuartoUI == null)
            {
                passosQuartoUI = gameObject.AddComponent<ObjetivoPassos>();
                passosQuartoUI.Configurar(hud.canvas, entrada, () => rig != null ? rig.camera : null, LegendaQuartoNaTela);
            }
            int feitos = 0; int atual = -1;
            for (int i = 0; i < PassosQuarto.Length; i++)
            {
                if (PassoQuartoFeito(PassosQuarto[i].id)) feitos++;
                else if (atual < 0) atual = i;
            }
            if (atual < 0) { EncerrarPassosQuarto(); return; }
            var p = PassosQuarto[atual];
            // a porta só ganha seta depois do apelido (antes dele ela nem tem o E)
            Vector3? alvo = p.id == "porta" && !portaLiberada ? null : TopoDaPeca(p.peca);
            passosQuartoUI.Definir(feitos + 1, PassosQuarto.Length, p.legenda, alvo);
        }

        void EncerrarPassosQuarto()
        {
            legendaQuarto = false;
            if (passosQuartoUI != null) passosQuartoUI.Encerrar();
        }

        /// <summary>A legenda aparece só no jogo solto dentro do quarto: some em diálogo, pergunta, criação, cutscene, transição e pausa.</summary>
        bool LegendaQuartoNaTela()
        {
            if (!legendaQuarto || !NoQuartoDoPrologo()) return false;
            if (tela != TelaDemo.Jogo || emTransicao || guardaRoupaAberto) return false;
            if (dialogo != null && dialogo.Ativo) return false;
            if (campoTexto != null && campoTexto.Ativo) return false;
            if (instrucaoEnredo != null && instrucaoEnredo.Ativo) return false;   // o cartão "É assim que se joga" usa o mesmo lugar
            return true;
        }

        /// <summary>Ponto acima do topo da peça (onde a seta da legenda fica); null se a peça não existe.</summary>
        Vector3? TopoDaPeca(string peca)
        {
            var t = PecaDaSala(peca);
            if (t == null) return null;
            var r = t.GetComponentInChildren<Renderer>();
            if (r == null) return t.position + Vector3.up * SETA_PASSO_ACIMA;
            var b = r.bounds;
            return new Vector3(b.center.x, b.max.y + SETA_PASSO_ACIMA, b.center.z);
        }

        // ================================================================ cena 3 — o reencontro
        // 20/10/2026: antes do reencontro toca a cutscene P3 (o Digo esperando na calçada da G131; JogoCutscenesIntro.cs)
        void SairParaORua()
        {
            EncerrarPassosQuarto();   // 03/11/2026: abriu a porta — último passo do quarto feito, a legenda some de vez
            CutsceneIntro("P3", SairParaORuaDepoisDoVideo);
        }

        void SairParaORuaDepoisDoVideo()
        {
            LimparInterativos();
            hud.Objetivo("");
            Vector3 porta = PortaCasaJogador(out var fora);
            StartCoroutine(Transicao(() =>
            {
                if (salaPrologo != null) salaPrologo.gameObject.SetActive(false);
                salaPrologo = null;
                CameraInterior.Sair();   // 20/10/2026: na rua volta o céu, o corte distante e a câmera solta
                LuzDeDentro(false);
                rig.distancia = distanciaFora;
                gps.MostrarMini(true);
                // o encontro é na calçada, além do toldo da porta (1,8 m): o Digo espera 2,2 m adiante, para o lado da
                // rua por onde os dois vão correr; a câmera fica atrás do jogador, na calçada (fora do toldo)
                var rua = Vector3.Cross(Vector3.up, fora);
                jogador.Teleportar(porta + fora * 2.6f);
                jogador.transform.rotation = Quaternion.LookRotation(rua);
                rig.yaw = Mathf.Atan2(rua.x, -rua.z);
                rig.pitch = 0.12f;
                var d = missao.digo;
                if (d != null)
                {
                    d.gameObject.SetActive(true);
                    d.Configurar();
                    var pd = porta + fora * 2.6f + Vector3.Cross(Vector3.up, fora) * 2.2f;
                    if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(pd); else d.transform.position = pd;
                    d.OlharPara(jogador.Posicao);
                }
            }));
            Invoke(nameof(Reencontro), 0.9f);
        }

        /// <summary>Porta da casa do jogador e o lado de fora. 16/10/2026: G131, vizinha do Digo (a G129 é a oficina — escolha corrigida pelo Eduardo).</summary>
        Vector3 PortaCasaJogador(out Vector3 fora)
        {
            fora = Vector3.forward;
            var vila = GameObject.Find("ReeloCityBairros");
            var casas = vila != null ? vila.transform.Find("Bairro_Vila/Vila_Casas") : null;
            Bounds? paredes = null, porta = null;
            if (casas != null)
                foreach (Transform t in casas)
                {
                    if (!t.name.StartsWith(CASA_JOGADOR + "_")) continue;
                    var r = t.GetComponentInChildren<Renderer>();
                    if (r == null) continue;
                    if (t.name.Contains("Paredes")) paredes = r.bounds;
                    if (t.name == PORTA_CASA_JOGADOR) porta = r.bounds;
                }
            if (porta == null) { Debug.LogWarning($"[Prologo] porta {PORTA_CASA_JOGADOR} não encontrada"); return spawn; }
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

        void Reencontro()
        {
            var d = missao.digo;
            if (missao.digoP != null) missao.digoP.Tocar("acenar", 0.2f);
            dialogo.Falar(() =>
            {
                var esc = GetComponent<EscolhaUI>();
                if (esc == null) { esc = gameObject.AddComponent<EscolhaUI>(); esc.Configurar(hud.canvas, entrada); }
                esc.Perguntar("", "Você reconhece o Digo na hora.", new[] { "O Digo é firmeza, claro que conheço", "Disfarçar a emoção", "Provocar: \"Demorou, hein?\"" }, k =>
                {
                    string[] chave = { "abraco", "disfarce", "provocacao" };
                    estado.campanha.Gravar("prologo_reencontro", chave[k]);
                    estado.Salvar();
                    Dialogo.Fala[] reacao = k == 0
                        ? new[] { Dialogo.F("Digo", "Aí sim! Sabia que tu não ia esquecer do pai."), Dialogo.F("Digo", "Bora que o vento não espera!") }
                        : k == 1
                        ? new[] { Dialogo.F("Digo", "Que cara é essa? Parece que viu assombração."), Dialogo.F("Digo", "Acorda, bora logo!") }
                        : new[] { Dialogo.F("Digo", "Demorei? Eu tô aqui faz é tempo, tu que é lerdo!"), Dialogo.F("Digo", "Bora, cola aí!") };
                    dialogo.Falar(CorrerComDigo, reacao);   // reações do Digo: proposta
                });
            }, Dialogo.F("Digo", "Vai ficar aí parado? O vento já virou. Cola aí."));
        }

        Vector3 destinoCorrida;

        void CorrerComDigo()
        {
            Vector3 porta = PortaCasaJogador(out var fora);
            var rua = Vector3.Cross(Vector3.up, fora);   // ao longo da rua
            destinoCorrida = porta + fora * 2.6f + rua * 22f;   // pela calçada (fora*5 caía na pista)
            destinoCorrida.y = AlturaChao(destinoCorrida.x, destinoCorrida.z);
            hud.Objetivo("Corra com o Digo");
            gps.waypoints.Clear(); gps.AlternarMundo(destinoCorrida.x, destinoCorrida.z);
            var d = missao.digo;
            if (d != null) d.Ir(destinoCorrida + rua * 1.2f, 4.5f, () => d.OlharPara(jogador.Posicao));
            StartCoroutine(EsperarCorrida());
        }

        IEnumerator EsperarCorrida()
        {
            while (Vector2.Distance(new Vector2(jogador.Posicao.x, jogador.Posicao.z), new Vector2(destinoCorrida.x, destinoCorrida.z)) > 4f) yield return null;
            gps.Limpar();
            hud.Objetivo("");
            yield return Titulo();
            estado.campanha.prologoConcluido = true;
            estado.campanha.nivelNarrativo = Mathf.Max(estado.campanha.nivelNarrativo, 1);   // Nível 1 — Criança que voltou
            estado.Salvar();
            emPrologo = false;
            MotorHistoria.EmCena = false;
            HudDoMundo(true);
            missao.PerguntarTutorialAposPrologo();
        }

        /// <summary>Título "Pipa Verso" sobre a cidade (logo da tela inicial), 3,5 s.</summary>
        IEnumerator Titulo()
        {
            var go = new GameObject("TituloPrologo", typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 55;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720);
            var grupo = go.GetComponent<CanvasGroup>(); grupo.alpha = 0f;
            // o logo atual ainda diz Pipa Verse; a Bíblia fixa o nome Pipa Verso: só o texto até o logo novo chegar
            var txt = Pv.Texto(go.transform, "titulo", "Pipa Verso", 110, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Ancorar(txt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 150));
            var ol = txt.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.6f, 0.25f, 0.08f, 0.9f); ol.effectDistance = new Vector2(4, -4);
            txt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -4);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.0f) { grupo.alpha = t; yield return null; }
            grupo.alpha = 1f;
            yield return new WaitForSecondsRealtime(2.5f);
            for (float t = 1; t > 0f; t -= Time.unscaledDeltaTime / 1.0f) { grupo.alpha = t; yield return null; }
            Destroy(go);
        }

        // ================================================================ sons simples (gerados aqui; trocar por gravações depois)
        void Tocar(AudioClip c) { if (somPrologo != null && c != null) somPrologo.PlayOneShot(c, 0.8f); }

        static AudioClip SomVibrar()
        {
            int hz = 22050, n = (int)(hz * 0.9f);
            var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)hz; bool on = (t % 0.45f) < 0.32f; d[i] = on ? 0.35f * Mathf.Sin(2 * Mathf.PI * 165f * t) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 30f * t)) : 0f; }
            var c = AudioClip.Create("vibrar", n, 1, hz, false); c.SetData(d, 0); return c;
        }

        static AudioClip SomLinha()
        {
            int hz = 22050, n = (int)(hz * 2.6f);
            var d = new float[n]; var r = new System.Random(3); float f = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)hz, k = t / 2.6f;
                f += 2 * Mathf.PI * (8f + 40f * k) / hz;                    // catraca do carretel acelerando
                float clique = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(f)), 40f);
                float vento = ((float)r.NextDouble() * 2f - 1f) * 0.25f * k;  // a linha correndo vira vento
                d[i] = (clique * 0.6f + vento) * Mathf.Min(1f, (2.6f - t) * 2f);
            }
            var c = AudioClip.Create("linha", n, 1, hz, false); c.SetData(d, 0); return c;
        }

        static AudioClip SomBater()
        {
            int hz = 22050, n = (int)(hz * 1.4f);
            var d = new float[n];
            float[] batidas = { 0.0f, 0.28f, 0.56f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)hz, s = 0f;
                foreach (var b in batidas) { float u = t - b; if (u >= 0 && u < 0.18f) s += Mathf.Sin(2 * Mathf.PI * 95f * u) * Mathf.Exp(-u * 32f); }
                d[i] = s * 0.9f;
            }
            var c = AudioClip.Create("bater", n, 1, hz, false); c.SetData(d, 0); return c;
        }
    }
}
