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
        SetupVm Setup { get; }
        IReadOnlyList<ItemVm> Items { get; }
        /// <summary>Última partida jogada; o menu mostra.</summary>
        MatchSetup LastMatch { get; }
        /// <summary>Última montagem usada naquele modo, ou o padrão das regras. A tela trabalha em uma cópia.</summary>
        MatchSetup LastOf(PlayMode mode);
        IReadOnlyList<CreditGroup> Credits { get; }
        string PlayerName { get; }
        /// <summary>Moedas guardadas entre partidas.</summary>
        int Coins { get; }
        IReadOnlyList<OutfitVm> Outfits { get; }
        IReadOnlyList<GunVm> Arsenal { get; }

        // ---- imagens (nulo é aceito em todas)
        /// <summary>Foto da fase, 16:9.</summary>
        Texture Photo(string levelId);
        /// <summary>Álbum da fase, 16:9, na ordem em que passa no carregamento.</summary>
        IReadOnlyList<Texture> Photos(string levelId);
        PlanVm Plan(string levelId);
        /// <summary>Time de corpo inteiro, com fundo transparente.</summary>
        Texture TeamPhoto(SquadId squad);

        Texture OutfitPhoto(string id);

        // ---- ações
        bool BuyOutfit(string id);
        bool WearOutfit(string id);
        bool BuyPart(AttachmentId id);
        /// <summary>Põe ou tira da arma um acessório já comprado; pôr troca o do mesmo encaixe.</summary>
        bool FitPart(WeaponId gun, AttachmentId id, bool on);
        /// <summary>Grava e aplica. A cópia recebida é nova a cada chamada.</summary>
        void ApplySettings(GameSettings s);
        void StartMatch(MatchSetup s);
        /// <summary>Carregou e a pessoa mandou começar, ou fechou a pausa. Esconda o cursor aqui.</summary>
        void Resume();
        void Restart();
        /// <summary>Descarrega a partida, se houver. A interface já volta sozinha para a tela certa.</summary>
        void LeaveGame();
        void QuitGame();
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
