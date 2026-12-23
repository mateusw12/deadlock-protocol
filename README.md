# Linha Morta

FPS single-player para navegador: cinco fases, três tipos de inimigo, vinte armas de fogo e duas facas fictícias, granadas, coletes, escudo, loja e upgrades. TypeScript, Vite, Three.js (WebGL 2) e Rapier. O progresso fica no `localStorage`.

Modo principal: 5 contra 5 com bomba, no Galpão 12 e na Avenida do Relógio. Próxima tarefa: levar esse modo aos outros mapas. Plano e pendências em [docs/A_FAZER.md](docs/A_FAZER.md).

## Rodar

Requer Node 20 ou mais novo.

```bash
npm install
npm run dev        # desenvolvimento em http://localhost:5173
npm test           # testes de regras e das cinco fases
npm run build      # checa tipos e gera dist/
npm run preview    # serve o dist/ para conferir
npm run lan        # gera e abre o jogo para a rede local, na porta 5173
```

## Jogar em rede local

Dois jogadores no mesmo Wi-Fi, na Partida Livre, com bots completando os times.

1. Quem hospeda roda `npm run lan`, abre `http://localhost:5173` e entra em **Rede local**. A sala mostra o endereço para o colega.
2. O colega abre esse endereço no navegador, entra em **Rede local** e escolhe jogar junto ou contra.
3. Quem hospeda começa a partida.

Se o endereço não abrir, libere o Node.js no Firewall do Windows para esse tipo de rede. Wi-Fi de empresa ou de visitantes pode impedir um aparelho de falar com o outro.

## Publicar

`dist/` é um site estático com caminhos relativos: copie a pasta para qualquer hospedagem (GitHub Pages, Netlify, Cloudflare Pages, Nginx), na raiz ou num subdiretório. Abrir o `index.html` direto do disco (`file://`) não funciona, porque o navegador bloqueia os módulos. Vale ligar compressão gzip ou brotli para `.js` e `.wasm`.

## Controles

| Tecla | Ação | | Tecla | Ação |
|---|---|---|---|---|
| W A S D | mover | | R | recarregar |
| Mouse | olhar | | 1 / 2 / 3 | arma principal / secundária / faca |
| Botão esquerdo | atirar | | E | abrir porta e portão, ligar esteira, usar terminal |
| Botão direito | mirar, estocar com a faca ou levantar o escudo | | Shift | correr |
| 4 | sacar a granada e trocar o tipo | | G | arremesso direto |
| Q | última arma | | Roda | trocar de arma |
| Espaço | pular | | Ctrl | agachar |
| B | loja, na Partida Livre e no modo bomba | | Tab | placar |
| Esc | pausar | | Setas, Enter | navegar nos menus e na loja |

Todas podem ser trocadas em Configurações, na aba Teclas, inclusive por botões do mouse; só Esc e a roda são fixos.

Sangue (gotas, respingos e poças) liga e desliga em Configurações, na aba Vídeo, e vale na hora, até no meio da partida.

No Chrome e no Firefox, `Ctrl+W` fecha a aba e a página não consegue impedir. Para agachar e andar para a frente sem risco, use C, que liga e desliga o agachamento.

## Estrutura

```
src/core         laço, renderização, entrada, configurações
src/player       jogador e arma em primeira pessoa
src/combat       armas, facas, granadas, escudo, dano e sangue
src/enemies      IA, navegação e modelos animados
src/match        Partida Livre e modo com bomba (bomb/): times, nascimento, placar e regras
src/net          partida em rede local: sala, servidor e previsão no navegador
src/world        portas, vidros, pneus, objetos soltos e o que explode
src/levels       fases em dados, peças de cenário, objetivos, luz
src/persistence  save com versão e economia
src/data         armas, upgrades, inimigos, materiais, créditos
src/audio        sons sintetizados e áudio espacial
src/ui           menus, HUD, loja, minimapa
tests            regras (Vitest) e navegador (Playwright)
tools            preparo de assets e luz (Python e Blender)
```

- **Simulação separada do desenho.** A partida inteira roda em passo fixo e sem navegador. Os testes usam isso: um robô joga cada fase do início ao fim.
- **Conteúdo em dados.** Preço, dano, cadência e efeitos ficam em `src/data`. As fases são funções em `src/levels` que devolvem sólidos, objetos, inimigos e objetivos.

## Entorno das fases

O que aparece além do muro nas fases a céu aberto fica em `src/levels/surroundings.ts` (ruas, quarteirões, galpões, a outra margem do porto, morros) e é desenhado por `BackdropView.ts`. Não tem colisão nem entra no pré-cálculo de luz, então mudar o entorno não pede novo `bake.sh`. `tests/surroundings.test.ts` lança raios de todo lugar alcançável e falha se alguém enxergar o vazio.

## Cenário que reage

`LevelBuilder.wall()` põe porta em vão de gente e vidro em vão com peitoril, sozinho; `bare: true` deixa o vão aberto, `shutter` faz portão de enrolar. O que se solta e o que explode está em `src/data/props.ts`.

## Testes

- `npm test`: economia, progressão, inventário, combate e as cinco fases (surgimentos válidos, caminhos, conclusão e derrota).
- `node tests/browser/flow.mjs chrome` ou `firefox`, com o `npm run dev` ligado: joga com mouse e teclado de verdade no navegador instalado (compra, tiro, recarga, pausa, reinício, progresso salvo). Para testar o build, rode `npm run preview` e defina `URL1=http://localhost:4173/`.
- `node tests/browser/freeplay.mjs <pasta>`: configura e joga uma Partida Livre.
- `node tests/browser/lan.mjs <pasta>`: dois navegadores na mesma partida em rede; defina `URL0=http://<ip>:5173/?debug`, com o `npm run lan` ligado.
- `node tests/browser/gear.mjs <pasta>`, `grenades.mjs` e `melee.mjs`: compram, usam e fotografam proteção, granadas e facas. `bomb.mjs` joga o modo com bomba. O endereço com `?debug` vai em `URL0`.
- `node tests/browser/blood.mjs <pasta> [qualidade]`: sangue ligado e desligado, com fotos e custo por quadro.
- Abrir com `?debug` expõe `window.app` no console e dispensa a captura do cursor. O contador de FPS fica em Configurações → Mostrar FPS.

## Assets e luz

Tudo o que o jogo carrega já está em `public/assets`; nada é baixado de fora durante a partida. Os passos abaixo só são necessários para mudar os assets. Precisam de Python 3 com Pillow e NumPy, e do Blender 5.2.

```bash
python tools/fetch_assets.py          # texturas, céus e objetos CC0 do Poly Haven
python tools/gray_textures.py         # versões neutras das texturas tingidas
blender -b --python tools/blender/vehicles.py -- truck_cab  # caminhão; também trailer e trailer_short
bash tools/bake.sh 8                  # luz das cinco fases
bash tools/bake.sh 8 city             # luz de uma fase
```

**Mudou a geometria de uma fase? Refaça a luz dela.** O mapa de luz é montado a partir da lista de sólidos; sem refazer, a iluminação sai embaralhada. Se o Blender estiver em outro lugar, defina a variável `BLENDER`.

Fotos do menu: `node tests/browser/shots.mjs <pasta>`.

## Licenças

| Conteúdo | Licença |
|---|---|
| Código, fases, armas, braços e inimigos | próprios do projeto |
| Sons | sintetizados em tempo real pelo próprio código |
| Texturas, objetos de cenário e céus: [Poly Haven](https://polyhaven.com) | CC0 1.0 |
| Three.js | MIT |
| Rapier | Apache 2.0 |
| Fonte Saira Condensed (Omnibus-Type) | SIL OFL 1.1 |

A mesma lista aparece em Créditos, dentro do jogo. Detalhes dos modelos: `tools/blender/weapons/CREDITS.md` e `tools/blender/enemies/CREDITS.md`.

<!-- DESEMPENHO -->
