using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Monta, em tempo de jogo, o Avatar humanoide (Mecanim) de um esqueleto com
    /// nomes de osso do Mixamo (os nossos modelos Meshy/Digo). Com ele a pose do
    /// personagem pode ser copiada para qualquer outro humanoide (avatar Genies).
    /// A pose de repouso vem da pose de ligação da malha (bindposes, a T-pose do
    /// modelo), não da pose atual: os moradores já estão animados quando o avatar
    /// Genies chega, e o repouso tirado da pose atual abria os braços de todos
    /// em quase T (26/09/2026).
    /// </summary>
    public static class EsqueletoHumano
    {
        /// <summary>Osso humano do Mecanim → nome do osso no rig Mixamo.</summary>
        static readonly (HumanBodyBones humano, string osso)[] Mapa =
        {
            (HumanBodyBones.Hips, "Hips"),
            (HumanBodyBones.Spine, "Spine"),
            (HumanBodyBones.Chest, "Spine1"),
            (HumanBodyBones.UpperChest, "Spine2"),
            (HumanBodyBones.Neck, "Neck"),
            (HumanBodyBones.Head, "Head"),
            (HumanBodyBones.LeftShoulder, "LeftShoulder"),
            (HumanBodyBones.LeftUpperArm, "LeftArm"),
            (HumanBodyBones.LeftLowerArm, "LeftForeArm"),
            (HumanBodyBones.LeftHand, "LeftHand"),
            (HumanBodyBones.RightShoulder, "RightShoulder"),
            (HumanBodyBones.RightUpperArm, "RightArm"),
            (HumanBodyBones.RightLowerArm, "RightForeArm"),
            (HumanBodyBones.RightHand, "RightHand"),
            (HumanBodyBones.LeftUpperLeg, "LeftUpLeg"),
            (HumanBodyBones.LeftLowerLeg, "LeftLeg"),
            (HumanBodyBones.LeftFoot, "LeftFoot"),
            (HumanBodyBones.LeftToes, "LeftToeBase"),
            (HumanBodyBones.RightUpperLeg, "RightUpLeg"),
            (HumanBodyBones.RightLowerLeg, "RightLeg"),
            (HumanBodyBones.RightFoot, "RightFoot"),
            (HumanBodyBones.RightToes, "RightToeBase"),
        };

        /// <summary>
        /// Avatar humanoide do rig sob <paramref name="raiz"/> (null se faltar osso
        /// obrigatório). O avatar vale para qualquer instância do mesmo modelo.
        /// </summary>
        static Vector3 Pos(Matrix4x4 m) => m.GetColumn(3);

        public static UnityEngine.Avatar Construir(Transform raiz)
        {
            var porNome = new Dictionary<string, Transform>();
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;

            var humanos = new List<HumanBone>();
            foreach (var (humano, osso) in Mapa)
            {
                if (!porNome.ContainsKey(osso)) continue;
                var hb = new HumanBone { humanName = HumanTrait.BoneName[(int)humano], boneName = osso };
                hb.limit.useDefaultValues = true;
                humanos.Add(hb);
            }

            // repouso em mundo de cada osso da pele: malha no mundo × inversa da bindpose
            var repouso = new Dictionary<Transform, Matrix4x4>();
            foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var sm = smr.sharedMesh;
                if (sm == null) continue;
                var bp = sm.bindposes;
                var bs = smr.bones;
                var malha = smr.transform.localToWorldMatrix;
                for (int i = 0; i < bs.Length && i < bp.Length; i++)
                    if (bs[i] != null && !repouso.ContainsKey(bs[i])) repouso[bs[i]] = malha * bp[i].inverse;
            }
            var mundo = new Dictionary<Transform, Matrix4x4>();
            Matrix4x4 Mundo(Transform t)
            {
                if (mundo.TryGetValue(t, out var m)) return m;
                if (repouso.TryGetValue(t, out m)) { }
                else if (t == raiz || t.parent == null) m = t.localToWorldMatrix;
                else m = Mundo(t.parent) * Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
                mundo[t] = m;
                return m;
            }

            // o Mecanim quer a referência em T-pose; os modelos do Meshy ficam no repouso
            // original (braços meio abaixados, que deformam melhor): a T-pose é montada
            // aqui, só na descrição do esqueleto — braços na horizontal, pernas retas
            var todos = raiz.GetComponentsInChildren<Transform>(true);
            var W = new Dictionary<Transform, Matrix4x4>();
            foreach (var t in todos) W[t] = Mundo(t);
            Transform Osso(string n) => porNome.TryGetValue(n, out var t) ? t : null;
            var coxaE = Osso("LeftUpLeg"); var coxaD = Osso("RightUpLeg");
            Vector3 cima = raiz.up;
            Vector3 esq = coxaE != null && coxaD != null ? (Pos(W[coxaE]) - Pos(W[coxaD])) : -raiz.right;
            esq = (esq - Vector3.Dot(esq, cima) * cima).normalized;
            void Alinhar(string osso, string filho, Vector3 alvo)
            {
                var b = Osso(osso); var c = Osso(filho);
                if (b == null || c == null) return;
                var dir = Pos(W[c]) - Pos(W[b]);
                if (dir.sqrMagnitude < 1e-10f) return;
                var r = Quaternion.FromToRotation(dir.normalized, alvo);
                var piv = Pos(W[b]);
                var m = Matrix4x4.Translate(piv) * Matrix4x4.Rotate(r) * Matrix4x4.Translate(-piv);
                foreach (var d in b.GetComponentsInChildren<Transform>(true)) W[d] = m * W[d];
            }
            Alinhar("LeftArm", "LeftForeArm", esq); Alinhar("LeftForeArm", "LeftHand", esq);
            Alinhar("RightArm", "RightForeArm", -esq); Alinhar("RightForeArm", "RightHand", -esq);
            Alinhar("LeftUpLeg", "LeftLeg", -cima); Alinhar("LeftLeg", "LeftFoot", -cima);
            Alinhar("RightUpLeg", "RightLeg", -cima); Alinhar("RightLeg", "RightFoot", -cima);

            var esqueleto = new List<SkeletonBone>();
            foreach (var t in todos)
            {
                var local = t == raiz || t.parent == null || !W.ContainsKey(t.parent) ? Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) : W[t.parent].inverse * W[t];
                esqueleto.Add(new SkeletonBone
                {
                    name = t.name,
                    position = local.GetColumn(3),
                    rotation = local.rotation,
                    scale = local.lossyScale,
                });
            }

            var desc = new HumanDescription
            {
                human = humanos.ToArray(),
                skeleton = esqueleto.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false,
            };
            var av = AvatarBuilder.BuildHumanAvatar(raiz.gameObject, desc);
            if (av == null || !av.isValid || !av.isHuman)
            {
                Debug.LogWarning($"EsqueletoHumano: avatar humanoide inválido para {raiz.name}");
                return null;
            }
            av.name = raiz.name + "_humano";
            return av;
        }
    }
}
