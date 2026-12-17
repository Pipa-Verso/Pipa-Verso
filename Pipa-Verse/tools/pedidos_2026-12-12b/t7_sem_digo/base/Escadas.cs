using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Geometria exata das escadas da cidade (Resources/escadas_novas.json, gerado pelo
    /// refazer_escadas.py): cada lance tem origem, direção de subida, meia largura, chão do pé
    /// (baseY), primeira quina (sIni, distância da origem ao longo da direção), fim (sFim),
    /// número de degraus, espelho e piso. Os ciclos de subir/descer (captura CMU ajustada no
    /// Blender) foram feitos para essa geometria no referencial do Blender: primeira quina a
    /// 0,6 m da origem do ciclo, piso k a espelho·k.
    /// </summary>
    [System.Serializable]
    public class EscadaDef
    {
        public int id;
        public float ox, oz, dx, dz, meia, baseY, sIni, sFim, espelho, piso;
        public int degraus;
        public Vector3 Dir => new Vector3(dx, 0f, dz);
        public float Topo => baseY + espelho * degraus;
        /// <summary>Distância ao longo da subida (s) e lateral (t) de um ponto.</summary>
        public void Local(Vector3 p, out float s, out float t)
        {
            var r = new Vector3(p.x - ox, 0f, p.z - oz);
            s = Vector3.Dot(r, Dir);
            t = Vector3.Dot(r, new Vector3(-dz, 0f, dx));
        }
        /// <summary>Ponto do mundo na distância s da origem (no eixo do lance), altura y.</summary>
        public Vector3 Ponto(float s, float t, float y) => new Vector3(ox, y, oz) + Dir * s + new Vector3(-dz, 0f, dx) * t;
    }

    public static class Escadas
    {
        [System.Serializable] class Lista { public EscadaDef[] escadas; }
        static EscadaDef[] lista;
        public static EscadaDef[] Todas
        {
            get
            {
                if (lista == null)
                {
                    var ta = Resources.Load<TextAsset>("escadas_novas");
                    lista = ta != null ? JsonUtility.FromJson<Lista>(ta.text).escadas : new EscadaDef[0];
                }
                return lista;
            }
        }

        /// <summary>Lance criado em runtime (escada lateral de prédio alto). Entra na mesma busca do jogador.</summary>
        public static void Registrar(EscadaDef e)
        {
            if (e == null) return;
            var baseLista = Todas;
            var n = new EscadaDef[baseLista.Length + 1];
            baseLista.CopyTo(n, 0);
            n[baseLista.Length] = e;
            lista = n;
        }

        /// <summary>
        /// Lance sob o ponto p (dos pés): dentro da largura, entre 0,3 m antes da 1ª quina e o fim,
        /// e na faixa de altura do lance.
        /// </summary>
        public static EscadaDef Achar(Vector3 p, out float s, out float t)
        {
            s = t = 0f;
            foreach (var e in Todas)
            {
                e.Local(p, out float si, out float ti);
                if (Mathf.Abs(ti) > e.meia - 0.1f) continue;
                if (si < e.sIni - 0.3f || si > e.sFim) continue;
                if (p.y < e.baseY - 0.4f || p.y > e.Topo + 0.4f) continue;
                s = si; t = ti; return e;
            }
            return null;
        }
    }
}
