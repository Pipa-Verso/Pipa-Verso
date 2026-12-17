using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse;

// Modo de edição. Mede folhas atravessando a GEOMETRIA VISUAL (colisores de câmera "cam_" das malhas da cidade e
// colisores do cenário), não só as caixas: um segmento do caule (centro do vaso, altura do vértice) até cada vértice da
// planta não pode cruzar superfície alguma. Profundidade = distância do ponto de cruzamento ao vértice.
public static class Script
{
    static int Mascara => Tri.MascaraCamera;
    static float Pior(Transform v, out Vector3 normal)
    {
        normal = Vector3.zero; float pior = 0f;
        var centro = v.position;
        foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.name != "planta" || mf.sharedMesh == null) continue;
            var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
            for (int i = 0; i < vs.Length; i += 2)
            {
                var w = M.MultiplyPoint3x4(vs[i]);
                var o = new Vector3(centro.x, w.y, centro.z);
                if (Physics.Linecast(o, w, out var h, Mascara, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform.root.name == "Vasos" || h.collider.transform.IsChildOf(v)) continue;
                    // chão sob o vaso (relevo, laje): não é parede
                    if (h.normal.y > 0.7f && h.point.y < v.position.y + 0.12f) continue;
                    if (h.collider.transform.root.name == "ChaoIrregular" || h.collider.name == "Cuboid_0") continue;
                    float d = Vector3.Distance(h.point, w);
                    if (d > pior) { pior = d; normal = h.normal; }
                }
            }
        }
        return pior;
    }
    public static string Run()
    {
        var sb = new StringBuilder(); var piores = new List<(float, string, Vector3)>();
        int total = 0, ruins = 0;
        foreach (Transform v in GameObject.Find("Vasos").transform)
        {
            if (!v.gameObject.activeInHierarchy) continue;
            total++;
            float p = Pior(v, out _);
            if (p > 0.01f) { ruins++; piores.Add((p, v.name, v.position)); }
        }
        sb.AppendLine($"vasos ativos={total} com folha atravessando geometria visual (>1cm)={ruins}");
        foreach (var p in piores.OrderByDescending(x => x.Item1).Take(15)) sb.AppendLine($"  {p.Item2} {p.Item3:F1} {p.Item1 * 100:F1}cm");
        File.WriteAllText(Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/vasos_visual.txt"), sb.ToString());
        return sb.ToString();
    }
}
