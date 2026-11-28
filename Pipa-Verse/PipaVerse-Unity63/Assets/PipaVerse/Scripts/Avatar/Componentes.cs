using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// "Pega ou cria" sem o operador ?? — no Editor, GetComponent devolve um
    /// objeto nulo falso quando falta o componente, e o ?? não o trata como
    /// nulo (26/09/2026: os adereços dos moradores quebravam por isso).
    /// </summary>
    public static class Componentes
    {
        public static T Garantir<T>(this GameObject g) where T : Component
        {
            var c = g.GetComponent<T>();
            return c != null ? c : g.AddComponent<T>();
        }

        /// <summary>O primeiro que não é nulo (nulo do Unity incluído).</summary>
        public static T Ou<T>(T a, T b) where T : Object => a != null ? a : b;
    }
}
