export interface CreditGroup { title: string; items: { name: string; note: string; licence: string }[] }

export const CREDITS: CreditGroup[] = [
  { title: 'Feito para o jogo', items: [
    { name: 'Fases, regras e interface', note: 'Código e mapas próprios', licence: 'Original' },
    { name: 'Equipamentos, granadas, mãos e adversários', note: 'Modelados por script no Blender', licence: 'Original' },
    { name: 'Todos os sons', note: 'Sintetizados no navegador com Web Audio', licence: 'Original' },
    { name: 'Iluminação das fases', note: 'Pré-calculada no Blender Cycles', licence: 'Original' },
  ] },
  { title: 'Poly Haven (polyhaven.com)', items: [
    { name: 'Texturas PBR', note: 'Concreto, tijolo, metal, asfalto, madeira e outras', licence: 'CC0 1.0' },
    { name: 'Objetos de cenário', note: 'Caixas, barris, móveis, carro coberto e outros', licence: 'CC0 1.0' },
    { name: 'Céus HDRI', note: 'Usados no céu e na luz ambiente', licence: 'CC0 1.0' },
  ] },
  { title: 'Programas', items: [
    { name: 'Three.js', note: 'Render WebGL 2', licence: 'MIT' },
    { name: 'Rapier', note: 'Física e raios', licence: 'Apache 2.0' },
    { name: 'Saira Condensed', note: 'Omnibus-Type', licence: 'SIL OFL 1.1' },
  ] },
];
