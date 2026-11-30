namespace EndlessRunner.Audio
{
    public enum UISoundType
    {
        ButtonClick,
        CardPopup,
        CardClick,
        CardSwipeConfirm,
        LevelUpBanner,
        WeaponWheelOpen,
        WeaponWheelClose,
        WeaponWheelSelect
    }

    public enum WeaponSoundType
    {
        Fire,
        AutoFire,
        Reload,
        MagOut,
        MagIn,
        EmptyClick,
        Equip
    }

    public enum BossSoundType
    {
        Roar,
        Spit,
        Hurt,
        Death,
        PhaseChange
    }

    public enum BugSoundType
    {
        Skitter,
        Attack,
        Hurt,
        Death
    }

    public enum ImpactSoundType
    {
        BulletHitFlesh,
        BulletHitSurface,
        PlayerHurt,
        PlayerDeath
    }

    public enum LootSoundType
    {
        AmmoPickup,
        WeaponPickup,
        HealthPickup,
        ArmorPickup
    }
}

