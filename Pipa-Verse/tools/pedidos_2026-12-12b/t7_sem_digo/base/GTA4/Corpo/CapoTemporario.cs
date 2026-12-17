using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // Atropelamento de frente: o carro do trânsito só tem uma CAIXA (BoxCollider do para-choque, 35 cm, até o teto). Uma caixa
    // não tem capô — o corpo bateria numa parede da altura do teto. Por PAtropelamento.tempoCapo segundos o corpo físico ignora
    // a caixa e encontra, no lugar dela, a forma do carro: capô (frente, até a altura do capô), para-brisa inclinado e cabine.
    // Os colisores ficam na camada do corpo ativo (13), que só colide com ela mesma e com o cenário: nenhum outro personagem,
    // raio da IA ou do trânsito os enxerga (todos pulam colisor com Rigidbody ou estão em camadas ignoradas).
    // Ônibus/van (capô acima de alturaMaxCapo): não cria — o impacto é de frente chapada (o corpo é jogado para a frente).
    // 15/10 (conserto do atropelamento travando): o capô é PREPARADO quando o carro ainda está a < 0,45 s da pessoa (previsão do
    // NMBrace) e fica guardado desligado no carro; no impacto só liga (sem criar objetos, sem RaycastAll, sem GetComponent em
    // laço) e, passado o tempo, desliga em vez de ser destruído.
    public class CapoTemporario : MonoBehaviour
    {
        float fim;
        bool semCapo;                 // carro alto (ônibus/van): preparado, mas não há capô
        Collider[] doCarro;           // colisores do carro (guardados na preparação)
        readonly List<(Collider a, Collider b)> ignorados = new List<(Collider, Collider)>(64);
        static readonly RaycastHit[] hitsBuf = new RaycastHit[8];

        /// <summary>Prepara (1× por carro) o capô desligado. Chamar antes do impacto (previsão &lt; 0,45 s). Devolve null se não há caixa.</summary>
        public static CapoTemporario Preparar(GameObject carro, int camada, PAtropelamento at)
        {
            if (carro == null) return null;
            var capo = carro.GetComponentInChildren<CapoTemporario>(true);
            if (capo != null) return capo;
            var bc = carro.GetComponent<BoxCollider>() ?? carro.GetComponentInChildren<BoxCollider>();
            if (bc == null) return null;
            var t = bc.transform;
            var c = bc.center; var s = bc.size;
            float baixo = c.y - s.y * 0.5f, teto = c.y + s.y * 0.5f;
            float capoLocal = baixo + (teto - baixo) * at.alturaCapoFracao;

            var go = new GameObject("CA_Capo");
            go.layer = camada;
            go.transform.SetParent(t, false);
            go.SetActive(false);
            capo = go.AddComponent<CapoTemporario>();
            capo.doCarro = carro.GetComponentsInChildren<Collider>(true);
            // altura do capô acima do chão (m do mundo)
            float yCapo = t.TransformPoint(new Vector3(c.x, capoLocal, c.z)).y;
            float yChao = ChaoSob(t.TransformPoint(c), carro.transform);
            if (yCapo - yChao > at.alturaMaxCapo) { capo.semCapo = true; return capo; }

            float frente = c.z + s.z * 0.5f, tras = c.z - s.z * 0.5f;
            float compCapo = s.z * at.comprimentoCapoFracao;
            float zCapoFim = frente - compCapo;
            // capô
            var bCapo = go.AddComponent<BoxCollider>();
            bCapo.center = new Vector3(c.x, (baixo + capoLocal) * 0.5f, frente - compCapo * 0.5f);
            bCapo.size = new Vector3(s.x, capoLocal - baixo, compCapo);
            // para-brisa: rampa do fim do capô até o teto, com a inclinação dada (graus sobre a horizontal)
            float subida = teto - capoLocal;
            float corrida = Mathf.Min(subida / Mathf.Tan(Mathf.Max(10f, at.inclinacaoParabrisa) * Mathf.Deg2Rad), (zCapoFim - tras) * 0.6f);
            var a = new Vector3(c.x, capoLocal, zCapoFim); var b = new Vector3(c.x, teto, zCapoFim - corrida);
            var pb = new GameObject("parabrisa"); pb.layer = go.layer; pb.transform.SetParent(go.transform, false);
            pb.transform.localPosition = (a + b) * 0.5f - Vector3.up * 0.05f;
            pb.transform.localRotation = Quaternion.LookRotation(a - b, Vector3.up);
            var bPb = pb.AddComponent<BoxCollider>(); bPb.size = new Vector3(s.x, 0.1f, (a - b).magnitude);
            // cabine/teto: do topo do para-brisa até a traseira
            var bCab = go.AddComponent<BoxCollider>();
            float zCab = zCapoFim - corrida;
            bCab.center = new Vector3(c.x, (baixo + teto) * 0.5f, (zCab + tras) * 0.5f);
            bCab.size = new Vector3(s.x, teto - baixo, Mathf.Max(0.1f, zCab - tras));
            return capo;
        }

        /// <summary>No impacto: liga o capô (preparado antes; se não foi, prepara agora) e faz o corpo ignorar a caixa do carro.</summary>
        public static bool Criar(GameObject carro, CorpoAtivo corpo, PAtropelamento at)
        {
            if (carro == null || corpo == null) return false;
            var capo = Preparar(carro, corpo.Camada, at);
            if (capo == null || capo.semCapo) return false;
            capo.Ligar(corpo, at);
            return true;
        }

        void Ligar(CorpoAtivo corpo, PAtropelamento at)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            fim = Mathf.Max(fim, Time.time + at.tempoCapo);
            // o corpo deixa de ver a caixa do carro (e qualquer outro colisor dele que não seja o capô) por tempoCapo
            var corpoCols = corpo.Colisores();
            for (int i = 0; i < doCarro.Length; i++)
            {
                var k = doCarro[i];
                if (k == null || k.isTrigger || k.transform.IsChildOf(transform)) continue;
                for (int j = 0; j < corpoCols.Length; j++)
                {
                    var p = corpoCols[j]; if (p == null) continue;
                    Physics.IgnoreCollision(p, k, true); ignorados.Add((p, k));
                }
            }
        }

        static float ChaoSob(Vector3 p, Transform carro)
        {
            int n = Physics.RaycastNonAlloc(p, Vector3.down, hitsBuf, 6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            float melhor = p.y - 1f; float dist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = hitsBuf[i];
                if (h.collider.transform.IsChildOf(carro) || h.collider.attachedRigidbody != null) continue;
                if (h.distance < dist) { dist = h.distance; melhor = h.point.y; }
            }
            return melhor;
        }

        void Update()
        {
            if (Time.time < fim) return;
            for (int i = 0; i < ignorados.Count; i++) { var (a, b) = ignorados[i]; if (a != null && b != null) Physics.IgnoreCollision(a, b, false); }
            ignorados.Clear();
            gameObject.SetActive(false);          // fica guardado no carro para o próximo atropelamento
        }
    }
}
