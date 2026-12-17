# Pipa Verse

Jogo, assets de produção e ferramentas do projeto.

## Projeto atual — Unity

Abra `PipaVerse-Unity63` no Unity Hub com o editor **6000.3.25f1**.
As pastas `Assets`, `Packages` e `ProjectSettings` contêm o projeto editável.
O Unity restaura os pacotes declarados em `Packages/manifest.json` na primeira abertura.
O SDK Genies incorporado em `Packages` é uma dependência do jogo e acompanha o projeto.
O editor, seus módulos instalados, Library e caches não são versionados.

## Download dos assets

Instale o Git LFS antes de clonar o repositório:

```sh
git lfs install
git clone https://github.com/iMagik367/Pipa-Verse.git
cd Pipa-Verse
git lfs pull
```

Os modelos, texturas, animações e arquivos de mídia são armazenados com Git LFS.
As pastas de materiais na raiz preservam os arquivos de origem usados na produção.

## Compilações disponíveis

As compilações existentes também são armazenadas com Git LFS:

- `PipaVerse-Unity63/Build/Windows`: compilação Windows e revisões em subpastas; execute o `PipaVerse.exe` da versão desejada, mantendo as pastas e DLLs ao lado dele.
- `PipaVerse-Unity/Build/Web`: compilação web da versão Unity anterior.
- `jogo-pipa/dist`: compilação web da versão Three.js/Vite.

Execute `git lfs pull` antes de usar as compilações. As versões web precisam ser servidas por um servidor HTTP compatível com seus arquivos. Caches de execução, logs e dados de depuração `DoNotShip` não acompanham as compilações.

## Versão web

A versão anterior em Three.js/Vite está em `jogo-pipa`:

```sh
cd jogo-pipa
npm ci
npm run dev
```

## Ferramentas e documentação

- `tools`: scripts de produção e integração com Unity/Blender.
- `docs` e `design`: documentação e planejamento.
- `production`: registros de produção e validação.

O histórico anterior à organização destas pastas corresponde à versão web na raiz.
