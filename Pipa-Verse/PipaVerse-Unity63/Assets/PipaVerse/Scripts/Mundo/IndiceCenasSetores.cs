using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Índice das cenas aditivas de setor (06/11/2026, agente QQ, streaming de verdade). Gravado pelo pipeline da build
    /// (tools/web/WebSetoresCenas.cs) na cena principal: para cada cena de setor (endereço Addressables), a caixa no mundo de tudo
    /// que ela tem (visual + colisores). O <see cref="StreamingSetores"/> mede a distância do jogador a estas caixas para carregar
    /// e descarregar as cenas, e não deixa o jogador cair dentro de uma caixa cuja cena ainda não chegou.
    /// </summary>
    public class IndiceCenasSetores : MonoBehaviour
    {
        /// <summary>Endereço Addressables de cada cena de setor.</summary>
        public string[] enderecos;
        /// <summary>Caixa no mundo do conteúdo de cada cena (mesma ordem de <see cref="enderecos"/>).</summary>
        public Bounds[] caixas;
        /// <summary>Quantos colisores cada cena tem (0 = só visual: não precisa segurar o jogador).</summary>
        public int[] colisores;
        /// <summary>Anel de cada cena: 0 perto (detalhe + colisores), 1 médio (LOD mais simples do próprio modelo), 2 longe (versão distante).</summary>
        public int[] niveis;
        /// <summary>Célula de cada cena (chave da grade de <see cref="celula"/> m).</summary>
        public Vector2Int[] chaves;
        /// <summary>Lado da célula (m).</summary>
        public float celula = 50f;
    }
}
