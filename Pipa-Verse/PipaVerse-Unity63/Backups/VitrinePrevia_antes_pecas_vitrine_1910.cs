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
            balancar = it.tipo == "pipa" || it.tipo == "skin";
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
            if (icones.TryGetValue(it.id, out var t)) return t;
            filaIcones.Enqueue((it, pronto));
            if (!gerando) StartCoroutine(GerarIcones());
            return null;
        }

        IEnumerator GerarIcones()
        {
            gerando = true;
            while (filaIcones.Count > 0)
            {
                var (it, pronto) = filaIcones.Dequeue();
                if (icones.TryGetValue(it.id, out var pr)) { pronto?.Invoke(pr); continue; }
                var obj = Criar(it);
                if (obj == null) continue;
                var rt = new RenderTexture(160, 160, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8, name = "icone_" + it.id };
                rt.Create();
                obj.transform.position = PalcoIcone;
                obj.transform.rotation = Quaternion.Euler(0f, it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" ? 0f : 200f, 0f) * obj.transform.rotation;
                Enquadrar(obj, camIcone, PalcoIcone, it.tipo == "visual");
                camIcone.targetTexture = rt;
                camIcone.enabled = true;
                yield return null;              // a câmera desenha neste quadro
                yield return new WaitForEndOfFrame();
                camIcone.enabled = false;
                camIcone.targetTexture = null;
                Destroy(obj);
                icones[it.id] = rt;
                pronto?.Invoke(rt);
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
                    g = Pipa.ConstruirMalha(it.cor);
                    break;
                case "linha":
                    if (jogo != null && jogo.prefabCarretel != null) g = Instantiate(jogo.prefabCarretel);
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
