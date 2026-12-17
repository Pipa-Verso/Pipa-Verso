# Guarda-chuva v3: a inclinação para fora vem do PULSO (a mão gira junto com o cabo, ±22° de desvio, dentro do limite ±30°),
# nunca do cabo girando dentro da mão — o encaixe mão×cabo continua o do Blender (≤ 0,1 mm). Mede dedos×eixo do cabo.
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera14/Scripts/GTA4/Chuva")
p = 'ChuvaNoNpc.cs'
s = open(p, encoding='utf-8').read()
def R(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)

R("""            var an = av.AnimatorVisivel; if (an == null) return;
            var mao = an.GetBoneTransform(HumanBodyBones.RightHand); var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var min = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (mao == null || med == null || ind == null || min == null) return;""",
"""            var an = av.AnimatorVisivel; if (an == null) return;
            var mao = an.GetBoneTransform(HumanBodyBones.RightHand); var med = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var ind = an.GetBoneTransform(HumanBodyBones.RightIndexProximal); var min = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            if (mao == null || med == null || ind == null || min == null) return;
            Colocar(an, mao, med, ind, min);
            if (!AjusteGuardaChuva) return;
            // escolhe inclinação/escala; a inclinação é aplicada no PULSO (a mão gira com o cabo dentro dela) e o objeto é recolocado
            Ajustar(an, out float th, out float k);
            if (th > 0.1f) { mao.RotateAround(mao.position, transform.forward, -th); Colocar(an, mao, med, ind, min); }
            guarda.transform.localScale *= k;
            var cab = an.GetBoneTransform(HumanBodyBones.Head);
            if (cab != null) { Medir(guarda.transform, cab, out var f, out var h); FolgaCabeloCm = f * 100f; HasteLadoCm = h * 100f; }
            InclinacaoGraus = th; DiametroCm = 2f * R_MOD * guarda.transform.lossyScale.x * 100f;
            DedosCaboMm = MedirDedos(an);
        }

        /// <summary>Menor distância (mm) dos ossos dos dedos da mão direita ao eixo do cabo, menos o raio do cabo (12 mm) — para o
        /// teste: igual com e sem inclinação = o cabo não gira dentro da mão.</summary>
        [System.NonSerialized] public float DedosCaboMm;
        float MedirDedos(Animator an)
        {
            var t = guarda.transform; float esc = t.lossyScale.x; float menor = 9f;
            var ossos = new[] { HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightThumbDistal };
            foreach (var o in ossos)
            {
                var b = an.GetBoneTransform(o); if (b == null) continue;
                var l = t.InverseTransformPoint(b.position);
                if (l.y < -0.16f || l.y > 0.10f) continue;                        // só na altura do cabo
                menor = Mathf.Min(menor, Mathf.Sqrt(l.x * l.x + l.z * l.z) * esc - 0.012f * esc);
            }
            return menor * 1000f;
        }

        void Colocar(Animator an, Transform mao, Transform med, Transform ind, Transform min)
        {""")

R("""            guarda.transform.localScale = Vector3.one * (s * Lm / pai);
            if (AjusteGuardaChuva) Ajustar(an, pai);
        }""", """            guarda.transform.localScale = Vector3.one * (s * Lm / pai);
        }""")

# Ajustar: devolve inclinação e escala, sem deixar a rotação aplicada
R("""        void Ajustar(Animator an, float pai)
        {
            var cab = an.GetBoneTransform(HumanBodyBones.Head); if (cab == null) return;""",
"""        void Ajustar(Animator an, out float thOut, out float kOut)
        {
            thOut = 0f; kOut = 1f;
            var cab = an.GetBoneTransform(HumanBodyBones.Head); if (cab == null) return;""")
R("""            t.localScale = esc0v * melhorK; t.rotation = Quaternion.AngleAxis(-melhorTh, fr) * rot0;
            FolgaCabeloCm = mf * 100f; HasteLadoCm = mh * 100f; InclinacaoGraus = melhorTh; DiametroCm = 2f * R_MOD * t.lossyScale.x * 100f;
        }""", """            t.localScale = esc0v; t.rotation = rot0;           // a inclinação vai para o pulso (quem chama)
            thOut = melhorTh; kOut = melhorK;
        }""")
open(p, 'w', encoding='utf-8', newline='').write(s)
print('ok')
