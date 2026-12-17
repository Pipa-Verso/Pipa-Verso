using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Raiz de uma cena aditiva de setor (04/11/2026, plano de otimização, etapa 3; gerada por WebSetoresCenas.cs na build). Só tem
    /// cenário VISUAL parado (malhas sem colisor e sem script); colisões, portas, lojas, missões e NPCs ficam na cena principal.
    /// Guarda os renderizadores agrupados por célula (<see cref="chaves"/>[i] usa <see cref="renderers"/>[<see cref="inicio"/>[i] ..
    /// <see cref="inicio"/>[i+1]]) e os entrega às células (<see cref="SetorCidade"/>) ao carregar; ao descarregar, as células
    /// voltam à versão distante.
    /// </summary>
    public class SetorConteudo : MonoBehaviour
    {
        /// <summary>Endereço Addressables desta cena (o mesmo de SetorCidade.cenaSetor).</summary>
        public string endereco;
        /// <summary>Células cobertas por esta cena.</summary>
        public Vector2Int[] chaves;
        /// <summary>Início de cada célula em <see cref="renderers"/>; tem chaves.Length + 1 posições.</summary>
        public int[] inicio;
        /// <summary>Renderizadores de detalhe da cena, em ordem de célula.</summary>
        public Renderer[] renderers;

        /// <summary>Renderizadores desta cena que tiveram a sombra desligada pelo StreamingSetores (sombras pequenas da qualidade atual).</summary>
        [System.NonSerialized] public readonly System.Collections.Generic.List<Renderer> semSombra = new System.Collections.Generic.List<Renderer>();

        void OnEnable() => StreamingSetores.Registrar(this, true);
        void OnDisable() => StreamingSetores.Registrar(this, false);
    }
}
