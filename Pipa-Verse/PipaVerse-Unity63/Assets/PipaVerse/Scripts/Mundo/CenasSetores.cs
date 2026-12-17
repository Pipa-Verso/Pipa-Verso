using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Carga e descarga das cenas aditivas de setor (04/11/2026, plano de otimização, etapa 3) por Addressables. Cada carregamento
    /// fica associado ao seu handle; a descarga usa o mesmo handle (o bundle sai da memória quando ninguém mais o usa). No máximo
    /// <see cref="MAX_SIMULTANEAS"/> operações em andamento (o pico da ativação é o que trava). Um pedido de descarga durante a
    /// carga é guardado e feito uma vez, quando a carga termina; falha de carga marca a cena como indisponível (a célula continua
    /// com a versão distante, que é sempre segura). Classe estática, conduzida por <see cref="StreamingSetores"/>.
    /// </summary>
    public static class CenasSetores
    {
        public const int MAX_SIMULTANEAS = 1;
        /// <summary>06/11/2026 (agente QQ, células de 50 m): cargas ao mesmo tempo (as descargas têm a vaga delas, <see cref="MAX_SIMULTANEAS"/>).</summary>
        public const int MAX_CARGAS = 2;
        static int cargasEmAndamento;
        /// <summary>Tempo de carga (s) de uma cena de setor: a última, a média e a maior (relatório do percurso: "quanto leva para entrar").</summary>
        public static float UltimaCargaS, MaiorCargaS; static double somaCargaS;
        /// <summary>Cena da carga mais lenta (relatório).</summary>
        public static string MaiorCena = "";
        public static float MediaCargaS => TotalCargas > 0 ? (float)(somaCargaS / TotalCargas) : 0f;

        enum Fase { Carregando, Carregada, Descarregando, Falhou }
        class Estado { public AsyncOperationHandle<SceneInstance> h; public Fase fase; public bool sairDepois, obsoleta; public float t0, tentarEm; }
        static readonly Dictionary<string, Estado> cenas = new Dictionary<string, Estado>();
        static int emAndamento;
        static readonly HashSet<string> visitadas = new HashSet<string>();

        static readonly Dictionary<Scene, Estado> ativando = new Dictionary<Scene, Estado>();
        internal static bool AtivacaoDescartada(Scene cena) =>
            ativando.TryGetValue(cena, out var e) && e.obsoleta;

        internal static void Desejar(string endereco, bool precisa)
        {
            if (!cenas.TryGetValue(endereco, out var e)) return;
            if (e.fase == Fase.Carregando) e.sairDepois = !precisa;
            if (precisa && e.fase == Fase.Falhou && Time.unscaledTime >= e.tentarEm)
                cenas.Remove(endereco);
        }

        internal static bool Aceitar(string endereco, Scene cena)
        {
            return cenas.TryGetValue(endereco, out var e) && e.h.IsValid() &&
                   e.h.Result.Scene == cena && !e.sairDepois;
        }

        // A operação com ativação suspensa bloqueia a fila do Unity. Mesmo uma
        // rota cancelada deve ativar, sem registrar consumidores, e descarregar.
        internal static void CarregarAndroid(string endereco, int prioridade)
        {
            var e = new Estado { fase = Fase.Carregando, t0 = Time.realtimeSinceStartup };
            cenas.Add(endereco, e);
            cargasEmAndamento++;
            e.h = Addressables.LoadSceneAsync(endereco, LoadSceneMode.Additive, false, prioridade);
            e.h.Completed += h =>
            {
                if (h.Status != AsyncOperationStatus.Succeeded)
                {
                    if (h.IsValid()) Addressables.Release(h);
                    if (!cenas.TryGetValue(endereco, out var atual) || atual != e) return;
                    cargasEmAndamento--;
                    e.fase = Fase.Falhou;
                    e.tentarEm = Time.unscaledTime + 5f;
                    Debug.LogWarning($"[Setores] falha em {endereco}, nova tentativa em 5 s");
                    return;
                }
                var cena = h.Result.Scene;
                ativando[cena] = e;
                h.Result.ActivateAsync().completed += _ =>
                {
                    ativando.Remove(cena);
                    if (!cenas.TryGetValue(endereco, out var atual) || atual != e)
                    {
                        if (h.IsValid() && h.Result.Scene.isLoaded) Addressables.UnloadSceneAsync(h);
                        return;
                    }
                    cargasEmAndamento--;
                    e.fase = Fase.Carregada;
                    if (e.sairDepois || !StreamingSetores.SetorAtivo(endereco))
                    {
                        Descarregar(endereco);
                        return;
                    }
                    if (!visitadas.Add(endereco)) CenarioAndroid.Recargas++;
                    TotalCargas++;
                    UltimaCargaS = Time.realtimeSinceStartup - e.t0;
                    somaCargaS += UltimaCargaS;
                    CenarioAndroid.Plano.Utilizavel(UltimaCargaS);
                    if (UltimaCargaS > MaiorCargaS) { MaiorCargaS = UltimaCargaS; MaiorCena = endereco; }
                };
            };
        }

        /// <summary>Cenas carregadas agora (para o relatório do percurso).</summary>
        public static int Carregadas { get { int n = 0; foreach (var e in cenas.Values) if (e.fase == Fase.Carregada) n++; return n; } }

        /// <summary>06/11/2026 (agente QQ): nome de cena de setor (streaming em anéis) — quem escuta sceneLoaded ignora estas.</summary>
        public static bool EhSetor(string nome) => nome != null && (nome.StartsWith("Perto_") || nome.StartsWith("Medio_") || nome.StartsWith("Longe_") || nome.StartsWith("SetorCena_") || nome.StartsWith("Setor_"));

        public static bool Carregada(string endereco) => cenas.TryGetValue(endereco, out var e) && e.fase == Fase.Carregada;
        public static bool Ocupada(string endereco) => cenas.TryGetValue(endereco, out var e) && (e.fase == Fase.Carregando || e.fase == Fase.Descarregando);
        /// <summary>A carga desta cena falhou (a célula fica na versão distante e o jogador não espera por ela).</summary>
        public static bool Falhou(string endereco) => cenas.TryGetValue(endereco, out var e) && e.fase == Fase.Falhou;
        /// <summary>Operações (carga/descarga) em andamento agora.</summary>
        public static int EmAndamento => emAndamento + cargasEmAndamento;
        /// <summary>06/11/2026 (agente QQ): cargas e descargas feitas nesta sessão (relatório do percurso).</summary>
        public static int TotalCargas, TotalDescargas;

        /// <summary>Pede a cena (não faz nada se já está, se está indo ou se o limite de operações foi atingido). Devolve true se começou.</summary>
        public static bool Carregar(string endereco) => Carregar(endereco, 50);

        /// <summary>
        /// 07/11/2026 (agente QQ): com prioridade. A cena perto (chão e colisão do jogador) vai na frente das cargas de fundo do jogo
        /// (Resources.LoadAsync dos moradores, roupas) — com 50 ela esperava a fila e uma levou 13 s na b6.
        /// </summary>
        public static bool Carregar(string endereco, int prioridade)
        {
            if (string.IsNullOrEmpty(endereco)) return false;
            if (cenas.TryGetValue(endereco, out var e)) { if (e.fase == Fase.Carregando) e.sairDepois = false; return false; }
            if (cargasEmAndamento >= (OrcamentoVideo.AndroidLeve ? 1 : MAX_CARGAS)) return false;
            e = new Estado { fase = Fase.Carregando, t0 = Time.realtimeSinceStartup };
            cenas[endereco] = e; cargasEmAndamento++;
            e.h = Addressables.LoadSceneAsync(endereco, LoadSceneMode.Additive, true, prioridade);
            e.h.Completed += h =>
            {
                cargasEmAndamento--;
                if (h.Status != AsyncOperationStatus.Succeeded) { e.fase = Fase.Falhou; Debug.LogWarning($"[Setores] cena {endereco} não carregou"); return; }
                e.fase = Fase.Carregada; TotalCargas++;
                UltimaCargaS = Time.realtimeSinceStartup - e.t0; somaCargaS += UltimaCargaS; if (UltimaCargaS > MaiorCargaS) { MaiorCargaS = UltimaCargaS; MaiorCena = endereco; }
                if (UltimaCargaS > 2f) Debug.Log($"[Setores] carga lenta: {endereco} em {UltimaCargaS:F1} s ({cargasEmAndamento} outras cargas e {emAndamento} descargas em andamento)");
                if (e.sairDepois) Descarregar(endereco);
            };
            return true;
        }

        /// <summary>Libera a cena pelo mesmo handle (uma vez). Durante a carga, fica para quando terminar.</summary>
        public static bool Descarregar(string endereco)
        {
            if (!cenas.TryGetValue(endereco, out var e)) return false;
            if (e.fase == Fase.Carregando) { e.sairDepois = true; return false; }
            if (e.fase != Fase.Carregada) return false;
            if (emAndamento >= MAX_SIMULTANEAS) return false;
            e.fase = Fase.Descarregando; emAndamento++;
            var op = Addressables.UnloadSceneAsync(e.h, UnloadSceneOptions.UnloadAllEmbeddedSceneObjects, true);
            bool android = CenarioAndroid.Plano != null;
            op.Completed += resultado =>
            {
                if (android && (!cenas.TryGetValue(endereco, out var atual) || atual != e)) return;
                emAndamento--;
                if (android && resultado.Status != AsyncOperationStatus.Succeeded)
                {
                    Debug.LogWarning($"[Setores] falha na descarga de {endereco}");
                    if (e.h.IsValid() && e.h.Result.Scene.isLoaded) { e.fase = Fase.Carregada; return; }
                }
                cenas.Remove(endereco);
                TotalDescargas++;
            };
            return true;
        }

        /// <summary>Esquece o estado (troca de cena principal: o Unity já descarregou as aditivas).</summary>
        public static void Zerar()
        {
            foreach (var e in cenas.Values) e.obsoleta = true;
            visitadas.Clear();
            cenas.Clear();
            emAndamento = cargasEmAndamento = 0;
        }
    }
}
