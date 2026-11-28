using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Medidor do fluxo do trânsito em Play (15/10/2026, trânsito v2 — para provar que não há engarrafamento). Menu do Editor
    /// "Pipa Verse/GTA4/Trânsito/Medir fluxo 60 s" (ou <see cref="Iniciar"/>). Uma amostra por segundo:
    ///  • carros ativos; parados há mais de 10 s (e quantos desses NÃO estão numa espera normal de sinal/PARE/cruzamento/pedestre);
    ///  • trechos com fila (≥ 3 carros parados há mais de 10 s no mesmo trecho) e quantos sem espera normal;
    ///  • o que segura os parados (motivo); maior tempo parado;
    ///  • contadores do TrafegoCidade no período: ciclos de espera desfeitos, reciclagens (travados / longe), contornos de carro
    ///    travado, buzinas, vezes que um carro esperou na linha para não bloquear o cruzamento.
    /// Grava em &lt;projeto&gt;/Logs/transito_fluxo_AAAAMMDD_HHMMSS.txt (CSV por segundo + resumo) e mostra o resumo no Console.
    /// 16/10/2026: também POR CRUZAMENTO/ROTATÓRIA (nó da rede): carros que passaram, carro·s parados &gt; 10 s (e sem espera normal),
    /// carro·s PARADOS DENTRO DA CAIXA (conversão, &gt; 3 s — o sinal do engarrafamento), maior tempo parado, pico de parados ao mesmo
    /// tempo e % do tempo perto da câmera (&lt; 80 m: simulação completa; longe ela decide a cada 3 quadros).
    /// </summary>
    public class MedidorFluxoTransito : MonoBehaviour
    {
        public static MedidorFluxoTransito Atual;
        float duracao = 60f, t0, prox;
        int c0Ciclos, c0Rec, c0RecT, c0RecL, c0Cont, c0Buz, c0Caixa;
        int amostras, somaAtivos, maxP10, maxP10Ruim, maxFilas, maxFilasRuins, amostrasComFilaRuim;
        double somaPct, somaPctRuim;
        float maxParado; string piorCarro = "-";
        readonly int[] somaMotivo = new int[System.Enum.GetValues(typeof(Motorista.Motivo)).Length];
        readonly StringBuilder csv = new StringBuilder();
        readonly Dictionary<TrafegoCidade.Trecho, int> filas = new Dictionary<TrafegoCidade.Trecho, int>(), filasRuins = new Dictionary<TrafegoCidade.Trecho, int>();
        readonly HashSet<TrafegoCidade.Trecho> trechosFilaRuimVistos = new HashSet<TrafegoCidade.Trecho>();

        // por nó (cruzamento/rotatória)
        class No { public int id; public bool rot; public Vector3 p; public int passaram, parados10, ruins, naCaixa, picoSimult, simult, amostrasPerto; public float maiorParado; }
        readonly Dictionary<int, No> nos = new Dictionary<int, No>();
        readonly Dictionary<Motorista, TrafegoCidade.Trecho> anterior = new Dictionary<Motorista, TrafegoCidade.Trecho>();

        static int NoDe(TrafegoCidade.Trecho a) => a == null ? -1 : a.conexao ? a.no : a.noFim;

        void MontarNos()
        {
            var tr = TrafegoCidade.Instancia; if (tr == null) return;
            var soma = new Dictionary<int, Vector3>(); var cont = new Dictionary<int, int>();
            foreach (var c in tr.conexoes)
            {
                if (c.no < 0) continue;
                if (!nos.TryGetValue(c.no, out var n)) nos[c.no] = n = new No { id = c.no };
                if (c.tipo == "rot") n.rot = true;
                var m = c.Ponto(c.L * 0.5f);
                soma[c.no] = (soma.TryGetValue(c.no, out var v) ? v : Vector3.zero) + m; cont[c.no] = (cont.TryGetValue(c.no, out var k) ? k : 0) + 1;
            }
            foreach (var kv in soma) nos[kv.Key].p = kv.Value / cont[kv.Key];
        }

        /// <summary>Começa a medir (só em Play). Uma medição por vez: a nova substitui a anterior.</summary>
        public static void Iniciar(float segundos)
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Trafego] Medir fluxo: só em Play (cena ReeloCity)."); return; }
            if (TrafegoCidade.Instancia == null) { Debug.LogWarning("[Trafego] Medir fluxo: não há TrafegoCidade nesta cena."); return; }
            if (Atual != null) Destroy(Atual.gameObject);
            var go = new GameObject("MedidorFluxoTransito");
            Atual = go.AddComponent<MedidorFluxoTransito>();
            Atual.duracao = Mathf.Max(5f, segundos);
            Debug.Log($"[Trafego] medindo o fluxo por {Atual.duracao:0} s…");
        }

        void Start()
        {
            t0 = Time.time; prox = t0;
            c0Ciclos = TrafegoCidade.CiclosDesfeitos; c0Rec = TrafegoCidade.Reciclagens; c0RecT = TrafegoCidade.ReciclagensTravados;
            c0RecL = TrafegoCidade.ReciclagensLonge; c0Cont = TrafegoCidade.Contornos; c0Buz = TrafegoCidade.Buzinas; c0Caixa = TrafegoCidade.CaixaSegurou;
            MontarNos();
            csv.AppendLine("t_s;ativos;parados_10s;pct_parados_10s;parados_10s_sem_espera_normal;pct_sem_espera_normal;trechos_com_fila;trechos_com_fila_sem_espera_normal;ciclos_desfeitos;reciclagens;reciclagens_travados;reciclagens_longe;contornos;buzinas;segurou_na_linha_caixa;maior_parado_s");
        }

        void Update()
        {
            // entradas nas conversões a cada quadro (a 1 amostra/s uma conversão curta passaria sem ser vista)
            var tr = TrafegoCidade.Instancia;
            if (tr != null)
                foreach (var m in tr.Motoristas)
                {
                    if (m == null || !m.isActiveAndEnabled) continue;
                    var a = m.Atual; anterior.TryGetValue(m, out var ant);
                    if (a != ant)
                    {
                        anterior[m] = a;
                        if (a != null && a.conexao && a.no >= 0 && nos.TryGetValue(a.no, out var n)) n.passaram++;
                    }
                }
            if (Time.time < prox) return;
            prox = Time.time + 1f;
            Amostra();
            if (Time.time - t0 >= duracao) { Gravar(); Destroy(gameObject); }
        }

        void Amostra()
        {
            var tr = TrafegoCidade.Instancia; if (tr == null) return;
            int ativos = 0, p10 = 0, p10Ruim = 0; float maior = 0f;
            filas.Clear(); filasRuins.Clear();
            foreach (var n in nos.Values)
            {
                n.simult = 0;
                if ((n.p - TrafegoCidade.Olho).sqrMagnitude < 80f * 80f) n.amostrasPerto++;
            }
            foreach (var m in tr.Motoristas)
            {
                if (m == null || !m.isActiveAndEnabled) continue;
                ativos++;
                {
                    var a0 = m.Atual; int k = NoDe(a0);
                    if (k >= 0 && nos.TryGetValue(k, out var no))
                    {
                        if (m.Parado > no.maiorParado) no.maiorParado = m.Parado;
                        if (a0.conexao && m.Parado > 3f) no.naCaixa++;
                        if (m.Parado > 10f) { no.parados10++; no.simult++; if (!m.EsperaLegitima()) no.ruins++; }
                    }
                }
                if (m.Parado > maior) { maior = m.Parado; if (m.Parado > maxParado) { maxParado = m.Parado; piorCarro = $"{m.name} ({m.MotivoParada}) em {m.pos.x:0},{m.pos.z:0}"; } }
                if (m.Parado <= 10f) continue;
                p10++; somaMotivo[(int)m.MotivoParada]++;
                bool normal = m.EsperaLegitima();
                if (!normal) p10Ruim++;
                var a = m.Atual; if (a == null) continue;
                filas[a] = (filas.TryGetValue(a, out var n) ? n : 0) + 1;
                if (!normal) filasRuins[a] = (filasRuins.TryGetValue(a, out var nr) ? nr : 0) + 1;
            }
            int nFilas = 0, nFilasRuins = 0;
            foreach (var kv in filas) if (kv.Value >= 3) nFilas++;
            foreach (var kv in filasRuins) if (kv.Value >= 3) { nFilasRuins++; trechosFilaRuimVistos.Add(kv.Key); }
            float pct = ativos > 0 ? 100f * p10 / ativos : 0f, pctRuim = ativos > 0 ? 100f * p10Ruim / ativos : 0f;
            foreach (var n in nos.Values) if (n.simult > n.picoSimult) n.picoSimult = n.simult;
            amostras++; somaAtivos += ativos; somaPct += pct; somaPctRuim += pctRuim;
            maxP10 = Mathf.Max(maxP10, p10); maxP10Ruim = Mathf.Max(maxP10Ruim, p10Ruim);
            maxFilas = Mathf.Max(maxFilas, nFilas); maxFilasRuins = Mathf.Max(maxFilasRuins, nFilasRuins);
            if (nFilasRuins > 0) amostrasComFilaRuim++;
            csv.AppendLine(string.Join(";", new[]
            {
                (Time.time - t0).ToString("0"), ativos.ToString(), p10.ToString(), pct.ToString("0.0"), p10Ruim.ToString(), pctRuim.ToString("0.0"),
                nFilas.ToString(), nFilasRuins.ToString(), (TrafegoCidade.CiclosDesfeitos - c0Ciclos).ToString(), (TrafegoCidade.Reciclagens - c0Rec).ToString(),
                (TrafegoCidade.ReciclagensTravados - c0RecT).ToString(), (TrafegoCidade.ReciclagensLonge - c0RecL).ToString(), (TrafegoCidade.Contornos - c0Cont).ToString(),
                (TrafegoCidade.Buzinas - c0Buz).ToString(), (TrafegoCidade.CaixaSegurou - c0Caixa).ToString(), maior.ToString("0")
            }));
        }

        void Gravar()
        {
            int n = Mathf.Max(1, amostras);
            var r = new StringBuilder();
            r.AppendLine($"Pipa Verse — medição do fluxo do trânsito ({System.DateTime.Now:dd/MM/yyyy HH:mm:ss}), {amostras} amostras de 1 s, hora do jogo {CicloDiaNoite.Hora:00.0} h");
            r.AppendLine($"carros ativos (média): {somaAtivos / (float)n:0.0}");
            r.AppendLine($"parados há mais de 10 s: média {somaPct / n:0.0} %, pico {maxP10} carros");
            r.AppendLine($"  …sem espera normal (não é sinal/PARE/cruzamento ocupado/pedestre): média {somaPctRuim / n:0.0} %, pico {maxP10Ruim} carros");
            r.AppendLine($"trechos com fila (≥ 3 parados > 10 s): pico {maxFilas}; sem espera normal: pico {maxFilasRuins}, em {amostrasComFilaRuim} de {amostras} amostras, {trechosFilaRuimVistos.Count} trechos diferentes");
            r.AppendLine($"ciclos de espera desfeitos: {TrafegoCidade.CiclosDesfeitos - c0Ciclos}");
            r.AppendLine($"reciclagens (fora da vista): {TrafegoCidade.Reciclagens - c0Rec} (travados {TrafegoCidade.ReciclagensTravados - c0RecT}, longe {TrafegoCidade.ReciclagensLonge - c0RecL})");
            r.AppendLine($"contornos de carro travado: {TrafegoCidade.Contornos - c0Cont}; buzinas: {TrafegoCidade.Buzinas - c0Buz}; esperas na linha para não bloquear o cruzamento: {TrafegoCidade.CaixaSegurou - c0Caixa}");
            r.AppendLine($"maior tempo parado: {maxParado:0} s — {piorCarro}");
            var mot = new StringBuilder("motivo dos parados > 10 s (soma das amostras): ");
            var nomes = System.Enum.GetNames(typeof(Motorista.Motivo));
            for (int i = 0; i < nomes.Length; i++) if (somaMotivo[i] > 0) mot.Append($"{nomes[i]} {somaMotivo[i]}  ");
            r.AppendLine(mot.ToString());
            // critério (observação, não veredito do jogo): fila sem espera normal que persiste = engarrafamento
            bool semEngarrafamento = maxFilasRuins == 0 || amostrasComFilaRuim <= amostras / 10;
            r.AppendLine(semEngarrafamento
                ? "RESULTADO: sem engarrafamento (nenhuma fila parada sem motivo de trânsito persistiu)"
                : "RESULTADO: houve fila parada sem motivo de trânsito em mais de 10 % das amostras — ver CSV e 'maior tempo parado'");
            RelatorioNos(r, n);
            var resumo = r.ToString();
            r.AppendLine();
            r.Append(csv);
            try
            {
                var pasta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
                Directory.CreateDirectory(pasta);
                var arq = Path.Combine(pasta, $"transito_fluxo_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt");
                File.WriteAllText(arq, r.ToString(), new UTF8Encoding(false));
                Debug.Log($"[Trafego] medição do fluxo gravada em {arq}\n{resumo}");
            }
            catch (System.Exception e) { Debug.LogWarning("[Trafego] medição do fluxo: não gravou o arquivo (" + e.Message + ")\n" + r); }
        }

        void RelatorioNos(StringBuilder r, int n)
        {
            r.AppendLine();
            r.AppendLine("POR CRUZAMENTO/ROTATÓRIA (carro·s = soma, 1 amostra/s; 'na caixa' = parado > 3 s DENTRO da conversão = sinal de engarrafamento)");
            r.AppendLine("nó   tipo  posição(x,z)   passaram  /min  parados>10s(carro·s)  sem_espera_normal  na_caixa  pico_simult  maior_parado_s  perto_câmera_%");
            var lista = new List<No>(nos.Values);
            lista.Sort((a, b) => (b.naCaixa * 3 + b.parados10).CompareTo(a.naCaixa * 3 + a.parados10));
            float min = Mathf.Max(1f, n) / 60f;
            int mostrados = 0;
            foreach (var x in lista)
            {
                bool mostrar = mostrados < 20 || x.rot || x.naCaixa > 0 || x.ruins > 0;
                if (!mostrar) continue;
                mostrados++;
                r.AppendLine($"{x.id,-4} {(x.rot ? "rot " : "cruz")}  {x.p.x,6:0},{x.p.z,-6:0}  {x.passaram,8}  {x.passaram / min,4:0}  {x.parados10,20}  {x.ruins,17}  {x.naCaixa,8}  {x.picoSimult,11}  {x.maiorParado,14:0}  {100f * x.amostrasPerto / Mathf.Max(1, n),14:0}");
            }
            int caixaRot = 0, caixaCruz = 0, ruimRot = 0, ruimCruz = 0;
            foreach (var x in lista) { if (x.rot) { caixaRot += x.naCaixa; ruimRot += x.ruins; } else { caixaCruz += x.naCaixa; ruimCruz += x.ruins; } }
            r.AppendLine($"total parado na caixa: rotatórias {caixaRot} carro·s, cruzamentos {caixaCruz} carro·s · sem espera normal: rotatórias {ruimRot}, cruzamentos {ruimCruz}");
        }

        void OnDestroy() { if (Atual == this) Atual = null; }
    }
}
