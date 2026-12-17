// [20/10/2026] T12 — só leitura: malhas que o final da rua vai recortar (local: pos, normal, uv; submalhas) -> T12/saida/dump/<n>.bin
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static readonly string[] ALVOS = {
    "ReeloCityBairros/MalhaViaria/Asfalto", "ReeloCityBairros/MalhaViaria/Calcadas", "ReeloCityBairros/MalhaViaria/Asfalto_Rua_do_Patio",
    "ReeloCityBairros/MalhaViaria/Calcada_Rua_do_Patio", "ReeloCityBairros/MalhaViaria/Preenchimento_frestas", "ReeloCityBairros/MalhaViaria/Sinalizacao_branca",
    "ReeloCityBairros/MalhaViaria/Sinalizacao_amarela", "ReeloCityBairros/Bairro_LajeNova/Asfalto", "ReeloCityBairros/Bairro_LajeNova/Calcadas",
    "ReeloCityBairros/Bairro_LajeNova/Guarda_corpos", "ReeloCityBairros/Bairro_LajeNova/Postes_ornamentais" };
  public static string Run(){
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string D="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T12/saida/dump/"; System.IO.Directory.CreateDirectory(D);
    var sb=new StringBuilder(); int k=0;
    foreach(var p in ALVOS){
      var go=GameObject.Find(p); if(!go){ sb.Append("FALTA "+p+"; "); continue; }
      var mf=go.GetComponent<MeshFilter>(); var m=mf.sharedMesh; var V=m.vertices; var Nn=m.normals; var U=m.uv;
      var M=go.transform.localToWorldMatrix;
      using(var bw=new System.IO.BinaryWriter(System.IO.File.Create(D+k+".bin"))){
        bw.Write(V.Length); bw.Write(m.subMeshCount);
        for(int i=0;i<V.Length;i++){ var w=M.MultiplyPoint3x4(V[i]); bw.Write(w.x); bw.Write(w.y); bw.Write(w.z);
          var n=Nn!=null&&Nn.Length==V.Length?M.MultiplyVector(Nn[i]).normalized:Vector3.up; bw.Write(n.x); bw.Write(n.y); bw.Write(n.z);
          var u=U!=null&&U.Length==V.Length?U[i]:Vector2.zero; bw.Write(u.x); bw.Write(u.y); }
        for(int s=0;s<m.subMeshCount;s++){ var T=m.GetTriangles(s); bw.Write(T.Length); foreach(var t in T) bw.Write(t); }
      }
      sb.Append($"{k}|{p}|{AssetDatabase.GetAssetPath(m)}|{m.name}|v{V.Length}|sub{m.subMeshCount}|uv2={m.uv2!=null&&m.uv2.Length>0}|col={m.colors!=null&&m.colors.Length>0}|tan={m.tangents!=null&&m.tangents.Length>0}|idx={m.indexFormat}|ident={(go.transform.localToWorldMatrix==Matrix4x4.identity)}\n"); k++;
    }
    System.IO.File.WriteAllText(D+"lista.txt",sb.ToString()); return sb.ToString();
  }
}
