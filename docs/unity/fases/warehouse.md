# Galpão 12

Planta: `warehouse.svg`, gerada da fase real com `ARENA_SVG=1 tools/unity/check.sh test ArenaLayout`.
Código: `Core~/Levels/Arenas/Warehouse.cs`.

## Ideia

Terminal de carga no fim da tarde. O galpão, um metro acima do chão, corta o mapa ao meio. A oeste fica o pátio ferroviário; a leste, a triagem e a administração. Quem manda nas estantes escolhe por onde entrar.

## Rotas, de base a base

| Rota | Comprimento | A 3,4 m/s | Caráter |
|---|---|---|---|
| Pátio ferroviário | 141 m | 41 s | vagões e contêineres; passa pelo ponto A |
| Galpão | 102 m | 30 s | corredores curtos entre estantes, mezanino por cima |
| Rua da administração | 123 m | 36 s | aberta, com janelas de cima; passa pelo ponto B |

As rotas não dividem trecho fora das bases e se ligam por portas, plataforma e escadas.

## Pontos e bases

| | A, transbordo | B, triagem |
|---|---|---|
| Ataque chega em | 19,3 s | 17,6 s |
| Defesa chega em | 17,4 s | 14,8 s |
| Rotas do ataque | 69 e 72 m | 64 e 64 m |
| Rotas da defesa | 62 e 68 m | 53 e 56 m |
| Entradas | 6 | 4 |

- **A**: entre duas linhas de vagões, sob o pórtico. Vigiado da cabine de sinalização e da plataforma.
- **B**: sob o telheiro, com esteira e contêiner. Vigiado da sacada da administração.
- De A a B são 79 m andando.
- **Ataque**: pátio sul, atrás das carretas. **Defesa**: doca norte, atrás do muro. Nenhuma base vê a outra nem os pontos.

## Marcos

Pórtico (A), telheiro ocre (B), número 12 nas fachadas do galpão, caixa-d'água no estacionamento, passarela e cabine.

## Flancos

Oficina, Armazém velho, Refeitório, Sucata, Rua dos fundos, Garagem e Desvio norte formam o anel de fora. Servem a Equipes e Cada um por si; nas partidas de bots do modo bomba quase não são usados.

## Modos

- Bomba e Eliminação: as duas bases, 8 contra 8.
- Equipes: as mesmas bases e itens no chão.
- Cada um por si: 32 nascimentos em `Plan.Solo`, sem visão direta entre vizinhos a menos de 32 m.
- Conquista: não se aplica.

## Textos

| | Português | Inglês |
|---|---|---|
| Nome | Galpão 12 | Warehouse 12 |
| Lugar | Distrito industrial · 17h40 | Industrial district, 5:40 pm |
| Descrição | Terminal de carga entre a linha férrea e a administração. O galpão corta o mapa ao meio: quem manda nas estantes escolhe por onde entrar. | A freight terminal between the railway and the offices. The warehouse splits the map in two: whoever holds the racks chooses the way in. |
