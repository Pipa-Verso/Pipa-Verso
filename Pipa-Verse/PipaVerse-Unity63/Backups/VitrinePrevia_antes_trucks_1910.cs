using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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

        public void Configurar()
        {
            jogo = FindAnyObjectByType<Jogo>();
            Grande = new RenderTexture(640, 560, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = "vitrine_grande" };
            Grande.Create();
            camGrande = CriarCamera("VitrineCamera", Palco, Grande);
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
                camGrande.enabled = true;
                return;
            }
            atual = Criar(it);
            atualId = it.id;
            if (atual == null) return;
            balancar = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" || Vista(it) != null;   // peça de um ângulo certo balança em vez de girar
            girador.rotation = Quaternion.identity;
            atual.transform.SetParent(girador, true);
            Enquadrar(atual, camGrande, Palco, it.tipo == "visual");
            camGrande.enabled = true;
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
            bool porNivel = (it.tipo == "componente" && it.oferta != "bau") || it.tipo == "linha";
            return $"{it.tipo}|{Parte(it)}|{it.eqTipo}|{(porNivel ? it.nivel : 0)}|{ColorUtility.ToHtmlStringRGBA(it.cor)}|{ColorUtility.ToHtmlStringRGBA(it.CorBaixo)}|{it.material}";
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
                var rt = new RenderTexture(160, 160, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = "icone_" + it.id };
                rt.Create();
                obj.transform.position = PalcoIcone;
                bool deFrente = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" || Vista(it) != null;
                obj.transform.rotation = Quaternion.Euler(0f, deFrente ? 0f : 200f, 0f) * obj.transform.rotation;
                Enquadrar(obj, camIcone, PalcoIcone, it.tipo == "visual");
                camIcone.targetTexture = rt;
                camIcone.Render();              // desenha agora (vários por quadro)
                camIcone.targetTexture = null;
                obj.SetActive(false);
                Destroy(obj);
                icones[chave] = rt;
                pronto?.Invoke(rt);
                if (++feitos % ICONES_POR_QUADRO == 0) yield return null;
            }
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
                    g = Pipa.ConstruirMalha(it.cor, baixo: it.CorBaixo, material: it.material, vitrine: true);   // 18/10: plástico/tecido; plástico opaco no ícone (cor cheia)
                    break;
                case "componente":
                    // 19/10/2026: o baú é o baú (modelo próprio da loja, aprovado no Blender); os reforços, a pipa com os remendos de fita
                    if (it.oferta == "bau") g = CriarBau();
                    else { g = Pipa.ConstruirMalha(it.cor); if (it.eqTipo == "reforcos") Reforcos(g, it.cor); }
                    break;
                case "linha":
                    if (it.eqTipo == "carretel") g = CriarCarretelVazio();   // 19/10/2026: carretel sem linha, com o miolo (aprovado no Blender)
                    if (g == null && jogo != null && jogo.prefabCarretel != null) { g = Instantiate(jogo.prefabCarretel); Carretel(g, it); }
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
            }
            if (g == null) return null;
            SoAPeca(g, it);
            if (it.tipo == "componente" && it.oferta != "bau") AcabarPipa(g, it.nivel);
            if (it.tipo == "componente") MarcarClose(g, Parte(it));
            var vista = Vista(it);
            if (vista.HasValue) g.transform.rotation = vista.Value * g.transform.rotation;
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
            if (it.eqTipo == "carretel") return;   // o carretel vazio vem do modelo próprio (CriarCarretelVazio)
            if (it.nivel <= 1) return;
            var a = PipaVerse.Jogo.Acabamentos[Mathf.Clamp(it.nivel - 1, 0, PipaVerse.Jogo.Acabamentos.Length - 1)];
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
            { "trucks", new[] { "Wheels4", "Wheels2", "Skating_Board" } },   // o truck da frente com as rodas dele (SoSubmalha)
            { "rolamentos", new[] { "Wheels4", "Wheels2" } },
        };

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
            if (it.tipo == "skate" && parte == "trucks") SoSubmalha(g, "Skating_Board", 2);
        }

        /// <summary>
        /// Troca o renderer do shape por uma cópia da malha só com a submalha pedida (2 = trucks): congela a malha (skinned ou
        /// não) no espaço do renderer, apaga os triângulos das outras submalhas e põe num MeshRenderer simples no mesmo lugar.
        /// </summary>
        static void SoSubmalha(GameObject g, string nome, int sub)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith(nome)) continue;
                Mesh m = null;
                if (r is SkinnedMeshRenderer smr) { m = new Mesh(); smr.BakeMesh(m, true); }
                else { var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) m = Instantiate(mf.sharedMesh); }
                if (m == null || m.subMeshCount <= sub) return;
                // só os triângulos da submalha, do lado das rodas que ficaram (o truck da frente); malha compactada,
                // senão os limites continuam os do shape inteiro e o truck sai minúsculo no quadro
                var rodas = new List<Vector3>();
                foreach (var rr in g.GetComponentsInChildren<Renderer>(true)) if (rr.name.StartsWith("Wheels")) rodas.Add(r.transform.InverseTransformPoint(rr.bounds.center));
                var vs = m.vertices; var ns = m.normals; var us = m.uv; var tri = m.GetTriangles(sub);
                Vector3 alvo = Vector3.zero; foreach (var v in rodas) alvo += v; if (rodas.Count > 0) alvo /= rodas.Count;
                var b0 = new Bounds(vs[tri[0]], Vector3.zero); foreach (int t in tri) b0.Encapsulate(vs[t]);
                int eixo = b0.size.x >= b0.size.y && b0.size.x >= b0.size.z ? 0 : b0.size.y >= b0.size.z ? 1 : 2;   // o comprimento do skate
                float meio = b0.center[eixo]; bool lado = rodas.Count == 0 || alvo[eixo] >= meio;
                var mapa = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<int>();
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    float c = (vs[tri[i]][eixo] + vs[tri[i + 1]][eixo] + vs[tri[i + 2]][eixo]) / 3f;
                    if ((c >= meio) != lado) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        int o = tri[i + k];
                        if (!mapa.TryGetValue(o, out int n)) { n = nv.Count; mapa[o] = n; nv.Add(vs[o]); if (ns.Length > o) nn.Add(ns[o]); if (us.Length > o) nu.Add(us[o]); }
                        nt.Add(n);
                    }
                }
                m = new Mesh { name = nome + "_truck" };
                m.SetVertices(nv); if (nn.Count == nv.Count) m.SetNormals(nn); if (nu.Count == nv.Count) m.SetUVs(0, nu);
                m.SetTriangles(nt, 0); m.RecalculateBounds();
                var mats = new[] { r.sharedMaterials[sub] };
                var go = new GameObject(nome + "_so" + sub, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(r.transform.parent, false);
                go.transform.localPosition = r.transform.localPosition; go.transform.localRotation = r.transform.localRotation;
                go.transform.localScale = r.transform.localScale;
                if (r is SkinnedMeshRenderer)
                {
                    // a malha congelada já tem a escala do mundo: o objeto novo fica com escala 1 no mundo
                    go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    var ps = go.transform.parent != null ? go.transform.parent.lossyScale : Vector3.one;
                    go.transform.localScale = new Vector3(1f / Mathf.Max(1e-5f, ps.x), 1f / Mathf.Max(1e-5f, ps.y), 1f / Mathf.Max(1e-5f, ps.z));
                }
                go.GetComponent<MeshFilter>().sharedMesh = m;
                var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = mats;
                var bloco = new MaterialPropertyBlock();
                r.GetPropertyBlock(bloco, sub); mr.SetPropertyBlock(bloco, 0);   // a cor/acabamento do cartão
                Object.DestroyImmediate(r);
                return;
            }
        }

        /// <summary>Ângulo que mostra a peça: lixa de cima, trucks e estampa de baixo, rodas de lado, selim e guidão de 3/4.</summary>
        static Quaternion? Vista(Catalogo.Item it)
        {
            if (it.tipo == "componente")
                switch (Parte(it))
                {
                    case "armacao": return Quaternion.Euler(18f, -32f, 0f);   // 3/4: aparece o arco da vareta e a linha
                    case "cabresto": return Quaternion.Euler(8f, -68f, 0f);   // quase de lado: o triângulo do cabresto
                }
            switch (it.tipo == "skate" || it.tipo == "bike" ? Parte(it) : null)
            {
                case "lixa": return Quaternion.Euler(-62f, 0f, 0f);
                case "trucks": return Quaternion.Euler(0f, 40f, 0f) * Quaternion.Euler(140f, 0f, 0f);   // de baixo, de 3/4: o truck com as rodas
                case "estampa": return Quaternion.Euler(62f, 0f, 0f);
                case "shape": return Quaternion.Euler(-24f, 0f, 0f);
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
            var malha = PipaVerse.Rabiola.MalhaLaco();
            var a = PipaVerse.Rabiola.MaterialLaco(colorida ? new Color(1f, 0.82f, 0.25f) : new Color(0.96f, 0.95f, 0.92f));   // 17/10/2026: tira realista
            var b = PipaVerse.Rabiola.MaterialLaco(colorida ? new Color(0.2f, 0.55f, 0.95f) : new Color(0.9f, 0.22f, 0.27f));
            for (int i = 0; i < 9; i++)
            {
                var l = new GameObject("laco", typeof(MeshFilter), typeof(MeshRenderer));
                l.transform.SetParent(g.transform, false);
                // uma curva suave, como no vento
                l.transform.localPosition = new Vector3(Mathf.Sin(i * 0.55f) * 0.12f, -i * 0.2f, 0f);
                l.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 20f : -20f, Mathf.Sin(i * 0.55f) * 12f);
                l.GetComponent<MeshFilter>().sharedMesh = malha;
                l.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? a : b;
            }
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
