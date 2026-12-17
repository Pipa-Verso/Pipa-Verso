# 09/10/2026: +40 moradores (37–76). Só com o Unity PARADO. Os 36 de antes ficam idênticos (2ª rodada de nascimento).
import subprocess
B = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/'


def editar(arq, pares):
    p = B + 'Scripts/' + arq; raw = open(p, 'rb').read(); bom = raw.startswith(b'\xef\xbb\xbf'); s = raw.decode('utf-8-sig')
    crlf = '\r\n' in s; s = s.replace('\r\n', '\n')
    for a, b in pares:
        assert a in s, (arq, a[:70]); s = s.replace(a, b, 1)
    if crlf: s = s.replace('\n', '\r\n')
    open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(s)


editar('Avatar/NpcsGenies.cs', [("        public const int QtdExtras = 36;",
                                 "        public const int QtdExtras = 76;   // 36 de 05/10 + 40 de 09/10 (≈120 avatares no total; Centro mais cheio)")])
editar('Mundo/PovoarCidade.cs', [
    ("        struct Bairro { public string nome; public Vector3 centro; public Vector2 meia; public int moradores, carros, caes; }",
     "        struct Bairro { public string nome; public Vector3 centro; public Vector2 meia; public int moradores, carros, caes, novos; }"),
    ('moradores = 6, carros = 10, caes = 0 },', 'moradores = 6, carros = 10, caes = 0, novos = 4 },'),
    ('meia = new Vector2(165f, 125f), moradores = 6, carros = 10, caes = 4 },', 'meia = new Vector2(165f, 125f), moradores = 6, carros = 10, caes = 4, novos = 5 },'),
    ('moradores = 6, carros = 14, caes = 4 },', 'moradores = 6, carros = 14, caes = 4, novos = 7 },'),
    ('moradores = 6, carros = 18, caes = 4 },', 'moradores = 6, carros = 18, caes = 4, novos = 12 },'),
    ('meia = new Vector2(190f, 142f), moradores = 6, carros = 12, caes = 4 },', 'meia = new Vector2(190f, 142f), moradores = 6, carros = 12, caes = 4, novos = 6 },'),
    ('meia = new Vector2(184f, 124f), moradores = 6, carros = 12, caes = 4 },', 'meia = new Vector2(184f, 124f), moradores = 6, carros = 12, caes = 4, novos = 6 },'),
    ("""                nm += Moradores(b, ref extra);
            }""", """                nm += Moradores(b, ref extra, b.moradores);
            }
            // 09/10/2026: +40 moradores numa 2ª rodada (os 36 de antes ficam idênticos: mesmo sorteio, mesmo lugar, mesma ficha)
            foreach (var b in Bairros) nm += Moradores(b, ref extra, b.novos);"""),
    ("        static int Moradores(Bairro b, ref int extra)", "        static int Moradores(Bairro b, ref int extra, int quantos)"),
    ("            for (int k = 0; k < b.moradores && extra < Avatares.NpcsGenies.QtdExtras; k++)",
     "            for (int k = 0; k < quantos && extra < Avatares.NpcsGenies.QtdExtras; k++)"),
])
subprocess.check_call(['python', 'D:/Pipa Verse/Pipa-Verse/tools/npcs/fichas_json.py', B + 'Resources/Npcs/fichas.json'])
print('ok')
