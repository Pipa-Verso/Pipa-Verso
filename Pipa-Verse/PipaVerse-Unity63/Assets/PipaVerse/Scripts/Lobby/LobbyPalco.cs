using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): o palco 3D do lobby, na cena Abertura (sem a cidade — LEI 04/11, menu leve). O avatar DA
    /// CONTA no centro (X 836, pés no piso), parado com a animação parada aprovada do jogador (idle_peso, a mesma da cidade — nenhuma
    /// pose nova), sem sombra; os amigos do grupo nas laterais (1–2 amigos: centros X 558/1112, altura 394, pés em Y 557; 3 amigos:
    /// X 493/637/1136, altura 338), um pouco atrás do avatar local. A câmera do palco desenha também o canvas do fundo (rua, sombra
    /// de contato), por trás dos avatares; os painéis ficam no canvas por cima. Sem RenderTexture: desenha direto na tela.
    /// O Digo nunca entra aqui: sem ficha, o palco fica vazio e o lobby mostra a silhueta de espera.
    /// </summary>
    public class LobbyPalco : MonoBehaviour
    {
        public const float REF_W = 1672f, REF_H = 941f;
        /// <summary>Pés do avatar local (Y no quadro) e altura dele na tela (unidades do quadro).</summary>
        public const float PE_LOCAL = 588f, ALTURA_LOCAL = 540f;
        /// <summary>Profundidade dos amigos atrás do avatar local (m): o local fica na frente (ordem das camadas do guia).</summary>
        const float FUNDO_AMIGOS = 0.6f;
        const float FOV = 20f;

        public Camera Camera { get; private set; }
        public AvatarJogador Principal { get; private set; }
        /// <summary>Alvo da prévia do espelho (o Personagem do avatar local: forward = para onde ele olha).</summary>
        public Transform AlvoPrincipal { get; private set; }
        public bool PrincipalPronto => Principal != null && Principal.Pronto;

        Personagem persPrincipal;
        float k = 300f;            // unidades do quadro por metro, no plano do avatar local
        float alturaPrincipal = 1.75f;
        Light[] luzes;
        readonly Color ambiente = new Color(0.5f, 0.49f, 0.47f);
        SphericalHarmonicsL2 ambienteAntes;
        bool ambienteTrocado;

        class Amigo { public string id, ficha; public GameObject go; public AvatarJogador av; public Personagem pers; public float altura; public bool pronto; }
        readonly List<Amigo> amigos = new List<Amigo>();

        static readonly (string nome, Color cor, float intens, Vector2 ang)[] Estudio =
        {
            ("principal", new Color(1f, 0.95f, 0.88f), 1.15f, new Vector2(30f, 35f)),
            ("preenchimento", new Color(0.86f, 0.9f, 1f), 0.5f, new Vector2(8f, -45f)),
            ("contraluz", new Color(0.8f, 0.88f, 1f), 0.75f, new Vector2(25f, 165f)),
        };

        public void Configurar()
        {
            var cgo = new GameObject("CameraPalcoLobby");
            cgo.transform.SetParent(transform, false);
            Camera = cgo.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = new Color(0.03f, 0.06f, 0.13f, 1f);
            Camera.cullingMask = (1 << Tri.CamadaJogador) | (1 << 5);
            Camera.fieldOfView = FOV; Camera.nearClipPlane = 0.3f; Camera.farClipPlane = 60f;
            Camera.depth = 5f;   // por cima da câmera do menu (que só limpa a tela)
            Camera.allowHDR = false;
            var dc = cgo.AddComponent<UniversalAdditionalCameraData>();
            dc.renderPostProcessing = false; dc.renderShadows = false; dc.requiresDepthTexture = false; dc.requiresColorTexture = false;
            dc.SetRenderer(1);   // o mesmo renderer da prévia do espelho (sem a oclusão em tela da cidade)
            luzes = new Light[Estudio.Length];
            for (int i = 0; i < Estudio.Length; i++)
            {
                var d = Estudio[i];
                var lg = new GameObject("LuzPalco_" + d.nome);
                lg.transform.SetParent(cgo.transform, false);
                lg.transform.localRotation = Quaternion.Euler(d.ang.x, d.ang.y, 0f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Directional; l.color = d.cor; l.intensity = d.intens; l.shadows = LightShadows.None;
                l.cullingMask = 1 << Tri.CamadaJogador;
                luzes[i] = l;
            }
            RenderPipelineManager.beginCameraRendering += Antes;
            RenderPipelineManager.endCameraRendering += Depois;

            var pgo = new GameObject("PalcoJogador");
            pgo.transform.SetParent(transform, false);
            pgo.layer = Tri.CamadaJogador;
            persPrincipal = pgo.AddComponent<Personagem>();
            persPrincipal.aguardarHumanoide = true;
            persPrincipal.enabled = false;
            AlvoPrincipal = pgo.transform;
            Principal = pgo.AddComponent<AvatarJogador>();
            Principal.Configurar(Tri.CamadaJogador);
            Principal.AoCarregar += ok => { if (ok || Principal.Raiz != null) Vincular(Principal, persPrincipal); };
            Posicionar();
        }

        /// <summary>Liga o esqueleto montado ao Personagem do palco (a mesma ligação dos moradores: clipes do jogador).</summary>
        static void Vincular(AvatarJogador av, Personagem p)
        {
            if (av == null || av.Raiz == null || av.Pronto) return;
            av.UsarRigProprioNpc(p, 0f);
            if (av.Raiz != null)
                foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;   // personagem sem sombra (LEI)
        }

        /// <summary>Monta o avatar da conta (ficha do servidor). false = falhou (o lobby mantém a silhueta e oferece nova tentativa).</summary>
        public async UniTask<bool> CarregarPrincipal(string ficha)
        {
            if (string.IsNullOrEmpty(ficha)) return false;
            bool ok = await Principal.Carregar(ficha);
            if (this == null) return false;
            Vincular(Principal, persPrincipal);
            if (Principal.Raiz == null) return false;
            alturaPrincipal = Altura(Principal.Raiz, AlvoPrincipal.position.y, 1.75f);
            Posicionar();
            return Principal.Pronto;
        }

        /// <summary>Remontou pelo espelho (Carregar de outra ficha): religa e mede de novo.</summary>
        public void Religar()
        {
            Vincular(Principal, persPrincipal);
            if (Principal.Raiz != null) { alturaPrincipal = Altura(Principal.Raiz, AlvoPrincipal.position.y, alturaPrincipal); Posicionar(); }
        }

        static float Altura(Transform raiz, float piso, float padrao)
        {
            float topo = float.MinValue;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>())
                if (r.enabled) topo = Mathf.Max(topo, r.bounds.max.y);
            return topo > piso + 0.6f ? Mathf.Clamp(topo - piso, 0.9f, 2.3f) : padrao;
        }

        // ------------------------------------------------------------ amigos do grupo

        /// <summary>Os amigos que estão no grupo (sem o jogador), na ordem do grupo. Monta só quem mudou; tira quem saiu.</summary>
        public void DefinirAmigos(List<(string id, string ficha)> lista)
        {
            for (int i = amigos.Count - 1; i >= 0; i--)
            {
                var a = amigos[i];
                int j = lista.FindIndex(x => x.id == a.id);
                if (j < 0 || lista[j].ficha != a.ficha) { Destroy(a.go); amigos.RemoveAt(i); }
            }
            var nova = new List<Amigo>();
            foreach (var (id, ficha) in lista)
            {
                var a = amigos.Find(x => x.id == id);
                if (a == null)
                {
                    a = new Amigo { id = id, ficha = ficha, altura = 1.7f };
                    a.go = new GameObject("PalcoAmigo_" + id);
                    a.go.transform.SetParent(transform, false);
                    a.go.layer = Tri.CamadaJogador;
                    a.pers = a.go.AddComponent<Personagem>(); a.pers.aguardarHumanoide = true; a.pers.enabled = false;
                    a.av = a.go.AddComponent<AvatarJogador>(); a.av.Configurar(Tri.CamadaJogador);
                    CarregarAmigo(a).Forget();
                }
                nova.Add(a);
            }
            amigos.Clear(); amigos.AddRange(nova);
            Posicionar();
        }

        async UniTaskVoid CarregarAmigo(Amigo a)
        {
            if (string.IsNullOrEmpty(a.ficha)) return;   // sem avatar na conta: nada no palco (nunca o Digo)
            await a.av.Carregar(a.ficha);
            if (this == null || a.go == null) return;
            Vincular(a.av, a.pers);
            if (a.av.Raiz == null) return;
            a.go.transform.localScale = Vector3.one;
            a.altura = Altura(a.av.Raiz, a.go.transform.position.y, 1.7f);
            a.pronto = true;
            Posicionar();
        }

        /// <summary>O Animator do amigo já montado no palco (para a foto do retrato), ou null.</summary>
        public Animator AnimatorDoAmigo(string id)
        {
            var a = amigos.Find(x => x.id == id);
            return a != null && a.pronto && a.av != null ? a.av.AnimatorVisivel : null;
        }

        public void MostrarAmigos(bool v) { foreach (var a in amigos) if (a.go != null) a.go.SetActive(v); }

        /// <summary>Centros X e altura (quadro) dos amigos para <paramref name="n"/> amigos no grupo.</summary>
        public static float[] CentrosAmigos(int n, out float altura)
        {
            altura = n >= 3 ? 338f : 394f;
            return n >= 3 ? new[] { 493f, 637f, 1136f } : new[] { 558f, 1112f };
        }
        public const float PE_AMIGOS = 557f;

        // ------------------------------------------------------------ enquadramento

        /// <summary>Altura do canvas em unidades de referência (Canvas Scaler "Expand" pela referência 1672 × 941).</summary>
        static float AlturaCanvas => Screen.height / Mathf.Max(0.0001f, Mathf.Min(Screen.width / REF_W, Screen.height / REF_H));

        float Distancia => AlturaCanvas / (2f * k * Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad));

        /// <summary>Ponto do quadro (X/Y, origem no topo esquerdo) no mundo, no plano a <paramref name="atras"/> m atrás do avatar local.</summary>
        Vector3 Mundo(float x, float y, float atras)
        {
            float d = Distancia, f = (d + atras) / d;
            return new Vector3((x - REF_W * 0.5f) / k * f, (REF_H * 0.5f - y) / k * f, atras);
        }

        int telaW, telaH;
        void Posicionar()
        {
            telaW = Screen.width; telaH = Screen.height;
            k = Mathf.Clamp(ALTURA_LOCAL / Mathf.Max(0.5f, alturaPrincipal), 200f, 420f);
            if (Camera != null)
            {
                Camera.transform.localPosition = new Vector3(0f, 0f, -Distancia);
                Camera.transform.localRotation = Quaternion.identity;
            }
            if (AlvoPrincipal != null)
            {
                AlvoPrincipal.localPosition = Mundo(REF_W * 0.5f, PE_LOCAL, 0f);
                AlvoPrincipal.localRotation = Quaternion.Euler(0f, 180f, 0f);   // de frente para a câmera
            }
            var xs = CentrosAmigos(amigos.Count, out float alt);
            for (int i = 0; i < amigos.Count; i++)
            {
                var a = amigos[i]; if (a.go == null) continue;
                float x = i < xs.Length ? xs[i] : xs[xs.Length - 1];
                a.go.transform.localPosition = Mundo(x, PE_AMIGOS, FUNDO_AMIGOS);
                // virados um pouco para o centro, como no protótipo
                a.go.transform.localRotation = Quaternion.Euler(0f, 180f + (x < REF_W * 0.5f ? -14f : 14f), 0f);
                float d = Distancia, alturaMundo = alt / k * (d + FUNDO_AMIGOS) / d;
                a.go.transform.localScale = Vector3.one * (a.pronto ? alturaMundo / Mathf.Max(0.5f, a.altura) : 1f);
            }
        }

        void LateUpdate()
        {
            if (Screen.width != telaW || Screen.height != telaH) Posicionar();
        }

        void Antes(ScriptableRenderContext ctx, Camera c)
        {
            if (c != Camera) return;
            ambienteAntes = RenderSettings.ambientProbe;
            var sh = new SphericalHarmonicsL2(); sh.AddAmbientLight(ambiente);
            RenderSettings.ambientProbe = sh;
            ambienteTrocado = true;
        }

        void Depois(ScriptableRenderContext ctx, Camera c)
        {
            if (c != Camera || !ambienteTrocado) return;
            RenderSettings.ambientProbe = ambienteAntes;
            ambienteTrocado = false;
        }

        /// <summary>Liga/desliga o palco (O espelho tem a prévia própria; ao entrar no mundo tudo sai).</summary>
        public void Ligado(bool v)
        {
            if (Camera != null) Camera.enabled = v;
            if (luzes != null) foreach (var l in luzes) if (l != null) l.enabled = v;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Antes;
            RenderPipelineManager.endCameraRendering -= Depois;
        }
    }
}
