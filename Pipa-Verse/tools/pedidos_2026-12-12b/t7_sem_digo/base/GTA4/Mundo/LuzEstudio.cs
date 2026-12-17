using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // MUN-12 — Iluminação de estúdio para o personagem (loja / bag / menu). Origem: GTA IV common\data\PlayerSettingsLights.dat
    // (8 spots, 3 ativos): principal quente (156,140,95) intensidade 0.275 em (7.6, 1.3, 2.8), cone 1°/7.9°;
    // preenchimento (156,152,106) 0.058 em (−3, 1, 1); contraluz fria (80,95,130) 0.48 em (−4.8, −3.4, 6.8); alcance 40.
    // Coordenadas do GTA: x = lado, y = frente do personagem, z = cima → no Unity (x, z, y) no espaço do personagem.
    [Serializable]
    public class LuzEstudioDef
    {
        public string nome;
        public Color cor;
        [Tooltip("Intensidade do PlayerSettingsLights.dat (× escalaIntensidade).")] public float intensidade;
        [Tooltip("Posição do GTA (x lado, y frente, z cima), em m.")] public Vector3 posicaoGta;
        [Tooltip("Cone interno/externo (graus, meio-ângulo como no .dat).")] public float coneInterno = 1f, coneExterno = 7.9f;
        public LuzEstudioDef() { }
        public LuzEstudioDef(string n, int r, int g, int b, float i, Vector3 p, float ci, float ce) { nome = n; cor = new Color(r / 255f, g / 255f, b / 255f); intensidade = i; posicaoGta = p; coneInterno = ci; coneExterno = ce; }
    }

    public class LuzEstudio : MonoBehaviour
    {
        public LuzEstudioDef[] luzes =
        {
            new LuzEstudioDef("principal_quente",  156, 140,  95, 0.275f, new Vector3( 7.6f,  1.3f, 2.8f), 1f, 7.9f),
            new LuzEstudioDef("preenchimento",     156, 152, 106, 0.058f, new Vector3(-3.0f,  1.0f, 1.0f), 10f, 30f),  // cone não medido
            new LuzEstudioDef("contraluz_fria",     80,  95, 130, 0.48f,  new Vector3(-4.8f, -3.4f, 6.8f), 10f, 30f),  // cone não medido
        };
        [Tooltip("Alcance (PlayerSettingsLights.dat: 40).")] public float alcance = 40f;
        [Tooltip("Converte a intensidade do GTA para o URP (0.275 × 40 = 11).")] public float escalaIntensidade = 40f;
        [Tooltip("Altura do ponto mirado no personagem (m).")] public float alturaMira = 1.1f;
        [Tooltip("Camadas iluminadas (padrão: tudo). Use só a do avatar para não clarear a loja.")] public LayerMask mascara = ~0;
        [Tooltip("Sombra só na principal.")] public bool sombraPrincipal = true;

        Light[] criadas; Transform alvo;
        public bool Ligada => alvo != null;

        /// <summary>Acende as 3 luzes em volta do personagem (segue ele até Desligar).</summary>
        public void Ligar(Transform personagem)
        {
            alvo = personagem;
            if (criadas == null)
            {
                criadas = new Light[luzes.Length];
                for (int i = 0; i < luzes.Length; i++)
                {
                    var go = new GameObject("LuzEstudio_" + luzes[i].nome);
                    go.transform.SetParent(transform, false);
                    var l = go.AddComponent<Light>();
                    l.type = LightType.Spot;
                    criadas[i] = l;
                }
            }
            for (int i = 0; i < criadas.Length; i++)
            {
                var d = luzes[i]; var l = criadas[i];
                l.color = d.cor; l.intensity = d.intensidade * escalaIntensidade; l.range = alcance;
                l.spotAngle = Mathf.Clamp(d.coneExterno * 2f, 1f, 179f); l.innerSpotAngle = Mathf.Clamp(d.coneInterno * 2f, 0f, l.spotAngle);
                l.cullingMask = mascara;
                l.shadows = LightShadows.None;   // i06 (29/11/2026): nenhuma sombra (era Soft na principal com sombraPrincipal)
                l.enabled = true;
            }
            Posicionar();
        }

        public void Desligar()
        {
            alvo = null;
            if (criadas != null) foreach (var l in criadas) if (l != null) l.enabled = false;
        }

        void LateUpdate() { if (alvo != null) Posicionar(); }

        void Posicionar()
        {
            var mira = alvo.position + Vector3.up * alturaMira;
            for (int i = 0; i < criadas.Length; i++)
            {
                var g = luzes[i].posicaoGta;
                var p = alvo.TransformPoint(new Vector3(g.x, g.z, g.y));
                criadas[i].transform.SetPositionAndRotation(p, Quaternion.LookRotation(mira - p, Vector3.up));
            }
        }

        void OnDisable() => Desligar();
    }
}
