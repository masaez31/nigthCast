using UnityEngine;
using NightCast.Runtime.UI;

namespace NightCast.Runtime
{
    /// <summary>
    /// Enlace del Composition Root con los presenters MVP de Meta-juego:
    /// Garaje, Lonja/Tienda, Cuaderno de Capturas y Mapa de la Costa.
    /// Todas las vistas reutilizan tarjetas fijas in-place (sin ClearChildren/Destroy en cada clic).
    /// </summary>
    public partial class GameBootstrapper
    {
        private GaragePresenter _garagePresenter;
        private ShopPresenter _shopPresenter;
        private JournalPresenter _journalPresenter;
        private CoastalMapPresenter _mapPresenter;

        private void BuildMetaPresenters(Transform staticRoot)
        {
            _garagePresenter = new GaragePresenter(staticRoot, _font, _economyService, ShowPortScreen);
            _shopPresenter = new ShopPresenter(staticRoot, _font, _economyService, ShowPortScreen);
            _journalPresenter = new JournalPresenter(staticRoot, _font, ShowPortScreen);
            _mapPresenter = new CoastalMapPresenter(staticRoot, _font, _economyService, TryStartFishingSession, ShowPortScreen);
        }

        private void ShowGarageScreen()
        {
            _screenRouter.ShowOnly(ScreenId.Garage);
            _garagePresenter.Refresh(_playerState);
        }

        private void ShowShopScreen()
        {
            _screenRouter.ShowOnly(ScreenId.Shop);
            _shopPresenter.Open(_playerState);
        }

        private void ShowJournalScreen()
        {
            _screenRouter.ShowOnly(ScreenId.Journal);
            _journalPresenter.Refresh(_playerState);
        }

        private void ShowMapScreen()
        {
            _screenRouter.ShowOnly(ScreenId.Map);
            _mapPresenter.Open(_playerState);
        }
    }
}
