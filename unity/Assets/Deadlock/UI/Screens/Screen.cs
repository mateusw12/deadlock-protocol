using UnityEngine.UIElements;

namespace Deadlock.UI
{
    /// <summary>Uma tela da pilha. El é montado no construtor.</summary>
    abstract class Screen
    {
        public VisualElement El; /// <summary>Recebe o foco ao abrir.</summary>
        public VisualElement First; /// <summary>A de baixo, ou o jogo, continua visível.</summary>
        public bool Overlay;
        protected UiRoot Ui => UiRoot.I;
        protected IUiHost Host => UiRoot.I.Host;
        /// <summary>Esc, botão B ou Voltar. Falso: não faz nada.</summary>
        public virtual bool Back() => false;
        public virtual void Leave() { }
        public virtual void Tick(float dt) { }
        /// <summary>LB e RB, ou Q e E: abas.</summary>
        public virtual void Tab(int d) { }
        /// <summary>A tela de cima fechou.</summary>
        public virtual void Return() { }
    }
}
