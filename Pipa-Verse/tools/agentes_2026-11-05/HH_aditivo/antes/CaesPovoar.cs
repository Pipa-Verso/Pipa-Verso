using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>Solta os cães dos donos depois que o NavMesh dos bairros entrou (PovoarCidade, mesmo AfterSceneLoad).</summary>
    public class CaesPovoar : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            yield return null; yield return null;
            int i = 0;
            foreach (var c in PovoarArenaRuntime.caes)
            {
                if (c.dono == null) continue;
                var pf = Resources.Load<GameObject>("Animais/Caes/" + c.raca);
                if (pf == null) continue;
                var go = new GameObject($"Cao_Praca_{c.raca}_{i++}");
                go.transform.SetParent(transform);
                go.transform.position = c.dono.position - c.dono.forward * 1.2f + c.dono.right * 0.6f;
                var vis = Object.Instantiate(pf, go.transform); vis.name = "visual";
                go.AddComponent<CaoDoDono>().Configurar(c.dono, vis.GetComponent<Animator>(), c.modo, c.raca);
            }
            PovoarArenaRuntime.caes.Clear();   // 04/11/2026: a lista estática não segura os donos depois de soltar os cães
        }
    }
}
