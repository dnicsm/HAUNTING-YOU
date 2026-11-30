// Every sound-effect event in the game. Values are explicit so that
// adding or reordering entries never breaks slots already filled in the Sound Library.
public enum Sfx
{
    // Player
    PlayerHurt = 0,
    PlayerDeath = 1,
    FootstepWalk = 2,
    FootstepRun = 3,
    PlayerJump = 4,
    PlayerDodge = 5,
    ShieldBlock = 6,
    OrbPickup = 7,
    LifeLost = 8,

    // Hazards
    FurnitureCharge = 100,
    FurnitureHit = 101,
    StickyMudEnter = 102,
    FallingHazardDrop = 103,
    TrapSnap = 104,
    ActiveEnemyHazard = 105,
    GhostHaunt = 106,
    HazardDamageZone = 107,
    HazardFireZone = 108,

    // Ghost
    GhostLungeWindup = 200,
    GhostLungeHit = 201,
    GhostLungeDodged = 202,
    GhostNearby = 203,
    GhostUIDisruption = 204,
    GhostLightsOut = 205,
    GhostLightsOn = 206,
    GhostThrow = 207,
    GhostProjectileHit = 208,

    // World
    CabinetOpen = 300,
    KeyFound = 301,
    KeyFlyToDoor = 302,
    DoorUnlock = 303,
    DoorLocked = 304,

    // Boss
    BossHit = 400,
    BossDeath = 401,
    LampLit = 402,
    GustBlow = 403,
    GalePull = 404,
    BossFightStart = 405,
    WindVortex = 406,
    LampSmoke = 407,
    BossShrink = 408,

    // Menus
    UIClick = 500,
    UIHover = 501,
}
