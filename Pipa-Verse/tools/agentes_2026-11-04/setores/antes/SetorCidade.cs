using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Uma célula da cidade (04/11/2026, plano de otimização, etapa 3). Criada pelo pipeline da build (WebSetores.cs) no objeto da
    /// versão distante: guarda os renderizadores de detalhe da célula e a caixa dela. Quem decide perto/longe é
    /// <see cref="StreamingSetores"/>. Longe: o detalhe fica com <c>forceRenderingOff</c> (não mexe em <c>enabled</c>, que outros
    /// sistemas usam) e a versão distante aparece; colisores e scripts da célula continuam valendo.
    /// </summary>
    public class SetorCidade : MonoBehaviour
    {
        /// <summary>Renderizadores de detalhe (cenário parado) desta célula.</summary>
        public Renderer[] detalhe;
        /// <summary>Caixa da célula no mundo (detalhe + versão distante).</summary>
        public Bounds caixa;
        /// <summary>Bairro (PovoarCidade) onde fica o centro da célula, para o relatório.</summary>
        public string bairro;

        public bool Perto { get; private set; } = true;
        MeshRenderer distante;

        void Awake() { distante = GetComponent<MeshRenderer>(); Mostrar(true, true); }

        /// <summary>Troca entre detalhe (perto) e versão distante (longe).</summary>
        public void Mostrar(bool perto, bool forcar = false)
        {
            if (perto == Perto && !forcar) return;
            Perto = perto;
            if (detalhe != null) foreach (var r in detalhe) if (r != null) r.forceRenderingOff = !perto;
            if (distante != null) distante.enabled = !perto;
        }

        /// <summary>Distância (no plano) do ponto à caixa da célula; 0 dentro dela.</summary>
        public float Distancia(Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - caixa.center.x) - caixa.extents.x);
            float dz = Mathf.Max(0f, Mathf.Abs(p.z - caixa.center.z) - caixa.extents.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
