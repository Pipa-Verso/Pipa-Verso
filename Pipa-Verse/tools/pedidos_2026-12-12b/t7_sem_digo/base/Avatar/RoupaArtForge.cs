using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Roupa gerada no ArtForge (gerador da Genies) a partir das imagens de
    /// referência de um morador, com rig feito no Blender sobre o corpo Genies dele.
    ///
    /// A malha está no espaço da malha do corpo do avatar (o SkinnedMeshRenderer
    /// "Default"), e os pesos apontam para ossos pelo nome. No jogo ela usa os
    /// ossos e as poses de bind do próprio corpo vivo, então deforma igual ao corpo.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/Roupa ArtForge")]
    public class RoupaArtForge : ScriptableObject
    {
        public Mesh malha;
        public Material material;
        [Tooltip("Ossos dos pesos, na ordem dos índices de BoneWeight")]
        public string[] ossos;

        /// <summary>
        /// Veste a roupa no avatar Genies cuja raiz é <paramref name="raiz"/>.
        /// Devolve o renderer criado, ou null se o corpo não foi achado.
        /// </summary>
        public SkinnedMeshRenderer Vestir(Transform raiz, int camada)
        {
            if (raiz == null || malha == null) return null;
            // 13/10/2026: no avatar próprio o corpo vem em partes ("AvatarBase_..._N"), todas no mesmo espaço de malha do
            // antigo "Default" — junta os ossos e as poses de bind de todas elas
            SkinnedMeshRenderer corpo = null;
            var indice = new Dictionary<string, (Transform osso, Matrix4x4 bind)>();
            foreach (var s in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (s.sharedMesh == null || !(s.name == "Default" || s.name.StartsWith("AvatarBase_"))) continue;
                if (corpo == null || s.bones.Length > corpo.bones.Length) corpo = s;
                var bp = s.sharedMesh.bindposes;
                for (int i = 0; i < s.bones.Length && i < bp.Length; i++)
                    if (s.bones[i] != null && !indice.ContainsKey(s.bones[i].name)) indice[s.bones[i].name] = (s.bones[i], bp[i]);
            }
            if (corpo == null)
            {
                Debug.LogWarning("Roupa ArtForge " + name + ": corpo do avatar não encontrado");
                return null;
            }
            var bones = new Transform[ossos.Length];
            var binds = new Matrix4x4[ossos.Length];
            int faltou = 0;
            for (int i = 0; i < ossos.Length; i++)
            {
                if (indice.TryGetValue(ossos[i], out var o)) { bones[i] = o.osso; binds[i] = o.bind; }
                else { bones[i] = corpo.rootBone; binds[i] = Matrix4x4.identity; faltou++; }
            }
            // cópia por avatar: as poses de bind mudam com as proporções de cada morador
            var m = Instantiate(malha);
            m.bindposes = binds;
            // 29/10/2026: a mesma forma do corpo do menino/menina (o corpo já vem deformado)
            var montado = raiz.GetComponentInParent<PipaVerse.AvatarProprio.AvatarMontado>();
            if (montado != null) PipaVerse.AvatarProprio.FormaCorpo.Deformar(m, bones, montado.Forma, montado.CatalogoPecas);
            var go = new GameObject("roupa_artforge_" + name);
            go.layer = camada;
            go.transform.SetParent(corpo.transform.parent, false);
            go.transform.localPosition = corpo.transform.localPosition;
            go.transform.localRotation = corpo.transform.localRotation;
            go.transform.localScale = corpo.transform.localScale;
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = m;
            smr.bones = bones;
            smr.rootBone = corpo.rootBone;
            smr.sharedMaterial = material;
            smr.updateWhenOffscreen = false;
            smr.localBounds = corpo.localBounds;
            if (faltou > 0) Debug.LogWarning($"Roupa ArtForge {name}: {faltou} ossos sem par no corpo");
            return smr;
        }
    }
}
