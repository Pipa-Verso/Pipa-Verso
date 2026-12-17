using UnityEngine;

namespace PipaVerse
{
    /// <summary>IK de bebida: anima o braço esquerdo entre a boca e uma posição de descanso.</summary>
    [DefaultExecutionOrder(10005)]
    public class Bebendo : MonoBehaviour, IPoseVisual
    {
        Transform ombro, cotovelo, pulso, cabeca;
        Mao mao;
        Morador morador;
        float t;

        public void Configurar(Morador m)
        {
            morador = m;
            UsarVisual(m.transform);
            t = Random.value * 4f;
        }

        public void UsarVisual(Transform raiz)
        {
            if (raiz == null) return;
            ombro = Tri.Achar(raiz, "LeftArm");
            cotovelo = Tri.Achar(raiz, "LeftForeArm");
            pulso = Tri.Achar(raiz, "LeftHand");
            cabeca = Tri.Achar(raiz, "Head");
            mao = Mao.Medir(raiz, "LeftHand");
        }

        void LateUpdate()
        {
            if (morador == null || ombro == null || cotovelo == null || pulso == null || cabeca == null || mao == null) return;
            t += Time.deltaTime;
            float fase = t % 4.4f;
            float beber = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((fase - 0.45f) / 0.35f))
                        * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((fase - 2.0f) / 0.35f)));
            var frente = transform.forward;
            var boca = cabeca.position + frente * 0.105f - Vector3.up * 0.13f;
            var descanso = cabeca.position + frente * 0.16f - Vector3.up * 0.55f;
            var centro = Vector3.Lerp(descanso, boca, beber);
            var alvo = centro - (mao.Centro - pulso.position);
            var dica = ombro.position + frente * 0.2f - Vector3.up * 0.28f;
            IK.DoisOssos(ombro, cotovelo, pulso, alvo, dica, 1f);
            pulso.rotation = Quaternion.LookRotation(-mao.Palma, mao.Dedos);
            Dedos.Curvar(pulso, mao.Palma, mao.Lateral, 52f, 24f);
            foreach (var p in morador.props)
                if (p.prop == "lata") Objetos.AtualizarObjeto(p, morador);
        }
    }
}
