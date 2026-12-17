using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// 04/12/2026 (ep. 6, 1ª pessoa): no objeto do <see cref="Jogador"/>. A pose calculada (<see cref="PoseCalculadaGenies"/>, ordem
    /// 20000) é aplicada DEPOIS do LateUpdate do <see cref="AvatarJogador"/>; empinando, o clipe por baixo (pipa_parado) tem o quadril a
    /// ~48 m do corpo e o olho medido antes da pose punha a câmera da 1ª pessoa longe do jogador e a cabeça não sumia. Este gancho
    /// (<see cref="IAjusteDepoisDaPose"/>) mede o olho e a cabeça de novo com os ossos já posados, no mesmo quadro.
    /// </summary>
    public class OlhoDepoisDaPose : MonoBehaviour, IAjusteDepoisDaPose
    {
        /// <summary>Avatar cujo olho é medido.</summary>
        public AvatarJogador avatar;

        /// <summary>Chamado pela pose calculada logo depois de posar os ossos.</summary>
        public void AjustarDepoisDaPose(Transform quadril) { if (avatar != null) avatar.MedirDepoisDaPose(); }
    }
}
