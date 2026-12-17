using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
// Instâncias de AberturasInstanciadas (janelas/portas/vasos dos assets) nas frentes e dentro das 3 lojas.
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var zonas = new[] { ("Wear", new Bounds(new Vector3(14f, 3f, 55.5f), new Vector3(10.6f, 7f, 9f))), ("Pipas", new Bounds(new Vector3(25f, 3f, 55.5f), new Vector3(10.6f, 7f, 9f))), ("Barb", new Bounds(new Vector3(38.65f, 3f, 55.2f), new Vector3(6.6f, 7f, 8f))) };
    foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
        var b = ab.Dados.bytes; int p = 0;
        for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) {
            int n = System.BitConverter.ToInt32(b, p); p += 4;
            for (int i = 0; i < n; i++) {
                var m = new Matrix4x4(); for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(b, p); p += 4; }
                var pos = (Vector3)m.GetColumn(3);
                foreach (var (nz, z) in zonas) if (z.Contains(pos))
                    sb.AppendLine($"{ab.name} peça {q} '{(ab.Pecas[q].Perto ? ab.Pecas[q].Perto.name : "?")}' soPerto={ab.Pecas[q].SoPerto} inst {i} em {nz}: pos {pos}");
            }
        }
        sb.AppendLine($"{ab.name}: dados={AssetDatabase.GetAssetPath(ab.Dados)}");
    }
    return sb.ToString();
} }
