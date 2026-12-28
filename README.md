# Deadlock Protocol

FPS tático em Unity, sozinho com bots, com cinco modos: Equipes, Bomba, Eliminação, Cada um por si e Conquista. Armas, equipes e lugares são fictícios.

## Rodar

1. Abra a pasta `deadlock/` no Unity Hub, com o Editor **6000.4.7f1**. A arte usa Git LFS: rode `git lfs install` antes de clonar.
2. Abra a cena `Assets/Deadlock/Game/Main.unity` e aperte Play.

As teclas ficam em Configurações, dentro do jogo.

## Conferir sem abrir o Editor

Precisa do SDK do .NET.

```bash
bash tools/unity/check.sh core           # compila as regras
bash tools/unity/check.sh test           # testes das regras
bash tools/unity/check.sh test Economy   # só os testes de um assunto
```

## Pastas

```
deadlock/Assets/Deadlock   o jogo: Core (regras em C# puro), Game, UI, Render, Audio, Characters, Art
tools/unity                scripts de arte, som, personagens e testes
tools/blender              modelos próprios: armas, granadas, escudo, árvores e veículos
tools/models               modelos de origem, que tools/unity/art converte para o jogo
docs/unity                 documentação
```

## Documentos

- [Situação e próximos passos](docs/unity/RETOMADA.md)
- [Fila de conteúdo](docs/unity/CONTEUDO.md) e [mecânicas](docs/unity/MECANICAS.md)
- [Decisões](docs/unity/DECISOES.md)
- [Regras de trabalho e de código](docs/unity/AGENTES.md)
- [Créditos e licenças](docs/unity/CREDITOS.md)

A versão para navegador (Linha Morta) foi removida em 28/12/2026. O último commit com ela é `59890a5`.
