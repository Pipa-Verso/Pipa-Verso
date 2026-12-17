using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// 28/10/2026 (Eduardo: "quando um carro passa perto do avatar ele já colide e derruba o avatar"): o contato carro × pessoa
    /// era medido na cápsula do CharacterController (raio 0,32 m, mais larga que os ombros) — o carro passava a 10–20 cm do corpo
    /// e já contava como atropelamento de frente. Aqui o corpo de verdade vira esferas: as partes do corpo físico (se montado)
    /// ou os ossos do Animator humanoide (e o meio de cada segmento), cada um com a espessura real daquela parte.
    /// </summary>
    public static class ContatoCorpo
    {
        public const int MAX = 40;

        // osso, filho (meio do segmento; None = sem meio), raio (m, adulto) — tronco/cabeça/braços/pernas
        static readonly HumanBodyBones[] OSSO =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes,
        };
        static readonly HumanBodyBones[] FILHO =
        {
            HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.LastBone, HumanBodyBones.LastBone,
            HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LastBone,
            HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LastBone,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, HumanBodyBones.LastBone,
            HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, HumanBodyBones.LastBone,
        };
        static readonly float[] RAIO =
        {
            0.14f, 0.13f, 0.14f, 0.13f, 0.06f, 0.10f,
            0.055f, 0.045f, 0.045f,
            0.055f, 0.045f, 0.045f,
            0.085f, 0.06f, 0.05f, 0.04f,
            0.085f, 0.06f, 0.05f, 0.04f,
        };

        /// <summary>Esferas do corpo da pessoa (centro no mundo, raio). Devolve quantas; 0 = sem esqueleto (use a cápsula).</summary>
        public static int Esferas(GameObject pessoa, Vector3[] c, float[] r) => Esferas(pessoa, c, r, null);

        /// <summary>
        /// Igual a Esferas, e marca em <paramref name="braco"/> (se não for null) as esferas do braço/antebraço/mão.
        /// 29/10/2026 (T29, teste medido no Play: o carro passou com a mão a 0,6 cm do lado e o avatar caiu SEM batida — a esfera da
        /// mão, de lado, contava como "na frente do carro" e pedia o NMBrace, que desequilibrava e derrubava): o braço que raspa o
        /// carro não é atropelamento — quem decide o atropelamento/brace é o tronco, o quadril, a cabeça e as pernas; o braço só leva um empurrão.
        /// </summary>
        public static int Esferas(GameObject pessoa, Vector3[] c, float[] r, bool[] braco)
        {
            if (pessoa == null) return 0;
            var corpo = CorpoAtivo.De(pessoa, false);
            if (corpo != null && corpo.Montado)
            {
                int np = Mathf.Min(corpo.NumPartes, c.Length);
                for (int i = 0; i < np; i++)
                {
                    c[i] = corpo.OssoDaParte(i).position; r[i] = corpo.RaioDaParte(i);
                    if (braco != null && i < braco.Length) braco[i] = i >= (int)ParteCorpo.BracoE;   // BracoE..MaoD (TiposCorpo.ParteCorpo)
                }
                return np;
            }
            var an = Humanoide(pessoa);
            if (an == null) return 0;
            float esc = Mathf.Clamp(an.humanScale, 0.5f, 1.5f);
            int n = 0;
            for (int i = 0; i < OSSO.Length && n < c.Length - 1; i++)
            {
                var o = an.GetBoneTransform(OSSO[i]); if (o == null) continue;
                bool eBraco = i >= 6 && i <= 11;   // OSSO 6..11 = braço, antebraço e mão (E e D)
                if (braco != null && n < braco.Length) braco[n] = eBraco;
                c[n] = o.position; r[n] = RAIO[i] * esc; n++;
                if (FILHO[i] == HumanBodyBones.LastBone) continue;
                var f = an.GetBoneTransform(FILHO[i]); if (f == null) continue;
                if (braco != null && n < braco.Length) braco[n] = eBraco;
                c[n] = (o.position + f.position) * 0.5f; r[n] = RAIO[i] * esc; n++;
            }
            return n;
        }

        static readonly System.Collections.Generic.Dictionary<int, Animator> cache = new System.Collections.Generic.Dictionary<int, Animator>();

        // o Animator humanoide da pessoa (o jogador tem outros Animators: pipa, mochila…); guardado por pessoa
        static Animator Humanoide(GameObject pessoa)
        {
            int id = pessoa.GetInstanceID();
            if (cache.TryGetValue(id, out var a) && a != null && a.isActiveAndEnabled) return a;
            a = null;
            foreach (var x in pessoa.GetComponentsInChildren<Animator>())
                if (x.isActiveAndEnabled && x.isHuman && x.avatar != null) { a = x; break; }
            if (cache.Count > 512) cache.Clear();
            cache[id] = a;
            return a;
        }

        /// <summary>Penetração (m) de uma esfera (centro l no referencial da caixa, raio r) na caixa de meias medidas m; ≤ 0 = fora.</summary>
        public static float Penetracao(Vector3 l, Vector3 m, float r)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(l.x) - m.x), dy = Mathf.Max(0f, Mathf.Abs(l.y) - m.y), dz = Mathf.Max(0f, Mathf.Abs(l.z) - m.z);
            float fora = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            if (fora > 0f) return r - fora;
            return r + Mathf.Min(m.x - Mathf.Abs(l.x), Mathf.Min(m.y - Mathf.Abs(l.y), m.z - Mathf.Abs(l.z)));
        }
    }
}
