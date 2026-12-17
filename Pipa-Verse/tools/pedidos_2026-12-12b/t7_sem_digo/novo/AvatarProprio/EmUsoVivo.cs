using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// 11/12/2026 (Eduardo, item 2: "ao entrar em casa e ir ao quarto o avatar do jogador some"): quando a ReeloCity sai (o quarto é
    /// outra cena), os caches da cidade (FormaCorpo, AvatarMontado, CabeloSobChapeu, TingirRoupas) destruíam TODAS as malhas e
    /// texturas copiadas — "nenhum avatar vivo as usa: a cidade saiu". Mas o avatar do jogador continua vivo no quarto: as malhas do
    /// corpo e das roupas dele viravam nulas (só a mochila, que é asset, aparecia). Aqui: o que algum renderizador ainda vivo usa
    /// (de qualquer cena carregada, inclusive DontDestroyOnLoad); quem solta os caches não destrói isso.
    /// </summary>
    public static class EmUsoVivo
    {
        /// <summary>Malhas desenhadas agora por algum SkinnedMeshRenderer/MeshFilter vivo (ativo ou não).</summary>
        public static HashSet<Mesh> Malhas()
        {
            var s = new HashSet<Mesh>();
            foreach (var sk in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (sk != null && sk.sharedMesh != null) s.Add(sk.sharedMesh);
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mf != null && mf.sharedMesh != null) s.Add(mf.sharedMesh);
            return s;
        }

        /// <summary>Texturas presas nos materiais de algum renderizador vivo (ativo ou não).</summary>
        public static HashSet<Texture> Texturas()
        {
            var s = new HashSet<Texture>();
            var ids = new List<int>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    ids.Clear(); m.GetTexturePropertyNameIDs(ids);
                    foreach (var id in ids) { var t = m.GetTexture(id); if (t != null) s.Add(t); }
                }
            }
            return s;
        }
    }
}
