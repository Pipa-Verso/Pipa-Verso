var go = UnityEngine.GameObject.Find("Interiores"); if (go == null) return "Interiores nao encontrado";
int ativos = 0, inativos = 0, rOff = 0; var ex = new System.Text.StringBuilder();
foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(true)) {
    var r = mf.GetComponent<UnityEngine.MeshRenderer>();
    if (!mf.gameObject.activeInHierarchy) inativos++; else if (r == null || !r.enabled) rOff++; else ativos++;
    if (ex.Length < 300) ex.Append(mf.transform.parent.name + "/" + mf.name + "(" + mf.gameObject.activeInHierarchy + ") ");
}
return "ativo=" + go.activeInHierarchy + " filhos=" + go.transform.childCount + " ativos=" + ativos + " inativos=" + inativos + " rendererOff=" + rOff + " ex: " + ex;
