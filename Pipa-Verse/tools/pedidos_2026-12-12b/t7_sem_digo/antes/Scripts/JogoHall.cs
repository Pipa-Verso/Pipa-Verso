using PipaVerse.Demo;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// Hall da Fama (Praça do Vento) — 21/10/2026, Eduardo: "aqui no hall ele precisa apertar E para entrar e não atravessar a porta".
    /// As 6 folhas de vidro (Hall_porta_vidro_1a..3b) são sólidas na cena (BoxCollider até o topo do vão + NavMeshObstacle com
    /// recorte: tools/ue/rs/t12_hall_portas_aplicar.cs). Em cada uma das 3 portas há um "E entrar" na calçada do alpendre e um
    /// "E sair" do lado de dentro; os dois ficam a 1 m do plano da porta (z = 101,6), então o mais perto é sempre o do lado em que o
    /// jogador está. Mesma transição das lojas (escurece, aparece do outro lado). O Hall fica no próprio mapa: sol e céu continuam
    /// (como as lojas de vitrine), a câmera fica presa nas paredes (CameraInterior). O Digo que estiver junto entra/sai junto
    /// (com o recorte ele não atravessa mais a porta sozinho) e, na missão 1.4, segue para o ponto dele lá dentro.
    /// </summary>
    public partial class Jogo
    {
        const float HALL_PORTA_Z = 101.6f, HALL_FORA_Z = 100.6f, HALL_DENTRO_Z = 102.6f, HALL_ALCANCE = 2.2f;
        static readonly float[] HallPortasX = { 767.0f, 770.0f, 773.0f };
        Transform hallCorpo;
        bool dentroDoHall;
        /// <summary>Destino do SeguirDigo em andamento (JogoCapitulo1); null fora dele.</summary>
        Vector3? seguirDigoDestino;

        /// <summary>Chamado uma vez em IniciarDemo, junto com as lojas.</summary>
        void CriarPortasHall()
        {
            // 06/12/2026 (análise dos logs da compilação): no jogo compilado o Hall vem num setor do streaming (Perto/Medio), que
            // ainda não chegou quando a demo começa: o Find falhava e o Hall ficava SEM as portas "E entrar". Agora as portas são
            // criadas sempre (pontos fixos; chão de reserva 0,3 m = alpendre real 0,288) e o corpo do Hall é achado depois, só
            // quando o jogador está perto (AcharHallCorpo), porque o setor pode carregar e descarregar.
            AcharHallCorpo(true);
            for (int i = 0; i < HallPortasX.Length; i++)
            {
                float x = HallPortasX[i];
                // como as portas das lojas: ficam em interativosFachada (desligam enquanto o jogador está dentro de uma loja)
                interativosFachada.Add(Interativos.Criar($"hall_entrar_{i + 1}", new Vector3(x, ChaoHall(x, HALL_FORA_Z), HALL_FORA_Z), "entrar no Hall da Fama", HALL_ALCANCE, () => EntrarHall(x)));
                interativosFachada.Add(Interativos.Criar($"hall_sair_{i + 1}", new Vector3(x, ChaoHall(x, HALL_DENTRO_Z), HALL_DENTRO_Z), "sair do Hall da Fama", HALL_ALCANCE, () => SairHall(x)));
            }
            StartCoroutine(VigiarHall());
        }

        /// <summary>
        /// Ponto dentro do salão do Hall (térreo). 29/10/2026, medido no Play por raio: o vestíbulo das portas vai de x 764,75 a
        /// 775,25 (portas em z 101,6) e o salão de x 756,25 a 783,75 a partir da parede da frente (face de dentro em z 104,25). Antes
        /// era uma caixa só de x 746 a 784 desde z 101,6: os dois recantos da fachada do lado de FORA (x 756–764 e 776–784, z 101,6–104)
        /// contavam como "dentro" e ligavam a câmera de interior na calçada.
        /// </summary>
        static bool NoHall(Vector3 p) => p.z < 123.5f && p.y < 8f &&
            ((p.x > 764.75f && p.x < 775.25f && p.z > HALL_PORTA_Z) || (p.x > 756.25f && p.x < 783.75f && p.z > 104.1f));

        /// <summary>
        /// 21/10/2026 (verificador): a câmera de interior do Hall segue onde o jogador ESTÁ, não só o "E" da porta — save
        /// carregado com o jogador lá dentro, "Começar de novo", teleporte de cutscene ou do GPS: liga/desliga sozinha.
        /// Só desliga a câmera de interior se ela for a do Hall (não mexe na das lojas nem na do Prólogo).
        /// </summary>
        System.Collections.IEnumerator VigiarHall()
        {
            var espera = new WaitForSeconds(0.25f);
            while (true)
            {
                yield return espera;
                if (jogador == null || emTransicao || DentroDeLoja) continue;
                if (hallCorpo == null && !AcharHallCorpo(false)) continue;
                bool dentro = NoHall(jogador.Posicao);
                if (dentro && (!dentroDoHall || CameraInterior.SalaAtual != hallCorpo))
                {
                    if (CameraInterior.Ativo && CameraInterior.SalaAtual != hallCorpo) continue;   // outra sala (Prólogo) manda
                    dentroDoHall = true;
                    CameraInterior.Entrar(rig.camera, hallCorpo, false);
                }
                else if (!dentro && dentroDoHall)
                {
                    dentroDoHall = false;
                    if (CameraInterior.SalaAtual == hallCorpo) CameraInterior.Sair();
                }
            }
        }

        float hallProximaBusca;
        bool hallAchadoLogado;
        /// <summary>
        /// 06/12/2026: acha o Hall_corpo do setor carregado. GameObject.Find custa ~20 ms na cidade, então só procura com o jogador
        /// a menos de 80 m do Hall e no máximo a cada 2 s (forcar ignora o intervalo: início e passagem pela porta).
        /// </summary>
        bool AcharHallCorpo(bool forcar)
        {
            if (hallCorpo != null) return true;
            if (!forcar)
            {
                if (Time.time < hallProximaBusca || jogador == null) return false;
                hallProximaBusca = Time.time + 2f;
                var p = jogador.Posicao;
                if (Mathf.Abs(p.x - 770f) > 80f || Mathf.Abs(p.z - 112f) > 80f) return false;
            }
            var corpo = GameObject.Find("Hall_corpo");
            if (corpo != null)
            {
                hallCorpo = corpo.transform;
                if (!hallAchadoLogado) { hallAchadoLogado = true; Debug.Log("[Hall] portas do Hall prontas (Hall_corpo achado)"); }
            }
            return hallCorpo != null;
        }

        /// <summary>Chão de verdade (alpendre 0,288 / piso do Hall 0,298) no ponto.</summary>
        static float ChaoHall(float x, float z) =>
            Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0.3f;

        void EntrarHall(float x) => AtravessarPortaHall(x, true);
        void SairHall(float x) => AtravessarPortaHall(x, false);

        void AtravessarPortaHall(float x, bool entrando)
        {
            if (emTransicao || DentroDeLoja || jogador.congelado) return;
            float zDestino = entrando ? HALL_DENTRO_Z + 0.1f : HALL_FORA_Z - 0.1f;
            var destino = new Vector3(x, ChaoHall(x, zDestino) + 0.02f, zDestino);
            var frente = entrando ? Vector3.forward : Vector3.back;
            // o Digo junto (até 12 m) atravessa com o jogador: com a porta recortada no NavMesh ele não passa sozinho.
            // Na missão 1.4 (SeguirDigo com destino do outro lado da porta) ele vai junto a QUALQUER distância — senão ficava
            // preso do lado de fora e a missão não andava (verificador 21/10/2026).
            var d = missao != null ? missao.digo : null;
            bool digoDoLadoDeCa = d != null && NoHall(d.transform.position) != entrando;
            bool missaoDoOutroLado = seguirDigoDestino is Vector3 alvoM && NoHall(alvoM) == entrando;
            bool missaoDeCa = seguirDigoDestino is Vector3 alvoC && NoHall(alvoC) != entrando;   // o ponto dele é deste lado: fica
            bool levarDigo = d != null && d.gameObject.activeInHierarchy && digoDoLadoDeCa && !missaoDeCa
                && (missaoDoOutroLado || Vector3.Distance(d.transform.position, jogador.Posicao) < 12f);
            StartCoroutine(Transicao(() =>
            {
                if (entrando) pipa.Guardar();   // igual às lojas
                jogador.Teleportar(destino);
                jogador.Virar(Tri.YawDe(frente));
                rig.yaw = Mathf.Atan2(frente.x, -frente.z);
                rig.pitch = 0.1f;
                dentroDoHall = entrando;
                if (entrando && (hallCorpo != null || AcharHallCorpo(true))) CameraInterior.Entrar(rig.camera, hallCorpo, false);   // no mapa: céu e sol ficam
                else CameraInterior.Sair();
                if (levarDigo) LevarDigoPelaPortaHall(d, destino + new Vector3(x < 772f ? 1.0f : -1.0f, 0f, entrando ? 0.5f : -0.5f));
            }));
        }

        void LevarDigoPelaPortaHall(PersonagemMovel d, Vector3 ponto)
        {
            if (NavMesh.SamplePosition(ponto, out var h, 1.5f, NavMesh.AllAreas)) ponto = h.position;
            if (d.agente != null && d.agente.isOnNavMesh) d.agente.Warp(ponto); else d.transform.position = ponto;
            d.OlharPara(jogador.Posicao);
            // missão 1.4 ("Entre no Hall com o Digo"): lá dentro ele segue para o ponto dele
            if (d.agente != null && seguirDigoDestino is Vector3 alvo && Vector3.Distance(ponto, alvo) > 1.6f && (alvo.z > HALL_PORTA_Z) == (ponto.z > HALL_PORTA_Z))
                d.Ir(alvo, 3.0f);
        }
    }
}
