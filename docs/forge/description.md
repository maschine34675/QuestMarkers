# QuestMarkers

World-anchored markers for your unfinished quest objectives. Press **I** and
for a few seconds every open objective on this map shows where it is - a zone to
visit, a spot to plant an item or beacon, a quest item lying somewhere - with
the quest name and the distance. Off-screen objectives get an arrow at the
screen border, and the markers fade out again so they never clutter the raid.

## Features

- **Pins in the world**, not on a map: their tip sits on the objective, with
  quest name and distance underneath; distant ones draw slightly smaller.
- **One icon and colour per kind** of objective - gold flag for a place to
  reach, green crate for an item to leave, violet antenna for a beacon, orange
  burst for a flare, blue case for a quest item to find, rose door for an
  extract a quest sends you to - on the pins and on the edge arrows.
- **Your extracts too**: the same list the game shows on the exfil panel,
  as diamonds in the world - green when open, amber and pulsing while a
  countdown runs, grey while not confirmed open: a switch, a car or a train
  still outstanding, or an exit left to chance, whose roll the markers never
  give away. An extract a quest sends you to keeps its rose pin and shows the
  same state. Secret exits appear only once found, and as a scav you get the
  exits that raid claimed for you.
- **Airdrops and the BTR, followed live**: a round marker rides along with
  every airdrop crate from the moment it leaves the plane, and with the BTR
  while it is out on its route on Woods, Streets and Lighthouse.
- **Two keys, each with its own checklist**: tick in F12 what a key shows -
  quests, extracts, airdrops, the BTR. The second key is not bound out of
  the box and shows the extracts alone, so it can be your extract compass.
- **A glance, not an overlay.** Six seconds per keypress (configurable, or
  keep them on), and the same peek automatically at raid start.
- **Only what is still open**: completed conditions and picked-up quest items
  disappear; objectives of other maps never show.
- **Part of the game's picture**: drawn by the game in the same frame as the
  world, so the markers do not trail it when you turn, and always below the
  raid interface.
- **Stays out of the way**: takes no input, and hides while you are dead, in a
  menu, in third person or looking through a magnified optic.

## Installation and first use

Extract this zip over your SPT folder (`BepInEx/plugins/maschine-QuestMarkers.dll`).
Start a raid: the markers appear for six seconds, and I brings them back - the
same key the Quest Tracker mod uses for its panel.
Everything else - the second key and both keys' lists, distance and marker
limits, labels, arrows, auto-hide, size - is in the F12 configuration menu
under *maschine-QuestMarkers*.

## Requirements and compatibility

- SPT 5.0. For SPT 4.1 use version 1.4.0. Client mod only, nothing to install
  on the server.
- No other mod is needed, and every screen mode works, exclusive fullscreen
  included. Versions before 2.0.0 needed Anvil-WebOverlay; if no other mod of
  yours uses it, you can remove it.
- Fika: not tested. The mod only reads the local player's quest data and draws
  locally, so it is expected to work, but that is unverified.

## Credits

The markers are set in Chakra Petch by Cadson Demak, bundled unchanged under
the SIL Open Font License 1.1. It needs no installation: font, licence and
notice all sit inside the plugin, which keeps a working copy of the font in
`BepInEx/cache`.

## Limitations

- Markers show through walls - there is no occlusion.
- Kill, handover, skill and trader conditions have no position and get no
  marker; "find item" means quest items lying in the raid, not found-in-raid
  collection quests.
- A zone id that exists several times on a map is shown once, at the combined
  center.
- *Capacity Check*, *Signal - Part 3* and *Spa Tour - Part 2* get no
  marker. These quests are retired and can no longer be completed in the game.
  Story objectives that wait for something to happen, such as using a terminal,
  get none either: they name an event, not a place.
- Extract markers show whether an exit is open, not what it asks of you
  (paracord, payment), just like the exfil panel before you step in.
- The markers also appear in screenshots, recordings and streams of the game.

## Support

Report problems with your exact SPT and mod versions, what you expected and
what happened, and the client log `BepInEx/LogOutput.log`.
