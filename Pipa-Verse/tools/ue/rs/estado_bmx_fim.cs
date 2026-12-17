using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pd = j.GetComponent<PipaVerse.Pedalar>();
    var bk = GameObject.Find("BMX_Azul_inicio").transform; var b = bk.GetComponent<PipaVerse.Bicicleta>();
    var off = Quaternion.Inverse(Quaternion.Euler(0, bk.eulerAngles.y, 0)) * (j.transform.position - bk.position);
    return $"ativo={pd.Ativo} congelado={j.congelado} cena={j.PoseCenaAtiva} bikeIncl={Mathf.DeltaAngle(0, bk.eulerAngles.z):F1} theta={b.Theta:F2} montada={b.Montada} jogador(local bike)=({off.x:F2},{off.y:F2},{off.z:F2})";
} }
