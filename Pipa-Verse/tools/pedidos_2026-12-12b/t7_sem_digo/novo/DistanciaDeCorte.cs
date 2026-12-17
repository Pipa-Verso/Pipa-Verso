using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Distância máxima de desenho por camada na câmera do jogo: os detalhes pequenos
    /// (vasos e afins, camada <see cref="Camada"/>) somem a partir de <see cref="Metros"/>,
    /// onde já nem apareciam direito na tela. Camera.layerCullDistances não é salvo na
    /// cena, então é aplicado aqui ao iniciar (o componente é posto pelo OtimizarCena).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class DistanciaDeCorte : MonoBehaviour
    {
        /// <summary>Camada dos detalhes pequenos (sem colisão, sem sombra).</summary>
        public const int Camada = 14;
        public float Metros = 60f;
        /// <summary>27/10/2026 (Web): fios, isoladores, interiores de vitrine, grades e miúdos de calçada (tools/web/WebCorte.cs põe nela).</summary>
        public const int CamadaWeb = 15;
        public const float MetrosWeb = 50f;

        void Awake() => Aplicar();

        public void Aplicar()
        {
            var cam = GetComponent<Camera>();
            var d = new float[32];
            d[Camada] = Mundo.Horizonte.DistanciaCamada(Camada, Metros);
#if (UNITY_WEBGL || PV_OTIMIZADO) && !UNITY_EDITOR
            d[CamadaWeb] = Mundo.Horizonte.DistanciaCamada(CamadaWeb, MetrosWeb);
#endif
            // 05/11/2026 (agente DD): moradores e animais (SkinnedMeshRenderer, fora do GPU Resident Drawer) somem pela distância do perfil
            d[Tri.CamadaMoradores] = Mundo.Horizonte.DistanciaCamada(Tri.CamadaMoradores, 0f);
            cam.layerCullDistances = d;
            cam.layerCullSpherical = true; // a distância é pela esfera (girar a câmera não faz sumir/aparecer)
        }
    }
}
