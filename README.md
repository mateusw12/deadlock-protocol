# Linha Morta

FPS single-player para navegador: cinco fases, três tipos de inimigo, dez armas fictícias, loja e upgrades. TypeScript, Vite, Three.js (WebGL 2) e Rapier. Sem servidor: o progresso fica no `localStorage`.

## Rodar

Requer Node 20 ou mais novo.

```bash
npm install
npm run dev        # desenvolvimento em http://localhost:5173
npm test           # testes de regras e das cinco fases
npm run build      # checa tipos e gera dist/
npm run preview    # serve o dist/ para conferir
```

## Publicar

`dist/` é um site estático com caminhos relativos: copie a pasta para qualquer hospedagem (GitHub Pages, Netlify, Cloudflare Pages, Nginx), na raiz ou num subdiretório. Abrir o `index.html` direto do disco (`file://`) não funciona, porque o navegador bloqueia os módulos. Vale ligar compressão gzip ou brotli para `.js` e `.wasm`.

## Controles

| Tecla | Ação | | Tecla | Ação |
|---|---|---|---|---|
| W A S D | mover | | R | recarregar |
| Mouse | olhar | | 1 / 2 | arma principal / secundária |
| Botão esquerdo | atirar | | E | interagir |
| Botão direito | mirar | | Shift | correr |
| Espaço | pular | | Ctrl | agachar |
| Esc | pausar | | Setas, Enter | navegar nos menus e na loja |

No Chrome e no Firefox, `Ctrl+W` fecha a aba e a página não consegue impedir. Para agachar e andar para a frente sem risco, use C, que liga e desliga o agachamento.

## Estrutura

```
src/core         laço, renderização, entrada, configurações
src/player       jogador e arma em primeira pessoa
src/combat       armas, dano e projéteis
src/enemies      IA, navegação e modelos animados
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

## Testes

- `npm test`: economia, progressão, inventário, combate e as cinco fases (surgimentos válidos, caminhos, conclusão e derrota).
- `node tests/browser/flow.mjs chrome` ou `firefox`, com o `npm run dev` ligado: joga com mouse e teclado de verdade no navegador instalado (compra, tiro, recarga, pausa, reinício, progresso salvo). Para testar o build, rode `npm run preview` e defina `URL1=http://localhost:4173/`.
- Abrir com `?debug` expõe `window.app` no console e dispensa a captura do cursor. O contador de FPS fica em Configurações → Mostrar FPS.

## Assets e luz

Tudo o que o jogo carrega já está em `public/assets`; nada é baixado de fora durante a partida. Os passos abaixo só são necessários para mudar os assets. Precisam de Python 3 com Pillow e NumPy, e do Blender 5.2.

```bash
python tools/fetch_assets.py          # texturas, céus e objetos CC0 do Poly Haven
python tools/gray_textures.py         # versões neutras das texturas tingidas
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
