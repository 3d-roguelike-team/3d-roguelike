namespace Roguelike.Core
{
    public interface IWeapon
    {
        int CurrentAmmo { get; }
        int MaxAmmo { get; }
        bool IsReloading { get; }

        /// <summary>
        /// How far the current reload (or cooldown) is, from 0 (just started) to 1 (done). 1 when not reloading.
        /// For HUD bars and icons, which can't reference the weapon's own module.
        /// </summary>
        float ReloadProgress { get; }

        void TryFire();
        void Reload();
    }
}
