using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse;

// Modo de edição. Critério: nenhum vértice da planta pode atravessar geometria visual (segmento caule→vértice sem cruzar
// superfície, ignorando o chão sob o vaso). Remédios em ordem: girar (24 passos), afastar da parede (até 0,6 m, com chão e
// espaço), podar até 0,70. O que sobrar fica listado (posição, giro, normal da parede, profundidade) para a variante de
// planta com lado plano feita no Blender; nada é retirado nesta etapa.
public static class Script
{
    static float Pior(Transform v, out Vector3 normal)
    {
        normal = Vector3.zero; float pior = 0f; var soma = Vector3.zero;
        foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.name != "planta" || mf.sharedMesh == null) continue;
            var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
            for (int i = 0; i < vs.Length; i += 2)
            {
                var w = M.MultiplyPoint3x4(vs[i]);
                var o = new Vector3(v.position.x, w.y, v.position.z);
                if (!Physics.Linecast(o, w, out var h, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) continue;
                if (h.collider.transform.root.name == "Vasos" || h.collider.transform.IsChildOf(v)) continue;
                if (h.normal.y > 0.7f && h.point.y < v.position.y + 0.12f) continue;
                if (h.collider.transform.root.name == "ChaoIrregular" || h.collider.name == "Cuboid_0") continue;
                float d = Vector3.Distance(h.point, w);
                if (d > pior) pior = d;
                var n = h.normal; n.y = 0f; soma += n.normalized * d;
            }
        }
        if (soma.sqrMagnitude > 1e-6f) normal = soma.normalized;
        return pior;
    }
    static float Chao(Vector3 p)
    {
        float best = float.NaN;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore))
        { if (h.collider.transform.root.name == "Vasos") continue; if (float.IsNaN(best) || h.point.y > best) best = h.point.y; }
        return best;
    }
    static bool Livre(Transform v)
    {
        var b = new Bounds(v.position + Vector3.up * 0.35f, new Vector3(0.5f, 0.6f, 0.5f));
        foreach (var c in Physics.OverlapBox(b.center, b.extents * 0.9f, Quaternion.identity, ~(1 << Tri.CamadaSoCamera)))
        {
            if (c.transform.root.name == "Vasos" || c.transform.root.name == "ChaoIrregular" || c.name == "Cuboid_0") continue;
            if (c.bounds.max.y <= v.position.y + 0.03f) continue;
            return false;
        }
        return true;
    }
    public static string Run()
    {
        int ok = 0, girados = 0, afastados = 0, podados = 0, pendentes = 0;
        var pend = new StringBuilder();
        foreach (Transform v in GameObject.Find("Vasos").transform)
        {
            if (!v.gameObject.activeInHierarchy) continue;
            var pos0 = v.position; var rot0 = v.rotation;
            float prof = Pior(v, out var normal);
            if (prof <= 0.01f) { ok++; continue; }
            // giro
            float melhor = prof; var melhorRot = rot0;
            for (int k = 1; k < 24; k++)
            {
                v.rotation = rot0 * Quaternion.Euler(0f, k * 15f, 0f); Physics.SyncTransforms();
                float p = Pior(v, out _);
                if (p < melhor) { melhor = p; melhorRot = v.rotation; }
                if (p <= 0.01f) break;
            }
            v.rotation = melhorRot; Physics.SyncTransforms();
            if (melhor <= 0.01f) { girados++; continue; }
            // afasta na direção da normal da parede (para longe dela)
            bool res = false; var basePos = v.position;
            Pior(v, out normal);
            if (normal.sqrMagnitude > 0.5f)
                for (int it = 1; it <= 12 && !res; it++)
                {
                    var np = basePos + normal * (0.05f * it);
                    float ch = Chao(np);
                    if (float.IsNaN(ch) || Mathf.Abs(ch - pos0.y) > 0.25f) break;
                    np.y = ch; v.position = np; Physics.SyncTransforms();
                    if (!Livre(v)) break;
                    if (Pior(v, out _) <= 0.01f) res = true;
                }
            if (res) { afastados++; continue; }
            v.position = basePos; Physics.SyncTransforms();
            // poda leve
            var planta = v.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "planta");
            if (planta != null)
            {
                var e0 = planta.localScale;
                for (float f = 0.92f; f >= 0.7f; f -= 0.04f)
                {
                    planta.localScale = e0 * f; Physics.SyncTransforms();
                    if (Pior(v, out _) <= 0.01f) { res = true; break; }
                }
                if (res) { podados++; continue; }
                planta.localScale = e0;
            }
            float pf = Pior(v, out var nf);
            pendentes++;
            pend.AppendLine($"{v.name}\t{v.position.x:F3}\t{v.position.y:F3}\t{v.position.z:F3}\tyaw={v.eulerAngles.y:F0}\tparedeN={nf.x:F2},{nf.z:F2}\tprof={pf * 100:F0}cm\tesc={v.lossyScale.x:F2}");
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        File.WriteAllText(Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/vasos_pendentes.txt"), pend.ToString());
        return $"ok={ok} girados={girados} afastados={afastados} podados={podados} pendentes(lado plano)={pendentes}";
    }
}
