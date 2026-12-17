// refaz o NavMesh dos bairros novos (Editor/NavMeshBairros.Assar) depois da troca da Laje Nova (05/10)
using UnityEditor;
public static class Script {
    public static string Run() {
        var t = System.Type.GetType("PipaVerse.EditorTools.NavMeshBairros, Assembly-CSharp-Editor");
        if (t == null) return "ERRO: NavMeshBairros nao encontrado";
        return (string)t.GetMethod("Assar").Invoke(null, null);
    }
}
