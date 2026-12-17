using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>Carro do teste medido: caixa de carro (1,8 × 1,44 × 4,3 m) cinemática andando reto a velocidade constante.</summary>
    [DefaultExecutionOrder(-100)]
    public class CarroDeTeste : MonoBehaviour, IVelocidadeVeiculo
    {
        public Vector3 velocidade; public float percursoMax = 22f;
        Rigidbody rb; Vector3 inicio;
        public Vector3 VelocidadeMundo => velocidade;
        void Awake() { rb = GetComponent<Rigidbody>(); inicio = transform.position; }
        void FixedUpdate()
        {
            if ((rb.position - inicio).sqrMagnitude > percursoMax * percursoMax) velocidade = Vector3.zero;
            if (velocidade != Vector3.zero) rb.MovePosition(rb.position + velocidade * Time.fixedDeltaTime);
        }
    }

    /// <summary>
    /// Teste numérico de Play do atropelamento a 40 km/h no jogador (menu "Pipa Verse/GTA4/Corpo Ativo/Teste medido: atropelamento
    /// 40 km/h"). Grava em &lt;projeto&gt;/Logs/teste_atropelamento_*.txt:
    ///  • passo/quadro do CONTATO (medido aqui, por conta própria: caixa do carro × ossos do corpo) × passo/quadro do IMPULSO
    ///    (gravado pelo CorpoAtivo) — têm de ser o MESMO passo físico; e o 1º passo em que o corpo físico já se move com o carro;
    ///  • brace: quanto tempo antes do impacto (tem de ser &lt; 0,45 s);
    ///  • ms de CPU por quadro dos scripts do corpo (médio/máx/quadros acima de 1 ms) e bytes alocados por quadro;
    ///  • pior ângulo por junta (física e visível) contra a tabela da lei;
    ///  • se alguma escala de osso (ou comprimento) mudou;
    ///  • montagens de esqueleto no quadro do evento (tem de ser 0: pré-montado).
    /// </summary>
    [DefaultExecutionOrder(20000)]
    public class TesteAtropelamentoMedido : MonoBehaviour
    {
        enum Fase { Preparando, Correndo, Depois, Fim }
        Fase fase; float tFase, tTotal;
        GameObject jogador; CorpoAtivo corpo; CarroDeTeste carro; BoxCollider caixa;
        float velocidade = 11.11f;
        // medidas
        float passoContato = -1f; int quadroContato = -1; float folgaContato; int passosFixos, passoIdxContato = -1, passoIdxImpulso = -1, passoIdxMovimento = -1;
        float passoMovimento = -1f; int montagensAntes;
        Transform[] todos; Vector3[] escala0, pos0; bool[] ehHumano;
        float maxDifEscala, maxDifComprimento; string ossoEscala = "—", ossoComprimento = "—";
        int quadrosDepois; float msMaxQuadroTotal;

        public static TesteAtropelamentoMedido Iniciar(GameObject jogador, float velocidadeMs = 11.11f)
        {
            var go = new GameObject("TesteAtropelamentoMedido");
            var t = go.AddComponent<TesteAtropelamentoMedido>();
            t.jogador = jogador; t.velocidade = velocidadeMs;
            t.corpo = CorpoAtivo.De(jogador, true);
            if (t.corpo != null && !t.corpo.Montado) t.corpo.PedirMontagem(true);
            return t;
        }

        void Update()
        {
            tFase += Time.deltaTime; tTotal += Time.deltaTime;
            if (corpo == null || jogador == null) { Debug.LogWarning("Teste medido: sem jogador/corpo ativo"); Destroy(gameObject); return; }
            switch (fase)
            {
                case Fase.Preparando:
                    // espera o esqueleto pré-montado (fila: 1 por quadro) e a calibração dos músculos, no máximo 6 s
                    if ((corpo.Montado && corpo.MusculosProntos && tFase > 0.5f) || tFase > 6f)
                    {
                        if (!corpo.Montado) { Escrever("o esqueleto físico não foi montado em 6 s"); return; }
                        CriarCarro(); fase = Fase.Correndo; tFase = 0f;
                    }
                    break;
                case Fase.Correndo:
                    if (corpo.PassoImpulso >= 0f && corpo.PassoImpulso >= inicioCorrida) { fase = Fase.Depois; tFase = 0f; }
                    else if (tFase > 6f) Escrever("o carro passou e não houve impulso de atropelamento");
                    break;
                case Fase.Depois:
                    if (tFase > 5f) Escrever(null);
                    break;
            }
        }

        float inicioCorrida;
        void CriarCarro()
        {
            var raiz = jogador.transform;
            var fw = raiz.forward; fw.y = 0f; fw.Normalize();
            var go = new GameObject("CarroDeTeste_Atropelamento");
            go.transform.SetPositionAndRotation(raiz.position + fw * 9f, Quaternion.LookRotation(-fw, Vector3.up));
            caixa = go.AddComponent<BoxCollider>(); caixa.center = new Vector3(0f, 0.72f, 0f); caixa.size = new Vector3(1.8f, 1.44f, 4.3f);
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None;
            carro = go.AddComponent<CarroDeTeste>(); carro.velocidade = -fw * velocidade;
            go.AddComponent<AtropelamentoTrafego>();
            // medições a partir daqui
            corpo.ZerarMedicoes(); corpo.MedirAlocacao = true;
            montagensAntes = CorpoAtivo.MontagensNoEvento;
            inicioCorrida = Time.fixedTime;
            var anim = corpo.AnimatorVisivel;
            todos = anim.transform.GetComponentsInChildren<Transform>(true);
            escala0 = new Vector3[todos.Length]; pos0 = new Vector3[todos.Length]; ehHumano = new bool[todos.Length];
            for (int i = 0; i < todos.Length; i++) { escala0[i] = todos[i].localScale; pos0[i] = todos[i].localPosition; }
            for (int b = 0; b < (int)HumanBodyBones.LastBone; b++)
            {
                if (b == (int)HumanBodyBones.Hips) continue;
                var t = anim.GetBoneTransform((HumanBodyBones)b); if (t == null) continue;
                int k = Array.IndexOf(todos, t); if (k >= 0) ehHumano[k] = true;
            }
        }

        void FixedUpdate()
        {
            if (fase != Fase.Correndo && fase != Fase.Depois) return;
            passosFixos++;
            if (carro == null || caixa == null || corpo == null || !corpo.Montado) return;
            // CONTATO medido aqui, por conta própria: caixa do carro AGORA + v·dt contra os ossos do corpo (raio de cada parte)
            if (passoContato < 0f)
            {
                var t = caixa.transform; var centro = t.TransformPoint(caixa.center); var meia = caixa.size * 0.5f;
                var dir = carro.velocidade.normalized; float v = carro.velocidade.magnitude;
                float folga = float.MaxValue;
                for (int i = 0; i < corpo.NumPartes; i++)
                {
                    var o = corpo.OssoDaParte(i); float r = corpo.RaioDaParte(i);
                    var l = t.InverseTransformDirection(o.position - centro);
                    if (Mathf.Abs(l.x) > meia.x + r || Mathf.Abs(l.y) > meia.y + r) continue;
                    folga = Mathf.Min(folga, Vector3.Dot(o.position - centro, dir) - meia.z - r);
                }
                if (v > 0.5f && folga <= v * Time.fixedDeltaTime + 0.01f)
                { passoContato = Time.fixedTime; quadroContato = Time.frameCount; folgaContato = folga; passoIdxContato = passosFixos; }
            }
            if (corpo.PassoImpulso >= inicioCorrida && passoIdxImpulso < 0 && Mathf.Approximately(corpo.PassoImpulso, Time.fixedTime)) passoIdxImpulso = passosFixos;
            // 1º passo em que os corpos rígidos já andam com o carro (o impulso entrou na simulação)
            if (passoMovimento < 0f && corpo.PassoImpulso >= inicioCorrida)
            {
                foreach (var c in corpo.Colisores())
                {
                    var rb = c != null ? c.attachedRigidbody : null;
                    if (rb != null && !rb.isKinematic && Vector3.Dot(rb.linearVelocity, carro.velocidade.normalized) > 0.5f * velocidade)
                    { passoMovimento = Time.fixedTime; passoIdxMovimento = passosFixos; break; }
                }
            }
        }

        void LateUpdate()
        {
            if ((fase != Fase.Correndo && fase != Fase.Depois) || todos == null) return;
            if (fase == Fase.Depois) quadrosDepois++;
            msMaxQuadroTotal = Mathf.Max(msMaxQuadroTotal, corpo.MsUltimoQuadro);
            for (int i = 0; i < todos.Length; i++)
            {
                var t = todos[i]; if (t == null) continue;
                float de = (t.localScale - escala0[i]).magnitude;
                if (de > maxDifEscala) { maxDifEscala = de; ossoEscala = t.name; }
                if (ehHumano[i])
                {
                    float dc = Mathf.Abs(t.localPosition.magnitude - pos0[i].magnitude);
                    if (dc > maxDifComprimento) { maxDifComprimento = dc; ossoComprimento = t.name; }
                }
            }
        }

        void Escrever(string falha)
        {
            fase = Fase.Fim;
            var sb = new StringBuilder();
            sb.AppendLine($"TESTE MEDIDO — atropelamento a {velocidade * 3.6f:F0} km/h no jogador ({DateTime.Now:dd/MM/yyyy HH:mm:ss})");
            sb.AppendLine($"Unity {Application.unityVersion} · passo físico {Time.fixedDeltaTime * 1000f:F1} ms · avatar {(corpo != null && corpo.AnimatorVisivel != null ? corpo.AnimatorVisivel.name : "?")}");
            if (falha != null) sb.AppendLine("FALHOU: " + falha);
            sb.AppendLine();
            sb.AppendLine("1) CONTATO × IMPULSO (tem de ser o mesmo passo físico)");
            sb.AppendLine($"   contato (medido pelo teste)   : passo fixedTime {passoContato:F3} s · quadro {quadroContato} · nº do passo {passoIdxContato} · folga no início do passo {folgaContato * 100f:F1} cm");
            sb.AppendLine($"   contato (detector do carro)   : passo fixedTime {RegistroAtropelamento.PassoContato:F3} s · quadro {RegistroAtropelamento.QuadroContato} · folga {RegistroAtropelamento.FolgaNoPasso * 100f:F1} cm");
            sb.AppendLine($"   impulso (CorpoAtivo.Atropelar): passo fixedTime {corpo.PassoImpulso:F3} s · quadro {corpo.QuadroImpulso} · nº do passo {passoIdxImpulso} · dentro do FixedUpdate: {(corpo.ImpulsoNoPassoFisico ? "sim" : "NÃO")}");
            sb.AppendLine($"   corpo já andando com o carro  : passo fixedTime {passoMovimento:F3} s · nº do passo {passoIdxMovimento}");
            bool mesmo = passoContato >= 0f && Mathf.Approximately(passoContato, corpo.PassoImpulso);
            sb.AppendLine($"   MESMO PASSO FÍSICO: {(mesmo ? "SIM" : "NÃO")}  (diferença {(corpo.PassoImpulso - passoContato) * 1000f:F1} ms)");
            sb.AppendLine($"   brace (NMBrace) pedido {(RegistroAtropelamento.TtcApoio >= 0f ? $"{RegistroAtropelamento.TtcApoio:F3} s antes do impacto previsto (limite 0,45 s)" : "— (não houve)")}");
            sb.AppendLine($"   montagens de esqueleto no evento durante o teste: {CorpoAtivo.MontagensNoEvento - montagensAntes} (tem de ser 0 — pré-montado)");
            sb.AppendLine();
            sb.AppendLine("2) CPU dos scripts do corpo (FixedUpdate + LateUpdate, por quadro, só com o corpo acordado)");
            sb.AppendLine($"   médio {corpo.MsMedio:F3} ms · máximo {corpo.MsMax:F3} ms · {corpo.QuadrosMedidos} quadros · acima de {corpo.P.desempenho.msMaxPorCorpo} ms: {corpo.QuadrosAcimaDoOrcamento}");
            sb.AppendLine($"   pior quadro por etapa (ms): {corpo.PiorQuadroEtapas}");
            sb.AppendLine($"   memória alocada por quadro pelo corpo: máximo {corpo.BytesMax} bytes (tem de ser 0 fora do quadro do impacto)");
            sb.AppendLine();
            sb.AppendLine("3) PIOR ÂNGULO POR JUNTA (flex / torção / lado) — física e visível — e o limite da lei");
            for (int i = 1; i < corpo.NumPartes; i++)
            {
                var L = LimitesAnatomicos.Tabela[i]; var f = corpo.PiorFisica(i); var v = corpo.PiorVisivel(i);
                string lim = L.ombro ? $"cone atrás ≤{LimitesAnatomicos.OMBRO_TRAS} cruza ≤{LimitesAnatomicos.OMBRO_CRUZA} ±{L.torcao}" : $"{L.flexMin}…{L.flexMax} ±{L.torcao} ±{L.lateral}";
                bool okV = L.Dentro(v, 0.6f);
                sb.AppendLine($"   {(ParteCorpo)i,-11} física {f.x,6:F1} {f.y,6:F1} {f.z,6:F1} (quadros fora {corpo.ForaFisica(i)}) | visível {v.x,6:F1} {v.y,6:F1} {v.z,6:F1} (quadros fora {corpo.ForaVisivel(i)}) {(okV ? "OK" : "FORA")} | lei {lim}");
            }
            sb.AppendLine();
            sb.AppendLine("4) ESCALA / COMPRIMENTO DOS OSSOS (só rotações podem mudar)");
            sb.AppendLine($"   maior mudança de escala local: {maxDifEscala:F5} ({ossoEscala}) → {(maxDifEscala < 1e-4f ? "NENHUMA ESCALA MUDOU" : "ESCALA MUDOU")}");
            sb.AppendLine($"   maior mudança de comprimento de osso humanoide: {maxDifComprimento * 1000f:F2} mm ({ossoComprimento})");
            sb.AppendLine();
            sb.AppendLine("5) TEMPOS DA QUEDA (comparar com as fichas do GTA IV)");
            sb.AppendLine("   " + corpo.RelatorioQueda());
            sb.AppendLine();
            sb.AppendLine("6) PROTEÇÃO POR MÚSCULOS (2ª camada da lei na pose visível)");
            sb.AppendLine(corpo.RelatorioMusculos());
            sb.AppendLine();
            sb.AppendLine(corpo.ConferirJuntasMontadas());
            LimitesAnatomicos.ConferirLei(out var lei); sb.AppendLine(lei);

            string pasta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
            Directory.CreateDirectory(pasta);
            string arq = Path.Combine(pasta, $"teste_atropelamento_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            File.WriteAllText(arq, sb.ToString(), new UTF8Encoding(true));
            Debug.Log($"Teste medido do atropelamento gravado em {arq}\n" + sb);
            corpo.MedirAlocacao = false;
            if (carro != null) Destroy(carro.gameObject);
            Destroy(gameObject);
        }
    }
}
