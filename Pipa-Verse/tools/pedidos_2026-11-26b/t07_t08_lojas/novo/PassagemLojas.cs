using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// 26/11/2026 (t07, Eduardo, vídeo "Travamento na entrada das lojas": "na porta da Reelo Pipas a câmera entra mas a personagem
    /// trava e é empurrada para fora"). Causa (lida do disco): na frente das lojas de sala no mapa (Reelo Pipas, Reelo Wear, Barbearia
    /// da Quebrada) a verga da porta, a vidraça sobre a porta (Collider_Frente_Vidro_sobre_porta) e a sanefa do toldo ficam a 2,05–2,20 m.
    /// A cápsula do jogador (Jogador.cs: 1,84 m, pele 0,02, stepOffset 0,2) parada na calçada (y 0,16) chega a 2,04 com a pele — passa
    /// por baixo; mas a cada passo o CharacterController SOBE o stepOffset (0,2 -> 2,24) antes de andar de lado: a cápsula alta bate na
    /// verga/vidraça, o passo é barrado e ela é empurrada para trás. A câmera (esfera de 0,22 m no ombro) passa e "entra".
    /// Correção sem tirar NADA da colisão (objetos sólidos):
    /// <list type="number">
    /// <item><see cref="AjustarDegrau"/>: perto da frente da loja o degrau automático fica limitado ao vão até o teto mais baixo em volta
    ///   (a cápsula não sobe para dentro da verga); os degraus da porta (0,08) continuam sendo vencidos;</item>
    /// <item><see cref="Liberar"/>: o MeshCollider da fachada recebe a cópia de colisão com as peças até <see cref="DELTA_MAX"/> abaixo do vão
    ///   da cápsula parada subidas (Resources/ColisaoLojas/&lt;malha&gt;_passagem, gerada do disco por
    ///   tools/pedidos_2026-11-26b/t07_t08_lojas/gerar_colisao_passagem.py; na barbearia a verga de 2,04 sobe 10 mm). O limite vem da
    ///   folga entre a cápsula e o cabelo mais alto do catálogo (2,02 − 1,959 − 0,02 = 0,041 m): a cápsula bate antes da cabeça chegar na
    ///   peça visível, andando, pulando, no skate ou na bike.</item>
    /// </list>
    /// Peças mais baixas que isso no vão da porta: as bandeirinhas da Reelo Pipas (tecido/papel, base 1,960) e a sanefa recortada da
    /// barbearia (base 2,000) SAEM da colisão de passagem só no vão (x da porta ± 0,3 m, base entre 1,9 e 2,1 m, linha do toldo z ≥ 56,2;
    /// coordenador, 26/11) — ficam acima do cabelo mais alto do catálogo (1,959 m sobre a calçada): não encostam na cabeça. O resto fica sólido.
    /// </summary>
    public static class PassagemLojas
    {
        /// <summary>Pasta em Resources das malhas de colisão "com passagem" e o sufixo do nome (= nome da malha original + sufixo).</summary>
        public const string PASTA = "ColisaoLojas/", SUFIXO = "_passagem";
        /// <summary>m que a colisão de uma peça pode ficar acima da peça visível sem a cabeça do avatar a atravessar (conta acima).</summary>
        public const float DELTA_MAX = 0.041f;
        /// <summary>Área da frente da loja, no espaço da porta: meia largura (x), de quanto para dentro até quanto para fora (z).</summary>
        public static float MEIA_LARGURA = 6f, DENTRO = 1.5f, FORA = 3.5f;
        /// <summary>Raio (m) em volta do eixo da cápsula onde se procura o teto mais baixo (raio da cápsula + o que ela anda num passo).</summary>
        public static float ALCANCE_TETO = 0.4f;
        /// <summary>m de folga entre o topo da cápsula (com a pele) e o teto ao limitar o degrau.</summary>
        public static float FOLGA_TETO = 0.005f;

        static readonly Collider[] buffer = new Collider[256];
        static readonly RaycastHit[] tetos = new RaycastHit[64];
        static readonly HashSet<int> feitos = new HashSet<int>();
        static readonly Dictionary<string, Mesh> malhas = new Dictionary<string, Mesh>();
        static CharacterController ccMudado;
        static float degrauOriginal = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { feitos.Clear(); malhas.Clear(); ccMudado = null; degrauOriginal = -1f; }

        /// <summary>
        /// Põe a malha de colisão "com passagem" no MeshCollider da fachada da loja (chamado com a loja ligada; refazer não custa).
        /// <paramref name="sala"/> = Interiores/Interior_*; <paramref name="porta"/> = marcador da porta (frente para a rua).
        /// Devolve quantos colisores mudaram agora.
        /// </summary>
        public static int Liberar(Transform sala, Transform porta)
        {
            if (porta == null) return 0;
            var centro = porta.position + porta.forward * ((FORA - DENTRO) * 0.5f) + Vector3.up * 1.6f;
            var meia = new Vector3(MEIA_LARGURA, 1.6f, (FORA + DENTRO) * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(centro, meia, buffer, porta.rotation, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            int mudou = 0;
            for (int i = 0; i < n; i++)
            {
                var c = buffer[i]; buffer[i] = null;
                if (!(c is MeshCollider mc) || c.attachedRigidbody != null || !DaLoja(c.transform, sala)) continue;
                int id = c.GetInstanceID();
                if (feitos.Contains(id)) continue;
                if (TrocarMalha(mc)) { feitos.Add(id); mudou++; }
            }
            if (mudou > 0) Debug.Log($"[PassagemLojas] {(sala != null ? sala.name : porta.name)}: {mudou} fachada(s) com a colisão de passagem");
            return mudou;
        }

        /// <summary>Os pés estão na frente desta porta (área onde a verga/toldo podem barrar o degrau automático).</summary>
        public static bool NaFrente(Transform porta, Vector3 pes)
        {
            if (porta == null) return false;
            var l = porta.InverseTransformPoint(pes);
            return Mathf.Abs(l.x) <= MEIA_LARGURA && l.z >= -DENTRO && l.z <= FORA && Mathf.Abs(l.y) < 2f;
        }

        /// <summary>
        /// Degrau automático da cápsula limitado ao teto mais baixo em volta (<paramref name="perto"/> = está na frente de uma loja);
        /// fora, volta ao valor de antes. Teto = superfície virada para baixo achada por uma esfera que sobe do meio do corpo.
        /// </summary>
        public static void AjustarDegrau(CharacterController cc, bool perto)
        {
            if (cc == null) return;
            if (!perto)
            {
                if (ccMudado == cc && degrauOriginal >= 0f) cc.stepOffset = degrauOriginal;
                ccMudado = null;
                return;
            }
            if (ccMudado != cc) { ccMudado = cc; degrauOriginal = cc.stepOffset; }
            var t = cc.transform;
            float s = Mathf.Abs(t.lossyScale.y);
            float altura = cc.height * s, pes = t.position.y + (cc.center.y * s) - altura * 0.5f;
            float topo = pes + cc.skinWidth + altura + cc.skinWidth;   // topo da cápsula em repouso, com a pele de contato
            var de = new Vector3(t.position.x, pes + altura * 0.5f, t.position.z);
            float raio = cc.radius * s + ALCANCE_TETO;
            float teto = float.PositiveInfinity;
            int n = Physics.SphereCastNonAlloc(de, raio, Vector3.up, tetos, altura, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = tetos[i];
                if (h.distance <= 0f || h.normal.y > -0.3f || h.collider == null || h.collider.attachedRigidbody != null) continue;   // parede encostada no começo / não é teto
                if (h.point.y > pes + 0.5f && h.point.y < teto) teto = h.point.y;
            }
            float degrau = float.IsPositiveInfinity(teto) ? degrauOriginal : Mathf.Clamp(teto - topo - FOLGA_TETO, 0f, degrauOriginal);
            if (!Mathf.Approximately(cc.stepOffset, degrau)) cc.stepOffset = degrau;
        }

        /// <summary>O colisor é da loja: da sala (Interiores/Interior_*) ou de uma fachada PF_Shop_* (até 4 pais acima).</summary>
        static bool DaLoja(Transform t, Transform sala)
        {
            if (sala != null && t.IsChildOf(sala)) return true;
            for (int i = 0; i < 5 && t != null; i++, t = t.parent)
                if (t.name.StartsWith("PF_Shop_")) return true;
            return false;
        }

        /// <summary>Malha de colisão com passagem (Resources), se houver uma para a malha deste colisor.</summary>
        static bool TrocarMalha(MeshCollider mc)
        {
            var atual = mc.sharedMesh;
            if (atual == null || atual.name.EndsWith(SUFIXO)) return false;
            if (!malhas.TryGetValue(atual.name, out var nova))
            {
                nova = Resources.Load<Mesh>(PASTA + atual.name + SUFIXO);
                malhas[atual.name] = nova;
            }
            if (nova == null) return false;
            mc.sharedMesh = nova;
            return true;
        }
    }
}
