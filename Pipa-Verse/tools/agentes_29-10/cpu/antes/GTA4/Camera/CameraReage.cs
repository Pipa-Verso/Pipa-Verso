using UnityEngine;

namespace PipaVerse.GTA4
{
    // EXE-21 — Câmera reage a dano, queda e velocidade (CCamFollowPed/CCamFollowVehicle + VISUALSETTINGS.DAT do GTA IV).
    // Liga o jogador ao DesfoqueSituacao (CAM-01) e ao TremorCamera (CAM-02). Só lê o jogador; não mexe no controlador.
    [DefaultExecutionOrder(800)]
    public class CameraReage : MonoBehaviour
    {
        [Tooltip("Vazio = acha o Jogador da cena.")]
        [SerializeField] Transform alvo;
        [Header("Queda (cam.followped.blur.falling 3–10 m/s)")]
        [SerializeField] float quedaMinimaParaTremer = 6f;     // m/s de impacto para tremer no pouso
        [SerializeField] float quedaForte = 11f;               // m/s → perfil "queda"
        [Header("Velocidade (cam.followvehicle.blur.speed 25–50 m/s)")]
        [Tooltip("Multiplica a velocidade medida antes de comparar com 25–50 m/s (1 = igual ao GTA). A BMX raramente passa de 15 m/s; use > 1 para sentir antes.")]
        [SerializeField] float escalaVelocidade = 1f;
        [Header("Eventos")]
        [SerializeField] string tremorGolpe = "golpe";
        [SerializeField] string tremorBatida = "batida_carro";
        [SerializeField] string tremorExplosao = "explosao";
        [SerializeField] float alcanceExplosao = 60f;

        PipaVerse.Jogador jogador;
        Vector3 posAnt; bool temAnt; float vyAnt; bool noArAnt;

        void OnEnable() { EventosUrbanos.AoAnunciar += AoEvento; }
        void OnDisable() { EventosUrbanos.AoAnunciar -= AoEvento; }

        void Achar()
        {
            if (alvo != null) { if (jogador == null) jogador = alvo.GetComponent<PipaVerse.Jogador>(); return; }
            jogador = FindFirstObjectByType<PipaVerse.Jogador>();
            if (jogador != null) alvo = jogador.transform;
        }

        void LateUpdate()
        {
            if (alvo == null) { Achar(); if (alvo == null) return; }
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var p = alvo.position;
            if (!temAnt) { posAnt = p; temAnt = true; return; }
            var v = (p - posAnt) / dt; posAnt = p;
            bool noChao = jogador == null || jogador.grounded;
            float queda = noChao ? 0f : Mathf.Max(0f, -v.y);
            DesfoqueSituacao.InformarQueda(queda);
            var vh = new Vector2(v.x, v.z).magnitude * escalaVelocidade;
            if (vh < 80f) DesfoqueSituacao.InformarVelocidadeVeiculo(vh);    // ignora teletransporte

            // pouso: tremor proporcional à velocidade de queda no quadro anterior
            if (noArAnt && noChao && vyAnt > quedaMinimaParaTremer)
                TremorCamera.Disparar(vyAnt > quedaForte ? "queda" : "pouso", Mathf.Clamp01(vyAnt / quedaForte) + 0.3f);
            noArAnt = !noChao; vyAnt = queda;
        }

        void AoEvento(EventoUrbano e)
        {
            if (alvo == null) return;
            bool comigo = e.vitima != null && (e.vitima.transform == alvo || e.vitima.transform.IsChildOf(alvo));
            switch (e.tipo)
            {
                case TipoEvento.LevouGolpe:
                case TipoEvento.Empurrado:
                    if (comigo) { DesfoqueSituacao.Disparar(SituacaoDesfoque.DanoAPe); TremorCamera.Disparar(tremorGolpe); }
                    break;
                case TipoEvento.LevouTiro:
                    if (comigo) { DesfoqueSituacao.Disparar(SituacaoDesfoque.DanoMirando); TremorCamera.Disparar(tremorGolpe, 1.3f); }
                    break;
                case TipoEvento.Atropelamento:
                case TipoEvento.BatidaCarro:
                    bool autor = e.autor != null && (e.autor.transform == alvo || e.autor.transform.IsChildOf(alvo));
                    if (comigo || autor) { DesfoqueSituacao.Disparar(SituacaoDesfoque.BatidaVeiculo); TremorCamera.Disparar(tremorBatida, 0.5f); }
                    else TremorCamera.Disparar(tremorBatida, e.posicao, 0.3f, 25f);
                    break;
                case TipoEvento.Explosao:
                    TremorCamera.Disparar(tremorExplosao, e.posicao, 1f, alcanceExplosao);
                    break;
            }
        }
    }
}
