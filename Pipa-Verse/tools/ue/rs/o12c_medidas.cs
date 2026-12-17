// o12c (12/11/2026): mede, UMA vez e fora do Play, os 13 modelos de carro estacionado (Resources/Povoamento/Carros) e grava
// Resources/Povoamento/carros_medidas.json — o PovoarCidade passa a sortear e posicionar os carros sem carregar os modelos.
// Um modelo por vez (LoadPrefabContents + Unload + UnloadUnusedAssetsImmediate): nada de carga em massa.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Script
{
    static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture);
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        const string pasta = "Assets/PipaVerse/Resources/Povoamento/Carros";
        var caminhos = Directory.GetFiles(pasta, "*.prefab").Select(p => p.Replace('\\', '/')).OrderBy(p => p, System.StringComparer.Ordinal).ToList();
        var sb = new StringBuilder(); var log = new StringBuilder();
        sb.Append("{\"modelos\":[");
        int k = 0; float erroMax = 0f;
        foreach (var cam in caminhos)
        {
            var nome = Path.GetFileNameWithoutExtension(cam);
            var root = PrefabUtility.LoadPrefabContents(cam);
            try
            {
                var rs = root.GetComponentsInChildren<Renderer>();
                var b = new Bounds(root.transform.position, Vector3.zero); bool primeiro = true;
                foreach (var r in rs) { if (primeiro) { b = r.bounds; primeiro = false; } else b.Encapsulate(r.bounds); }
                bool aoLongoDeX = b.size.x > b.size.z;
                var esc = root.transform.localScale;
                var w2l = root.transform.worldToLocalMatrix; var S = Matrix4x4.Scale(esc);
                if (k++ > 0) sb.Append(',');
                sb.Append("{\"nome\":\"").Append(nome).Append("\",\"comprimento\":").Append(F(Mathf.Max(b.size.x, b.size.z)))
                  .Append(",\"largura\":").Append(F(Mathf.Min(b.size.x, b.size.z))).Append(",\"aoLongoDeX\":").Append(aoLongoDeX ? "true" : "false")
                  .Append(",\"escala\":[").Append(F(esc.x)).Append(',').Append(F(esc.y)).Append(',').Append(F(esc.z)).Append("],\"pecas\":[");
                int np = 0; var tipos = new HashSet<string>();
                foreach (var r in rs)
                {
                    tipos.Add(r.GetType().Name);
                    var rel = S * w2l * r.transform.localToWorldMatrix;
                    var lb = r.localBounds;
                    // conferência: a caixa do mundo refeita da local tem de bater com r.bounds
                    var m = r.transform.localToWorldMatrix; var c = m.MultiplyPoint3x4(lb.center); var e = lb.extents;
                    var ew = new Vector3(Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                                         Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                                         Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
                    erroMax = Mathf.Max(erroMax, (c - r.bounds.center).magnitude, (ew - r.bounds.extents).magnitude);
                    if (np++ > 0) sb.Append(',');
                    sb.Append("{\"m\":[");
                    for (int i = 0; i < 16; i++) { if (i > 0) sb.Append(','); sb.Append(F(rel[i])); }
                    sb.Append("],\"c\":[").Append(F(lb.center.x)).Append(',').Append(F(lb.center.y)).Append(',').Append(F(lb.center.z))
                      .Append("],\"e\":[").Append(F(e.x)).Append(',').Append(F(e.y)).Append(',').Append(F(e.z)).Append("]}");
                }
                sb.Append("]}");
                log.AppendLine($"{nome}: {np} peças ({string.Join("/", tipos)}), {Mathf.Max(b.size.x, b.size.z):F2} x {Mathf.Min(b.size.x, b.size.z):F2} m, escala {esc}, rot {root.transform.rotation.eulerAngles}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); EditorUtility.UnloadUnusedAssetsImmediate(); }
        }
        sb.Append("]}");
        const string saida = "Assets/PipaVerse/Resources/Povoamento/carros_medidas.json";
        File.WriteAllText(saida, sb.ToString());
        AssetDatabase.ImportAsset(saida);
        return $"{k} modelos gravados em {saida}; erro máx. caixa {erroMax:E2} m\n{log}";
    }
}
