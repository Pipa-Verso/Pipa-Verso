using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// Uma célula da cidade (04/11/2026, plano de otimização, etapa 3; anéis em 06/11/2026, agente QQ). Criada pelo pipeline da build
    /// (WebSetores.cs). Guarda os renderizadores de detalhe da célula que ficaram no núcleo e a caixa dela.
    /// <para>Com cenas de setor (pipeline WebSetoresCenas de 06/11, <see cref="cenas"/> preenchido), a célula tem três anéis, cada um
    /// numa cena Addressables própria que entra e sai: 0 perto (detalhe + colisores), 1 médio (o LOD mais simples que o próprio modelo
    /// já tem), 2 longe (versão distante leve). Aparece SÓ o anel mais detalhado que já chegou (<see cref="Atualizar"/>); o detalhe que
    /// ficou no núcleo aparece nos anéis 0 e 1 e some no 2 (a versão distante já o tem). Nenhum anel carregado: nada da célula
    /// aparece além do núcleo (está além da névoa).</para>
    /// Sem cenas (projeto do editor, pipeline antigo): perto/longe pelo raio, como antes (<see cref="Mostrar"/>).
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
        /// <summary>Endereço (Addressables) da cena perto desta célula (a 1ª de <see cref="cenas"/>); vazio = tudo no núcleo.</summary>
        public string cenaSetor;
        /// <summary>06/11/2026 (agente QQ): endereços das cenas desta célula por anel (0 perto, 1 médio, 2 longe; vazio = não tem).</summary>
        public string[] cenas;

        public bool Perto { get; private set; } = true;
        /// <summary>Anel mostrado agora (0, 1, 2; −1 = nenhum chegou). Só com <see cref="cenas"/>.</summary>
        public int Mostrado { get; private set; } = -2;
        /// <summary>O detalhe desta célula está todo presente (sem cena de setor, ou a cena perto dela já carregou).</summary>
        public bool DetalhePronto => string.IsNullOrEmpty(cenaSetor) || anel[0] != null;
        /// <summary>Usa os anéis (cenas de setor de 06/11).</summary>
        public bool PorAneis => cenas != null && cenas.Length == 3;
        /// <summary>Quantos renderizadores uma troca desta célula mexe.</summary>
        public int Renderizadores => (detalhe != null ? detalhe.Length : 0) + Conta(0) + Conta(1) + Conta(2) + 1;

        MeshRenderer distante;
        readonly SetorConteudo[] anel = new SetorConteudo[3];
        readonly int[] ini = new int[3], fim = new int[3];

        /// <summary>A célula não tem cena perto nem média (tudo dela ficou no núcleo): perto, mostra o núcleo em vez da versão distante.</summary>
        public bool SoNucleo => PorAneis && string.IsNullOrEmpty(cenas[0]) && string.IsNullOrEmpty(cenas[1]);
        /// <summary>Posto pelo StreamingSetores: a célula está no alcance do anel médio (só vale para <see cref="SoNucleo"/>).</summary>
        public bool NucleoPerto { get; set; }

        int Conta(int n) => anel[n] != null ? fim[n] - ini[n] : 0;

        void Awake()
        {
            distante = GetComponent<MeshRenderer>();
            if (PorAneis) { Atualizar(true); return; }
            // com cena de setor (pipeline de 04/11), a célula começa longe: o detalhe ainda não existe
            Mostrar(string.IsNullOrEmpty(cenaSetor), true);
        }

        /// <summary>Troca entre detalhe (perto) e versão distante (longe) — pipeline sem anéis.</summary>
        public void Mostrar(bool perto, bool forcar = false)
        {
            if (PorAneis) { Atualizar(forcar); return; }
            if (perto == Perto && !forcar) return;
            Perto = perto;
            if (distante == null) distante = GetComponent<MeshRenderer>();
            if (detalhe != null) foreach (var r in detalhe) if (r != null) r.forceRenderingOff = !perto;
            Ligar(0, perto);
            if (distante != null) distante.enabled = !perto;
        }

        void Ligar(int n, bool sim)
        {
            var c = anel[n]; if (c == null || c.renderers == null) return;
            for (int i = ini[n]; i < fim[n] && i < c.renderers.Length; i++) { var r = c.renderers[i]; if (r != null) r.forceRenderingOff = !sim; }
        }

        /// <summary>Mostra só o anel mais detalhado que já chegou. Devolve true se mudou.</summary>
        public bool Atualizar(bool forcar = false)
        {
            int m = anel[0] != null ? 0 : anel[1] != null ? 1 : SoNucleo && NucleoPerto ? 0 : anel[2] != null ? 2 : -1;
            if (m == Mostrado && !forcar) return false;
            Mostrado = m; Perto = m == 0;
            for (int n = 0; n < 3; n++) Ligar(n, n == m);
            bool nucleo = m != 2;   // o detalhe do núcleo some só quando a versão distante (que o contém) aparece
            if (detalhe != null) foreach (var r in detalhe) if (r != null) r.forceRenderingOff = !nucleo;
            if (distante != null) distante.enabled = false;
            return true;
        }

        /// <summary>Uma cena desta célula chegou: os renderizadores dela (faixa <paramref name="i0"/>..<paramref name="i1"/>) entram apagados até <see cref="Atualizar"/>.</summary>
        public void AdicionarDetalhe(SetorConteudo dono, Renderer[] rs, int i0, int i1)
        {
            int n = Mathf.Clamp(dono.nivel, 0, 2);
            anel[n] = dono; ini[n] = i0; fim[n] = i1;
            for (int i = i0; i < i1; i++) { var r = rs[i]; if (r != null) r.forceRenderingOff = true; }
            if (PorAneis) Atualizar(); else { var p = Perto; Perto = !p; Mostrar(p, true); }
        }

        /// <summary>A cena <paramref name="dono"/> vai descarregar: o anel dela some e aparece o próximo que estiver carregado.</summary>
        public void RemoverDetalhe(SetorConteudo dono)
        {
            int n = Mathf.Clamp(dono.nivel, 0, 2);
            if (anel[n] != dono) return;
            anel[n] = null;
            if (PorAneis) Atualizar(); else if (!string.IsNullOrEmpty(cenaSetor)) Mostrar(false);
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
