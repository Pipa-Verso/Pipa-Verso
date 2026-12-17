using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Impede que os braços entrem no corpo (mão dentro do quadril com o braço
    /// abaixado, antebraço dentro da barriga). As animações foram feitas para
    /// outro corpo; em personagens de quadril largo, corpo forte ou proporção de
    /// desenho a mão atravessava a malha (pedido do Eduardo, 26/09/2026).
    ///
    /// Na primeira vez mede o perfil real do corpo pela malha (largura e
    /// profundidade por altura, só vértices do tronco, quadril e coxas, sem os
    /// braços). A cada quadro, depois da animação e do espelho de pose, confere
    /// cotovelo, meio do antebraço e mão: se algum está dentro do perfil,
    /// abre o braço no ombro só o necessário para ficar de fora com folga.
    /// Funciona com Animator humanoide (Genies) ou com nomes de osso do Mixamo.
    /// </summary>
    [DefaultExecutionOrder(10005)]
    public class SemPenetracao : MonoBehaviour
    {
        const int Faixas = 24;
        const float Baixo = -0.55f, Alto = 0.75f; // metros em relação ao quadril, no eixo do corpo
        public float folga = 0.015f;

        Animator anim;
        EspelhoHumanoide espelho;
        Personagem personagemFonte;
        Transform quadril, peito, coxaE, coxaD;
        Transform[] ombro = new Transform[2], cotovelo = new Transform[2], mao = new Transform[2];
        // perfil: meia largura (lado esquerdo/direito) e meia profundidade por faixa de altura
        readonly float[] larguraE = new float[Faixas], larguraD = new float[Faixas], prof = new float[Faixas];
        float raioBraco = 0.045f;
        bool pronto;
        float escalaMedida; // o perfil é em metros: se o avatar muda de tamanho (criança), mede de novo
        int tentativas;
        bool doJogador;          // 01/12/2026: o Personagem que anima este corpo é o do jogador
        float proximaBusca;      // 01/12/2026: busca do Personagem sem achar, no máximo 1×/s
        float medirApos;         // 01/12/2026: roupa trocada — mede de novo depois disto (as peças novas já montadas)

        public void Configurar(Animator a) { anim = a; pronto = false; }

        /// <summary>
        /// 01/12/2026 (Eduardo, vídeo do andar, "braço de avião"): o perfil do corpo era medido uma vez só, com a roupa daquele momento
        /// — depois de vestir um casaco/saia e tirar, o braço continuava sendo aberto pelo contorno da roupa velha. Chamado pelo
        /// AvatarJogador ao trocar peça (AoRemontar): mede de novo daqui a 0,3 s, com o personagem parado.
        /// </summary>
        public void Remedir() { pronto = false; tentativas = 0; medirApos = Time.time + 0.3f; }

        bool corpoMudou;
        /// <summary>
        /// 13/12/2026 (T5, Ombros no espelho): o corpo mudou de forma (AvatarMontado.CorpoAplicado). O perfil é medido de novo no
        /// próximo LateUpdate, ANTES do ajuste do braço daquele quadro — sem quadro nenhum com o braço sem ajuste (o Remedir deixa 0,3 s
        /// sem ajuste) nem com o perfil velho (corpo menor: braço aberto contra um tronco que não existe; corpo maior: braço dentro).
        /// </summary>
        public void CorpoMudou() { corpoMudou = true; }

        /// <summary>O Personagem que anima este corpo: NPC antigo pelo espelho; jogador e NPC Genies, o do pai (o avatar é filho dele).</summary>
        Personagem Fonte()
        {
            if (personagemFonte != null) return personagemFonte;
            if (Time.time < proximaBusca) return null;
            proximaBusca = Time.time + 1f;
            if (espelho == null) espelho = GetComponent<EspelhoHumanoide>();
            personagemFonte = espelho != null && espelho.Fonte != null ? espelho.Fonte.GetComponentInChildren<Personagem>(true) : GetComponentInParent<Personagem>();
            doJogador = personagemFonte != null && personagemFonte.GetComponent<Jogador>() != null;
            return personagemFonte;
        }

        /// <summary>
        /// 01/12/2026 (Eduardo, vídeo do andar: braços abertos "de avião" andando): andando/correndo o braço fica com a animação. O andar
        /// novo (andar_natural, Walk_Loop da Quaternius) balança o braço rente ao corpo, e o perfil medido COM a roupa empurrava o braço
        /// para fora no ombro a cada quadro. Jogador: nada de ajuste em andar*/correr*/pular_correndo. NPC: como antes (correr e
        /// pular_correndo — antes só valia para o NPC antigo com espelho; o Genies não achava o Personagem) e também no andar_natural.
        /// </summary>
        bool Locomovendo()
        {
            var p = Fonte();
            if (p == null) return false;
            string a = p.Animacao, c = p.ClipeReal;
            if (a == "correr" || a == "pular_correndo" || c == "correr" || c == "pular_correndo" || c == Jogador.ANDAR_NATURAL) return true;
            return doJogador && a != null && (a.StartsWith("andar") || a.StartsWith("correr"));
        }

        void Start() { if (!pronto && MedirAgora()) Medir(); }

        // 05/11/2026 (agente I, ativação travada): os ~126 personagens da cidade mediam o perfil do corpo (malha assada) todos no
        // Start, dentro do quadro da ativação da cidade (editor: 2,0 s). No máximo MEDIDAS_POR_QUADRO por quadro; os outros medem
        // nos quadros seguintes pelo LateUpdate (que já mede enquanto não está pronto) — por baixo da tela de carregamento.
        const int MEDIDAS_POR_QUADRO = 6;
        static int quadroMedidas = -1, medidasNoQuadro;
        static bool MedirAgora()
        {
            if (Time.frameCount != quadroMedidas) { quadroMedidas = Time.frameCount; medidasNoQuadro = 0; }
            return medidasNoQuadro++ < MEDIDAS_POR_QUADRO;
        }

        Transform Osso(HumanBodyBones b, string nomeMixamo)
        {
            if (anim != null && anim.isHuman)
            {
                var t = anim.GetBoneTransform(b);
                if (t != null) return t;
            }
            return Achar(transform, nomeMixamo);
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

        /// <summary>Referencial do corpo: origem no quadril, X para a direita da bacia, Y subindo pela coluna.</summary>
        bool Referencial(out Vector3 o, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            o = x = y = z = Vector3.zero;
            if (quadril == null || peito == null || coxaE == null || coxaD == null) return false;
            o = quadril.position;
            x = (coxaD.position - coxaE.position).normalized;
            y = peito.position - quadril.position;
            y = (y - Vector3.Dot(y, x) * x).normalized;
            z = Vector3.Cross(x, y);
            return x.sqrMagnitude > 0.5f && y.sqrMagnitude > 0.5f;
        }

        void Medir()
        {
            if (++tentativas > 20) { enabled = false; return; }
            quadril = Osso(HumanBodyBones.Hips, "Hips");
            peito = Componentes.Ou(Osso(HumanBodyBones.Chest, "Spine1"), Osso(HumanBodyBones.Spine, "Spine"));
            coxaE = Osso(HumanBodyBones.LeftUpperLeg, "LeftUpLeg");
            coxaD = Osso(HumanBodyBones.RightUpperLeg, "RightUpLeg");
            ombro[0] = Osso(HumanBodyBones.LeftUpperArm, "LeftArm");
            ombro[1] = Osso(HumanBodyBones.RightUpperArm, "RightArm");
            cotovelo[0] = Osso(HumanBodyBones.LeftLowerArm, "LeftForeArm");
            cotovelo[1] = Osso(HumanBodyBones.RightLowerArm, "RightForeArm");
            mao[0] = Osso(HumanBodyBones.LeftHand, "LeftHand");
            mao[1] = Osso(HumanBodyBones.RightHand, "RightHand");
            if (!Referencial(out var o, out var ex, out var ey, out var ez) || ombro[0] == null || ombro[1] == null || mao[0] == null || mao[1] == null) return;

            // ossos dos braços (e dedos): vértices dominados por eles não entram no perfil do corpo
            var braco = new HashSet<Transform>();
            foreach (var s in ombro) foreach (var t in s.GetComponentsInChildren<Transform>(true)) braco.Add(t);
            System.Array.Clear(larguraE, 0, Faixas); System.Array.Clear(larguraD, 0, Faixas); System.Array.Clear(prof, 0, Faixas);
            var somaRaio = 0f; int nRaio = 0;
            var m = new Mesh();
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var sm = smr.sharedMesh;
                if (sm == null || !sm.isReadable) continue;
                var ossos = smr.bones;
                smr.BakeMesh(m, true);
                var vs = m.vertices;
                var bw = sm.boneWeights;
                if (bw.Length != vs.Length) continue;
                var mat = smr.transform.localToWorldMatrix;
                // eixo do antebraço para medir a grossura do braço
                for (int i = 0; i < vs.Length; i++)
                {
                    int bi = bw[i].boneIndex0;
                    if (bi < 0 || bi >= ossos.Length || ossos[bi] == null) continue;
                    var w = mat.MultiplyPoint3x4(vs[i]);
                    if (braco.Contains(ossos[bi]))
                    {
                        // grossura do braço: distância ao segmento cotovelo→mão
                        for (int s = 0; s < 2; s++)
                        {
                            if (ossos[bi] != cotovelo[s] || mao[s] == null) continue;
                            somaRaio += DistSegmento(w, cotovelo[s].position, mao[s].position); nRaio++;
                        }
                        continue;
                    }
                    var d = w - o;
                    float h = Vector3.Dot(d, ey);
                    if (h < Baixo || h > Alto) continue;
                    int f = Mathf.Clamp((int)((h - Baixo) / (Alto - Baixo) * Faixas), 0, Faixas - 1);
                    float px = Vector3.Dot(d, ex), pz = Mathf.Abs(Vector3.Dot(d, ez));
                    if (px < 0f) larguraE[f] = Mathf.Max(larguraE[f], -px); else larguraD[f] = Mathf.Max(larguraD[f], px);
                    prof[f] = Mathf.Max(prof[f], pz);
                }
            }
            Destroy(m);
            escalaMedida = transform.lossyScale.y;
            if (nRaio > 20) raioBraco = Mathf.Clamp(somaRaio / nRaio, 0.02f, 0.09f);
            pronto = true;
        }

        static float DistSegmento(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector3.Distance(p, a + ab * t);
        }

        /// <summary>Quanto o ponto está dentro do corpo, no lado do braço (0 = fora).</summary>
        float Penetracao(Vector3 p, int lado, Vector3 o, Vector3 ex, Vector3 ey, Vector3 ez, float raio)
        {
            var d = p - o;
            float h = Vector3.Dot(d, ey);
            if (h < Baixo || h > Alto) return 0f;
            int f = Mathf.Clamp((int)((h - Baixo) / (Alto - Baixo) * Faixas), 0, Faixas - 1);
            float px = Vector3.Dot(d, ex), pz = Mathf.Abs(Vector3.Dot(d, ez));
            if (pz > prof[f] + raio) return 0f; // na frente ou atrás do corpo
            // braço esquerdo tem de ficar à esquerda do contorno (px negativo)
            float limite = (lado == 0 ? larguraE[f] : larguraD[f]) + raio + folga;
            if (limite <= raio + folga + 0.001f) return 0f; // faixa sem corpo medido
            float fora = lado == 0 ? -px : px;
            return fora < limite ? limite - fora : 0f;
        }

        void LateUpdate()
        {
            // 01/12/2026: andando/correndo não mede (as coxas fora do repouso alargavam o perfil) nem empurra o braço (Locomovendo)
            bool locomovendo = Locomovendo();
            if (!pronto) { if (!locomovendo && Time.time >= medirApos && MedirAgora()) Medir(); return; }
            if (quadril == null || mao[0] == null || mao[1] == null) { pronto = false; tentativas = 0; return; } // esqueleto trocado
            if (Mathf.Abs(transform.lossyScale.y - escalaMedida) > 0.01f) { pronto = false; tentativas = 0; return; }
            if (locomovendo) return;
            // 13/12/2026 (T5): corpo novo = perfil novo neste mesmo quadro (se a medida falhar, o perfil anterior continua valendo)
            if (corpoMudou) { corpoMudou = false; tentativas = 0; Medir(); if (!pronto) return; }
            if (!Referencial(out var o, out var ex, out var ey, out var ez)) return;
            for (int lado = 0; lado < 2; lado++)
            {
                var sh = ombro[lado];
                if (sh == null || cotovelo[lado] == null) continue;
                // duas passadas: a primeira abre o braço, a segunda confere o que sobrou
                for (int it = 0; it < 2; it++)
                {
                    var el = cotovelo[lado].position;
                    var ha = mao[lado].position;
                    float pior = 0f; Vector3 ponto = ha;
                    foreach (var (p, r) in new[] { (el, raioBraco * 1.2f), ((el + ha) * 0.5f, raioBraco), (ha, raioBraco * 1.1f) })
                    {
                        float pen = Penetracao(p, lado, o, ex, ey, ez, r);
                        if (pen > pior) { pior = pen; ponto = p; }
                    }
                    if (pior <= 0f) break;
                    // gira o braço no ombro em torno do eixo "para a frente" do corpo, para fora
                    float dist = Vector3.Distance(sh.position, ponto);
                    if (dist < 0.05f) break;
                    float ang = Mathf.Asin(Mathf.Clamp01(pior / dist)) * Mathf.Rad2Deg;
                    // sinal: o braço esquerdo vai para −X do corpo, o direito para +X
                    var eixo = ez * (lado == 0 ? 1f : -1f);
                    var teste = Quaternion.AngleAxis(ang, eixo) * (ponto - sh.position);
                    float antes = Vector3.Dot(ponto - o, ex), depois = Vector3.Dot(sh.position + teste - o, ex);
                    bool certo = lado == 0 ? depois < antes : depois > antes;
                    if (!certo) eixo = -eixo;
                    sh.rotation = Quaternion.AngleAxis(ang, eixo) * sh.rotation;
                }
            }
        }
    }
}
