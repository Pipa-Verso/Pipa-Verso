using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// 25/11/2026 (P07 / BUG-ROUPA-NPC-AXILA, lei "nada entra em nada"): na roupa de cima, a face de dentro da manga junto da axila
    /// (pesos só no braço: ArmTwist1/2/3) passava para dentro do tronco da própria peça quando o braço desce (empinar: 20–41 mm em 100%
    /// dos quadros, medida por número de voltas). Passo ÚNICO e determinístico, junto da forma do corpo (FormaCorpo.Malha, uma vez
    /// por malha): cada vértice da manga que, em repouso, fica a menos de <see cref="Raio"/> da superfície do tronco da MESMA peça
    /// recebe parte dos pesos do vértice do tronco mais perto (até <see cref="Forca"/>, menos quanto mais longe), e passa a seguir o
    /// tronco na axila. Os dois lados (a regra não depende do lado). Nada por quadro; nada muda em repouso (só pesos).
    /// </summary>
    public static class AxilaRoupa
    {
        /// <summary>Liga/desliga (medição antes × depois).</summary>
        public static bool Ligado = true;
        /// <summary>Distância (m, em repouso) até o tronco da peça dentro da qual a manga recebe peso do tronco.</summary>
        public static float Raio = 0.10f;   // 25/11: validado pelos .obj (moletom e camiseta: 0 dentro com 0,10 m e 0,9)
        /// <summary>Fração máxima dos pesos do tronco (vértice colado no tronco); cai a 0 na distância <see cref="Raio"/>.</summary>
        public static float Forca = 0.9f;
        /// <summary>Medição: malhas corrigidas e vértices que receberam peso do tronco.</summary>
        public static int Malhas, Vertices;
        /// <summary>Medição: por malha corrigida, os índices que mudaram e os pesos de antes (para medir o deslocamento visível).</summary>
        public static readonly Dictionary<Mesh, KeyValuePair<int[], BoneWeight[]>> Mudancas = new Dictionary<Mesh, KeyValuePair<int[], BoneWeight[]>>();

        static bool Braco(string n) => n.Contains("ArmTwist") || n.EndsWith("LeftArm") || n.EndsWith("RightArm") || n.EndsWith("LeftArmBind") || n.EndsWith("RightArmBind");
        static bool Tronco(string n) => n.Contains("Spine") || n.Contains("Chest");

        /// <summary>Corrige os pesos da manga na axila da malha <paramref name="m"/> (cópia legível, já com a forma do corpo).</summary>
        public static void Corrigir(Mesh m, Transform[] ossos)
        {
            if (!Ligado || m == null || !m.isReadable || ossos == null || !m.name.StartsWith("WardrobeGear")) return;
            var v = m.vertices; var bw = m.boneWeights; int n = Mathf.Min(v.Length, bw.Length); if (n == 0) return;
            var cls = new byte[n];
            for (int i = 0; i < n; i++)
            {
                int b = bw[i].boneIndex0; var t = b >= 0 && b < ossos.Length ? ossos[b] : null; if (t == null) continue;
                cls[i] = Braco(t.name) ? (byte)1 : Tronco(t.name) ? (byte)2 : (byte)0;
            }
            var grade = new Dictionary<Vector3Int, List<int>>(); float C = Mathf.Max(0.01f, Raio);
            for (int i = 0; i < n; i++) if (cls[i] == 2) { var k = Vector3Int.FloorToInt(v[i] / C); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(i); }
            if (grade.Count == 0) return;
            int mudou = 0; var idxs = new List<int>(); var antes = new List<BoneWeight>();
            for (int i = 0; i < n; i++)
            {
                if (cls[i] != 1) continue;
                var k = Vector3Int.FloorToInt(v[i] / C); int bj = -1; float bd = Raio * Raio;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                    if (grade.TryGetValue(k + new Vector3Int(x, y, z), out var l)) foreach (int j in l) { float d = (v[i] - v[j]).sqrMagnitude; if (d < bd) { bd = d; bj = j; } }
                if (bj < 0) continue;
                float f = Forca * (1f - Mathf.Sqrt(bd) / Raio);
                if (f <= 0.001f) continue;
                idxs.Add(i); antes.Add(bw[i]); bw[i] = Misturar(bw[i], bw[bj], f); mudou++;
            }
            if (mudou == 0) return;
            m.boneWeights = bw; Malhas++; Vertices += mudou; Mudancas[m] = new KeyValuePair<int[], BoneWeight[]>(idxs.ToArray(), antes.ToArray());
        }

        /// <summary>(1 − f)·a + f·b, ficando com as 4 maiores influências, normalizadas.</summary>
        static BoneWeight Misturar(BoneWeight a, BoneWeight b, float f)
        {
            var w = new Dictionary<int, float>();
            void Por(int i, float p) { if (p <= 0f) return; w[i] = (w.TryGetValue(i, out var o) ? o : 0f) + p; }
            Por(a.boneIndex0, a.weight0 * (1 - f)); Por(a.boneIndex1, a.weight1 * (1 - f)); Por(a.boneIndex2, a.weight2 * (1 - f)); Por(a.boneIndex3, a.weight3 * (1 - f));
            Por(b.boneIndex0, b.weight0 * f); Por(b.boneIndex1, b.weight1 * f); Por(b.boneIndex2, b.weight2 * f); Por(b.boneIndex3, b.weight3 * f);
            var lista = new List<KeyValuePair<int, float>>(w); lista.Sort((x, y) => y.Value.CompareTo(x.Value));
            float s = 0f; for (int i = 0; i < lista.Count && i < 4; i++) s += lista[i].Value; if (s <= 0f) return a;
            var r = new BoneWeight();
            if (lista.Count > 0) { r.boneIndex0 = lista[0].Key; r.weight0 = lista[0].Value / s; }
            if (lista.Count > 1) { r.boneIndex1 = lista[1].Key; r.weight1 = lista[1].Value / s; }
            if (lista.Count > 2) { r.boneIndex2 = lista[2].Key; r.weight2 = lista[2].Value / s; }
            if (lista.Count > 3) { r.boneIndex3 = lista[3].Key; r.weight3 = lista[3].Value / s; }
            return r;
        }
    }
}
