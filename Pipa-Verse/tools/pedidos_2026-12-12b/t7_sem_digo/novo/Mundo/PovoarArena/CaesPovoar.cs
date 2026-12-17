using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>Solta os cães dos donos depois que o NavMesh dos bairros entrou (PovoarCidade, mesmo AfterSceneLoad).</summary>
    public class CaesPovoar : MonoBehaviour
    {
        // 05/11/2026 (agente HH, ativação travada): o Resources.Load de cada raça lia o prefab (e, no 1º Instantiate, malhas e
        // texturas) do disco no meio de um quadro da barra (365–749 ms). Agora os prefabs vêm com Resources.LoadAsync (uma vez
        // por raça) e os cães nascem pela FilaCarga, um por quadro — mesmos cães, mesmos donos, mesmas posições (calculadas na
        // hora de nascer, como antes). A tela de carregamento espera a fila esvaziar.
        System.Collections.IEnumerator Start()
        {
            yield return null; yield return null;
            FilaCarga.Pedir(this, "CaesPovoar.Soltar", Soltar());
        }

        System.Collections.IEnumerator Soltar()
        {
            var lista = new List<PovoarArenaRuntime.Cao>(PovoarArenaRuntime.caes);
            PovoarArenaRuntime.caes.Clear();   // 04/11/2026: a lista estática não segura os donos depois de soltar os cães
            var pedidos = new Dictionary<string, ResourceRequest>();
            foreach (var c in lista)
                if (c.dono != null && !string.IsNullOrEmpty(c.raca) && !pedidos.ContainsKey(c.raca))
                    pedidos[c.raca] = Resources.LoadAsync<GameObject>("Animais/Caes/" + c.raca);
            foreach (var rq in pedidos.Values) while (!rq.isDone) yield return null;
            int i = 0;
            foreach (var c in lista)
            {
                if (c.dono == null) continue;
                var pf = pedidos.TryGetValue(c.raca ?? "", out var rq) ? rq.asset as GameObject : null;
                if (pf == null) continue;
                var go = new GameObject($"Cao_Praca_{c.raca}_{i++}");
                go.transform.SetParent(transform);
                go.transform.position = c.dono.position - c.dono.forward * 1.2f + c.dono.right * 0.6f;
                var vis = Object.Instantiate(pf, go.transform); vis.name = "visual";
                go.AddComponent<CaoDoDono>().Configurar(c.dono, vis.GetComponent<Animator>(), c.modo, c.raca);
                yield return null;   // um cão por quadro
            }
        }
    }
}
