# Roupas de meninas — conjuntos do AliExpress (30/10/2026) — regras para os agentes

O dono do jogo (Eduardo, fala pt-BR) aprovou 5 conjuntos femininos da Jotaz feitos por este método. Agora quer os 5 do
AliExpress **idênticos às fotos, perfeitos, o mais rápido possível**. Você faz os conjuntos do seu lote do começo ao fim.
Todo texto que você escrever (comentários, relatório) em português do Brasil.

## Referências (já baixadas)
`tools/roupas/meninas/ref/ali/<n>/*.jpg|png` (galeria inteira de cada produto) e `painel_<n>.jpg` (miniaturas).
1. Agasalho retrô anos 80: jaqueta corta-vento de zíper, gola alta, punho e barra de elástico, blocos de cor em diagonal + calça
   jogger com faixas diagonais e punho de elástico (+ faixa de cabeça). Variações rosa/azul-claro, roxo/amarelo/rosa, azul/amarelo.
2. Vestidinho regata de paetê, gola alta com zíper atrás, fendas laterais + short de paetê de elástico (+ munhequeiras, meião
   branco com 3 listras pretas). Muitas cores.
3. Cropped frente-única de paetê + saia de babados em camadas de paetê (+ mangas soltas/luvas de braço, polainas). Rosa e prata.
4. Regata cropped "dupla" (sobreposta, recorte no ombro) com estampa de letreiro + calça cargo larga metalizada (pink e azul),
   cós de elástico, bolsos cargo. Regata preta ou branca.
5. Top xadrez frente-única com amarração no pescoço + saia jeans de babados (2 camadas) + cinto/faixa vermelha (+ polainas).

## Peças novas (2º lote de links, 30/10) — refs em ref/ali/6..15 (painel geral: ref/ali/painel_6a15.jpg)
6. Conjunto: jaqueta corta-vento CROPPED em blocos de cor com faixa de letreiro + jogger com fita lateral de letreiro + top cropped
   (texto "LOLANTA" → "REELO WEAR"). Cores: pink, lilás, verde-neon, azul.
7. Calça cargo paraquedas bem larga (cordão na barra, bolsos cargo), vermelho/preto/cinza.
8. Legging flare (boca de sino) de cintura alta, rosa/preto/lilás.
9. Calça jeans flare com elástico na cintura, barra com renda e pérolas.
10. Saia plissada de tricô de cintura alta (cós largo), várias cores.
11. Conjunto: moletom com laço + letreiro "LOVE" e barra xadrez + calça jeans com punho xadrez.
12. Shortinho de ciclista (bermuda legging justa), várias cores.
13. Legging com saia de babado (saia-calça).
14. Short jeans de cós elástico, barra desfiada dobrada, bordado de margaridas.
15. Short jeans clochard (cós franzido) com botões e aplique de laço/flores.

## Regras do Eduardo (LEIS — não negocie)
- Idêntico à referência: corte, comprimento, golas, faixas, cores, costuras, zíper, babados. Medir e conferir de vários ângulos
  de perto antes de dizer que está pronto. Nada entra em nada (corpo nunca atravessa roupa; peças não se cruzam).
- Jogo infantil: nenhuma roupa marca volume na virilha (ver `jeans.achatar_virilha` / `jeans.volume_virilha`); nada sensual;
  personagem/estampa sempre infantil.
- Logos/nomes de marcas e textos de terceiros → trocar por arte própria; marca do jogo = "REELO WEAR" (mesmo lugar e cor).
  Sem personagens de terceiros. Sem moto. Só recursos grátis.
- Polígonos otimizados, proibido low poly (bordas lisas, nada facetado).
- NUNCA abrir o Blender em modo -b/--factory-startup; NUNCA mexer no Unity; NUNCA gerar build.

## Ferramentas (já prontas e aprovadas — reaproveite, não reinvente)
- Blender visível, fila: `cd tools/roupas && bash bl.sh <seu_script.py> <timeout_s>` (rode SEMPRE de dentro de `tools/roupas`).
  Um script por vez no Blender (a fila é compartilhada com outros 2 agentes): scripts curtos, sem loops longos.
- Arquivo de trabalho JÁ ABERTO: `Roupas/Meninas/Conjuntos_Ali.blend`. NUNCA abrir outro arquivo, NUNCA "save as";
  só `bpy.ops.wm.save_mainfile()`. Crie e mexa SÓ nas suas coleções, com prefixo `A<n>_` (ex.: `A1_Jaqueta`). Não apague nem
  esconda permanentemente nada de outro agente.
- Corpo da menina: coleção `Corpo_F` (objetos `Corpo_F_<i>_<papel>`; papel 'roupa' = regata/cueca do corpo, esconder nas fotos),
  esqueleto `Esq_F`. Guias Genies (`LT1_guide`, `LT2_guide`, `LB1_guide`). Medidas em metros, Z para cima, frente = -Y.
- Geradores aprovados (leia antes): `camisa.py` (base de camisa sobre molde, mangas, barras, `objeto()`), `camiseta.py`,
  `blusa.py` (baby look, gola V, debrum pintado pelo atributo 'debrum', trava LB1), `shorts.py` (short, cós elástico, debrum),
  `calca.py`/`jeans.py`/`bermuda.py` (calças, virilha lisa, cós, passantes, bolsos), `moletom.py` (moletons, zíper, capuz),
  `detalhes.py` (faixas, botões, tubos, zíper), `texturas.py` (texturas PBR assadas: tecidos Poly Haven em
  `Texturas gratuitas/polyhaven`, cores por tag 'peca', sublimação, 'debrum', jeans), `foto.py` (fotos de conferência:
  `foto.hdri()`, `foto.ver(nome, [coleções], vista, perto=((x,y,z), dist))` → `tools/roupas/fotos/<nome>.png`).
- Moldes do catálogo do jogo: `importar_pecas.importar(id, coleção, False)` traz peças do catálogo próprio para usar de molde
  (lista em `PipaVerse-Unity63/Assets/PipaVerse/Resources/AvatarProprio/Pecas/*.asset`, categoria Shirt/Pants/Shorts/Skirt/
  Dress/Jacket/Hoodie). Peça difícil parte de molde do catálogo, nunca do zero (ex.: saia → "denim mini skirt", vestido → Dress).
- Artes/estampas: Figma, arquivo `llEPKynJk0q1jdkcNA1HBk` (`mcp__plugin_design_figma__create_session` + `generate_image`,
  modelo `gpt-image-2.5-sunburst`), baixar a URL com curl para `Roupas/Meninas/arte/A<n>_*.png`. Texto/logo da loja → REELO WEAR.
  Paetê, xadrez e metalizado podem ser procedurais no `texturas.py` (crie função/config SUA num arquivo seu, ex. `tools/roupas/
  ali_<n>.py`; NÃO edite `texturas.py`, `blusa.py`, `shorts.py` nem outros módulos compartilhados — copie o que precisar).
- Lições caras (leia `tools/roupas/blusa.py`): faixa/debrum sobreposto briga com o tecido → pinte pela distância exata à borda;
  distância "pela malha" serrilha → use distância euclidiana à polilinha; peça de cima ≥ 4 mm por fora da LB1; de baixo por
  dentro dela (cós ≥ 3 mm dentro da LB1).

## Entrega (por conjunto)
1. Objetos finais no `Conjuntos_Ali.blend` (ex.: `A1_Jaqueta`, `A1_Calca`), coleções `A<n>_...`, texturas assadas (`texturas.fazer`
   gera `Roupas/tex/<obj>_*.png`), salvos.
2. Fotos de conferência: frente, 3/4, lado, costas, e zooms de golas/barras/zíper — conferidas por você, sem defeito.
3. Se houver variações de cor (rosa/roxo/azul etc.), faça a principal primeiro e as outras como cópias com outra textura.
4. Acessórios (faixa de cabeça, munhequeiras, meião, mangas soltas, polainas, cinto) DEPOIS das peças principais.
5. Relatório final curto: objetos criados, fotos (caminhos), medidas/conferências, o que ficou pendente.
