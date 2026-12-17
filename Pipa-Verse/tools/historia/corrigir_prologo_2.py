"""Correções do 2º teste em Play do Prólogo (15/10/2026): relógio, encontro fora do toldo com câmera de lado. Fora do Play."""
import os
SCR = os.path.join(os.path.dirname(__file__), '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Scripts')


def edit(rel, pares):
    p = os.path.join(SCR, rel)
    b = open(p, 'rb').read()
    bom = b.startswith(b'\xef\xbb\xbf')
    t = b.decode('utf-8-sig')
    crlf = '\r\n' in t
    t = t.replace('\r\n', '\n')
    for a, c in pares:
        assert a in t, (rel, a[:70])
        t = t.replace(a, c, 1)
    if crlf:
        t = t.replace('\n', '\r\n')
    open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(t)
    print('ok', rel)


edit('JogoPrologo.cs', [
    ("""                var rel = GameObject.Find("Relogio");
                if (rel != null) lista.Add(rel);""", """                // há mais de um objeto "Relogio" na cena: pega o canvas do relógio do ciclo dia/noite
                foreach (var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (cv.name == "Relogio") lista.Add(cv.gameObject);"""),
    ("""                jogador.Teleportar(porta + fora * 1.0f);
                jogador.transform.rotation = Quaternion.LookRotation(fora);
                rig.yaw = Mathf.Atan2(fora.x, -fora.z);
                rig.pitch = 0.1f;""", """                // o encontro é na calçada, além do toldo da porta (1,8 m): o Digo espera 2,2 m adiante, para o lado da
                // rua por onde os dois vão correr; a câmera fica atrás do jogador, na calçada (fora do toldo)
                var rua = Vector3.Cross(Vector3.up, fora);
                jogador.Teleportar(porta + fora * 2.6f);
                jogador.transform.rotation = Quaternion.LookRotation(rua);
                rig.yaw = Mathf.Atan2(rua.x, -rua.z);
                rig.pitch = 0.12f;"""),
    ("""                    var pd = porta + fora * 3.2f + Vector3.Cross(Vector3.up, fora) * 0.4f;""",
     """                    var pd = porta + fora * 2.6f + Vector3.Cross(Vector3.up, fora) * 2.2f;"""),
])
