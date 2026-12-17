"""Aplica a base do modo história (etapa 1) no projeto Unity — rodar SÓ com o Unity fora do Play.

- copia tools/historia/unity/Historia/*.cs para Assets/PipaVerse/Scripts/Historia/
- troca Demo/EstadoDemo.cs (save em arquivo + Reelo Coins/Rubi + campanha + migração)
- renomeia as moedas nos usos (Inventario, Missao, JogoDemo, HudUI)
- liga o MotorHistoria no Jogo (JogoDemo.IniciarDemo)
- bloqueia lutas do jogador e briga de NPC durante missão da campanha (decisão do Eduardo, 15/10/2026)
Backups: Backups/<arquivo>.antes-historia-2026-10-15
"""
import os, shutil, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SCR = os.path.join(RAIZ, 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Scripts')
STG = os.path.join(os.path.dirname(__file__), 'unity')
BKP = os.path.join(RAIZ, 'Backups')
SUF = '.antes-historia-2026-10-15'


def backup(rel):
    src = os.path.join(SCR, rel)
    dst = os.path.join(BKP, rel.replace('/', '_').replace('\\', '_') + SUF)
    if os.path.exists(src) and not os.path.exists(dst):
        shutil.copy2(src, dst)


FORMATO = {}   # rel -> (bom, crlf): cada arquivo volta com o mesmo BOM e a mesma quebra de linha


def ler(rel):
    with open(os.path.join(SCR, rel), 'rb') as f:
        b = f.read()
    bom = b.startswith(b'\xef\xbb\xbf')
    t = b.decode('utf-8-sig')
    crlf = '\r\n' in t
    FORMATO[rel] = (bom, crlf)
    return t.replace('\r\n', '\n')


def gravar(rel, t, bom=None):
    b0, crlf = FORMATO.get(rel, (False, False))
    if crlf:
        t = t.replace('\n', '\r\n')
    with open(os.path.join(SCR, rel), 'w', encoding='utf-8-sig' if b0 else 'utf-8', newline='') as f:
        f.write(t)


def trocar(rel, pares, bom=None):
    backup(rel)
    t = ler(rel)
    for a, b in pares:
        if a not in t:
            sys.exit(f'ERRO: trecho não achado em {rel}: {a[:70]!r}')
        t = t.replace(a, b)
    gravar(rel, t, bom)
    print('ok', rel)


os.makedirs(BKP, exist_ok=True)

# 1) scripts novos
dst = os.path.join(SCR, 'Historia')
os.makedirs(dst, exist_ok=True)
for f in os.listdir(os.path.join(STG, 'Historia')):
    shutil.copy2(os.path.join(STG, 'Historia', f), os.path.join(dst, f))
    print('novo Historia/' + f)

# 2) save
backup('Demo/EstadoDemo.cs')
shutil.copy2(os.path.join(STG, 'Demo', 'EstadoDemo.cs'), os.path.join(SCR, 'Demo', 'EstadoDemo.cs'))
print('ok Demo/EstadoDemo.cs')

# 3) moedas
trocar('Demo/Inventario.cs', [
    ('comprar com Relo Coin,', 'comprar com Reelo Coins,'),
    ('Saldos de Relo\n    /// Coin e Relo Safira', 'Saldos de Reelo\n    /// Coins e Reelo Rubi'),
    ('Compras com Relo Coin.', 'Compras com Reelo Coins.'),
    ('{estado.reloCoin} Relo Coin    <color=#5a93ea>◆</color> {estado.reloSafira} Safira', '{estado.reeloCoins} Reelo Coins    <color=#5a93ea>◆</color> {estado.reeloRubis} Reelo Rubi'),
    ('$"{it.preco} Relo Coin"', '$"{it.preco} Reelo Coins"'),
    ('estado.reloCoin >= it.preco ? Pv.Laranja', 'estado.reeloCoins >= it.preco ? Pv.Laranja'),
    ('acao.interactable = estado.reloCoin >= it.preco;', 'acao.interactable = estado.reeloCoins >= it.preco;'),
    ('if (estado.reloCoin < it.preco) { mensagem.text = $"Faltam {it.preco - estado.reloCoin} Relo Coin para {it.nome}."; return; }',
     'if (estado.reeloCoins < it.preco) { mensagem.text = $"Faltam {it.preco - estado.reeloCoins} Reelo Coins para {it.nome}."; return; }'),
    ('estado.reloCoin -= it.preco;', 'estado.reeloCoins -= it.preco;'),
])
trocar('Demo/Missao.cs', [
    ('estado.reloCoin += 100;', 'estado.reeloCoins += 100;'),
    ('"+100 Relo Coin"', '"+100 Reelo Coins"'),
    ('Toma 100 Relo Coins', 'Toma 100 Reelo Coins'),
])
trocar('UI/HudUI.cs', [
    ('public void Moedas(int reloCoin, int reloSafira)\n        {\n            moedasTxt.text = $"<color=#ed7e2e>●</color> {reloCoin} Relo Coin   <color=#5a93ea>◆</color> {reloSafira} Safira";',
     'public void Moedas(int coins, int rubis)\n        {\n            moedasTxt.text = $"<color=#ed7e2e>●</color> {coins} Reelo Coins   <color=#5a93ea>◆</color> {rubis} Reelo Rubi";'),
])

# 4) Jogo: moedas + motor da campanha
backup('JogoDemo.cs')
t = ler('JogoDemo.cs')
n = t.count('estado.reloCoin') + t.count('estado.reloSafira')
t = t.replace('estado.reloCoin', 'estado.reeloCoins').replace('estado.reloSafira', 'estado.reeloRubis')
print(f'JogoDemo: {n} usos de moeda renomeados')
pares = [
    ('        Missao missao;\n',
     '        Missao missao;\n        /// <summary>Campanha da Bíblia Mestra (capítulos em Resources/Historia/capitulos).</summary>\n        Historia.MotorHistoria historia;\n        Dictionary<string, Vector3> pontosHistoria;\n'),
    ('            missao.planando = () => planador != null && planador.Ativo;\n',
     '            missao.planando = () => planador != null && planador.Ativo;\n\n'
     '            // ------------------------------------------------ campanha (Bíblia Mestra, 15/10/2026)\n'
     '            historia = gameObject.AddComponent<Historia.MotorHistoria>();\n'
     '            historia.hud = hud;\n'
     '            historia.dialogo = dialogo;\n'
     '            historia.gps = gps;\n'
     '            historia.entrada = entrada;\n'
     '            historia.estado = estado;\n'
     '            historia.posJogador = () => jogador.Posicao;\n'
     '            historia.resolverPonto = PontoHistoria;\n'
     '            historia.CarregarCapitulos();\n'),
    ('        Vector3 Chao(Vector3 p) => new Vector3(p.x, AlturaChao(p.x, p.z) + 0.05f, p.z);\n',
     '        Vector3 Chao(Vector3 p) => new Vector3(p.x, AlturaChao(p.x, p.z) + 0.05f, p.z);\n\n'
     '        /// <summary>Ponto da campanha: nome em Resources/Historia/pontos.json ({"nome":[x,y,z]} ou [x,z]) ou [x,y,z]/[x,z] direto.</summary>\n'
     '        Vector3? PontoHistoria(JToken t)\n'
     '        {\n'
     '            if (t is JArray a) return PontoDe(a);\n'
     '            if (pontosHistoria == null)\n'
     '            {\n'
     '                pontosHistoria = new Dictionary<string, Vector3>();\n'
     '                var ta = Resources.Load<TextAsset>("Historia/pontos");\n'
     '                if (ta != null) foreach (var kv in JObject.Parse(ta.text)) if (kv.Value is JArray pa) pontosHistoria[kv.Key] = PontoDe(pa);\n'
     '            }\n'
     '            return t != null && pontosHistoria.TryGetValue((string)t, out var p) ? p : (Vector3?)null;\n'
     '        }\n\n'
     '        Vector3 PontoDe(JArray a)\n'
     '        {\n'
     '            float x = (float)a[0], z = (float)a[a.Count - 1];\n'
     '            return new Vector3(x, a.Count >= 3 ? (float)a[1] : AlturaChao(x, z), z);\n'
     '        }\n'),
]
for a, b in pares:
    if a not in t:
        sys.exit(f'ERRO: trecho não achado em JogoDemo.cs: {a[:70]!r}')
    t = t.replace(a, b, 1)
gravar('JogoDemo.cs', t, bom=True)
print('ok JogoDemo.cs')

# 5) sem briga durante missão da campanha
trocar('Golpes.cs', [
    ('        bool Proximo(bool soco)\n        {\n',
     '        bool Proximo(bool soco)\n        {\n            if (PipaVerse.Historia.MotorHistoria.EmMissao) return false;   // 15/10/2026: na campanha o conflito é no céu (Bíblia Mestra)\n'),
])
trocar('Mundo/VidaNpc.cs', [
    ('                return !crianca && !idoso && ficha.cor >= 0.6f && ficha.pav >= 0.6f;',
     '                if (PipaVerse.Historia.MotorHistoria.EmMissao) return false;   // 15/10/2026: sem briga durante missão da campanha\n'
     '                return !crianca && !idoso && ficha.cor >= 0.6f && ficha.pav >= 0.6f;'),
])
print('PRONTO')
