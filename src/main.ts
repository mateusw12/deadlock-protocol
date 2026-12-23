import '@fontsource/saira-condensed/latin-500.css';
import '@fontsource/saira-condensed/latin-700.css';
import '@fontsource/saira-condensed/latin-800.css';
import './ui/styles.css';
import './ui/bomb.css';
import { App } from './ui/App';
import { h } from './ui/dom';

const root = document.getElementById('app')!;
const debug = new URLSearchParams(window.location.search).has('debug');

function unsupported(text: string): void {
  root.replaceChildren(h('div', { class: 'screen dialog solid' }, h('div', { class: 'box' }, h('h1', {}, 'Linha Morta não abriu'), h('p', {}, text))));
}

try {
  if (!document.createElement('canvas').getContext('webgl2')) unsupported('Este navegador está sem WebGL 2. Ative a aceleração de hardware nas configurações ou abra em uma versão atual do Chrome ou do Firefox.');
  else {
    const canvas = document.createElement('canvas');
    canvas.id = 'view';
    root.replaceChildren(canvas);
    const app = new App(root, canvas, debug);
    if (debug) (window as Window & { app?: App }).app = app;
    app.menu();
  }
} catch (e) {
  console.error(e);
  unsupported('A inicialização do vídeo falhou. Recarregue a página; se continuar, atualize o driver de vídeo ou use outro navegador.');
}
