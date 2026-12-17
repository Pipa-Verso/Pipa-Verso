# 16/10/2026 — aplica o sistema de equipamento de pipa/bag/baú (Bíblia Mestra P1/P2/P3) no projeto Unity.

# Só rodar com o Unity FORA do Play. Faz backup de cada arquivo (.antes-equip-2026-10-16) e confere cada troca

# (o trecho antigo precisa existir exatamente uma vez; senão nada é gravado).

import hashlib, os, re, shutil, sys



RAIZ = os.path.join(os.path.dirname(__file__), '..', '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Scripts')

RAIZ = os.path.normpath(RAIZ)

NOVO = os.path.join(os.path.dirname(__file__), 'novo')

BK = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Backups'))

SUF = '.antes-equip-2026-10-16'



TROCAS = {

    'Demo/EstadoDemo.cs': [

        ('        public string avatarGenies = "";\n',

         '        public string avatarGenies = "";\n'

         '        /// <summary>Equipamento de pipa por instância: pipa montada, peças, linhas, carretéis, baú (16/10/2026).</summary>\n'

         '        public EstadoEquipamento equip = new EstadoEquipamento();\n'),

        ('                e.campanha ??= new EstadoCampanha();\n                if (migrar) e.Salvar();',

         '                e.campanha ??= new EstadoCampanha();\n'

         '                e.equip ??= new EstadoEquipamento();\n'

         '                if (!e.equip.migrado) { e.MigrarEquipamento(); migrar = true; }\n'

         '                if (migrar) e.Salvar();'),

        ('            e.itens.Add("linha_50");\n',

         '            e.itens.Add("linha_50");\n            Equip.Inicial(e.equip);\n'),

        ('            roupaCima = n.roupaCima; roupaBaixo = n.roupaBaixo;',

         '            roupaCima = n.roupaCima; roupaBaixo = n.roupaBaixo; equip = n.equip;'),

        ('        public bool Tem(string item) => itens.Contains(item);',

         '        /// <summary>\n'

         '        /// Save antigo (pipa/linha/rabiola por id) → equipamento novo: pipa branca nível 1 + carretel nível 1 com 50 m;\n'

         '        /// pipas coloridas compradas viram skins; o carretel +10 m vira carretel nível 2 com linha; a rabiola colorida, rabiola nível 2.\n'

         '        /// </summary>\n'

         '        public void MigrarEquipamento()\n'

         '        {\n'

         '            Equip.Inicial(equip);\n'

         '            foreach (var s in new[] { "pipa_verde", "pipa_sol", "pipa_ceu", "pipa_fogo" })\n'

         '                if (Tem(s) && !equip.skins.Contains(s)) equip.skins.Add(s);\n'

         '            if (equip.skins.Contains(pipaModelo)) Equip.PipaEquipada(equip).skin = pipaModelo;\n'

         '            if (Tem("linha_60") || Tem("linha_70")) Equip.CriarCarretelComLinha(equip, 2, "colecionavel");\n'

         '            if (Tem("rabiola_colorida")) Equip.CriarItem(equip, "rabiola", 2, "colecionavel");\n'

         '        }\n\n'

         '        public bool Tem(string item) => itens.Contains(item);'),

        ('            public string parte;\n',

         '            public string parte;\n'

         '            // 16/10/2026: cartões de equipamento e ofertas da loja de pipas (Inventario)\n'

         '            /// <summary>uid do item de equipamento (ItemEq) que este cartão mostra.</summary>\n'

         '            public string uid = "";\n'

         '            /// <summary>Tipo real do equipamento (pipa, armacao, linha, carretel…); "tipo" é o modelo da vitrine.</summary>\n'

         '            public string eqTipo = "";\n'

         '            public int nivel;\n'

         '            public int precoRubis;\n'

         '            /// <summary>Oferta da loja: comprar · completar · recuperar ("" = item comum).</summary>\n'

         '            public string oferta = "";\n'),

        ('new Item { id = "pipa_branca", nome = "Pipa branca", tipo = "pipa", preco = 0,',

         'new Item { id = "pipa_branca", nome = "Aparência padrão", tipo = "skin", preco = 0,'),

        ('new Item { id = "pipa_verde", nome = "Pipa Verde", tipo = "pipa", preco = 80,',

         'new Item { id = "pipa_verde", nome = "Skin Verde", tipo = "skin", preco = Equip.PrecoSkinBasica,'),

        ('new Item { id = "pipa_sol", nome = "Pipa Sol", tipo = "pipa", preco = 120,',

         'new Item { id = "pipa_sol", nome = "Skin Sol", tipo = "skin", preco = Equip.PrecoSkinBasica,'),

        ('new Item { id = "pipa_ceu", nome = "Pipa Céu", tipo = "pipa", preco = 150,',

         'new Item { id = "pipa_ceu", nome = "Skin Céu", tipo = "skin", preco = Equip.PrecoSkinBasica,'),

        ('new Item { id = "pipa_fogo", nome = "Pipa Fogo", tipo = "pipa", preco = 200,',

         'new Item { id = "pipa_fogo", nome = "Skin Fogo", tipo = "skin", preco = Equip.PrecoSkinBasica,'),

    ],

    'JogoDemo.cs': [

        ('            var pm = Catalogo.De(estado.pipaModelo) ?? Catalogo.De("pipa_branca");\n'

         '            pipa.SetCor(pm.cor);\n'

         '            var ln = Catalogo.De(estado.linha) ?? Catalogo.De("linha_50");\n'

         '            pipa.maxLine = ln.metros;\n'

         '            bool rab = !string.IsNullOrEmpty(estado.rabiola);\n'

         '            pipa.tail = true;\n'

         '            pipa.stability = rab ? 3.6f : 3f;\n'

         '            if (rab) pipa.CoresRabiola(new Color(1f, 0.82f, 0.25f), new Color(0.2f, 0.55f, 0.95f));\n'

         '            else pipa.CoresRabiola(new Color(0.96f, 0.95f, 0.92f), new Color(0.9f, 0.22f, 0.27f));\n',

         '            AplicarPipaEquipada();   // 16/10/2026: conjunto equipado (JogoEquipamento)\n'),

        ('_ => Coletar("col_carretel", "linha_60", "Carretel +10 m"));',

         '_ => ColetarEquip("col_carretel", "Carretel nível 2 com linha de 60 m", e => Equip.CriarCarretelComLinha(e, 2, "colecionavel")));'),

        ('_ => Coletar("col_rabiola", "rabiola_colorida", "Rabiola colorida"));',

         '_ => ColetarEquip("col_rabiola", "Rabiola nível 2", e => Equip.CriarItem(e, "rabiola", 2, "colecionavel")));'),

        ('            inventario.aoMudarEquipamento = AoMudarEquipamentoComPrevia;\n',

         '            inventario.aoMudarEquipamento = AoMudarEquipamentoComPrevia;\n            ConfigurarEquipamento();\n'),

        ('            estadoPipaAnterior = pipa.state;\n',

         '            AtualizarPipaCaida();\n            estadoPipaAnterior = pipa.state;\n'),

    ],

    'Jogo.cs': [

        ('                        hud.Toast("Cortaram sua pipa!", "ruim");\n',

         '                        hud.Toast("Cortaram sua pipa!", "ruim");\n                        AoCortaremMinhaPipa();\n'),

        ('                    if (jogador.grounded)\n                    {\n                        pipa.Lancar(jogador.PosicaoMao());',

         '                    if (jogador.grounded && PodeSoltarPipa())\n                    {\n                        pipa.Lancar(jogador.PosicaoMao());'),

    ],

    'Pipa.cs': [

        ('        public void Pegar()\n',

         '        /// <summary>Some na hora em qualquer estado (pipa caída que foi para a loja, 16/10/2026).</summary>\n'

         '        public void Sumir()\n'

         '        {\n'

         '            state = EstadoPipa.Guardada;\n'

         '            SetVisible(false);\n'

         '        }\n\n'

         '        public void Pegar()\n'),

    ],

    'Demo/VitrinePrevia.cs': [

        ('                case "pipa":\n                    g = Pipa.ConstruirMalha(it.cor);\n                    break;',

         '                case "pipa":\n                case "skin":\n                case "componente":\n                    g = Pipa.ConstruirMalha(it.cor);\n                    break;'),

        ('g = RabiolaExposta(it.id == "rabiola_colorida");', 'g = RabiolaExposta(it.id == "rabiola_colorida" || it.nivel > 1);'),

        ('balancar = it.tipo == "pipa";', 'balancar = it.tipo == "pipa" || it.tipo == "skin";'),

        ('Quaternion.Euler(0f, it.tipo == "pipa" ? 0f : 200f, 0f)', 'Quaternion.Euler(0f, it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" ? 0f : 200f, 0f)'),

    ],

    'JogoCenasLoja.cs': [

        ('var cor = it.tipo == "pipa" ? it.cor : (Catalogo.De(estado.pipaModelo) ?? Catalogo.De("pipa_branca")).cor;',

         'var cor = it.tipo == "pipa" || it.tipo == "skin" || it.tipo == "componente" ? it.cor : CorPipaEquipada();'),

    ],

    'JogoInteriores.cs': [

        ('foreach (var it in Catalogo.Itens) if (it.tipo == "pipa") cores.Add(it.cor);',

         'foreach (var it in Catalogo.Itens) if (it.tipo == "skin") cores.Add(it.cor);'),

    ],

}



NOVOS = {  # arquivo em novo/ → destino em Scripts/

    'Equipamento.cs': 'Historia/Equipamento.cs',

    'JogoEquipamento.cs': 'JogoEquipamento.cs',

}





def md5(p):

    return hashlib.md5(open(p, 'rb').read()).hexdigest()





def main():

    resultado = {}

    for rel, trocas in TROCAS.items():

        p = os.path.join(RAIZ, rel)

        raw = open(p, 'rb').read()
        crlf = b'\r\n' in raw
        bom = raw.startswith(b'\xef\xbb\xbf')
        s = raw.decode('utf-8-sig').replace('\r\n', '\n')
        for velho, novo in trocas:
            if novo in s:
                continue  # já aplicado
            n = s.count(velho)
            if n != 1:
                sys.exit(f'ERRO {rel}: trecho aparece {n}x — nada gravado.\n{velho[:120]}')
            s = s.replace(velho, novo)
        if crlf:
            s = s.replace('\n', '\r\n')
        resultado[rel] = (s, bom)
    # Inventario: substitui o arquivo inteiro só se ninguém mexeu nele depois da cópia

    inv = os.path.join(RAIZ, 'Demo', 'Inventario.cs')

    md5_orig = open(os.path.join(os.path.dirname(__file__), 'inventario_original.md5')).read().split()[0]

    if md5(inv) != md5_orig and md5(inv) != md5(os.path.join(NOVO, 'Inventario.cs')):

        sys.exit('ERRO: Inventario.cs mudou desde a cópia (outra sessão?) — nada gravado.')



    if '--testar' in sys.argv:
        print('teste: todas as trocas encontradas, nada gravado'); return
    os.makedirs(BK, exist_ok=True)
    for rel, (s, bom) in resultado.items():

        p = os.path.join(RAIZ, rel)

        bk = os.path.join(BK, os.path.basename(rel) + SUF)

        if not os.path.exists(bk):

            shutil.copy2(p, bk)

        open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(s)

        print('ok', rel)

    bk = os.path.join(BK, 'Inventario.cs' + SUF)

    if not os.path.exists(bk):

        shutil.copy2(inv, bk)

    shutil.copy2(os.path.join(NOVO, 'Inventario.cs'), inv)

    print('ok Demo/Inventario.cs')

    for src, dst in NOVOS.items():

        shutil.copy2(os.path.join(NOVO, src), os.path.join(RAIZ, dst))

        print('ok', dst)





if __name__ == '__main__':

    main()

