#if GENIES_SDK
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PipaVerse.Avatares;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Grupo de avatares de motorista (08/10/2026): <see cref="Tamanho"/> avatares Genies carregados um por vez no começo; a cada
    /// 0,5 s os carros com motorista mais perto da câmera (até <see cref="Raio"/> m) ficam com um avatar e quem passou de
    /// <see cref="RaioSolta"/> m devolve. Avatar livre fica escondido, longe de tudo (o LodPersonagens não o acende).
    /// 05/11/2026 (agente K, ativação travada): separado do MotoristaVeiculo.cs (lei: um MonoBehaviour por arquivo; o componente
    /// só nasce por código, em <see cref="Registrar"/>, nenhuma cena o referencia). O 1º CarregarAvatar lia os catálogos do
    /// avatar próprio (AvatarProprio/Catalogo e Baixo/Catalogo, ~355 texturas) com Resources.Load síncrono DENTRO do quadro da
    /// ativação da cidade (editor 5,3 s; build ~0,4 s). Agora o Start cede o quadro e lê os dois catálogos com
    /// Resources.LoadAsync (segundo plano); a tela de carregamento (JogoDemo.Carregamento) espera <see cref="Preparando"/>.
    /// Mesmos 24 avatares, mesma ordem das fichas.
    /// </summary>
    /// <example><code>PoolMotoristas.Registrar(this); // no MotoristaVeiculo; cria o grupo na 1ª chamada</code></example>
    public class PoolMotoristas : MonoBehaviour
    {
        public static int Tamanho = 24;
        public const float Raio = 110f, RaioSolta = 140f;
        static PoolMotoristas inst;
        static readonly List<MotoristaVeiculo> carros = new List<MotoristaVeiculo>();
        readonly Stack<AvatarJogador> livres = new Stack<AvatarJogador>();
        int carregados; float proxima;
        bool preparando = true; float tPreparo;

        /// <summary>Lendo os catálogos do avatar em segundo plano (a tela de carregamento espera; guarda de 30 s).</summary>
        public static bool Preparando => inst != null && inst.preparando && Time.realtimeSinceStartup - inst.tPreparo < 30f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { inst = null; carros.Clear(); }

        public static void Registrar(MotoristaVeiculo m)
        {
            if (inst == null) inst = new GameObject("PoolMotoristas").AddComponent<PoolMotoristas>();
            if (!carros.Contains(m)) carros.Add(m);
        }
        public static void Tirar(MotoristaVeiculo m) => carros.Remove(m);
        public static void Devolver(AvatarJogador av) { if (inst != null && av != null) inst.Guardar(av); }

        void Awake() { transform.position = new Vector3(0f, -1000f, 0f); tPreparo = Time.realtimeSinceStartup; }

        void OnDestroy() { if (inst == this) inst = null; }

        async void Start()
        {
            // fora do quadro da ativação: os catálogos vêm em segundo plano (mesmos caminhos de CatalogoAvatar.Instancia/Baixo;
            // com o objeto já na memória, o Resources.Load de lá é instantâneo)
            await UniTask.Yield();
            if (this == null) return;
            var rqA = Resources.LoadAsync<AvatarProprio.CatalogoAvatar>("AvatarProprio/Catalogo");
            var rqB = Resources.LoadAsync<AvatarProprio.CatalogoAvatar>("AvatarProprio/Baixo/Catalogo");
            while ((!rqA.isDone || !rqB.isDone) && this != null) await UniTask.Yield();
            if (this == null) return;
            _ = AvatarProprio.CatalogoAvatar.Instancia; _ = AvatarProprio.CatalogoAvatar.Baixo;
            preparando = false;
            Debug.Log($"[Motorista] catálogos lidos em segundo plano em {Time.realtimeSinceStartup - tPreparo:F1}s");
            for (int i = 0; i < Tamanho && this != null; i++)
            {
                var av = await MotoristaVeiculo.CarregarAvatar(transform, gameObject.layer);
                if (this == null) return;
                if (av != null) { Guardar(av); carregados++; }
            }
            Debug.Log($"[Motorista] grupo pronto: {carregados} avatares para {carros.Count} carros");
        }

        void Guardar(AvatarJogador av)
        {
            if (av == null || av.Raiz == null) return;
            foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var pose = av.Raiz.GetComponent<PoseCalculadaGenies>(); if (pose != null) pose.Configurar(null, av.Raiz);
            av.transform.SetParent(transform, false); av.Raiz.SetParent(transform, false); av.Raiz.localPosition = Vector3.zero;
            livres.Push(av);
        }

        readonly List<(float d, MotoristaVeiculo m)> ordem = new List<(float, MotoristaVeiculo)>();

        void Update()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 0.5f;
            var cam = Camera.main; if (cam == null) return;
            var olho = cam.transform.position;
            ordem.Clear();
            foreach (var c in carros)
            {
                if (c == null) continue;
                float d = (c.transform.position - olho).magnitude;
                if (c.TemAvatar && d > RaioSolta) { Guardar(c.Soltar()); continue; }
                if (!c.TemAvatar && d < Raio) ordem.Add((d, c));
            }
            if (ordem.Count == 0) return;
            ordem.Sort((a, b) => a.d.CompareTo(b.d));
            foreach (var (d, c) in ordem)
            {
                if (livres.Count == 0)
                {
                    // grupo cheio: tira do carro com motorista mais longe, se este estiver bem mais perto
                    MotoristaVeiculo pior = null; float dp = 0f;
                    foreach (var o in carros) if (o != null && o.TemAvatar) { float x = (o.transform.position - olho).magnitude; if (x > dp) { dp = x; pior = o; } }
                    if (pior == null || dp < d + 15f) break;
                    Guardar(pior.Soltar());
                }
                c.Receber(livres.Pop());
            }
        }
    }
}
#endif
