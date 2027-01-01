# All Pantographs Up

A code mod for Cities: Skylines II. In the base game, a fixed train formation with several pantographs raises only the first one. This mod raises all of them on the trains you choose and keeps the game's own animation.

**Download: [All Pantographs Up on Paradox Mods](https://mods.paradoxplaza.com/mods/174882/Windows)** (mod ID 174882)

繁體中文說明：[README.zh-TW.md](README.zh-TW.md)

![Top: base game, one pantograph up. Bottom: with the mod, all pantographs up. Rendered illustration.](docs/images/before-after.jpg)

*Rendered illustration, not an in-game screenshot.*

## Choose your trains

**After installing, open Options, select All Pantographs Up and switch on the trains you want.** The mod switches no train on for you. Until you choose one, all trains stay as in the base game.

## Which trains can be switched on

- Passenger, cargo and metro trains in a fixed formation with two or more pantographs, from the base game and from Paradox Mods. Their pantographs must be able to move.
- Not trams. Not trains pulled by a locomotive either: the base game already raises all their pantographs.

Tested in the game with the author's own EMU3000, EMU900 and E1000 push-pull (PP Tze-Chiang) trains.

## Options

- **Enable the mod**: the main switch. While it is off, every train follows the base game, and your choices are kept.
- **Switch on newly installed trains**: trains that you install later start switched on. This option is off at first.
- **Switch all on** and **Switch all off**: change the whole list at once.
- **One switch for each train**: trains that share a pantograph car switch together, and the description of the switch names them.

A change may not show right away. A running train may keep its old state until something changes, for example until its next stop at a station.

## Install

Subscribe on [Paradox Mods](https://mods.paradoxplaza.com/mods/174882/Windows). To install by hand, close the game and copy the whole folder `AllPantographsUp` into

`%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods\`

Use only one of the two. With both, the game finds the mod twice.

## How it works

`TransportTrainAISystem.UpdatePantograph` goes through a train from front to rear and stops raising pantographs after the first car whose prefab has the flag `TrainFlags.MultiUnit`. In version 1.7.0f1, the game reads that flag nowhere else. [`PantographSystem`](src/PantographSystem.cs) clears it on the pantograph cars of the chosen trains and updates the trains that are in the city at that moment. The game does the rest. It decides again whenever a train gets its next path, usually when it leaves a station, or turns round. Trains from a save keep the state that was saved until then.

- There are no Harmony patches.
- The system works only when a train asset or a setting changes. In every other frame it does one check and returns.
- Nothing is stored in the save. The settings are in `ModsSettings\AllPantographsUp\AllPantographsUp.coc`.
- The log is `Logs\AllPantographsUp.log`.

## Build

You need the .NET SDK 8 or later and the installed game. Visual Studio, Unity and the game's modding toolchain are not needed.

```
dotnet build -c Release -p:ManagedPath="C:\Program Files (x86)\Steam\steamapps\common\Cities Skylines II\Cities2_Data\Managed"
```

The mod is written to `bin\package\AllPantographsUp`. The build does not install or publish it.

## Tests

```
bash tests/offline/run.sh "/path/to/Cities Skylines II/Cities2_Data/Managed"
```

This runs the mod together with the game's own train, settings and options page code, without starting the game. It needs the .NET SDK 8. The script only reads the game's files. It changes and runs copies in `tests/offline/run`; do not commit or share that folder.

The tests do not replace a look into the game, because they draw nothing. Run them again after every update of the game.

## Publish

1. Build, and raise `ModVersion` and `ChangeLog` in [`Properties/PublishConfiguration.xml`](Properties/PublishConfiguration.xml).
2. Sign in to Paradox Mods in the game once, then close the game.
3. Run `tools\publish.bat` for the first upload, `tools\publish.bat version` for a new version, or `tools\publish.bat texts` for the texts and pictures only.
4. After the first upload, write the number of the mod into `ModId` and commit it.

## License

The code is free software under the [GNU General Public License, version 3 only](LICENSE), with an [additional permission](COPYING-EXCEPTION.md) to combine it with Cities: Skylines II. If you share a changed version, you must share its source code under the same license.

- [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) lists the parts that come from other projects.
- The pictures in `docs/images` are not under the GPL. They show the author's EMU900 train model and are licensed under [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/). Emblems and names of Taiwan Railway belong to their owner.

## AI disclosure and disclaimer

The code, the images and the texts were made with the help of Claude by Anthropic. The author directed the work and tested the mod in the game.

This is an unofficial fan creation. It is not affiliated with or endorsed by Paradox Interactive, Colossal Order or Taiwan Railway. All trademarks belong to their owners.

## Keywords

Cities: Skylines II (CS2) train pantograph mod, raise all pantographs, multiple pantographs, only one pantograph raised, EMU, high-speed rail, metro, catenary, overhead line

都市天際線2 集電弓模組、全車升弓、多弓同時升起、雙弓、只升一支集電弓、受電弓、電聯車、高鐵、地鐵、架線、パンタグラフ
