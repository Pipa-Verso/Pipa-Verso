using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 13/11/2026 (agente o12h, aprovado pelo Eduardo): versões low poly (300–450 tri) das plantas desenhadas por
    /// <see cref="PlantasInstanciadas"/>. Para cada tipo com o mesmo <see cref="Item.Nome"/>, o low poly substitui todos os níveis do
    /// LODGroup original menos o último (o cartão de longe), em todos os PCs. Fica em Resources/PlantasLowPoly.asset para valer também
    /// nas cópias por célula do streaming sem mexer na cena.
    /// Malhas: Cenario/PlantasPraca/LowPoly/&lt;planta&gt;_LowPoly.glb (feitas no Blender: Cenario_LowPoly/LowPoly_Arbustos_Vincas_APROVAR_2026-11-13.blend).
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/Plantas low poly")]
    public class PlantasLowPolyLista : ScriptableObject
    {
        /// <summary>Uma planta low poly: nome do tipo (PlantasInstanciadas.Tipo.Nome), malha e um material por submalha.</summary>
        [System.Serializable]
        public class Item
        {
            public string Nome;
            public Mesh Malha;
            public Material[] Materiais;
        }

        public Item[] Itens;

        static PlantasLowPolyLista cache; static bool lido;

        /// <summary>A lista de Resources/PlantasLowPoly (lida uma vez); null se não existir.</summary>
        public static PlantasLowPolyLista Atual
        {
            get
            {
                if (!lido) { cache = Resources.Load<PlantasLowPolyLista>("PlantasLowPoly"); lido = cache != null; }
                return cache;
            }
        }

        /// <summary>O item com este nome de tipo, ou null.</summary>
        public Item Achar(string nome)
        {
            if (Itens == null || string.IsNullOrEmpty(nome)) return null;
            foreach (var it in Itens) if (it != null && it.Malha != null && it.Nome == nome) return it;
            return null;
        }
    }
}
