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

        enum Fase { Carregando, Carregada, Descarregando, Falhou }
        class Estado { public AsyncOperationHandle<SceneInstance> h; public Fase fase; public bool sairDepois; }
        static readonly Dictionary<string, Estado> cenas = new Dictionary<string, Estado>();
        static int emAndamento;

        /// <summary>Cenas carregadas agora (para o relatório do percurso).</summary>
        public static int Carregadas { get { int n = 0; foreach (var e in cenas.Values) if (e.fase == Fase.Carregada) n++; return n; } }

        public static bool Carregada(string endereco) => cenas.TryGetValue(endereco, out var e) && e.fase == Fase.Carregada;
        public static bool Ocupada(string endereco) => cenas.TryGetValue(endereco, out var e) && (e.fase == Fase.Carregando || e.fase == Fase.Descarregando);

        /// <summary>Pede a cena (não faz nada se já está, se está indo ou se o limite de operações foi atingido). Devolve true se começou.</summary>
        public static bool Carregar(string endereco)
        {
            if (string.IsNullOrEmpty(endereco)) return false;
            if (cenas.TryGetValue(endereco, out var e)) { if (e.fase == Fase.Carregando) e.sairDepois = false; return false; }
            if (emAndamento >= MAX_SIMULTANEAS) return false;
            e = new Estado { fase = Fase.Carregando };
            cenas[endereco] = e; emAndamento++;
            e.h = Addressables.LoadSceneAsync(endereco, LoadSceneMode.Additive, true, 50);
            e.h.Completed += h =>
            {
                emAndamento--;
                if (h.Status != AsyncOperationStatus.Succeeded) { e.fase = Fase.Falhou; Debug.LogWarning($"[Setores] cena {endereco} não carregou"); return; }
                e.fase = Fase.Carregada;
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
            op.Completed += _ => { emAndamento--; cenas.Remove(endereco); };
            return true;
        }

        /// <summary>Esquece o estado (troca de cena principal: o Unity já descarregou as aditivas).</summary>
        public static void Zerar() { cenas.Clear(); emAndamento = 0; }
    }
}
