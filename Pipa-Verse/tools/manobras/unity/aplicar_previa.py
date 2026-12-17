"""18/10/2026: prévia da manobra nas lojas (o avatar do jogador fazendo a manobra selecionada) + ícone das manobras de bike
e skate nos cartões. Copia Scripts/Demo/PreviaManobra.cs e troca trechos em VitrinePrevia.cs, Bicicleta.cs e Inventario.cs
(cada trecho UMA vez). Backup: Backups/<nome>_antes_previa_manobra_1810.cs. Uso: python aplicar_previa.py [--conferir]
"""
import os, shutil, sys

sys.stdout.reconfigure(encoding='utf-8')
AQUI = os.path.dirname(os.path.abspath(__file__))
UNITY = os.path.join(AQUI, '..', '..', '..', 'PipaVerse-Unity63')
SCRIPTS = os.path.join(UNITY, 'Assets', 'PipaVerse', 'Scripts')
CONFERIR = '--conferir' in sys.argv

TROCAS = {
    'Demo/VitrinePrevia.cs': [
        ('''        bool balancar; // pipa: a vela tem uma face só, então balança em vez de dar a volta''',
         '''        bool balancar; // pipa: a vela tem uma face só, então balança em vez de dar a volta
        bool fixo;     // 18/10/2026: prévia de manobra (avatar fazendo a manobra) não gira'''),
        ('''            if (it == null) { Limpar(); return; }
            if (atualId == it.id && atual != null) return;
            Limpar();''',
         '''            if (it == null) { Limpar(); return; }
            if (atualId == it.id && atual != null) return;
            Limpar();
            if (PreviaManobra.EhManobra(it))
            {
                // 18/10/2026: o avatar do jogador fazendo a manobra, de 3/4, câmera parada
                atual = PreviaManobra.Criar(it, jogo);
                atualId = it.id;
                if (atual == null) return;
                fixo = true; balancar = false;
                girador.rotation = Quaternion.identity;
                atual.transform.SetParent(girador, true);
                var pm = atual.GetComponent<PreviaManobra>();
                atual.transform.position = Palco - pm.FocoLocal;
                float d = pm.Raio / Mathf.Sin(camGrande.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
                camGrande.transform.position = Palco + new Vector3(0f, pm.Raio * 0.2f, -d);
                camGrande.transform.LookAt(Palco);
                camGrande.enabled = true;
                return;
            }'''),
        ('''            atual = null;
            atualId = null;''',
         '''            atual = null;
            atualId = null;
            fixo = false;'''),
        ('''            if (girador == null) return;''',
         '''            if (girador == null || fixo) return;'''),
    ],
    'Bicicleta.cs': [
        ('''        /// <summary>Só a roda da frente num ângulo (rad) diferente da de trás.</summary>''',
         '''        /// <summary>Cópia (prévia da loja): o repouso de cada peça vem da bike original, não do quadro em que ela foi copiada.</summary>
        public void RepousoDe(Bicicleta orig)
        {
            if (orig == null) return;
            foreach (var kv in porNome)
            {
                if (!orig.porNome.TryGetValue(kv.Key, out var o)) continue;
                var p = kv.Value; p.pos = o.pos; p.rot = o.rot; p.centro = o.centro;
                p.t.localPosition = p.pos; p.t.localRotation = p.rot;
            }
            zFrente = orig.zFrente; zTras = orig.zTras;
        }

        /// <summary>Só a roda da frente num ângulo (rad) diferente da de trás.</summary>'''),
    ],
    'Demo/Inventario.cs': [
        ('''                if (it.oferta == "pp_manobra")
                {
                    // manobra de pipa: o ícone branco da manobra (o mesmo do botão em cima do minimapa) no disco azul-marinho
                    moldura.GetComponent<Image>().color = new Color(0.09f, 0.13f, 0.33f);
                    UIUtil.Ancorar(icone.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(lado * 0.72f, lado * 0.72f));
                    icone.texture = BarraManobras.Icone("pipa", it.uid); icone.color = Color.white;
                }''',
         '''                if (PreviaManobra.EhManobra(it))
                {
                    // manobra (pipa, bike, skate): o ícone branco da manobra (o mesmo do botão em cima do minimapa) no disco azul-marinho
                    moldura.GetComponent<Image>().color = new Color(0.09f, 0.13f, 0.33f);
                    UIUtil.Ancorar(icone.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(lado * 0.72f, lado * 0.72f));
                    icone.texture = BarraManobras.Icone(it.oferta == "pp_manobra" ? "pipa" : it.tipo == "bike" ? "bike" : "skate", it.uid); icone.color = Color.white;
                }'''),
        ('''            previa.gameObject.SetActive(!cena);
            float w = dl - 28f, y0 = cena ? -12f : -282f;''',
         '''            UIUtil.Ancorar(previa.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(300, 262));   // a prévia de manobra na cena muda isto
            previa.gameObject.SetActive(!cena);
            float w = dl - 28f, y0 = cena ? -12f : -282f;'''),
        ('''            var it = selecionado;
            aoSelecionar?.Invoke(it);
            bool comPrevia = previa.gameObject.activeSelf;''',
         '''            var it = selecionado;
            aoSelecionar?.Invoke(it);
            LayoutPreviaManobra(PreviaManobra.EhManobra(it));
            bool comPrevia = previa.gameObject.activeSelf;'''),
        ('''        float larguraBotoes = 292f;''',
         '''        float larguraBotoes = 292f;

        /// <summary>
        /// 18/10/2026: na cena da loja (Reelo Pipas) a prévia some para o jogador aparecer na sala; com uma MANOBRA selecionada ela
        /// volta pequena no alto da coluna, com o avatar fazendo a manobra (<see cref="PreviaManobra"/>), e o texto desce.
        /// </summary>
        void LayoutPreviaManobra(bool manobra)
        {
            bool cena = modoLoja != null && modoLoja != "bau" && modoCena;
            if (!cena) return;
            previa.gameObject.SetActive(manobra);
            float w = larguraBotoes, y0 = manobra ? -166f : -12f;
            if (manobra) UIUtil.Ancorar(previa.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(w, 150));
            UIUtil.Ancorar(nomeSel.rectTransform, new Vector2(0, 1), new Vector2(14, y0), new Vector2(w, 52));
            UIUtil.Ancorar(descSel.rectTransform, new Vector2(0, 1), new Vector2(14, y0 - 58), new Vector2(w, manobra ? 70 : 90));
            UIUtil.Ancorar(estadoSel.rectTransform, new Vector2(0, 1), new Vector2(14, y0 - (manobra ? 132 : 154)), new Vector2(w, 24));
        }'''),
    ],
}


def main():
    erros, novos = [], {}
    for nome, trocas in TROCAS.items():
        p = os.path.join(SCRIPTS, nome)
        s = open(p, encoding='utf-8', newline='').read()
        nl = '\r\n' if '\r\n' in s else '\n'
        for a, b in trocas:
            a2, b2 = a.replace('\n', nl), b.replace('\n', nl)
            n = s.count(a2)
            if n != 1: erros.append(f'{nome}: trecho aparece {n}x: {a.splitlines()[0][:90]}'); continue
            s = s.replace(a2, b2)
        novos[nome] = s
    if erros: print('\n'.join(erros)); sys.exit(1)
    if CONFERIR: print('conferido: todas as trocas aparecem 1x'); return
    os.makedirs(os.path.join(UNITY, 'Backups'), exist_ok=True)
    for nome, s in novos.items():
        p = os.path.join(SCRIPTS, nome)
        shutil.copy2(p, os.path.join(UNITY, 'Backups', os.path.basename(nome)[:-3] + '_antes_previa_manobra_1810.cs'))
        open(p, 'w', encoding='utf-8', newline='').write(s)
    shutil.copy2(os.path.join(AQUI, 'Scripts', 'Demo', 'PreviaManobra.cs'), os.path.join(SCRIPTS, 'Demo', 'PreviaManobra.cs'))
    org = os.path.join(AQUI, 'Resources', 'ManobrasPipa'); dst = os.path.join(UNITY, 'Assets', 'PipaVerse', 'Resources', 'ManobrasPipa')
    os.makedirs(dst, exist_ok=True); n = 0
    for f in (os.listdir(org) if os.path.isdir(org) else []):
        if f.endswith('.json'): shutil.copy2(os.path.join(org, f), os.path.join(dst, f)); n += 1
    print(f'aplicado: {len(novos)} scripts + PreviaManobra.cs + {n} caminhos de pipa')


if __name__ == '__main__':
    main()
