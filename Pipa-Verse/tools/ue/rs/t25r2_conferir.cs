// T25 rodada 2: SÓ LEITURA. Confere se os quarteirões LN_R1 do Unity têm exatamente os vértices dos bins de saida/unity e se a cena tem 0 blocos !u!115.
using UnityEngine; using UnityEditor; using System.IO; using System.Linq;
public static class Script {
  static int Conta(string arq, bool semPintura) {
    int tot = 0;
    using (var b = new BinaryReader(File.OpenRead(arq))) { int ns = b.ReadInt32();
      for (int s = 0; s < ns; s++) { var mat = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int nv = b.ReadInt32();
        b.BaseStream.Seek(nv * 32L, SeekOrigin.Current); int ni = b.ReadInt32(); b.BaseStream.Seek(ni * 4L, SeekOrigin.Current);
        if (!(semPintura && (mat == "faixa_branca" || mat == "Faixa_amarela"))) tot += nv; } }
    return tot;
  }
  public static string Run() {
    var U = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/saida/unity/";
    var pai = GameObject.Find("MalhaViaria/LN_R1_Ruas"); if (!pai) return "ERRO sem LN_R1_Ruas";
    int ok = 0, ruim = 0; var sb = new System.Text.StringBuilder();
    foreach (Transform q in pai.transform) {
      for (int k = 0; k < 3; k++) { var f = U + q.name + "_L" + k + ".bin"; if (!File.Exists(f)) continue;
        var mf = q.Find(q.name + "_LOD" + k)?.GetComponent<MeshFilter>(); int e = Conta(f, false);
        if (mf && mf.sharedMesh && mf.sharedMesh.vertexCount == e) ok++; else { ruim++; sb.Append($"{q.name} LOD{k} {(mf && mf.sharedMesh ? mf.sharedMesh.vertexCount : -1)}!={e}; "); } }
      var mc = q.GetComponent<MeshCollider>(); var f1 = U + q.name + "_L1.bin";
      if (mc && File.Exists(f1)) { if (mc.sharedMesh && mc.sharedMesh.vertexCount == Conta(f1, true)) ok++; else { ruim++; sb.Append($"{q.name} COL; "); } }
    }
    var cena = pai.scene; int n115 = File.ReadAllText(Path.GetFullPath(cena.path)).Split('\n').Count(l => l.StartsWith("--- !u!115"));
    return $"malhas iguais aos bins: {ok}, diferentes: {ruim} {sb} | cena suja={cena.isDirty} blocos !u!115={n115}";
  }
}
