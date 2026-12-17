using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Prévia 3D dos itens das lojas e da bag: um "palco" escondido bem acima da cidade,
    /// numa camada que a câmera do jogo não desenha, com câmera e luzes próprias.
    /// A câmera grande mostra o item selecionado girando (textura para a tela);
    /// a pequena tira o ícone de cada item uma vez (um item por quadro) e guarda.
    /// Itens: pipa (malha do jogo, na cor), carretel, rabiola, boné e mochila (modelos
    /// do jogo) e visual da barbearia (o personagem, vivo, na animação de espera).
    /// </summary>
    public class VitrinePrevia : MonoBehaviour
    {
        public const int Camada = 13;
        static readonly Vector3 Palco = new Vector3(0f, 420f, 0f);
        static readonly Vector3 PalcoIcone = new Vector3(60f, 420f, 0f);
        static readonly Color Fundo = new Color(1f, 0.918f, 0.694f, 1f);   // creme do Pipaverso (#ffeab1), combina com o papel da bag

        Camera camGrande, camIcone;
        public RenderTexture Grande { get; private set; }
        Transform girador;
        GameObject atual;
        string atualId;
        bool balancar; // pipa: a vela tem uma face só, então balança em vez de dar a volta
        bool fixo;     // 18/10/2026: prévia de manobra (avatar fazendo a manobra) não gira
        Jogo jogo;
        readonly Dictionary<string, Texture> icones = new Dictionary<string, Texture>();
        readonly Queue<(Catalogo.Item it, System.Action<Texture> pronto)> filaIcones = new Queue<(Catalogo.Item, System.Action<Texture>)>();
        bool gerando;
        RenderTexture rtIconeMsaa;   // 05/11/2026 (agente T): RT de desenho dos ícones, uma só

        /// <summary>
        /// 05/11/2026 (agente P, sobras ao sair da cidade): <c>vitrine_grande</c> (640x560 MSAA 8x) e os ícones <c>icone_*</c> eram
        /// RenderTextures sem dono ao sair: ficavam vivas no menu. Soltas quando a vitrine (da cena da cidade) é destruída.
        /// </summary>
        void OnDestroy()
        {
            if (camGrande != null) camGrande.targetTexture = null;
            if (Grande != null) { Grande.Release(); Destroy(Grande); Grande = null; }
            foreach (var t in icones.Values)
                if (t is RenderTexture r && r != null && r.name.StartsWith("icone_")) { r.Release(); Destroy(r); }
            icones.Clear();
            filaIcones.Clear();
            if (rtIconeMsaa != null) { rtIconeMsaa.Release(); Destroy(rtIconeMsaa); rtIconeMsaa = null; }
        }

        public void Configurar()
        {
            jogo = FindAnyObjectByType<Jogo>();
            // 05/11/2026 (agente T, RAM): sem Create aqui — a prévia (640x560, MSAA 8x + profundidade ≈ 25–34 MB medidos no relatório
            // de memória) ficava alocada a partida inteira; agora nasce no 1º desenho da câmera (loja aberta) e é solta ao fechar (Ativa).
            // 06/11/2026 (agente RR, recado do QQ: 34 MB sempre alocados): a RT nasce só quando a prévia é mostrada (Garantir) e é
            // DESTRUÍDA ao fechar (Soltar) — o Release de antes deixava o objeto ligado à câmera e à RawImage, que a recriavam.
            camGrande = CriarCamera("VitrineCamera", Palco, null);
            camIcone = CriarCamera("VitrineIcones", PalcoIcone, null);
            camIcone.enabled = false;
            var g = new GameObject("VitrineGirador");
            g.transform.SetParent(transform, false);
            g.transform.position = Palco;
            girador = g.transform;
            foreach (var p in new[] { Palco, PalcoIcone }) CriarLuzes(p);
            // a câmera do jogo não vê o palco
            if (Camera.main != null) Camera.main.cullingMask &= ~(1 << Camada);
            camGrande.enabled = false;
        }

        Camera CriarCamera(string nome, Vector3 palco, RenderTexture rt)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<Camera>();
            c.cullingMask = 1 << Camada;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Fundo;
            c.fieldOfView = 28f;
            c.nearClipPlane = 0.05f;
            c.farClipPlane = 30f;
            c.allowHDR = false;
            c.targetTexture = rt;
            go.transform.position = palco + new Vector3(0f, 0f, -3f);
            go.transform.LookAt(palco);
            var d = c.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = false;
            d.renderShadows = false;
            d.antialiasing = AntialiasingMode.None;
            return c;
        }

        void CriarLuzes(Vector3 palco)
        {
            // luz principal quente pela frente-esquerda, recorte frio por trás, preenchimento suave
            Luz(palco + new Vector3(-2.2f, 2.2f, -2.6f), new Color(1f, 0.95f, 0.88f), 9f);
            Luz(palco + new Vector3(2.4f, 1.6f, 2.2f), new Color(0.7f, 0.82f, 1f), 7f);
            Luz(palco + new Vector3(2.2f, -0.6f, -2.4f), new Color(0.9f, 0.9f, 1f), 3.5f);
        }

        void Luz(Vector3 pos, Color cor, float forca)
        {
            var go = new GameObject("VitrineLuz");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 8f;
            l.intensity = forca;
            l.color = cor;
            l.cullingMask = 1 << Camada;
            l.shadows = LightShadows.None;
        }

        /// <summary>Liga/desliga a câmera grande (só desenha com o painel aberto).</summary>
        public void Ativa(bool v)
        {
            if (camGrande != null) camGrande.enabled = v && atual != null;
            // 05/11/2026 (agente T): prévia fechada/sem item = memória de volta; a câmera recria a RT no próximo desenho (a imagem da
            // prévia fica transparente sem item — Inventario.PreencherDetalhe — então nada de lixo na tela)
            if (v && atual != null) Garantir(); else Soltar();
        }

        /// <summary>Imagem da loja que mostra a prévia grande (o Inventario põe; recebe a RT quando ela nasce).</summary>
        public RawImage Destino { get; set; }

        /// <summary>06/11/2026 (agente RR): cria a RT da prévia grande e liga na câmera e na imagem da loja.</summary>
        void Garantir()
        {
            if (Grande == null) Grande = new RenderTexture(640, 560, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = "vitrine_grande" };
            if (camGrande != null) camGrande.targetTexture = Grande;
            if (Destino != null) Destino.texture = Grande;
        }

        /// <summary>06/11/2026 (agente RR): solta e destrói a RT da prévia grande (loja fechada ou sem item).</summary>
        void Soltar()
        {
            if (Grande == null) return;
            if (camGrande != null) { camGrande.enabled = false; camGrande.targetTexture = null; }
            if (Destino != null && Destino.texture == Grande) Destino.texture = null;
            Grande.Release(); Destroy(Grande); Grande = null;
        }

        /// <summary>Mostra um item na prévia grande.</summary>
        public void Mostrar(Catalogo.Item it)
        {
            if (it == null) { Limpar(); return; }
            if (atualId == it.id && atual != null) return;
            Limpar();
            if (PreviaManobra.EhManobra(it))
            {
                // 18/10/2026: o avatar do jogador fazendo a manobra, de 3/4, câmera parada
                atual = PreviaManobra.Criar(it, jogo);
                atualId = it.id;
                if (atual == null) return;
                fixo = true; balancar = false;
                girador.rotation = Quaternion.identity;
                atual.transform.SetParent(girador, true);
                var pm = atual.GetComponent<PreviaManobra>();
                atual.transform.position = Palco - pm.FocoLocal;
                if (pm.Pontos != null)
                {
                    // 19/10/2026 (pipa): câmera reta para a frente, recuada até o último ponto (corpo e caminho da pipa) caber com folga
                    float tv = Mathf.Tan(camGrande.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.9f, th = tv * camGrande.aspect;
                    // 19/10/2026: inclinada para cima (pm.Inclinacao); os pontos medidos no espaço da câmera
                    var rc = Quaternion.Euler(-pm.Inclinacao, 0f, 0f); var ic = Quaternion.Inverse(rc);
                    float yMin = float.MaxValue, yMax = float.MinValue;
                    foreach (var p in pm.Pontos) { var r = ic * (p - pm.FocoLocal); yMin = Mathf.Min(yMin, r.y); yMax = Mathf.Max(yMax, r.y); }
                    float yc = (yMin + yMax) * 0.5f;   // recentra na vertical da câmera
                    float dp = 0.5f;
                    foreach (var p in pm.Pontos)
                    {
                        var r = ic * (p - pm.FocoLocal); r.y -= yc;
                        dp = Mathf.Max(dp, Mathf.Abs(r.y) / tv - r.z, Mathf.Abs(r.x) / th - r.z);
                    }
                    camGrande.transform.SetPositionAndRotation(Palco + rc * new Vector3(0f, yc, -dp), rc);
                }
                else
                {
                    float d = pm.Raio / Mathf.Sin(camGrande.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                    camGrande.transform.position = Palco + new Vector3(0f, pm.Raio * 0.2f, -d);
                    camGrande.transform.LookAt(Palco);
                }
                Garantir(); camGrande.enabled = true;
                return;
            }
            atual = Criar(it);
            atualId = it.id;
            if (atual == null) return;
            balancar = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" || Vista(it) != null;   // peça de um ângulo certo balança em vez de girar
            girador.rotation = Quaternion.identity;
            atual.transform.SetParent(girador, true);
            Enquadrar(atual, camGrande, Palco, it.tipo == "visual");
            Garantir(); camGrande.enabled = true;
        }

        /// <summary>
        /// 30/10/2026: roupa do catálogo do avatar (Reelo Wear, coleção Quebrada/Jotaz) parada na pose de ligação, com o material
        /// do jogo — a malha feminina, a mesma da foto de catálogo que o Eduardo aprovou.
        /// </summary>
        static GameObject CriarPecaAvatar(string id)
        {
            var p = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia?.Peca(id);
            if (p == null) return null;
            var g = new GameObject("peca_" + p.name);
            foreach (var parte in p.partes)
            {
                if (parte.malha == null) continue;
                var f = new GameObject(parte.malha.name);
                f.transform.SetParent(g.transform, false);
                f.AddComponent<MeshFilter>().sharedMesh = parte.malha;
                f.AddComponent<MeshRenderer>().sharedMaterial = parte.material;
            }
            return g;
        }

        void Limpar()
        {
            if (atual != null) Destroy(atual);
            atual = null;
            atualId = null;
            fixo = false;
            if (camGrande != null) camGrande.enabled = false;
        }

        void Update()
        {
            if (girador == null || fixo) return;
            if (balancar) girador.rotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 0.9f) * 35f, 0f);
            else girador.Rotate(0f, 38f * Time.unscaledDeltaTime, 0f, Space.World);
        }

        // ------------------------------------------------------------ ícones
        /// <summary>Ícone do item (cache); se ainda não existe, entra na fila e chama "pronto" quando sair.</summary>
        public Texture Icone(Catalogo.Item it, System.Action<Texture> pronto)
        {
            if (icones.TryGetValue(ChaveIcone(it), out var t)) return t;
            // 03/11/2026 (Eduardo: a foto das roupas na loja e no guarda-roupa tinha fundo e ficava pequena): peça do catálogo usa a
            // MESMA miniatura do guarda-roupa (sem fundo, enquadrada no padrão Genies — tools/ue/rs/icones_reelowear.cs)
            if (it.tipo == "peca")
            {
                var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
                var e = cat != null ? cat.entradas.Find(x => x != null && x.id == it.id) : null;
                if (e != null && e.icone != null) { icones[ChaveIcone(it)] = e.icone; return e.icone; }
            }
            filaIcones.Enqueue((it, pronto));
            if (!gerando) StartCoroutine(GerarIcones());
            return null;
        }

        /// <summary>
        /// 19/10/2026: itens que aparecem iguais (a mesma peça em níveis diferentes, os baús, os pneus da mesma cor...) dividem o
        /// ícone; antes cada cartão montava e fotografava o seu, ~1 s cada, e a loja abria toda vazia.
        /// </summary>
        static string ChaveIcone(Catalogo.Item it)
        {
            bool porAparencia = it.tipo == "componente" || it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "linha" || it.tipo == "bike" || it.tipo == "skate";
            if (!porAparencia) return it.id;
            if (it.oferta == "completar") return "completar|" + it.nivel;   // 11/12/2026 (item 17a): ícone próprio (linha solta), não o do rolinho
            bool porNivel = (it.tipo == "componente" && it.oferta != "bau") || it.tipo == "linha";
            return $"{it.tipo}|{Parte(it)}|{it.eqTipo}|{(porNivel ? it.nivel : 0)}|{ColorUtility.ToHtmlStringRGBA(it.cor)}|{ColorUtility.ToHtmlStringRGBA(it.CorBaixo)}|{it.material}|{it.linhaNivel}|{it.modeloRef}";
        }

        const int ICONES_POR_QUADRO = 4;

        IEnumerator GerarIcones()
        {
            gerando = true;
            yield return null;   // nunca dentro da chamada de Icone(): o cartão ainda põe o retorno (null) depois e apagaria o ícone
            int feitos = 0;
            while (filaIcones.Count > 0)
            {
                var (it, pronto) = filaIcones.Dequeue();
                string chave = ChaveIcone(it);
                if (icones.TryGetValue(chave, out var pr)) { pronto?.Invoke(pr); continue; }
                var obj = Criar(it);
                if (obj == null) continue;
                // 18/11/2026 (T5): no ícone da pipa-modelo só a pipa — a cauda/rabiola comprida (e a linha) deixava a pipa minúscula no cartão
                if (!string.IsNullOrEmpty(it.modeloRef))
                    foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
                        if (r.name.StartsWith("Cauda") || r.name == "Linha") r.gameObject.SetActive(false);
                // 05/11/2026 (agente T, RAM): desenha numa RT MSAA 8x ÚNICA e guarda só a imagem resolvida (160x160 sem profundidade,
                // 100 KB). Antes cada ícone guardava a sua MSAA 8x + profundidade (~1,7 MB cada; 100 itens = ~170 MB). Mesma imagem.
                if (rtIconeMsaa == null) rtIconeMsaa = new RenderTexture(160, 160, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = "icone_msaa_desenho" };
                if (!rtIconeMsaa.IsCreated()) rtIconeMsaa.Create();
                var rt = new RenderTexture(160, 160, 0, RenderTextureFormat.ARGB32) { name = "icone_" + it.id };
                rt.Create();
                obj.transform.position = PalcoIcone;
                bool deFrente = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" || Vista(it) != null;
                obj.transform.rotation = Quaternion.Euler(0f, deFrente ? 0f : 200f, 0f) * obj.transform.rotation;
                Enquadrar(obj, camIcone, PalcoIcone, it.tipo == "visual");
                camIcone.targetTexture = rtIconeMsaa;
                camIcone.Render();              // desenha agora (vários por quadro)
                camIcone.targetTexture = null;
                Graphics.Blit(rtIconeMsaa, rt);  // resolve o MSAA na imagem do ícone
                if (!string.IsNullOrEmpty(it.modeloRef)) PipasModelos.SoltarIcone(it.modeloRef, obj);   // 07/12/2026: lote 2 não fica preso na memória
                obj.SetActive(false);
                Destroy(obj);
                icones[chave] = rt;
                pronto?.Invoke(rt);
                if (++feitos % ICONES_POR_QUADRO == 0) yield return null;
            }
            if (rtIconeMsaa != null && rtIconeMsaa.IsCreated()) rtIconeMsaa.Release();   // fila vazia: a RT de desenho volta a ser só o objeto
            gerando = false;
        }

        // ------------------------------------------------------------ montagem dos itens
        GameObject Criar(Catalogo.Item it)
        {
            GameObject g = null;
            switch (it.tipo)
            {
                case "pipa":
                case "skin":
                    g = Pipa.ConstruirMalha(it.cor, baixo: it.CorBaixo, material: it.material, vitrine: true, modeloRef: it.modeloRef);   // 28/10: pipas-modelo   // 18/10: plástico/tecido; plástico opaco no ícone (cor cheia)
                    break;
                case "componente":
                    // 19/10/2026: o baú é o baú (modelo próprio da loja, aprovado no Blender); os reforços, a pipa com os remendos de fita
                    if (it.oferta == "bau") g = CriarBau();
                    else { g = Pipa.ConstruirMalha(it.cor); if (it.eqTipo == "reforcos") Reforcos(g, it.cor); }
                    break;
                case "linha":
                    // 26/11/2026 (t06, Eduardo: "Linha tem que ser SÓ o rolinho de linha"): "Linha nível N" (comprar, vender, completar,
                    // bag) = só o rolinho do nível, sem carretel; sem o modelo no projeto, fica o de antes
                    // 11/12/2026 (item 17a): "Completar linha" = só a linha solta, fora do rolinho, para diferenciar
                    if (it.oferta == "completar") { g = RolinhosLinha.CriarLinhaSolta(it.nivel); if (g != null) break; }
                    if (RolinhosLinha.EhRolinho(it)) { g = RolinhosLinha.Criar(it.nivel); if (g != null) break; }
                    // 18/11/2026 (T5): níveis 1–3 = latinha, garrafa PET, lata de leite (CarreteisQuebrada); a linha à venda aparece enrolada
                    // na latinha, na cor do nível. Carretel à venda vem sem linha; o do jogador, com a linha instalada.
                    {
                        int nc = it.eqTipo == "carretel" ? it.nivel : 1;
                        g = CarreteisQuebrada.Criar(nc, it.eqTipo != "carretel" || it.linhaNivel > 0);
                        if (g != null) { CarreteisQuebrada.TingirLinha(g, it.eqTipo == "carretel" ? it.linhaNivel : it.nivel); break; }
                    }
                    // 19/10/2026: carretel sem linha, com o miolo (aprovado no Blender); 21/10 (T19): com linha instalada, o carretel com a linha
                    // 26/11/2026 (t06): a carretilha (nível 4+) sem linha = o carretel novo do jogo, sem a linha enrolada (plástico aprovado:
                    // sem o acabamento de madeira/metal); sem o modelo, o carretel vazio de antes
                    if (it.eqTipo == "carretel" && it.linhaNivel <= 0 && CarreteisQuebrada.EhCarretilha(it.nivel))
                    {
                        g = RolinhosLinha.CriarCarretelNovo(0, comLinha: false);
                        if (g != null) break;
                    }
                    if (it.eqTipo == "carretel" && it.linhaNivel <= 0) g = CriarCarretelVazio();
                    if (g != null && it.nivel > 1)   // acabamento do nível (Jogo.Acabamentos, aprovado em 19/10), igual ao carretel na mão do avatar
                    {
                        var bl = new MaterialPropertyBlock();
                        foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (!r.name.StartsWith("Carretel_furo")) PipaVerse.Jogo.AcabarCarretel(r, it.nivel - 1, bl);
                    }
                    // 18/11/2026 (T5): carretilha (nível 4+) com linha instalada = o carretel_manivela aprovado (submalha 1 = linha); o carretel antigo foi apagado
                    // 26/11/2026 (t06): o carretel novo (o do vídeo de referência) é o carretel do jogo — no lugar da carretilha antiga,
                    // com a linha instalada na cor do nível dela; sem o modelo, a carretilha antiga como antes
                    // (break: o Carretel(g, it) abaixo só servia ao carretel_manivela — madeira no acabamento + linha tingida; a escala
                    // de todo item é refeita no fim do Criar, então nada falta ao carretel novo)
                    if (g == null && it.eqTipo == "carretel" && it.linhaNivel > 0) { g = RolinhosLinha.CriarCarretelNovo(it.linhaNivel); if (g != null) break; }
                    var pm = g == null ? Resources.Load<GameObject>("CarretelManivela/carretel_manivela") : null;
                    if (pm != null) { g = Instantiate(pm); Carretel(g, it); }
                    break;
                case "rabiola":
                    g = RabiolaExposta(it.id == "rabiola_colorida" || it.nivel > 1);
                    break;
                case "bone":
                case "bag":
                    if (jogo != null)
                        foreach (var a in jogo.acessorios)
                            if (a != null && a.id == it.id && a.prefab != null) { g = Instantiate(a.prefab); break; }
                    break;
                case "peca":
                    g = CriarPecaAvatar(it.id);
                    break;
                case "roupa":
                    if (jogo != null)
                        foreach (var r in jogo.roupasGenies)
                            if (r != null && r.id == it.id && r.vitrine != null) { g = Instantiate(r.vitrine); break; }
                    break;
                case "visual":
                    g = CriarPersonagem(it);
                    break;
                case "bike":
                    g = CriarBike(it);
                    break;
                case "skate":
                    g = CriarSkate(it);
                    break;
                case "missao":   // 10/12/2026: o Emblema Da Roda da Vila (prêmio da M06), montado no EmblemaRodaVila
                    if (it.id == PipaVerse.Historia.RodaVila.EMBLEMA) g = PipaVerse.EmblemaRodaVila.Criar();
                    break;
            }
            if (g == null) return null;
            if (!string.IsNullOrEmpty(it.corCarretel)) CoresCarretel.Pintar(g, it.corCarretel);   // 29/11/2026 (item 13): cartão de cor do carretel
            SoAPeca(g, it);
            if (it.tipo == "componente" && it.oferta != "bau") AcabarPipa(g, it.nivel);
            if (it.tipo == "componente") MarcarClose(g, Parte(it));
            var vista = Vista(it);
            if (vista.HasValue) g.transform.rotation = vista.Value * g.transform.rotation;
            if (it.tipo == "skate") OrientarSkate(g, Parte(it));
            if (it.tipo == "bike" && Parte(it) == "rodas")
            {
                // as rodas de frente para a câmera (a face no plano XY), um pouco de 3/4
                var rr = g.GetComponentsInChildren<Renderer>(true);
                if (rr.Length > 0)
                {
                    var bb = rr[0].bounds; foreach (var r in rr) bb.Encapsulate(r.bounds);
                    if (bb.size.z > bb.size.x) g.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * g.transform.rotation;
                    g.transform.rotation = Quaternion.Euler(0f, 25f, 0f) * g.transform.rotation;
                }
            }
            // os modelos vêm em escalas muito diferentes (cm, m): todo item fica com ~1 m no maior lado
            if (it.tipo != "visual")
            {
                var rs0 = g.GetComponentsInChildren<Renderer>(true);
                if (rs0.Length > 0)
                {
                    var b0 = rs0[0].bounds;
                    foreach (var r in rs0) b0.Encapsulate(r.bounds);
                    float maior = Mathf.Max(b0.size.x, Mathf.Max(b0.size.y, b0.size.z));
                    if (maior > 1e-4f) g.transform.localScale *= 1f / maior;
                }
            }
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Camada;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        // ------------------------------------------------------------ itens da Reelo Pipas (19/10/2026)
        /// <summary>Peça da pipa no nível: 1 = de fábrica, 2 = grafite, 3 = cromado, 4 = dourado (a paleta das peças de bike/skate).</summary>
        static void AcabarPipa(GameObject g, int nivel)
        {
            if (nivel <= 1) return;
            var bloco = new MaterialPropertyBlock();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                for (int i = 0; i < r.sharedMaterials.Length; i++) PipaVerse.Jogo.Acabar(r, i, nivel - 1, bloco, null, r.name.StartsWith("Vela") ? 0.55f : 1f);
        }

        const string FOCO = "foco_vitrine";

        /// <summary>
        /// Close da peça fina (varetas de 1 cm e linhas de 2 mm somem numa pipa de 1,3 m): armação = o cruzamento das varetas
        /// com a amarração em X; cabresto = o nó onde as pernas do cabresto se encontram, na frente da pipa.
        /// </summary>
        static void MarcarClose(GameObject g, string parte)
        {
            if (parte != "armacao" && parte != "cabresto") return;
            Renderer varetas = null, linha = null;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { if (r.name.StartsWith("Varetas")) varetas = r; else if (r.name.StartsWith("Linha")) linha = r; }
            if (varetas == null) return;
            var bv = varetas.bounds;
            Vector3 ponto; float raio;
            if (parte == "armacao")
            {
                // o cruzamento: no eixo vertical da pipa, na altura da vareta horizontal (a mais larga faixa de vértices)
                ponto = new Vector3(bv.center.x, bv.max.y - bv.size.y * 0.31f, bv.center.z);
                raio = bv.size.x * 0.2f;
            }
            else
            {
                if (linha == null) return;
                var bl = linha.bounds;   // o cabresto sai para a frente (eixo de menor medida da pipa): o nó é a ponta mais afastada
                float zn = Mathf.Abs(bl.max.z - bv.center.z) > Mathf.Abs(bl.min.z - bv.center.z) ? bl.max.z : bl.min.z;
                ponto = new Vector3(bl.center.x, bl.center.y, (zn + bv.center.z) * 0.5f);   // entre a pipa e o nó: as duas pernas e o nó
                raio = Mathf.Max(bl.size.z, 0.05f) * 0.55f;
            }
            var m = new GameObject(FOCO).transform;
            m.SetParent(g.transform, true); m.position = ponto;
            var ps = g.transform.lossyScale; m.localScale = Vector3.one * raio / Mathf.Max(1e-5f, ps.x);
        }

        /// <summary>Carretel: submalha 0 = madeira, 1 = linha. "Carretel" sai vazio; "Linha" sai enrolada, na cor do nível.</summary>
        static void Carretel(GameObject g, Catalogo.Item it)
        {
            var mr = g.GetComponentInChildren<MeshRenderer>(true); var mf = mr != null ? mr.GetComponent<MeshFilter>() : null;
            if (mr == null || mf == null || mf.sharedMesh == null || mf.sharedMesh.subMeshCount < 2) return;
            // o carretel vazio vem do modelo próprio (CriarCarretelVazio); 21/10 (T19): o carretel com linha instalada tem a madeira no
            // acabamento do nível dele e a linha na cor do nível da linha
            int nivelLinha = it.nivel;
            if (it.eqTipo == "carretel")
            {
                if (it.linhaNivel <= 0) return;
                PipaVerse.Jogo.AcabarCarretel(mr, it.nivel - 1, new MaterialPropertyBlock(), 0);
                nivelLinha = it.linhaNivel;
            }
            if (nivelLinha <= 1) return;
            var a = PipaVerse.Jogo.Acabamentos[Mathf.Clamp(nivelLinha - 1, 0, PipaVerse.Jogo.Acabamentos.Length - 1)];
            var bloco = new MaterialPropertyBlock();
            mr.GetPropertyBlock(bloco, 1);
            bloco.SetColor("baseColorFactor", a.cor); bloco.SetColor("_BaseColor", a.cor);
            mr.SetPropertyBlock(bloco, 1);
        }

        /// <summary>Remendos de fita (reforço) nas 4 pontas e no cruzamento das varetas, na frente do papel.</summary>
        static void Reforcos(GameObject g, Color cor)
        {
            var velas = new List<Renderer>();
            Renderer varetas = null;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.parent == null || r.transform.parent.name != "LOD0") continue;
                if (r.name.StartsWith("Vela")) velas.Add(r); else if (r.name.StartsWith("Varetas")) varetas = r;
            }
            if (varetas == null || velas.Count == 0) return;
            var b = varetas.bounds;
            float topoVela = float.MaxValue; foreach (var v in velas) topoVela = Mathf.Min(topoVela, v.bounds.size.y);   // a parte de cima da vela
            float yCruz = b.max.y - topoVela;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", Color.Lerp(cor, new Color(0.92f, 0.86f, 0.62f), 0.5f)); mat.SetFloat("_Smoothness", 0.55f);   // fita crepe/adesiva
            float lado = b.size.x * 0.085f, z = b.min.z - 0.003f;
            foreach (var p in new[] { new Vector3(b.center.x, b.max.y - lado * 0.4f, z), new Vector3(b.center.x, b.min.y + lado * 0.4f, z),
                                      new Vector3(b.min.x + lado * 0.4f, yCruz, z), new Vector3(b.max.x - lado * 0.4f, yCruz, z), new Vector3(b.center.x, yCruz, z) })
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(f.GetComponent<Collider>());
                f.name = "Reforco";
                f.transform.SetParent(g.transform, true);
                f.transform.position = p; f.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                f.transform.localScale = Vector3.one; f.transform.localScale = new Vector3(lado, lado, 1f) * (1f / Mathf.Max(1e-4f, g.transform.lossyScale.x));
                f.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        /// <summary>
        /// Baú da loja (aprovado pelo Eduardo em 19/10/2026: cenarios/Lojas/Bau_Loja_APROVADO_2026-10-19.blend → Resources/Lojas/Bau_Loja):
        /// a frente (fechadura) vem para a câmera, de 3/4.
        /// </summary>
        static GameObject CriarCarretelVazio()
        {
            var p = Resources.Load<GameObject>("Lojas/Carretel_Vazio");
            return p != null ? Instantiate(p) : null;
        }

        static GameObject CriarBau()
        {
            var p = Resources.Load<GameObject>("Lojas/Bau_Loja");
            if (p == null) return null;
            var g = Instantiate(p);
            g.transform.rotation = Quaternion.Euler(0f, 155f, 0f);
            return g;
        }

        // ------------------------------------------------------------ só a peça do cartão (19/10/2026)
        /// <summary>
        /// Que parte do modelo o cartão mostra: as peças da pipa (armação, vela, cabresto), da bike (rodas, coroa, guidão, selim,
        /// manoplas, pedais, pegs) e do skate (shape, rolamentos, rodas, trucks, lixa). Null = o modelo inteiro.
        /// </summary>
        static string Parte(Catalogo.Item it)
        {
            if (it.tipo == "componente") return it.eqTipo == "armacao" || it.eqTipo == "vela" || it.eqTipo == "cabresto" ? it.eqTipo : null;
            if (it.tipo == "bike")
                switch (it.oferta)
                {
                    case "peca": return it.uid;
                    case "cor_pneu": return "rodas";
                    case "cor_guidao": return "guidao";
                    case "cor_selim": return "selim";
                    case "cor_manoplas": return "manoplas";
                }
            if (it.tipo == "skate")
                switch (it.oferta)
                {
                    case "sk_peca": return it.uid;
                    case "sk_rodas": return "rodas";
                    case "sk_trucks": return "trucks";
                    case "sk_lixa": return "lixa";
                    case "sk_estampa": return "estampa";
                }
            return null;
        }

        /// <summary>Nomes dos renderers de cada peça (prefixos; bike: modelo BMX; pipa: PipaRealista; skate: SkateBoard_V1).</summary>
        static readonly Dictionary<string, string[]> PartesBike = new Dictionary<string, string[]>
        {
            { "rodas", new[] { "Front Wheel", "Back Wheel", "Hear hub" } },
            { "coroa", new[] { "Dental wheel", "Crankset", "Chain", "Pedal" } },
            { "guidao", new[] { "Bars", "Stem", "Grip" } },
            { "selim", new[] { "Seat", "Iron Bar" } },
            { "manoplas", new[] { "Grip", "Bars" } },
            { "pedais", new[] { "Pedal", "Crankset" } },
            { "pegs", new[] { "Peg", "Back Wheel", "Front Wheel" } },
        };
        static readonly Dictionary<string, string[]> PartesPipa = new Dictionary<string, string[]>
        {
            { "armacao", new[] { "Varetas", "Linha" } },      // varetas + a linha que fecha a armação (de 3/4, com o arco da vareta)
            { "vela", new[] { "Vela" } },
            { "cabresto", new[] { "Linha", "Varetas" } },     // de lado: o triângulo do cabresto saindo da pipa
        };
        static readonly Dictionary<string, string[]> PartesSkate = new Dictionary<string, string[]>
        {
            { "rodas", new[] { "Wheels4", "Wheels2" } },        // o par da frente (as quatro juntas ficam minúsculas no quadro)
            { "trucks", new[] { "Wheels4", "Wheels2", "Skating_Board" } },   // o truck da frente com as rodas dele (SoTrucks)
            { "rolamentos", new[] { "Wheels4", "Wheels2" } },
        };

        /// <summary>
        /// 21/10/2026 (T19, Eduardo: "as armações ainda estão mostrando a pipa inteira"): a pipa nas mãos do avatar na loja vira só a
        /// armação — varetas e a linha que fecha a armação (sem seda e sem as pernas do cabresto, que saem para a frente), no acabamento do nível.
        /// </summary>
        public static void SoArmacao(GameObject g, Catalogo.Item it)
        {
            SoAPeca(g, it);
            AcabarPipa(g, it.nivel);
            Renderer varetas = null;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Varetas")) varetas = r;
            var mv = varetas != null ? varetas.GetComponent<MeshFilter>()?.sharedMesh : null;
            if (mv == null) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Linha")) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                // no referencial da malha (o mesmo das varetas): o cabresto é o que passa da frente das varetas
                var paraLinha = r.transform.worldToLocalMatrix * varetas.transform.localToWorldMatrix;
                float lim = paraLinha.MultiplyPoint3x4(mv.bounds.max).z + 0.004f;
                var m = Object.Instantiate(mf.sharedMesh); var vs = m.vertices;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s); var fica = new List<int>(t.Length);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                        if (vs[t[i]].z <= lim && vs[t[i + 1]].z <= lim && vs[t[i + 2]].z <= lim) { fica.Add(t[i]); fica.Add(t[i + 1]); fica.Add(t[i + 2]); }
                    m.SetTriangles(fica, s);
                }
                m.name = mf.sharedMesh.name + "_armacao";
                mf.sharedMesh = m;
            }
        }

        /// <summary>Apaga do modelo tudo o que não é a peça do cartão (assim o enquadramento e o tamanho seguem só a peça).</summary>
        static void SoAPeca(GameObject g, Catalogo.Item it)
        {
            string parte = Parte(it);
            if (parte == null) return;
            var tabela = it.tipo == "bike" ? PartesBike : it.tipo == "skate" ? PartesSkate : PartesPipa;
            if (!tabela.TryGetValue(parte, out var nomes)) return;
            bool pipa = tabela == PartesPipa;
            if (pipa) foreach (var lod in g.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(lod);   // fica só o LOD0
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                bool fica = !pipa || (r.transform.parent != null && r.transform.parent.name == "LOD0");
                bool nome = false;
                foreach (var n in nomes) if (r.name.StartsWith(n)) { nome = true; break; }
                if (!fica || !nome) Object.DestroyImmediate(r);
            }
            if (it.tipo == "skate" && parte == "trucks") SoTrucks(g);
        }

        /// <summary>
        /// Trucks: o shape fica só com a submalha 2 (trucks) — cópia da malha com as outras submalhas vazias no MESMO renderer
        /// (skinned ou não), então nada sai do lugar — e o close vai no truck da frente, entre as duas rodas que ficaram.
        /// </summary>
        static void SoTrucks(GameObject g)
        {
            Vector3 meio = Vector3.zero; float vao = 0f; var rodas = new List<Vector3>();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Wheels")) { rodas.Add(r.bounds.center); continue; }
                if (!r.name.StartsWith("Skating_Board")) continue;
                Mesh orig = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (orig == null || orig.subMeshCount < 3) continue;
                var m = Instantiate(orig);
                for (int i = 0; i < m.subMeshCount; i++) if (i != 2) m.SetTriangles(new int[0], i);
                if (r is SkinnedMeshRenderer s2) s2.sharedMesh = m; else r.GetComponent<MeshFilter>().sharedMesh = m;
            }
            if (rodas.Count < 2) return;
            foreach (var p in rodas) meio += p; meio /= rodas.Count; vao = Vector3.Distance(rodas[0], rodas[1]);
            var f = new GameObject(FOCO).transform;
            f.SetParent(g.transform, true); f.position = meio;
            f.localScale = Vector3.one * vao * 0.75f / Mathf.Max(1e-5f, g.transform.lossyScale.x);
        }

        /// <summary>
        /// Skate: lixa = a face de cima para a câmera; estampa = a de baixo; trucks = de baixo, de 3/4. O "cima" é a normal média
        /// das faces da lixa (submalha 1 do shape dividido por Jogo.DividirShape), não um ângulo fixo do modelo.
        /// </summary>
        static void OrientarSkate(GameObject g, string parte)
        {
            if (parte != "lixa" && parte != "estampa" && parte != "trucks" && parte != "shape") return;
            Vector3 cima = Vector3.zero;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Skating_Board")) continue;
                var m = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (m == null || m.subMeshCount < 2) continue;
                var t = m.GetTriangles(1);
                Vector3[] vs;
                if (r is SkinnedMeshRenderer sk) { var bake = new Mesh(); sk.BakeMesh(bake); vs = bake.vertices; Object.Destroy(bake); }   // a tábua é girada pelo osso: a pose de verdade
                else vs = m.vertices;
                for (int i = 0; i + 2 < t.Length; i += 3) cima += Vector3.Cross(vs[t[i + 1]] - vs[t[i]], vs[t[i + 2]] - vs[t[i]]);
                cima = r.transform.TransformDirection(cima);
            }
            if (cima.sqrMagnitude < 1e-12f) return;
            var alvo = parte == "lixa" ? new Vector3(0f, 0.5f, -0.87f)      // de cima, inclinada para a câmera
                     : parte == "shape" ? new Vector3(0.25f, -0.45f, 0.86f)   // 3/4 por baixo: a tábua com a arte (o acabamento do nível tinge a arte)
                     : parte == "trucks" ? new Vector3(0.45f, -0.55f, 0.7f) // de baixo, de 3/4
                     : new Vector3(0f, -0.5f, 0.87f);                      // estampa: a face de baixo para a câmera
            g.transform.rotation = Quaternion.FromToRotation(cima.normalized, alvo.normalized) * g.transform.rotation;
        }

        /// <summary>Ângulo que mostra a peça: lixa de cima, trucks e estampa de baixo, rodas de lado, selim e guidão de 3/4.</summary>
        static Quaternion? Vista(Catalogo.Item it)
        {
            // 26/11/2026 (t06): rolinho (eixo em X) de 3/4 e um pouco de cima: aparece o furo do tubo e a linha enrolada
            if (RolinhosLinha.EhRolinho(it)) return Quaternion.Euler(15f, 0f, 0f) * Quaternion.Euler(0f, -35f, 0f);
            // 10/12/2026: o emblema de frente, um pouco de lado (aparece a espessura da lata)
            if (it.id == PipaVerse.Historia.RodaVila.EMBLEMA) return Quaternion.Euler(0f, -18f, 0f);
            if (it.tipo == "componente")
                switch (Parte(it))
                {
                    case "armacao": return Quaternion.Euler(18f, -32f, 0f);   // 3/4: aparece o arco da vareta e a linha
                    case "cabresto": return Quaternion.Euler(8f, -68f, 0f);   // quase de lado: o triângulo do cabresto
                }
            switch (it.tipo == "skate" || it.tipo == "bike" ? Parte(it) : null)
            {
                case "lixa":
                case "trucks":
                case "estampa": return Quaternion.identity;   // virados pela face da lixa (OrientarSkate)
                case "shape": return Quaternion.identity;   // OrientarSkate
                case "rodas":
                case "rolamentos": return it.tipo == "skate" ? Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-20f, 0f, 0f) : Quaternion.identity;   // bike: Criar vira pela face da roda
                case "selim":
                case "guidao":
                case "manoplas": return Quaternion.Euler(0f, 145f, 0f);
                case "coroa":
                case "pedais":
                case "pegs": return Quaternion.Euler(0f, 165f, 0f);
            }
            return null;
        }

        /// <summary>Bicicletaria: cópia da bike do jogador com as cores do cartão (prévia grátis; eqTipo = "quadro|pneu").</summary>
        static GameObject CriarBike(Catalogo.Item it)
        {
            var orig = GameObject.Find(PipaVerse.Jogo.NOME_BIKE_JOGADOR) ?? GameObject.Find("BMX_Azul_inicio");
            if (orig == null) return null;
            var g = Instantiate(orig);
            g.SetActive(false);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(b);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            g.SetActive(true);
            PipaVerse.Jogo.AplicarVisualBike(g, it.eqTipo ?? "");
            return g;
        }

        /// <summary>Loja de skate: cópia do skate do jogador com a estampa/cores do cartão (eqTipo = "estampa|rodas|trucks|lixa").</summary>
        static GameObject CriarSkate(Catalogo.Item it)
        {
            var orig = GameObject.Find(PipaVerse.Jogo.NOME_SKATE_JOGADOR) ?? GameObject.Find("Skate_BMX_Azul_inicio");
            if (orig == null) return null;
            var g = Instantiate(orig);
            g.SetActive(false);
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(b);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 35f, 0f));
            g.SetActive(true);
            PipaVerse.Jogo.AplicarVisualSkate(g, it.eqTipo ?? "");
            return g;
        }

        GameObject CriarPersonagem(Catalogo.Item it)
        {
            if (jogo == null || jogo.jogaveis == null) return null;
            if (!int.TryParse(it.id.Substring("visual_".Length), out int i) || i < 0 || i >= jogo.jogaveis.Length) return null;
            var m = jogo.jogaveis[i];
            if (m == null || m.prefab == null) return null;
            var raiz = new GameObject("vitrine_personagem");
            var inst = Instantiate(m.prefab, raiz.transform);
            inst.transform.localPosition = Vector3.zero;
            // vira para a câmera (o personagem olha para +Z; a câmera está em −Z)
            raiz.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var p = raiz.AddComponent<PipaVerse.Personagem>();
            bool temPeso = System.Array.Exists(m.clipes, c => c != null && c.name == "idle_peso");
            p.Reconfigurar(m.clipes, m.meta, temPeso ? "idle_peso" : "idle");
            return raiz;
        }

        static GameObject RabiolaExposta(bool colorida)
        {
            var g = new GameObject("vitrine_rabiola");
            // 26/11/2026 (T05, Eduardo: "nas lojas [...] o que vai variar nas rabiolas das lojas são as cores"): a rabiola de FITAS parada
            // (Rabiola_Fitas_Inteira) nas cores do item (nível 1 branco/vermelho, nível 2+ amarelo/azul, as mesmas da rabiola no jogo)
            var rf = PipaVerse.RabiolaFitas.Criar(g.transform, Color.white, 3.5f);
            if (rf != null)
            {
                rf.Parada();
                rf.Cores(colorida ? new Color(1f, 0.82f, 0.25f) : new Color(0.96f, 0.95f, 0.92f), colorida ? new Color(0.2f, 0.55f, 0.95f) : new Color(0.9f, 0.22f, 0.27f));
                return g;
            }
            Debug.LogError("[Rabiola] vitrine sem o modelo de fitas (Rabiola_Fitas sem Read/Write?)");   // 03/12/2026: laços antigos apagados
            return g;
        }

        /// <summary>Centraliza o objeto no palco e afasta a câmera para caber (rosto e tronco para personagem).</summary>
        static void Enquadrar(GameObject g, Camera cam, Vector3 palco, bool personagem)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            Vector3 foco;
            float raio;
            var marca = g.transform.Find(FOCO);
            if (marca != null)
            {
                // close marcado pela peça (armação, cabresto): foco no ponto e raio na escala do marcador
                foco = marca.position; raio = marca.lossyScale.x;
                g.transform.position += palco - foco;
                float dd = raio / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                cam.transform.position = palco + new Vector3(0f, raio * 0.15f, -dd);
                cam.transform.LookAt(palco);
                return;
            }
            if (personagem)
            {
                // cabeça e ombros: o terço de cima
                foco = new Vector3(b.center.x, b.max.y - b.size.y * 0.2f, b.center.z);
                raio = b.size.y * 0.24f;
            }
            else
            {
                foco = b.center;
                raio = b.extents.magnitude;
            }
            g.transform.position += palco - foco;
            float dist = raio / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            cam.transform.position = palco + new Vector3(0f, raio * 0.25f, -dist);
            cam.transform.LookAt(palco);
        }
    }
}
