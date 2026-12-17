using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Convenções herdadas do jogo Three.js. O glTFast importa o mundo
    /// espelhando X, então os ângulos de guinada do jogo original ("yaw",
    /// 0 = +Z, positivo girando de +Z para +X do Three) viram aqui:
    /// frente = (−sin yaw, 0, cos yaw) e Euler Y = −yaw. Produtos vetoriais
    /// que definem "lado" precisam ser invertidos para o visual ficar igual.
    /// </summary>
    public static class Tri
    {
        /// <summary>03/11/2026: Collider.ClosestPoint só vale para caixa, esfera, cápsula e malha convexa — em malha não convexa o
        /// Unity grava um erro com pilha no log a cada chamada (183 por sessão no Player.log, travadas na build). Aqui a malha
        /// não convexa usa a caixa do colisor.</summary>
        public static Vector3 PontoMaisPerto(Collider c, Vector3 p)
            => c is MeshCollider mc && !mc.convex ? c.bounds.ClosestPoint(p) : c.ClosestPoint(p);

        /// <summary>Camada dos moradores (raios da câmera e da pipa ignoram).</summary>
        public const int CamadaMoradores = 8;
        public const int CamadaJogador = 9;
        public const int CamadaPipa = 10;
        public const int CamadaPanorama = 11;
        /// <summary>Colisão só para a câmera: a malha visível da cidade (não colide com nada).</summary>
        public const int CamadaSoCamera = 12;
        /// <summary>Máscara "cenário": tudo menos moradores, jogador, pipa e panorama.</summary>
        public static readonly int MascaraCenario = ~((1 << CamadaMoradores) | (1 << CamadaJogador) | (1 << CamadaPipa) | (1 << CamadaPanorama) | (1 << CamadaSoCamera));
        /// <summary>O que a câmera não atravessa: cenário + malha visível da cidade.</summary>
        public static readonly int MascaraCamera = MascaraCenario | (1 << CamadaSoCamera);

        public static Vector3 Frente(float yaw) => new Vector3(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        /// <summary>Direita de quem está de frente para <c>Frente(yaw)</c>.</summary>
        public static Vector3 Direita(float yaw) => new Vector3(-Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        public static float YawDe(Vector3 dir) => Mathf.Atan2(-dir.x, dir.z);
        public static Quaternion Rot(float yaw) => Quaternion.Euler(0f, -yaw * Mathf.Rad2Deg, 0f);
        public static float YawDe(Transform t) => YawDe(t.forward);

        public static float Wrap(float a)
        {
            float r = a % (Mathf.PI * 2f);
            if (r > Mathf.PI) r -= Mathf.PI * 2f;
            if (r < -Mathf.PI) r += Mathf.PI * 2f;
            return r;
        }

        public static float DampAngle(float current, float target, float lambda, float dt)
        {
            float delta = Wrap(target - current);
            return current + delta * (1f - Mathf.Exp(-lambda * dt));
        }

        public static float Smooth(float k) => k * k * (3f - 2f * k);

        public static float SmoothStep(float x, float a, float b)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Produto vetorial com o mesmo resultado visual do Three.js (mundo espelhado).</summary>
        public static Vector3 Cruz(Vector3 a, Vector3 b) => Vector3.Cross(b, a);

        public static Transform Achar(Transform t, string nome)
        {
            if (t.name == nome) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = Achar(t.GetChild(i), nome);
                if (r != null) return r;
            }
            return null;
        }
    }
}
