# RumbleRacingHD — Underground Mayhem

An original Android arcade street-racing prototype combining neon-night tuner culture and car customization with stunt tracks and combat power-ups.

## First playable prototype in source
- Procedurally generated neon downtown oval circuit and stunt ramps.
- Player tuner car with on-screen steering, gas, brake and drift controls.
- Chase camera, speed HUD and landscape orientation.
- Four AI rival cars following the circuit.
- Rocket, mine and EMP actions; nitro boost.
- Scene and Android build settings are included; no paid assets are required for this prototype.

## Planned milestones
1. **Playable vertical slice:** validate controls and physics on devices; improve collision, race start/finish, and weapon balance.
2. **Street world:** free-roam district, garage, visual/performance tuning and events.
3. **Arcade expansion:** more stunt tracks, weapons, shortcuts and progression.
4. **Online:** multiplayer after offline gameplay is stable.

## Engine
Unity 2022.3 LTS, URP, C#.

## Android build
Open with Unity 2022.3 LTS and Android Build Support. Automated GitHub Actions builds require a valid Unity license in repository Actions secrets named `UNITY_LICENSE` (or a valid serial in `UNITY_SERIAL`). Run **Actions → Android APK Build → Run workflow**, then download the `RumbleRacingHD-Android-APK` artifact.

**Build status:** source prototype and scene are committed; an APK has not yet been produced. The latest CI attempt stopped before Unity compilation because the repository has no Unity license secret configured. The game still needs device testing and polish; this is not a finished commercial release.
