using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Copia, a cada quadro, a pose humanoide de um personagem "motor" (o nosso
    /// modelo com as animações do jogo, que fica invisível) para o avatar
    /// visível (Genies). Roda depois de tudo que mexe nos ossos do motor
    /// (animação, olhar, IK do celular), e antes de quem prende objetos no
    /// avatar visível (carretel, boné, mochila).
    ///
    /// O Genies remonta o esqueleto do avatar depois de criado (carga
    /// progressiva, troca de roupa na criação de personagem). O HumanPoseHandler
    /// guarda os ossos antigos e, se eles somem, o SetHumanPose derruba o
    /// Unity (crash nativo, 26/09/2026). Por isso o espelho confere a cada
    /// quadro se o esqueleto e o avatar ainda são os mesmos e se refaz.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class EspelhoHumanoide : MonoBehaviour
    {
        HumanPoseHandler fonte, destino;
        HumanPose pose;
        Transform raizFonte, raizDestino;
        UnityEngine.Avatar avFonte, avDestinoUsado;
        Animator animDestino;
        Transform ossoFonte, ossoDestino; // quadril: se for destruído, o esqueleto mudou
        int quadrosEspera;

        /// <summary>Avatar visível, que segue o motor.</summary>
        public Transform Destino => raizDestino;
        public Transform Fonte => raizFonte;
        public bool Ativo => fonte != null && destino != null;

        /// <summary>Ajuste da pose copiada antes de aplicar no visível (null = cópia pura, como sempre).</summary>
        public delegate void AjustePose(ref HumanPose p);
        /// <summary>
        /// 11/11/2026 (item 3, Digo com "mão de macaco"): o motor sem ossos de dedo manda os músculos dos dedos em 0, e no
        /// esqueleto do avatar visível isso abre a mão em leque. Quem precisa (DigoNovoVisual) põe aqui a mão relaxada.
        /// </summary>
        public AjustePose ajustarPose;
        /// <summary>Chamado logo depois de aplicar a pose no visível, no mesmo quadro (ajustes de osso por cima da pose).</summary>
        public System.Action depoisDeCopiar;

        public void Configurar(UnityEngine.Avatar avatarFonte, Transform rFonte, Animator destinoAnim, Transform rDestino)
        {
            Liberar();
            avFonte = avatarFonte;
            raizFonte = rFonte;
            animDestino = destinoAnim;
            raizDestino = rDestino;
            Montar();
            Copiar();
        }

        void Montar()
        {
            Liberar();
            if (avFonte == null || animDestino == null || raizFonte == null || raizDestino == null) return;
            var avDestino = animDestino.avatar;
            if (!avFonte.isHuman || avDestino == null || !avDestino.isHuman || !avDestino.isValid) return;
            ossoDestino = animDestino.GetBoneTransform(HumanBodyBones.Hips);
            ossoFonte = Achar(raizFonte, "Hips");
            if (ossoDestino == null || ossoFonte == null) return;
            fonte = new HumanPoseHandler(avFonte, raizFonte);
            destino = new HumanPoseHandler(avDestino, raizDestino);
            avDestinoUsado = avDestino;
        }

        static Transform Achar(Transform t, string nome)
        {
            if (t.name == nome) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Achar(t.GetChild(i), nome);
                if (r != null) return r;
            }
            return null;
        }

        public void Liberar()
        {
            fonte?.Dispose();
            destino?.Dispose();
            fonte = destino = null;
        }

        void LateUpdate() => Copiar();

        public void Copiar()
        {
            if (raizFonte == null || raizDestino == null) { Liberar(); return; }
            // a Genies pode trocar o Animator ao remontar o avatar: acha o novo em vez de desistir
            if (animDestino == null || animDestino.avatar == null || !animDestino.avatar.isHuman)
            {
                foreach (var a in raizDestino.GetComponentsInChildren<Animator>(true))
                    if (a.avatar != null && a.avatar.isHuman) { animDestino = a; break; }
                if (animDestino == null) { Liberar(); return; }
            }
            // esqueleto trocado (ossos destruídos) ou avatar novo: refaz os handlers antes de usar
            if (ossoDestino == null || ossoFonte == null || animDestino.avatar != avDestinoUsado)
            {
                Liberar();
                if (++quadrosEspera % 10 == 0) Montar(); // tenta de novo a cada 10 quadros
                return;
            }
            if (!Ativo) return;
            // o avatar visível fica fora da hierarquia do jogador (assim a busca de
            // ossos por nome do jogo continua achando os do motor): segue a raiz dele
            raizDestino.SetPositionAndRotation(raizFonte.position, raizFonte.rotation);
            fonte.GetHumanPose(ref pose);
            ajustarPose?.Invoke(ref pose);
            destino.SetHumanPose(ref pose);
            depoisDeCopiar?.Invoke();
        }

        void OnDestroy() => Liberar();
    }
}
