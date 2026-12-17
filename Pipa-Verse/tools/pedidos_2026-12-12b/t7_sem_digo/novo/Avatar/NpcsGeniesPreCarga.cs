#if GENIES_SDK
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PipaVerse.AvatarProprio;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 04/11/2026 (plano de otimização, travadas andando pela cidade): antes de montar o avatar de um NPC (morador, criança, pedestre
    /// da multidão, motorista), as peças da ficha dele (malha, material, texturas: Resources/AvatarProprio/…/Pecas) são carregadas
    /// em segundo plano (<see cref="Resources.LoadAsync{T}(string)"/>). Antes, o <see cref="MontadorAvatar.Montar"/> lia cada peça
    /// nova do disco com <c>Resources.Load</c> no meio do quadro (medido no editor: 0,5–22 s num quadro só em
    /// <c>UniTaskLoopRunnerYieldUpdate › Loading.ReadObject</c>). Com a peça já na memória, o <c>Resources.Load</c> do catálogo só
    /// acha o objeto carregado. As referências ficam guardadas aqui (o <c>Resources.UnloadUnusedAssets</c> não as joga fora: os NPCs
    /// nunca são desmontados).
    /// Também dá a vez: no máximo UMA montagem de avatar de NPC por quadro (<see cref="Vez"/>).
    /// </summary>
    public static class NpcsGeniesPreCarga
    {
        static readonly Dictionary<string, Object> prontas = new Dictionary<string, Object>();
        static readonly Dictionary<string, ResourceRequest> carregando = new Dictionary<string, ResourceRequest>();
        static int quadroDaVez = -1;

        /// <summary>
        /// 04/11/2026 (agente F, memória): ao sair da cidade as referências guardadas são soltas — senão todas as peças (malhas e
        /// texturas dos avatares) ficavam presas na RAM no menu leve, porque o UnloadUnusedAssets não solta o que um estático segura.
        /// Na próxima carga da cidade elas são lidas de novo (em segundo plano, como da 1ª vez).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar() => CargaCidade.AoSair("NpcsGeniesPreCarga", Soltar);

        /// <summary>Solta as peças guardadas (a cidade saiu).</summary>
        public static void Soltar()
        {
            prontas.Clear();
            carregando.Clear();
            quadroDaVez = -1;
        }

        /// <summary>Peças carregadas em segundo plano até agora (diagnóstico).</summary>
        public static int Carregadas => prontas.Count;

        /// <summary>
        /// O catálogo que o <see cref="AvatarJogador.Carregar"/> vai usar para este objeto (mesma regra de lá: baixo para morador e
        /// motorista sentado no carro; os outros na qualidade alta).
        /// </summary>
        public static bool UsaBaixo(GameObject go) =>
            go != null && (go.GetComponent<Morador>() != null || go.GetComponentInParent<Morador>() != null || go.GetComponentInParent<MotoristaVeiculo>() != null);

        /// <summary>Carrega em segundo plano as peças da ficha no catálogo que <paramref name="go"/> vai usar.</summary>
        public static UniTask Garantir(string ficha, GameObject go) => Garantir(ficha, UsaBaixo(go));

        /// <summary>Carrega (sem travar o quadro) todas as peças que a ficha usa no catálogo indicado.</summary>
        public static async UniTask Garantir(string ficha, bool baixo)
        {
            if (string.IsNullOrEmpty(ficha)) return;
            var cat = baixo && CatalogoAvatar.Baixo != null ? CatalogoAvatar.Baixo : CatalogoAvatar.Instancia;
            if (cat == null) return;
            var ids = new List<string>(MontadorAvatar.Ler(ficha).pecas)
            {
                MontadorAvatar.IdMasculino, MontadorAvatar.IdBaseFeminina, AvatarMontado.IdCabeloBuzz,
            };
            var pedidos = new List<ResourceRequest>();
            foreach (var id in ids)
            {
                var e = cat.Entrada(id);
                // peça que não existe na qualidade baixa: o montador procura na alta (mesmo caminho do AvatarMontado.Remontar)
                if (e == null && cat != CatalogoAvatar.Instancia && CatalogoAvatar.Instancia != null) e = CatalogoAvatar.Instancia.Entrada(id);
                if (e == null || string.IsNullOrEmpty(e.caminho) || prontas.ContainsKey(e.caminho)) continue;
                if (!carregando.TryGetValue(e.caminho, out var rq))
                {
                    rq = Resources.LoadAsync<PecaAvatar>(e.caminho);
                    carregando[e.caminho] = rq;
                }
                pedidos.Add(rq);
            }
            foreach (var rq in pedidos)
            {
                while (!rq.isDone) await UniTask.Yield();
            }
            // guarda as referências (e libera a lista de pedidos)
            var feitos = new List<string>();
            foreach (var kv in carregando) if (kv.Value.isDone) { if (kv.Value.asset != null) prontas[kv.Key] = kv.Value.asset; feitos.Add(kv.Key); }
            foreach (var k in feitos) carregando.Remove(k);
        }

        /// <summary>Espera a vez de montar: só uma montagem de avatar de NPC começa por quadro (o montador roda no quadro seguinte).</summary>
        public static async UniTask Vez()
        {
            while (Time.frameCount == quadroDaVez) await UniTask.Yield();
            quadroDaVez = Time.frameCount;
        }
    }
}
#endif
