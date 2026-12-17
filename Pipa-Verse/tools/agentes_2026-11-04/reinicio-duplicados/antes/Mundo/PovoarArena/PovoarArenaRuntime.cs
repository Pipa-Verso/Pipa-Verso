using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>Cria os moradores dos marcadores PontoPovoar (AfterSceneLoad: antes do Jogo.Start ler os MoradorInfo).</summary>
    public static class PovoarArenaRuntime
    {
        public static bool Ativo = true;
        internal struct Cao { public Transform dono; public string raca; public int modo; }
        internal static readonly List<Cao> caes = new List<Cao>();

        // 03/11/2026: o jogo abre pela cena de abertura/menu e só depois carrega a ReeloCity — o AfterSceneLoad só vale para a 1ª cena,
        // então a praça ficava sem ninguém. Agora povoa também quando a ReeloCity entrar (uma vez por carga).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            if (SceneManager.GetActiveScene().name == "ReeloCity") Iniciar();
        }
        static void AoCarregar(Scene s, LoadSceneMode m) { if (s.name == "ReeloCity") Iniciar(); }

        static void Iniciar()
        {
            caes.Clear();
            if (!Ativo) return;
            var feito = GameObject.Find("PovoarArena_Feito"); if (feito != null) return;   // já povoado nesta carga
            new GameObject("PovoarArena_Feito");
            var pontos = Object.FindObjectsByType<PontoPovoar>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);
            if (pontos.Length == 0) return;
            var bases = new Dictionary<string, MoradorInfo>();
            foreach (var m in Object.FindObjectsByType<MoradorInfo>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (m.GetComponent<PontoPovoar>() == null && !bases.ContainsKey(m.name)) bases[m.name] = m;
            bool fraca = Demo.MenuInicial.MaquinaFraca;
            int n = 0, k = 0;
            foreach (var pt in pontos)
            {
                k++;
                if (fraca && pt.kind == "parado" && k % 3 == 0 && pt.caoModo == 0) continue;   // PC fraco: 1 em 3 parados a menos
                if (!bases.TryGetValue(pt.baseNome, out var b) && !bases.TryGetValue("Pedestre apressado", out b)) continue;
                var go = Object.Instantiate(b.gameObject, b.transform.parent);
                go.name = pt.nome;
                go.transform.SetPositionAndRotation(pt.transform.position, pt.transform.rotation);
                var info = go.GetComponent<MoradorInfo>();
                info.kind = pt.kind;
                if (!string.IsNullOrEmpty(pt.espera)) info.espera = pt.espera;
                info.props = new List<string>(pt.props);
                info.rota = new List<Vector3>(pt.rota);
                info.velocidade = pt.velocidade;
                if (pt.kind == "pedestre" && string.IsNullOrEmpty(info.andar)) info.andar = "andar";
                if (!string.IsNullOrEmpty(pt.caoRaca) && pt.caoModo > 0) caes.Add(new Cao { dono = go.transform, raca = pt.caoRaca, modo = pt.caoModo });
                n++;
            }
            if (caes.Count > 0) new GameObject("PovoarArena_Caes").AddComponent<CaesPovoar>();
            Debug.Log($"[PovoarArena] {n} moradores de {pontos.Length} marcadores, {caes.Count} cães com dono");
        }
    }
}
