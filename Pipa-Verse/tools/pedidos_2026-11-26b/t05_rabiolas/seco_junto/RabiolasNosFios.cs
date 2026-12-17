using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 26/11/2026 (T05, Eduardo, APROVADO: "Todas as rabiolas do jogo [...] tudo"): as 26 rabiolas presas nos fios da rede elétrica
    /// (RE_Rabiolas.glb, aprovadas em 19/10: Rabiola_Vila_01..14 e Rabiola_LN_01..12, cada uma uma malha com a linha e os laços de
    /// sacolinha) viram rabiolas de FITAS (<see cref="RabiolaFitas"/>) no mesmo caminho e nas mesmas cores. O caminho de cada linha (as
    /// pernas que caem do fio e a volta enrolada nele) foi tirado do próprio glb por tools/pedidos_2026-11-26b/t05_rabiolas/ferramentas/
    /// extrair_rabiolas_fios.py (anéis do tubo da linha, no referencial local do nó no Unity: o glTFast inverte o X) e está em
    /// Resources/Pipa/rabiolas_fios.json. A cada cena carregada (a cidade inteira ou um setor do streaming) os objetos com esses nomes
    /// perdem a malha antiga e ganham as fitas como filhas (saem junto quando o setor descarrega). Paradas: redesenho só quando o LOD muda.
    /// </summary>
    public static class RabiolasNosFios
    {
        [System.Serializable] class Cadeia { public float[] p; public bool volta; public float comp; }
        [System.Serializable] class Item { public string nome; public Color cor, cor2; public Cadeia[] cadeias; }
        [System.Serializable] class Lista { public Item[] itens; }

        static Dictionary<string, Item> porNome;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar;
            SceneManager.sceneLoaded += AoCarregar;
        }

        static void AoCarregar(Scene cena, LoadSceneMode modo) => Trocar(cena);

        static bool Carregar()
        {
            if (porNome != null) return porNome.Count > 0;
            porNome = new Dictionary<string, Item>();
            var ta = Resources.Load<TextAsset>("Pipa/rabiolas_fios");
            if (ta == null) return false;
            try
            {
                var l = JsonUtility.FromJson<Lista>(ta.text);
                if (l != null && l.itens != null) foreach (var i in l.itens) if (i != null && !string.IsNullOrEmpty(i.nome)) porNome[i.nome] = i;
            }
            catch (System.Exception e) { Debug.LogWarning("[RabiolasNosFios] rabiolas_fios.json inválido: " + e.Message); }
            Resources.UnloadAsset(ta);
            return porNome.Count > 0;
        }

        /// <summary>Troca as rabiolas dos fios da cena <paramref name="cena"/> (devolve quantas).</summary>
        public static int Trocar(Scene cena)
        {
            if (!cena.IsValid() || !cena.isLoaded || !Carregar() || !RabiolaFitas.Disponivel) return 0;
            int feitas = 0;
            var pilha = new Stack<Transform>();
            var raizes = new List<GameObject>();
            cena.GetRootGameObjects(raizes);
            foreach (var r in raizes) pilha.Push(r.transform);
            while (pilha.Count > 0)
            {
                var t = pilha.Pop();
                if (t.name.StartsWith("Rabiola_") && porNome.TryGetValue(t.name, out var it)) { if (TrocarUma(t, it)) feitas++; continue; }
                for (int i = 0; i < t.childCount; i++) pilha.Push(t.GetChild(i));
            }
            return feitas;
        }

        static bool TrocarUma(Transform t, Item it)
        {
            if (t.Find("RabiolaFitas_0") != null || it.cadeias == null || it.cadeias.Length == 0) return false;
            var antigas = t.GetComponentsInChildren<MeshRenderer>(true);   // a malha antiga (no nó ou nas primitivas filhas do glTFast)
            int k = 0;
            foreach (var c in it.cadeias)
            {
                if (c == null || c.p == null || c.p.Length < 6) continue;
                var pts = new Vector3[c.p.Length / 3];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(c.p[3 * i], c.p[3 * i + 1], c.p[3 * i + 2]);
                var rf = RabiolaFitas.Criar(t, it.cor, c.comp + 0.5f);
                if (rf == null) break;
                rf.gameObject.name = "RabiolaFitas_" + k++;
                rf.gameObject.layer = t.gameObject.layer;
                rf.Cores(it.cor, it.cor2);
                rf.Fixar(pts);
            }
            if (k == 0) return false;
            // a malha antiga (linha + laços) sai: as fitas tomam o lugar
            foreach (var mr in antigas)
            {
                if (mr == null) continue;
                var mf = mr.GetComponent<MeshFilter>();
                Object.Destroy(mr);
                if (mf != null) Object.Destroy(mf);
            }
            return true;
        }
    }
}
