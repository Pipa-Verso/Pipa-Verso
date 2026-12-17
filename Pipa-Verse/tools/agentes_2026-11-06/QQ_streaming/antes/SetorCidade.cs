using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Uma célula da cidade (04/11/2026, plano de otimização, etapa 3). Criada pelo pipeline da build (WebSetores.cs) no objeto da
    /// versão distante (HLOD com textura): guarda os renderizadores de detalhe da célula que ficaram na cena principal e a caixa
    /// dela. Quando o pipeline WebSetoresCenas.cs move o cenário visual para uma cena aditiva de setor (<see cref="cenaSetor"/>), o
    /// detalhe dessa cena chega por <see cref="AdicionarDetalhe"/> quando ela carrega (SetorConteudo) e sai quando ela descarrega.
    /// Quem decide perto/longe é <see cref="StreamingSetores"/>. Longe: o detalhe fica com <c>forceRenderingOff</c> (não mexe em
    /// <c>enabled</c>, que outros sistemas usam) e a versão distante aparece; colisores e scripts continuam na cena principal.
    /// </summary>
    public class SetorCidade : MonoBehaviour
    {
        /// <summary>Renderizadores de detalhe (cenário parado) desta célula que estão na cena principal.</summary>
        public Renderer[] detalhe;
        /// <summary>Caixa da célula no mundo (detalhe + versão distante).</summary>
        public Bounds caixa;
        /// <summary>Bairro (PovoarCidade) onde fica o centro da célula, para o relatório.</summary>
        public string bairro;
        /// <summary>Índice da célula na grade (x, z) de WebSetores.CELULA metros.</summary>
        public Vector2Int chave;
        /// <summary>Endereço (Addressables) da cena do setor com o resto do detalhe desta célula; vazio = tudo está na cena principal.</summary>
        public string cenaSetor;

        public bool Perto { get; private set; } = true;
        /// <summary>O detalhe desta célula está todo presente (sem cena de setor, ou a cena dela já carregou).</summary>
        public bool DetalhePronto => string.IsNullOrEmpty(cenaSetor) || extraCarregado;
        /// <summary>Quantos renderizadores uma troca desta célula mexe (detalhe + vindos da cena de setor + a versão distante).</summary>
        public int Renderizadores => (detalhe != null ? detalhe.Length : 0) + extra.Count + 1;

        MeshRenderer distante;
        readonly List<Renderer> extra = new List<Renderer>();
        bool extraCarregado;

        void Awake()
        {
            distante = GetComponent<MeshRenderer>();
            // com cena de setor, a célula começa longe: o detalhe ainda não existe
            Mostrar(string.IsNullOrEmpty(cenaSetor), true);
        }

        /// <summary>Troca entre detalhe (perto) e versão distante (longe).</summary>
        public void Mostrar(bool perto, bool forcar = false)
        {
            if (perto == Perto && !forcar) return;
            Perto = perto;
            if (distante == null) distante = GetComponent<MeshRenderer>();
            if (detalhe != null) foreach (var r in detalhe) if (r != null) r.forceRenderingOff = !perto;
            foreach (var r in extra) if (r != null) r.forceRenderingOff = !perto;
            if (distante != null) distante.enabled = !perto;
        }

        /// <summary>Detalhe vindo de uma cena de setor que acabou de carregar (já entra no estado atual da célula).</summary>
        public void AdicionarDetalhe(Renderer[] rs, int ini, int fim)
        {
            for (int i = ini; i < fim; i++) { var r = rs[i]; if (r == null) continue; r.forceRenderingOff = !Perto; extra.Add(r); }
            extraCarregado = true;
        }

        /// <summary>A cena do setor vai descarregar: a célula volta à versão distante e esquece o detalhe dela.</summary>
        public void RemoverDetalhe()
        {
            extra.Clear(); extraCarregado = false;
            if (!string.IsNullOrEmpty(cenaSetor)) Mostrar(false);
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
