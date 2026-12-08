# Arachnid Invasion sound effects

Each tower has a separate shot and impact clip. The four enemy classes each have a death clip. These original synthesized effects contain no external recordings or samples. All WAVs are mono, 44.1 kHz, and 16-bit PCM.

The clips are under `Assets/Vuurlinie/Audio/SFX/`.

| Tower | Fire event | Projectile impact |
| --- | --- | --- |
| Basic Turret (Puls) | `PulsShoot.wav` | `PulsHit.wav` |
| Sniper | `SniperShoot.wav` | `SniperHit.wav` |
| Railgun / Rail Sniper | `RailgunShoot.wav` | `RailgunHit.wav` |
| Interceptor | `InterceptorShoot.wav` | `InterceptorHit.wav` |
| Rapid Gun | `RapidGunShoot.wav` | `RapidGunHit.wav` |
| Blast Cannon | `BlastCannonShoot.wav` | `BlastCannonHit.wav` |
| Ice Launcher | `IceLauncherShoot.wav` | `IceLauncherHit.wav` |
| Armored Tower | `ArmoredTowerShoot.wav` | `ArmoredTowerHit.wav` |
| Heavy Tower | `HeavyTowerShoot.wav` | `HeavyTowerHit.wav` |
| Frost Tower (Vorst) | `FrostTowerShoot.wav` | `FrostTowerHit.wav` |
| Volcano Tower (Vulkaan) | `VolcanoTowerShoot.wav` | `VolcanoTowerHit.wav` |

The tower clips are in `Weapons/`. The `Enemies/` folder contains `BasicEnemyDeath.wav`, `FastEnemyDeath.wav`, `TankEnemyDeath.wav`, and `BossEnemyDeath.wav`. Play each enemy clip at the combat death event before its object is removed, using a sound source that stays alive until playback finishes.
