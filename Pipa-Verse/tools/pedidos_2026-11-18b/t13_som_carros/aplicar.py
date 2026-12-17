"""T13 (18/11/2026): aplica o som dos carros no Assets. SEGURAR tools/.trava_unity e tools/.trava_codigo antes, editor fora do Play.
 1) SonsCidade.cs: 3 edições PONTUAIS relendo o arquivo do disco (T11 também mexe nele): cria o SomVeiculos no Awake; motor antigo só
    com SomVeiculos.Ativo=false; buzina vira BuzinaDeVezEmQuando (mantém os argumentos do Tocar que estiverem lá, ex. grupo do T11).
 2) copia Scripts/Audio/SomVeiculos.cs(+meta) e Resources/SomVeiculos/ (3 laços .ogg + ajustes json, com .meta).
Cópia datada de antes em antes/. Uso: python -I aplicar.py
"""
import os, re, shutil, sys, time
RAIZ = os.environ.get("T13_RAIZ", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse")
AQUI = os.path.dirname(os.path.abspath(__file__))
SC = os.path.join(RAIZ, "Scripts/Audio/SonsCidade.cs")
carimbo = time.strftime("%Y-%m-%d_%H%M%S")

raw = open(SC, "rb").read()
bom = raw.startswith(b"\xef\xbb\xbf")
txt = raw.decode("utf-8-sig")
crlf = "\r\n" in txt
t = txt.replace("\r\n", "\n")
if "SomVeiculos" in t:
    print("SonsCidade já tem o SomVeiculos: não mexo nele")
else:
    os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True)
    shutil.copy2(SC, os.path.join(AQUI, "antes", f"SonsCidade_{carimbo}.cs"))
    # a) Awake: depois do laço das fontes soltas
    m = re.search(r'(var s = Fonte\("solto_" \+ i, true\);.*?soltos\.Add\(s\);\n {12}\}\n)', t, re.S)
    assert m, "âncora das fontes soltas não achada"
    ins = ("            // 18/11/2026 (T13): motor dos carros do trânsito passando perto — pool próprio (ver SomVeiculos), mesma vida deste objeto\n"
           "            if (GetComponent<SomVeiculos>() == null) gameObject.AddComponent<SomVeiculos>();\n")
    t = t[:m.end()] + ins + t[m.end():]
    # b) início do Transito
    a = "        void Transito(float dt)\n        {\n"
    assert t.count(a) == 1, "âncora do Transito"
    t = t.replace(a, a + "            // 18/11/2026 (T13): o motor dos carros passou para o SomVeiculos; o antigo abaixo só volta com SomVeiculos.Ativo = false (A/B)\n"
                         "            if (SomVeiculos.Ativo) { PararMotoresAntigos(); BuzinaDeVezEmQuando(dt); return; }\n")
    # c) buzina: do comentário até o fim do método
    m = re.search(r' {12}// buzina de vez em quando, de um carro parado perto\n(.*?)\n {8}\}\n', t, re.S)
    assert m, "âncora da buzina"
    corpo = m.group(1)
    mt = re.search(r'Tocar\((.*?)\);\s*break;', corpo, re.S)
    assert mt, "chamada Tocar da buzina"
    args = mt.group(1).replace("m.transform.position", "parado.transform.position")
    novo = ("            BuzinaDeVezEmQuando(dt);\n"
            "        }\n\n"
            "        void PararMotoresAntigos()\n"
            "        {\n"
            "            for (int i = 0; i < MOTORES; i++)\n"
            "                if (motorDe[i] != null || motores[i].isPlaying) { motorDe[i] = null; motores[i].Stop(); }\n"
            "        }\n\n"
            "        /// <summary>Buzina de vez em quando, de um carro parado perto (com o SomVeiculos, procurado na lista do trânsito).</summary>\n"
            "        void BuzinaDeVezEmQuando(float dt)\n"
            "        {\n"
            "            tBuzina -= dt;\n"
            "            if (tBuzina > 0f) return;\n"
            "            tBuzina = Random.Range(25f, 60f);\n"
            "            Motorista parado = null;\n"
            "            if (SomVeiculos.Ativo) parado = SomVeiculos.CarroParadoPerto(Ouvido, RAIO_MOTOR);\n"
            "            else foreach (var m in motorDe) if (m != null && m.v < 1f) { parado = m; break; }\n"
            f"            if (parado != null) Tocar({args});\n"
            "        }\n")
    t = t[:m.start()] + novo + t[m.end():]
    out = t.replace("\n", "\r\n") if crlf else t
    open(SC, "wb").write((b"\xef\xbb\xbf" if bom else b"") + out.encode("utf-8"))
    shutil.copy2(SC, os.path.join(AQUI, "unity/Scripts/Audio/SonsCidade.cs"))   # staging = o que ficou no Assets (para compilar.py)
    print("SonsCidade: 3 edições aplicadas; buzina Tocar(", args, ")")

for rel in ["Scripts/Audio/SomVeiculos.cs", "Scripts/Audio/SomVeiculos.cs.meta"]:
    shutil.copy2(os.path.join(AQUI, "unity", rel), os.path.join(RAIZ, rel))
dst = os.path.join(RAIZ, "Resources/SomVeiculos")
os.makedirs(dst, exist_ok=True)
for f in os.listdir(os.path.join(AQUI, "unity/Resources/SomVeiculos")):
    shutil.copy2(os.path.join(AQUI, "unity/Resources/SomVeiculos", f), os.path.join(dst, f))
shutil.copy2(os.path.join(AQUI, "unity/Resources/SomVeiculos.meta"), os.path.join(RAIZ, "Resources/SomVeiculos.meta"))
print("copiados SomVeiculos.cs e Resources/SomVeiculos")
