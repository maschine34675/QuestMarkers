# QuestMarkers

World-anchored HUD markers for your unfinished quest objectives: zones to
visit, spots to place items or beacons at, and quest items lying in the raid.
No more running circles around a vague quest description - the marker floats
where the objective is, with the quest name and the distance. Your extracts,
airdrops and the BTR can be marked too.

## Main features

- **Markers anchored in the world.** Objectives on screen get a pin whose tip
  sits on the spot, with the quest name and distance below it; objectives off
  screen get an arrow at the screen border pointing toward them. Distant
  markers are drawn slightly smaller, which reads as depth rather than as a
  flat overlay.
- **An icon per kind of objective**, in its own colour, on the pin and on the
  edge arrow: a gold flag for a place to reach, a green crate for something
  to leave behind, a violet antenna for a beacon, an orange burst for a
  flare, a blue case for a quest item to find, a rose door for an extract a
  quest wants you to leave through.
- **A glance, not a permanent overlay.** The markers show for a few seconds
  per keypress and then fade out again (configurable, including "stay").
- **Only what is still open.** Completed conditions disappear, picked-up
  quest items too. Objectives of other maps never show.
- **Part of the game's picture.** The markers are drawn by the game itself,
  in the same frame as the world behind them, so they do not trail it when you
  turn. The raid interface and the inventory lie on top of them, and they take
  no mouse or keyboard input.
- **Your extracts too.** The extracts this raid gives you - the same list
  the game shows on the exfil panel - appear as diamonds, so they never pass
  for a quest objective: green when open, amber and pulsing while a
  countdown runs, grey while they are not confirmed open - a switch, a car
  or a train still outstanding, or an exit left to chance, whose roll the
  markers never give away. An extract a quest sends you to keeps its rose
  quest pin and shows the same state on it. Secret exits appear only once
  you have found them. Playing a scav you get the exits that raid claimed
  for you, the same ones its panel lists. The second key shows them alone
  out of the box, so the extracts can have a key of their own.
- **Airdrops and the BTR, followed live.** Both get a round marker - a third
  shape, so a moving thing never passes for a quest pin or an extract - that
  rides along with them: a cyan parachute on each airdrop crate from the
  moment it leaves the plane, all the way down and after it has landed, and a
  red armoured car on the BTR while it is out on its route on Woods and
  Streets, and on Lighthouse too.
- **Honest when the picture lies.** While aiming through a magnified optic
  (whose lens renders its own camera) the markers fade out instead of
  pointing at wrong pixels. A scav gets extract markers but no quest
  markers, because a scav carries no PMC quest log.

## Requirements and compatibility

- SPT 5.0 (client mod only, nothing to install server-side). This version does
  not run on SPT 4.1: use version 1.4.0 there. Settings and the config file
  are the same.
- No other mod is needed, and every screen mode works, exclusive fullscreen
  included.
- Fika: not tested. The mod only reads the local player's quest data and
  draws locally, so it is expected to work, but that is unverified.

## Installation

Extract the zip over your SPT folder; it places the single file
`BepInEx/plugins/maschine-QuestMarkers.dll`.

## Usage and default controls

**I** shows the markers for six seconds - a quick glance to orient
yourself, then they are out of the way again. The key works while moving,
and the same peek happens automatically when a raid starts. It is also the
Quest Tracker mod's panel key, so with both installed one press gives you
the list and the markers at once. Set *Auto-hide after* to 0 if you would
rather have them stay until you toggle them off.

Each key has its own checklist of what it shows - Quests, Extracts,
Airdrops, BTR - ticked right in the F12 settings menu. The toggle key shows
all four out of the box; a second key, not bound until you pick one, shows
the extracts alone. Pressing the other key while markers are up switches to
its list, and the same key again hides them. The automatic peek at raid
start uses the toggle key's list.

The options below are named as the F12 settings menu shows them; the keys in
`BepInEx/config/com.maschine.QuestMarkers.cfg` keep their own spelling.

| Section | Option | Default | Meaning |
|---|---|---|---|
| General | Toggle Key | I | Show or hide the markers ticked in the list below during a raid. |
| General | Toggle Key Shows | Quests, Extracts, Airdrops, BTR | What the toggle key marks, and what appears on its own at raid start. |
| General | Second Key | not set | A second key with its own list. |
| General | Second Key Shows | Extracts | What the second key marks. |
| General | Show At Raid Start | on | Show the toggle key's markers whenever a raid starts. |
| Filter | Maximum Quest Markers | 16 | At most this many quest markers at once; the closest objectives win. Extracts do not count. |
| Filter | Maximum Distance (m) | 0 (unlimited) | Hide markers farther away than this many meters, extracts included. |
| Display | Show Quest Names | on | Print the quest name under each marker. |
| Display | Show Distances | on | Print the distance under each marker. |
| Display | Arrows For Off-Screen Targets | on | Point at off-screen objectives with border arrows. |
| Display | Auto-Hide After (s) | 6 s | Hide the markers again this many seconds after they appeared. 0 keeps them visible. |
| Display | Marker Size | 1.8 | Overall size of the markers. |
| Display | Size At Distance | 0.5 | How large a far marker is compared to a close one; 1 makes every marker the same size. |
| Display | Distance For Smallest Size (m) | 250 m | Where that smallest size is reached. |
| Display | Use The Bundled Font | on | Label the markers in Chakra Petch, a squarish technical face. Off: the font the game uses in its own interface. |

## Known limitations

- Markers show through walls - there is no occlusion. For "go there"
  guidance that is usually what you want.
- Kill counters, handovers, skill and trader conditions have no world
  position and therefore no marker, and a "survive and extract" condition
  that names no particular exit gets none either - any extract will do.
  "Find item" means quest items lying in the raid, not found-in-raid
  collection quests; a condition that asks for an item category rather than
  a specific item gets no marker either.
- A zone id that exists several times in a map is shown as one marker at the
  combined center.
- Extract markers show whether an exit is open, not what it asks of you: a
  paracord or payment requirement stays invisible until you step in, as in
  vanilla. An exit left to chance stays grey for the whole raid - the exfil
  panel tells you once you have stood in it - and the co-op exit stays grey
  until a scav and a PMC start its countdown together. While you are committed
  to a transit, the extract markers are gone, as the game closes every exit
  to you then.
- An airdrop crate stays marked after it has been opened - the game gives no
  reliable sign that a crate is empty. The BTR is marked only while it is out
  on its route, not while it waits at its depot before setting out, and not
  after its route is done; nor while you ride in it. Both markers are
  labelled in English, as the game has no on-screen name of its own for them.
- Quest items inside containers are only known to the game once the
  container has been opened, so their marker can appear late.
- *Capacity Check*, *Signal - Part 3* and *Spa Tour - Part 2* get no
  marker. These quests are retired: a new SPT 5.0.0 profile cannot get them,
  and in a profile that still has them the game offers nothing to do at their
  spots. The new objective type of the story chapters that waits for something
  to happen, such as using a terminal, gets none either: it names an event,
  not a place.
- The markers are part of the game's picture, so they also appear in
  screenshots, recordings and streams of the game.

## Support

Please include your exact SPT and mod versions, what you expected, what
happened instead, and the client log
(`BepInEx/LogOutput.log`) when reporting a problem.

## Building

The SPT 4.1 project takes its references from the SPT install this folder sits
in (`<SPT>\Development\QuestMarkers`) and copies the DLL to that install's
`BepInEx\plugins`; `-p:DeployToSpt=false` skips the copy. A Release build of
either project also writes its zip to `artifacts\`; only the SPT 5.0 one is
released.

The SPT 5.0 build is a project of its own that compiles the same sources:

```
dotnet build Spt50\QuestMarkers50.csproj -c Release
```

It needs the .NET 10 SDK and gets the game and loader references from NuGet.
It copies nothing by default; `-p:Deploy50=true` puts the DLL into an SPT 5.0
install next to the 4.1 one (`-p:SPT50Path=...` for another place).

## License, credits, third-party

MIT. The quest-condition walk follows the approach proven by the DynamicMaps
and GTFO mods (both MIT) - thanks to their authors; no code was copied.

The markers are labelled in **Chakra Petch** by Cadson Demak, redistributed
unchanged under the SIL Open Font License 1.1. Rather than leaving a text
file in your plugins folder, both the font and its full licence live inside
the plugin: the notice is in the assembly's copyright field, which Windows
shows under *Properties - Details - Copyright*, the licence text is an
embedded resource named `QuestMarkers.font-license.txt`, and the plugin
names the font in the log at startup. The game can read a typeface from a file
only, so the plugin puts a copy of it into `BepInEx/cache`; characters Chakra
Petch does not have, such as Cyrillic, come from the game's own font.
`font/FONT-SOURCES.md` records where the file came from, its upstream commit
and its checksum.
