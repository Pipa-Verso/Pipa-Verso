using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse
{
    /// <summary>
    /// 02/12/2026 (lote 02/12, item 05 — Eduardo: "Toda vez que alguém corta a minha pipa ela vai parar fora do mapa"): a pipa do
    /// jogador cortada (avoada) cai SEMPRE dentro da cidade, num lugar aonde se chega a pé.
    /// <list type="number">
    /// <item>Avoada (<see cref="PassoCortada"/>): não passa da borda da cidade (retângulo que envolve os bairros, menos
    /// <see cref="CidadeMargem"/>): na borda a velocidade para fora é zerada e ela segue descendo rente à borda. Se passar do chão
    /// (nenhum colisor embaixo, abaixo de <see cref="CidadeYMin"/>), pousa no chão alcançável mais perto.</item>
    /// <item>Pousou (<see cref="PousoNaCidade"/>): fica onde caiu só se for dentro de um bairro, fora d'água, no NavMesh daquele andar
    /// e com caminho COMPLETO a pé desde o jogador. Senão vai para o chão alcançável mais perto do ponto (NavMesh até 40 m, chão de
    /// verdade, com caminho) e, sem nada, para o <see cref="ChaoAlcancavel.PontoAPe"/> (substitui o "escorrega do telhado para a rua"
    /// do JogoDemo, que só procurava NavMesh a 40 m e não olhava a borda da cidade nem o caminho).</item>
    /// </list>
    /// Vale para a pipa do jogador (<see cref="owner"/> == <see cref="DONO_JOGADOR"/>), inclusive a cópia que fica no mundo quando ele
    /// ignora a cortada (item 07, <see cref="LargarCaida"/> copia o dono). Pipas de NPC não mudam.
    /// Conferência contra regressão: tools/pedidos_2026-12-02/05_pipa_fora_do_mapa/conferir_pipa_na_cidade.py.
    /// </summary>
    public partial class Pipa
    {
        /// <summary>Dono da pipa do jogador (valor padrão de <see cref="owner"/>; NPCs usam o próprio nome).</summary>
        public const string DONO_JOGADOR = "Você";

        /// <summary>
        /// Bairros da cidade (Unity x/z): centro e meia medida de cada um, OS MESMOS do Editor/NavMeshBairros.cs (Bairros/BairrosFinos),
        /// onde o NavMesh é assado. Fora deles não há chão aonde se chega a pé.
        /// </summary>
        public static readonly (Vector2 centro, Vector2 meia)[] BairrosCidade =
        {
            (new Vector2(-10f, 323f),  new Vector2(172f, 132f)),   // LajeNova
            (new Vector2(371f, 49f),   new Vector2(173f, 156f)),   // Arena
            (new Vector2(371f, 371.5f), new Vector2(167f, 163f)),  // Centro
            (new Vector2(778f, 354f),  new Vector2(198f, 148f)),   // Parque
            (new Vector2(771f, 40f),   new Vector2(191f, 130f)),   // Praca
            (new Vector2(0f, -60f),    new Vector2(200f, 220f)),   // Vila
            (new Vector2(736f, 151f),  new Vector2(195f, 135f)),   // PracaVento
        };
        /// <summary>Folga (m) da borda da cidade que a avoada não passa (cai dentro, não em cima do limite).</summary>
        public static float CidadeMargem = 20f;
        /// <summary>Altura (m) abaixo da qual a avoada passou do chão (sem colisor embaixo): pousa no chão alcançável.</summary>
        public static float CidadeYMin = -20f;
        /// <summary>Raio (m) em que o chão alcançável é procurado em volta do ponto onde a pipa caiu.</summary>
        public static float CidadeRaioPouso = 40f;
        /// <summary>Velocidade (m/s) com que a avoada cortada além da borda volta para dentro da cidade enquanto desce.</summary>
        public static float CidadeVolta = 4f;

        bool PresaNaCidade => owner == DONO_JOGADOR;

        /// <summary>Verdadeiro se (x, z) de <paramref name="p"/> está dentro de algum bairro, a <paramref name="margem"/> m da borda.</summary>
        public static bool DentroDaCidade(Vector3 p, float margem = 0f)
        {
            foreach (var b in BairrosCidade)
                if (Mathf.Abs(p.x - b.centro.x) <= b.meia.x - margem && Mathf.Abs(p.z - b.centro.y) <= b.meia.y - margem) return true;
            return false;
        }

        /// <summary>Retângulo que envolve todos os bairros, encolhido em <paramref name="margem"/> (x0, x1, z0, z1).</summary>
        static Vector4 CaixaCidade(float margem)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var b in BairrosCidade)
            {
                x0 = Mathf.Min(x0, b.centro.x - b.meia.x); x1 = Mathf.Max(x1, b.centro.x + b.meia.x);
                z0 = Mathf.Min(z0, b.centro.y - b.meia.y); z1 = Mathf.Max(z1, b.centro.y + b.meia.y);
            }
            return new Vector4(x0 + margem, x1 - margem, z0 + margem, z1 - margem);
        }

        /// <summary>Ponto (x, z) trazido para dentro da caixa da cidade (altura mantida).</summary>
        static Vector3 NaCaixaCidade(Vector3 p, float margem)
        {
            var c = CaixaCidade(margem);
            return new Vector3(Mathf.Clamp(p.x, c.x, c.y), p.y, Mathf.Clamp(p.z, c.z, c.w));
        }

        /// <summary>Avoada do jogador: segura dentro da caixa da cidade e, se passou do chão, pousa no chão alcançável.</summary>
        void SegurarAvoadaNaCidade()
        {
            if (!PresaNaCidade) return;
            var c = CaixaCidade(CidadeMargem);
            // acabou de cruzar a borda: fica nela; já estava fora (cortada com a pipa longe, além da borda): volta andando para dentro
            // a CidadeVolta m/s (sem salto na tela)
            if (position.x < c.x) { if (prev.x >= c.x) position.x = c.x; velocity.x = Mathf.Max(velocity.x, prev.x >= c.x ? 0f : CidadeVolta); }
            else if (position.x > c.y) { if (prev.x <= c.y) position.x = c.y; velocity.x = Mathf.Min(velocity.x, prev.x <= c.y ? 0f : -CidadeVolta); }
            if (position.z < c.z) { if (prev.z >= c.z) position.z = c.z; velocity.z = Mathf.Max(velocity.z, prev.z >= c.z ? 0f : CidadeVolta); }
            else if (position.z > c.w) { if (prev.z <= c.w) position.z = c.w; velocity.z = Mathf.Min(velocity.z, prev.z <= c.w ? 0f : -CidadeVolta); }
            if (position.y < CidadeYMin) { state = EstadoPipa.Perdida; PousouAvoada(); }   // 06/12/2026: com o log [Avoada]
        }

        /// <summary>
        /// A pipa do jogador acabou de pousar: fica se o lugar é alcançável a pé dentro da cidade; senão vai para o chão alcançável
        /// mais perto (sempre dentro de um bairro).
        /// </summary>
        void PousoNaCidade()
        {
            if (!PresaNaCidade) return;
            var jog = Jogador.Atual;
            bool temRef = jog != null && ChaoAlcancavel.NoNavMesh(jog.Posicao, 3f, out _);
            Vector3 refNav = default;
            if (temRef) ChaoAlcancavel.NoNavMesh(jog.Posicao, 3f, out refNav);
            if (Alcancavel(position, temRef, refNav, false)) return;
            // o chão alcançável mais perto de onde ela caiu (trazido para dentro da cidade)
            var alvo = NaCaixaCidade(position, CidadeMargem);
            // 06/12/2026 (item 4, "pipa cortada cai perto"): primeiro o chão alcançável a até raioPousoPerto (15 m) de onde ela caiu
            if (PousoPerto(alvo, temRef, refNav, AjustesCorteLinha.Atual.raioPousoPerto, out var perto)) { PousarNaCidadeEm(perto); return; }
            if (NavMesh.SamplePosition(alvo, out var h, CidadeRaioPouso, NavMesh.AllAreas) && Alcancavel(h.position, temRef, refNav, true))
            { PousarNaCidadeEm(h.position); return; }
            // nada em volta: a regra única de ponto alcançável a pé (cai perto de quem anda, se preciso)
            PousarNaCidadeEm(ChaoAlcancavel.PontoAPe(alvo, temRef ? jog.Posicao : alvo));
        }

        /// <summary>
        /// 06/12/2026 (item 4): o chão alcançável mais perto de <paramref name="p"/> a até <paramref name="raio"/> m — o ponto do
        /// NavMesh mais perto e, se ele não serve (telhado sem caminho, água), 8 direções a meio raio e a raio inteiro (o mais perto
        /// que serve). Só no pouso (uma vez por pipa).
        /// </summary>
        static bool PousoPerto(Vector3 p, bool temRef, Vector3 refNav, float raio, out Vector3 achou)
        {
            achou = default;
            if (raio <= 0f) return false;
            if (NavMesh.SamplePosition(p, out var h0, raio, NavMesh.AllAreas) && Alcancavel(h0.position, temRef, refNav, true)) { achou = h0.position; return true; }
            float melhor = float.MaxValue;
            for (int anel = 1; anel <= 2; anel++)
            {
                float r = raio * 0.5f * anel;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    var c = p + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    if (!NavMesh.SamplePosition(c, out var h, raio * 0.5f, NavMesh.AllAreas)) continue;
                    var dd = h.position - p; dd.y = 0f;
                    float d2 = dd.sqrMagnitude;
                    if (d2 > raio * raio || d2 >= melhor || !Alcancavel(h.position, temRef, refNav, true)) continue;
                    melhor = d2; achou = h.position;
                }
                if (melhor < float.MaxValue) return true;
            }
            return false;
        }

        /// <summary>Dentro de um bairro, fora d'água, no NavMesh daquele andar e (com o jogador no NavMesh) com caminho completo a pé.</summary>
        static bool Alcancavel(Vector3 p, bool temRef, Vector3 refNav, bool soChao)
        {
            if (!Finito(p) || !DentroDaCidade(p)) return false;
            var agua = AguaMundo.Nivel(p);
            if (agua.HasValue && agua.Value > p.y - 0.05f) return false;
            if (!NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - p.y) > 0.6f) return false;
            if (soChao && !ChaoAlcancavel.EhChao(h.position)) return false;
            return !temRef || ChaoAlcancavel.TemCaminho(refNav, h.position);
        }

        /// <summary>Pousa deitada no ponto (como o <see cref="MoverPara"/>), parada.</summary>
        void PousarNaCidadeEm(Vector3 p)
        {
            velocity = Vector3.zero;
            if (kiteMesh != null) PousarEm(p + Vector3.up * 0.1f);
            else position = p + Vector3.up * 0.1f;
            prev = position;
        }
    }
}
