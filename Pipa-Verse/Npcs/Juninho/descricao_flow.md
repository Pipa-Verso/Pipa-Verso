# Juninho "Pé de Ouro" — descrição para gerar no Flow

**Quem é:** irmão mais novo da Rafaela, é um fenômeno no campinho. Jogador famoso na Europa. Quase não volta ao bairro.

**Base:** o menino de `Npcs/Menino 1/Frente.jpg` (ele criança). Este arquivo traz a versão adulta dele e a versão criança
descrita em texto.

**Idade:** a Rafaela tem 30 anos na versão adulta e 10 na versão criança; o Juninho fica com 27 e 7.

**Estilo:** 3D cartoon de longa-metragem, pose T, fundo cinza liso.

**Lei dos rostos cartoon:** olho grande e aberto, sorriso simpático. Nunca pálpebra caída nem olho apertado.

**Traços da referência que continuam no adulto:** pele morena, cabelo preto de cachos pequenos e fechados com volume em
cima, sobrancelhas pretas grossas, olhos castanhos grandes, orelhas um pouco aparentes, sorriso largo mostrando os
dentes, cores laranja e azul, munhequeira azul-marinho no pulso esquerdo.

## Prompt principal — adulto, 27 anos (frente)

```
Personagem 3D estilizado em estilo de animação de longa-metragem cartoon (estilo Pixar/Disney moderno), render de alta qualidade, corpo inteiro, vista frontal, em pose T perfeita (braços abertos na horizontal, palmas para baixo, dedos levemente afastados, pernas retas e levemente afastadas, pés apontando para a frente), centralizado, simétrico, olhando direto para a câmera.

Homem brasileiro de 27 anos, pele morena, 1,78 m, corpo atlético e definido de jogador de futebol profissional, ombros largos, cintura fina, pernas fortes com coxas e panturrilhas musculosas, postura confiante de estrela. Rosto adulto jovem de formato oval, maxilar definido, orelhas um pouco aparentes, sobrancelhas pretas grossas, olhos castanhos grandes, bem abertos e expressivos, barba rala bem aparada e desenhada, sorriso largo, alegre e simpático mostrando os dentes. Cabelo preto de cachos pequenos e fechados, com volume em cima e laterais bem baixas em degradê, com um risco fino raspado na lateral.

Roupa cara e esportiva de jogador famoso: camiseta laranja lisa de manga curta, de tecido de boa qualidade e caimento justo; bermuda azul-marinho de moletom na altura do joelho; tênis de cano alto branco e azul-petróleo, novo e impecável, sem marca; meias brancas curtas; corrente dourada fina no pescoço com um pingente pequeno em forma de chuteira; brinco pequeno brilhante em cada orelha; relógio dourado grande no pulso direito; munhequeira azul-marinho de tecido atoalhado no pulso esquerdo. Sem tatuagens.

Proporções cartoon estilizadas: cabeça levemente grande, olhos grandes e abertos, mãos e pés suavemente estilizados, anatomia correta com cinco dedos em cada mão. Tecidos com textura realista suave, pele com subsurface scattering suave.

Iluminação de estúdio suave e uniforme, sombra de contato suave no chão, fundo cinza-claro liso e contínuo. Sem texto, sem logotipos, sem escudo de time, sem número, sem marca d'água, sem objetos na mão, sem cenário. Formato vertical 2:3.
```

## Variação — uniforme de jogo

Repita o prompt inteiro trocando só o parágrafo da roupa:

```
Roupa: uniforme de futebol fictício, sem escudo e sem patrocinador: camisa de jogo laranja de manga curta com gola e punhos azul-marinho; calção azul-marinho acima do joelho; meiões laranja até abaixo do joelho com caneleiras por baixo; chuteiras douradas de travas, sem marca; munhequeira azul-marinho de tecido atoalhado no pulso esquerdo. Sem tatuagens, sem joias.
```

## Variação — criança, 7 anos (igual à referência)

Repita o prompt inteiro trocando os dois parágrafos do meio por estes:

```
Menino brasileiro de 7 anos, pele morena, corpo magro de criança, pernas finas e ágeis, postura alegre e cheia de energia. Rosto redondo de criança, orelhas um pouco aparentes, sobrancelhas pretas grossas, olhos castanhos grandes, bem abertos e expressivos, sorriso largo, alegre e simpático mostrando os dentes. Cabelo preto de cachos pequenos e fechados, com volume em cima e laterais curtas.

Roupa: camiseta laranja de manga curta com uma pipa azul pequena estampada no peito, do lado esquerdo; bermuda jeans azul-clara cargo com bolsos laterais, na altura do joelho; tênis de cano alto branco e azul-petróleo, sem marca; munhequeira azul-marinho de tecido atoalhado no pulso esquerdo.
```

## Outras vistas

Depois que a frente ficar boa, repita o prompt inteiro trocando só a primeira frase:

- **Costas:** troque "vista frontal… olhando direto para a câmera" por "vista de costas, mesma pose T, mesma roupa e
  mesmas proporções".
- **Lado:** troque por "vista lateral esquerda em perfil exato, mesma pose T, mesma roupa e mesmas proporções".

## Dicas

- Para o adulto sair com o mesmo rosto do menino, usar `Npcs/Menino 1/Frente.jpg` como imagem de referência junto com o
  prompt do adulto.
- Se o adulto sair com cara de adolescente, acrescentar no início "homem adulto de 27 anos, não adolescente" e reforçar
  "barba rala visível".
- Se aparecer escudo, número ou marca na roupa, acrescentar "roupa totalmente lisa, sem nenhum símbolo".
- Se o cabelo sair liso ou ondulado, reforçar "cachos pequenos e fechados tipo 3C/4A".
