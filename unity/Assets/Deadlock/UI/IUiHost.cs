using System.Collections.Generic;
using Deadlock.Core;
using UnityEngine;

namespace Deadlock.UI
{
    /// <summary>O que a interface pede ao jogo. A integração implementa; DemoHost é o exemplo completo.</summary>
    public interface IUiHost
    {
        // ---- dados
        GameSettings Settings { get; }
        VideoVm Video { get; }
        CampaignVm Campaign { get; }
        ShopVm Shop { get; }
        /// <summary>Última montagem usada; a tela trabalha em uma cópia.</summary>
        BombSetup LastBomb { get; }
        MatchSetup LastMatch { get; }
        IReadOnlyList<CreditGroup> Credits { get; }
        string PlayerName { get; }

        // ---- imagens (nulo é aceito em todas)
        /// <summary>Foto da fase, 16:9.</summary>
        Texture Photo(string levelId);
        PlanVm Plan(string levelId);
        /// <summary>Time de corpo inteiro, com fundo transparente.</summary>
        Texture TeamPhoto(SquadId squad);
        /// <summary>Imagem viva do item na loja (RenderTexture, por exemplo). Chamado uma vez por item; nulo usa a silhueta grande.</summary>
        Texture ShopPreview(ShopKind kind, string id);
        /// <summary>Arrasto sobre a imagem da loja, em unidades de tela.</summary>
        void RotatePreview(float dx);
        void ShopClosed();

        // ---- ações
        /// <summary>Grava e aplica. A cópia recebida é nova a cada chamada.</summary>
        void ApplySettings(GameSettings s);
        void ResetProgress();
        void StartLevel(int index);
        void StartBomb(BombSetup s);
        void StartMatch(MatchSetup s);
        /// <summary>Carregou e a pessoa mandou começar, ou fechou a pausa. Esconda o cursor aqui.</summary>
        void Resume();
        void Restart();
        /// <summary>Descarrega a partida, se houver. A interface já volta sozinha para a tela certa.</summary>
        void LeaveGame();
        void QuitGame();
        /// <summary>Compra ou troca na loja da campanha. Falso recusa, com o motivo por Shop.*.Block.</summary>
        bool Trade(ShopKind kind, string id, ShopAction action);
        /// <summary>Compra na loja da partida.</summary>
        bool Buy(string id);

        // ---- rede local; a resposta chega por UiRoot.ShowRoom e UiRoot.RoomLost
        void HostRoom(string name);
        void JoinRoom(string name, string address);
        void LeaveRoom();
        void SetRoomSide(bool rival);
        void SetRoomMatch(MatchSetup s);
        void StartRoom();
    }
}
