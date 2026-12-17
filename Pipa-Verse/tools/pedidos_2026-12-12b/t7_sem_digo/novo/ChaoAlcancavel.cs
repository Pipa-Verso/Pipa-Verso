using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 21/10/2026 (bug "o cachorro não pega a pipa; a pipa some e só o feixe de luz vai para longe, em lugares onde o cachorro
    /// jamais iria"): o NavMesh da cidade é assado com TODOS os colisores do cenário (Editor/NavMeshBairros.cs: CollectSources
    /// na MascaraCenario), então telhados, lajes e marquises também viram "chão andável". Os pontos do mandado em
    /// Resources/Historia/pontos.json têm altura fixa (y = 6,0) e o NavMesh.SamplePosition de 6–10 m pegava o ponto andável mais
    /// perto em 3D — que pode ser uma laje/telhado — e a pipa, o cão e o feixe iam para cima das casas.
    /// Aqui fica a regra única "ponto alcançável a pé": chão de verdade (o colisor mais baixo naquele x,z — nada embaixo),
    /// fora d'água, no NavMesh e com caminho COMPLETO a partir de quem anda a pé (o jogador). Classe estática (sem MonoBehaviour).
    /// </summary>
    public static class ChaoAlcancavel
    {
        /// <summary>Folga (m) entre o ponto e o chão mais baixo embaixo dele para contar como chão (não laje/telhado).</summary>
        public const float TOL_CHAO = 0.6f;
        /// <summary>Raio padrão (m) para procurar o ponto alcançável em volta do ponto pedido.</summary>
        public const float RAIO_PADRAO = 25f;
        /// <summary>Distância máxima (m) do ponto pedido até quem anda a pé: mais longe que isto, o ponto é trazido para perto.</summary>
        public const float LONGE_DEMAIS = 90f;

        static readonly RaycastHit[] hits = new RaycastHit[48];
        static NavMeshPath caminho;
        static readonly float[] aneis = { 0f, 1f, 2f, 3.5f, 5f, 7f, 9.5f, 12.5f, 16f, 20f, 25f, 32f, 40f };
        const int DIRECOES = 12;
        const int MAX_CAMINHOS = 80;   // limite de CalculatePath por busca (custo)

        /// <summary>Chão mais baixo do cenário em (x, z): o último colisor que um raio de cima para baixo atravessa.</summary>
        public static bool ChaoMaisBaixo(float x, float z, float topo, out Vector3 chao)
        {
            chao = default;
            int n = Physics.RaycastNonAlloc(new Vector3(x, topo, z), Vector3.down, hits, topo + 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            if (n <= 0) return false;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < n; i++) if (hits[i].point.y < menor) { menor = hits[i].point.y; chao = hits[i].point; }
            return true;
        }

        /// <summary>Verdadeiro se p está num chão de verdade (nada embaixo dele: não é laje, telhado, marquise, copa) e fora d'água.</summary>
        public static bool EhChao(Vector3 p)
        {
            // 21/10/2026 (Play): a Vila fica em patamares de pedra a 6 m em cima do gramado da cidade, então "o colisor mais
            // baixo" reprovava a Vila inteira. Agora vale a superfície logo embaixo do ponto, desde que não seja laje/telhado.
            if (!Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 1.5f + TOL_CHAO, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return false;
            if (EhCobertura(h.collider.name)) return false;
            if (!CeuAberto(h.point)) return false;
            var agua = AguaMundo.Nivel(p);
            return !(agua.HasValue && agua.Value > p.y - 0.05f);
        }

        static readonly string[] coberturas = { "_Laje", "Telhad", "Telha", "Cobertura", "Marquise", "Toldo", "Cubierta", "Roof" };

        /// <summary>Nome de colisor de laje/telhado/cobertura (onde ninguém anda a pé).</summary>
        static bool EhCobertura(string nome)
        {
            foreach (var c in coberturas) if (nome.IndexOf(c, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>Ponto de quem anda a pé (jogador) no NavMesh, para medir se um destino é alcançável.</summary>
        public static bool NoNavMesh(Vector3 p, float raio, out Vector3 r)
        {
            if (NavMesh.SamplePosition(p, out var h, raio, NavMesh.AllAreas)) { r = h.position; return true; }
            r = p; return false;
        }

        /// <summary>Há caminho completo a pé de "de" (já no NavMesh) até "ate" (já no NavMesh)?</summary>
        public static bool TemCaminho(Vector3 de, Vector3 ate)
        {
            if (caminho == null) caminho = new NavMeshPath();
            return NavMesh.CalculatePath(de, ate, NavMesh.AllAreas, caminho) && caminho.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>
        /// Ponto ALCANÇÁVEL A PÉ mais perto de <paramref name="desejado"/>, procurado em anéis até <paramref name="raio"/> m.
        /// Sempre: no NavMesh (no mesmo andar da superfície), fora d'água, com céu aberto em cima (a pipa cai do céu: nada de
        /// dentro de casa nem embaixo de marquise) e com caminho COMPLETO a partir de <paramref name="aPe"/> (quem vai a pé: o
        /// jogador, ou o portão para o cão). Preferência 1: chão de verdade (EhChao — nada embaixo: não é laje/telhado).
        /// Preferência 2 (se a 1 não achar nada no raio): a superfície alcançável MAIS BAIXA naquele x,z — continua sendo um lugar
        /// aonde se chega andando. Ponto pedido longe demais de quem anda (&gt; LONGE_DEMAIS) é puxado para perto antes.
        /// Sem nada: o chão alcançável mais perto de quem anda (a pipa "cai perto"); por último, o próprio ponto.
        /// </summary>
        public static Vector3 PontoAPe(Vector3 desejado, Vector3 aPe, float raio = RAIO_PADRAO)
        {
            bool temRef = NoNavMesh(aPe, 3f, out var refNav);
            var rel = desejado - aPe; rel.y = 0f;
            if (rel.magnitude > LONGE_DEMAIS) desejado = new Vector3(aPe.x, desejado.y, aPe.z) + rel.normalized * LONGE_DEMAIS;
            if (Achar(desejado, temRef, refNav, raio, out var p)) return p;
            // nada alcançável em volta do ponto pedido: cai perto de quem anda a pé
            if (temRef && Achar(aPe, true, refNav, 12f, out p)) return p;
            return temRef ? refNav : desejado;
        }

        static bool CeuAberto(Vector3 p) =>
            !Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 40f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);

        static bool Achar(Vector3 centro, bool temRef, Vector3 refNav, float raio, out Vector3 achado)
        {
            achado = centro;
            float topo = Mathf.Max(centro.y, refNav.y) + 60f;
            int caminhos = 0;
            bool temReserva = false; Vector3 reserva = centro;
            float giro = UnityEngine.Random.value * 360f;
            var ys = new System.Collections.Generic.List<Vector3>(8);
            foreach (float r in aneis)
            {
                if (r > raio) break;
                int dirs = r <= 0f ? 1 : DIRECOES;
                for (int k = 0; k < dirs; k++)
                {
                    var dir = Quaternion.Euler(0f, giro + k * (360f / DIRECOES), 0f) * Vector3.forward;
                    var xz = centro + dir * r;
                    // todas as superfícies neste x,z, de baixo para cima
                    int n = Physics.RaycastNonAlloc(new Vector3(xz.x, topo, xz.z), Vector3.down, hits, topo + 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    if (n <= 0) continue;
                    ys.Clear(); for (int i = 0; i < n; i++) ys.Add(hits[i].point);
                    ys.Sort((a, b) => a.y.CompareTo(b.y));
                    for (int i = 0; i < ys.Count; i++)
                    {
                        var sup = ys[i];
                        var agua = AguaMundo.Nivel(sup);
                        if (agua.HasValue && agua.Value > sup.y - 0.05f) continue;                // água: não
                        if (!NavMesh.SamplePosition(sup, out var h, 0.8f, NavMesh.AllAreas)) continue;
                        if (Mathf.Abs(h.position.y - sup.y) > 0.5f) continue;                    // o NavMesh achado é outro andar
                        if (!CeuAberto(h.position)) continue;                                    // dentro de casa / embaixo de marquise
                        if (temRef)
                        {
                            if (++caminhos > MAX_CAMINHOS) { if (temReserva) achado = reserva; return temReserva; }
                            if (!TemCaminho(refNav, h.position)) continue;                       // ilha sem acesso a pé (telhado solto)
                        }
                        bool chaoDeVerdade = i == 0 || sup.y - ys[0].y <= TOL_CHAO;
                        if (chaoDeVerdade) { achado = h.position; return true; }                 // preferência 1: o mais perto
                        if (!temReserva) { temReserva = true; reserva = h.position; }            // preferência 2: guarda o mais perto
                        break;                                                                   // neste x,z, a mais baixa alcançável basta
                    }
                }
            }
            if (temReserva) achado = reserva;
            return temReserva;
        }

        /// <summary>Superfície logo abaixo de p (para o anel do feixe ficar embaixo da pipa que cai, não no telhado mais alto).</summary>
        public static Vector3 Embaixo(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, out var h, 200f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point : p;
        }
    }
}
