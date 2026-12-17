using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 05/11/2026 (agente FF, "ativação travada": ao apertar Continuar a cidade montava num quadro só de 3–4,3 s na build).
    /// Fila dos trabalhos pesados de começo da cidade que NÃO precisam rodar no quadro em que a cena é ativada (varreduras da
    /// cena inteira, listas do chão molhado, postes, corte por tamanho, pelada...). Cada trabalho entra aqui e roda nos quadros
    /// seguintes, por baixo da tela de carregamento (a barra anda), no máximo <see cref="ORCAMENTO_MS"/> por quadro — um
    /// trabalho longo, escrito como <see cref="IEnumerator"/>, anda em fatias (cada <c>yield return null</c> é um ponto onde ele
    /// pode parar e continuar no quadro seguinte). A tela de carregamento (JogoDemo.Carregamento) espera a fila esvaziar antes de
    /// entregar o controle. Nada roda no mesmo quadro em que foi pedido.
    /// Roda pelo <see cref="FilaCargaExecutor"/> (criado sozinho na cena ativa); sair da cidade limpa a fila.
    /// </summary>
    /// <example><code>void Start() { FilaCarga.Pedir(this, "MeuSistema.Varrer", Varrer); }</code></example>
    public static class FilaCarga
    {
        /// <summary>Tempo de trabalho por quadro (ms). Depois disso o resto espera o quadro seguinte.</summary>
        public const float ORCAMENTO_MS = 30f;

        class Item { public Object dono; public bool temDono; public string nome; public IEnumerator passos; public int aPartirDe, ultimoQuadro = -1; public float ms, maior, msQuadro; public int quadros; }
        static readonly List<Item> fila = new List<Item>();

        /// <summary>Trabalhos ainda na fila (inclui o que está andando).</summary>
        public static int Pendentes => fila.Count;
        /// <summary>Nada esperando.</summary>
        public static bool Vazia => fila.Count == 0;
        /// <summary>Quantos trabalhos já terminaram nesta carga (para a barra de carregamento).</summary>
        public static int Feitos { get; private set; }

        /// <summary>
        /// Comparação A/B (medir o antes): com o argumento <c>-sem-fila-carga</c> (build) ou a chave de editor
        /// <c>PV_SemFilaCarga</c> = "1" (SessionState) todo pedido roda na hora, no mesmo quadro, como antes de 05/11/2026.
        /// </summary>
        public static bool Desligada { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            fila.Clear(); Feitos = 0;
            Desligada = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-sem-fila-carga") >= 0;
#if UNITY_EDITOR
            Desligada |= UnityEditor.SessionState.GetString("PV_SemFilaCarga", "") == "1";
#endif
            if (Desligada) Debug.Log("[Ativacao] FilaCarga DESLIGADA (-sem-fila-carga): os trabalhos rodam no quadro da ativação, como antes");
            EntradaComoAntes = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-entrada-antes") >= 0;
#if UNITY_EDITOR
            EntradaComoAntes |= UnityEditor.SessionState.GetString("PV_EntradaAntes", "") == "1";
#endif
            if (EntradaComoAntes) Debug.Log("[Ativacao] entrada como antes de 06/11 (-entrada-antes): Jogo.Start inteiro, raios um a um, gatos/galinhas e postes de uma vez");
        }

        /// <summary>
        /// 06/11/2026 (agente JJ), comparação A/B da entrada na cidade: com <c>-entrada-antes</c> (build) ou a chave de editor
        /// <c>PV_EntradaAntes</c> = "1" o Jogo.Start roda inteiro no quadro da ativação, o PovoarCidade sonda um raio por vez, gatos e
        /// galinhas nascem no quadro da ativação e os postes são achados num quadro só — como na build 05/11g.
        /// </summary>
        public static bool EntradaComoAntes { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("FilaCarga", () => { fila.Clear(); Feitos = 0; });

        /// <summary>Põe <paramref name="trabalho"/> na fila (roda inteiro, de uma vez, num quadro seguinte).</summary>
        /// <param name="dono">Componente/objeto dono: destruído antes da vez, o trabalho é descartado. null = sem dono.</param>
        public static void Pedir(Object dono, string nome, System.Action trabalho) => Pedir(dono, nome, Um(trabalho));

        /// <summary>Põe um trabalho em fatias na fila: cada <c>yield return null</c> pode virar um quadro novo.</summary>
        public static void Pedir(Object dono, string nome, IEnumerator passos) => Pedir(dono, nome, passos, false);

        /// <summary>
        /// 06/11/2026 (agente JJ): como <see cref="Pedir(Object, string, IEnumerator)"/>, mas o trabalho entra na FRENTE da fila
        /// (roda antes dos que já estavam esperando). Para o resto do <c>Jogo.Start</c>: o que vinha logo depois dele no quadro da
        /// ativação continua vindo antes dos outros adiados, na mesma ordem de antes.
        /// </summary>
        public static void PedirPrimeiro(Object dono, string nome, IEnumerator passos) => Pedir(dono, nome, passos, true);

        static void Pedir(Object dono, string nome, IEnumerator passos, bool primeiro)
        {
            if (passos == null) return;
            if (Desligada)   // A/B: roda na hora, como antes
            {
                // Trabalho que espera um LoadAsync (while (!rq.isDone) yield return null) nunca termina num laço síncrono:
                // depois de muitas voltas sem acabar, o resto segue pela fila normal (antes travava o jogo para sempre).
                for (int n = 0; n < 100000; n++) if (!passos.MoveNext()) return;
            }
            var item = new Item { dono = dono, temDono = !ReferenceEquals(dono, null), nome = nome, passos = passos, aPartirDe = Time.frameCount + 1 };
            if (primeiro) fila.Insert(0, item); else fila.Add(item);
            FilaCargaExecutor.Garantir();
        }

        static IEnumerator Um(System.Action a) { a?.Invoke(); yield break; }

        /// <summary>Um quadro de trabalho (chamado pelo <see cref="FilaCargaExecutor"/>).</summary>
        internal static void Passo()
        {
            if (fila.Count == 0) return;
            float t0 = Time.realtimeSinceStartup;
            int i = 0;
            while (i < fila.Count)
            {
                var it = fila[i];
                if (it.temDono && it.dono == null) { fila.RemoveAt(i); continue; }   // dono destruído (saiu da cidade)
                if (Time.frameCount < it.aPartirDe) { i++; continue; }              // pedido neste quadro: só no próximo
                float ti = Time.realtimeSinceStartup;
                bool falta;
                try { falta = it.passos.MoveNext(); }
                catch (System.Exception e) { Debug.LogException(e); falta = false; }
                float ms = (Time.realtimeSinceStartup - ti) * 1000f;
                if (Mundo.CenarioAndroid.Plano != null) Mundo.CenarioAndroid.MaiorPassoMs = Mathf.Max(Mundo.CenarioAndroid.MaiorPassoMs, ms);
                it.ms += ms;
                if (it.ultimoQuadro != Time.frameCount) { it.ultimoQuadro = Time.frameCount; it.quadros++; it.msQuadro = 0f; }
                it.msQuadro += ms; if (it.msQuadro > it.maior) it.maior = it.msQuadro;   // maior pedaço dele num quadro só
                if (!falta)
                {
                    fila.RemoveAt(i); Feitos++;
                    MedidorAtivacao.Adiado(it.nome, it.ms, it.maior, it.quadros);
                }
                if ((Time.realtimeSinceStartup - t0) * 1000f >= (Mundo.CenarioAndroid.Plano != null ? Mundo.CenarioAndroid.FatiaMs : ORCAMENTO_MS)) break;
                // fatia de um trabalho em andamento: continua no mesmo item enquanto houver orçamento
            }
        }
    }
}
