# Contact Time: build handoff

Updated 2026-12-05. Read this first when picking the build back up.

## What this is

Contact Time (working title; subtitle The Chemistry of Containment) is a free browser-based
simulation in which students work up the four biosafety levels, BSL-1 to BSL-4, and
decontamination chemistry computes whether containment holds. Authors: John Picione (chemistry),
Karen Braley and Bryan Alexander (microbiology). The plan and the rules are in the project brief
document, on four tabs: Brief, Novelty check, Chemistry model, BSL-1 storyboard.

## State on 2026-12-05

- Unity 6000.6.0f1, Universal Render Pipeline 17.6.0, project at `C:\Users\giova\Contact Time`.
- Repository: https://github.com/NeoGio73/contact-time (public, made 2026-12-05), branch `main`.
  It holds the source, the page and the compiled build in `docs`. Bought models and textures are
  not in it (see `.gitignore`).
- The build is published by GitHub Pages at https://neogio73.github.io/contact-time/ from the
  `docs` folder of `main` (Pages serves only the root or `docs` of a branch, which is why the
  build goes there). A push that changes `docs` updates the site a minute or two later.
- `Assets/ContactTime` holds the plumbing, copied and renamed from the Density Lab project's
  HandshakeLab on 2026-12-04.
- The scene is the BSL-1 room of the storyboard, first pass (2026-12-05): door and exit sign,
  hand-washing sink, bench with a reagent shelf, four waste bins; six views (room, bench, shelf,
  sink, waste, door) and 20 things that answer to a click. `ContactSceneBuilder.Bsl1.cs` lists them.
- Three sets of the Mixall pack are in `Assets/Mixall_Studio` (see Assets on hand); their materials
  are converted to the Universal Render Pipeline.
- Over the sink: a soap dispenser modelled for this room, and BlenderKit's paper towel dispenser
  and box of gloves; a BlenderKit wash bottle on the shelf. All four are in
  `Blender/contact_time_props.blend` and exported to `Assets/ContactTime/Models`.
- Labels: `Tools/contact_labels.py` draws `Assets/ContactTime/Textures/contact_labels.png` (eight
  cells); six bottles and the red bin (LAB WASTE, for the autoclave) carry one. The other three
  bins keep their recycling symbol.
- The timer is a sand glass three times life size, so that it reads from the bench view.
- The BSL-1 level is playable (2026-12-05): the rules are in `model.js`, the page runs them, and
  the room shows the residue going and the worktop and tray wet. See "The BSL-1 level" below.

Checked and working:

- Scripts compile with 0 errors. One analyzer warning in `ContactPackages.cs` (the same script
  gives it in Density Lab).
- Contact Time > Rebuild Scene builds `Assets/ContactTime/ContactTime.unity`.
- Contact Time > Render Views writes one picture per view to `Builds/ContactTimeViews`.
- Contact Time > Survey Props pictures every prefab of a set in `Builds/ContactTimeSurvey`
  (24 to a sheet, with a numbered list of names and sizes).
- Play mode runs with no errors or warnings; in it, Configure, Show (the residue goes), SetView
  and Click all do what the page expects.

- Contact Time > Build for the Browser succeeds (2026-12-05: 18.4 MB; about 2 min after a new
  package, a few seconds when only the page changed). The project has to be on the WebGL platform:
  building straight from the Windows platform failed on `WebGLInput`, so the first run switches
  the platform and asks to be run again. The project is on WebGL now. Unity names a build's files
  after the folder it builds into, so the build is made in `Builds/ContactTime` and `docs` is then
  replaced with a copy of it.
- Contact Time > Open the Build in a Browser serves `docs` at
  `http://localhost:8137/` from inside the editor and opens it (checked from inside the editor:
  the page, the lab files and `model.js` are served, and nothing outside the build folder is).
- `node Tools/contact_model_test.js` passes 36 of 36 checks of the rules.
- The build was played in headless Chrome (software WebGL, about 11 frames a second): all 18
  kinds of thing in the room are found by the pointer; the storyboard's route, played with real
  mouse clicks in the room, scores 7 of 7; three failing routes give the failures expected; with
  the clock running, a film of 70% ethanol dries after 3 s on screen. No page errors.

Not checked yet:

- The live address loads in a desktop browser on this computer (2026-12-05): the room draws, the
  wet films show, and the storyboard's route, played through the page's own calls, scores 7 of 7.
  Nobody has yet played it by hand there, and it has not been tried in D2L or on a phone.
- The numbers in `model.js` that are marked Modelled have no measured value behind them yet.
- One console warning in the browser: the pipeline's FSR upscaling shader is stripped, so its
  post-processing pass does not run. Nothing in the room uses it.

## Conventions (the Density Lab project's)

- One world unit is 10 cm. The worktop's top is y = 0, the floor is y = -9, the camera looks along +z.
- The scene is made by code. Do not edit `ContactTime.unity` by hand: change
  `ContactSceneBuilder.cs` and rebuild.
- The page keeps the procedure. Unity reports clicks and hovers and draws what the page sends.
- The decontamination rules live on the page in `Assets/WebGLTemplates/ContactTime/model.js`, as
  pure functions that Node can test (decided 2026-12-05). Every number is in its `NUMBERS` table
  with a unit, a source (CDC, Project or Modelled) and a note, and the page shows that table.
- Template files are passed through Unity's template step: keep them plain ASCII (`\u2081` for a
  subscript in a script, `<sub>` in the page), and do not start a line of `index.html` with `#`
  except for the loader's own `#if` lines.
- Bought packages (Highlight Plus, Liquid Volume Pro, Volumetric Light Beam) are reached by
  reflection, so the project compiles without them.
- Highlight Plus (Kronnect) is in the project since 2026-12-05: `Assets/HighlightPlus`, its
  Runtime and Editor folders copied from the Density Lab project, kept out of the repository.
  14 of the 20 things that answer to a click get its gold outline under the pointer. The other
  six are pointer zones (the worktop, the tap, the four bins): invisible boxes inside a bigger
  model, with no outline yet. `ContactPackages.EnsureOutlineFeature` adds the package's renderer
  feature to the renderers under `Assets/Settings` whenever the scene or the browser build is made.

Messages, as JSON:

- Room to page: `ready`, `configured`, `view` {view}, `arrived` {view}, `click` {item, n},
  `hover` {item, n}.
- Page to room, by SendMessage on the object `Lab`: `Configure(json)`, `Show(json)`,
  `SetView(name)`, `SetCalm("1" or "0")`.
- What `Show` carries (`ContactManager.RoomView`, made by `model.js` `roomView`): `level`,
  `residue`, `worktopWet`, `trayWet`.

## The BSL-1 level

- The page: `app.js` passes each click to `ContactModel.act`, lets time pass with `advance`
  (1 min of contact time in 3 s on screen; Wait 1 min, Wait 5 min and Stop the clock buttons),
  and scores the level with `score` when the door is clicked. Address options: `?intro=0`,
  `?clock=0` (clock stopped at the start), `?mock` (no 3D room; the buttons under "Use the room
  by name" still play the level).
- Clicks: a bottle picks it up (`ethanol70`, `ethanol95`, `bleach`, `quat`, `peroxide`,
  `detergent`, `water`); `cylinder` asks for a bleach dilution (undiluted, 1:10, 1:100, 1:1000);
  `worktop` or `tray` uses what is in hand there (detergent cleans, a disinfectant wets, water
  rinses, a paper towel wipes dry); `towels` takes a clean towel; `gloves` puts gloves on;
  `heatbin` or `trash` takes the used towels, then the gloves; `soap` then `tap` washes hands
  (refused with gloves on); `timer` lets 1 min pass; `door` ends the level.
- Sites: the worktop starts with a dried residue (soil); the steel tray is clean but steel.
  Kill is a straight line in wet contact time, capped at the starting load of 6 log10; the pass
  mark is 5 log10 on each site. A film dries (70% ethanol 1 min, 95% 0.5 min, water-based agents
  4 min) and the kill stops until the surface is wetted again.
- Score: five checks (Method, Spectrum, Strength, Contact, Damage), then Gloves and Hands; 7
  points. `held` (nothing let the organism out) and `damaged` (bleach above 500 ppm left on the
  steel) are reported apart; `passed` needs both right.
- The right column shows the procedure: nine numbered steps from `ContactModel.steps`, drawn in
  the other labs' routine style (a step done turns green; the first one not done is marked Next
  and shows its how-to). The steps give the order and leave the scored choices to the student; a
  green step means done, not done well. What is in hand, the bleach dilution chooser, the clock
  and the Wait buttons sit under the room.
- For tests, `window.ContactTime` has `click(item)`, `dilute(parts)`, `wait(minutes)`,
  `restart()`, `level()`, `result()` and `roomView()`.
- Not in yet: bleach losing chlorine with age, the biochemistry lens, the mixing trap, the cloth
  for the quaternary ammonium spray.

## Where things are

- `Assets/ContactTime/Scripts`: `ContactManager` (the link), `ContactPointer`, `Spot`,
  `PointerZone` (clicks and hovers), `ContactRig` (named camera views), `ContactRoom` (sizes),
  `ContactBridge` (to the page), `PackageBridge`, `LiquidBridge`, `BeamBridge`.
- `Assets/ContactTime/Editor`: `ContactSceneBuilder` (+ `.Mixall.cs`, which places props from the
  Mixall pack by name and height in cm), `ContactViews`, `ContactWebBuild`, `ContactBatch`,
  `ContactPackages`, `ContactSurvey`, `ContactServe` (serves the build to this computer's browser).
- `Assets/ContactTime/Plugins/WebGL/ContactTimeBridge.jslib`: the browser side of the link.
- `Assets/WebGLTemplates/ContactTime`: `index.html`, `app.js` (the page), `model.js` (the BSL-1
  rules and their numbers), `lab.css` (the Handshake lab's stylesheet, copied whole; trim later).
- `Tools/contact_model_test.js`: the Node tests of `model.js`. `Tools/contact_labels.py`: the labels.

## Commands

- Contact Time > Rebuild Scene
- Contact Time > Render Views
- Contact Time > Build for the Browser (output in `docs`, result in
  `Builds/contact_time_build_result.txt`)
- Contact Time > Open the Build in a Browser
- `node Tools/contact_model_test.js` (from the project folder; run it after any change to `model.js`)
- With the editor closed:
  `"C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Users\giova\Contact Time" -buildTarget WebGL -executeMethod ContactTime.EditorTools.ContactBatch.All -logFile Builds/contact_time_batch.log`

## Assets on hand

- Mixall "Laboratories - Big Pack" (in the Asset Store cache) holds six sets. In the project, under
  `Assets/Mixall_Studio/Laboratories - Mega Bundle`: School laboratory and Laboratory - interior
  and props (taken straight from the package file), and Big_laboratory's props folders (copied
  from the Density Lab project, with its texture settings). Not in the project: Chemistry Class -
  School, Modern laboratory, Underground laboratory, and Big_laboratory's building and characters.
- In use in the room: `lab_table_2`, `door`, `exit`, `chair_2`, `flask_4` (Laboratory set);
  `table_1_4`, `trashcan`, `hourglass_3`, `bottles_1_*`, `s_bottles_*` (Big_laboratory).
- Worth knowing for later levels: `water_tower` is a double lab sink with a drying rack;
  `cabinet_1` to `cabinet_4` look like ducted cabinets; `glove_box_1`; `dry_heat_cabinet_2` is a
  small bench-top sterilizer; `bag_1` is a transport box on a trolley. Some prefabs of the
  Laboratory set (blender, dispenser, extinguisher, keyboard, microscope) are missing their meshes
  in the package itself. The pack has no autoclave and no biosafety cabinet.
- Medical Laboratory PBR (bought 2026-12-04, not downloaded): sink, eyewash, waste bin, wall signs.
- Protective suit man (free, in My Assets, not downloaded): for the upper levels.
- BlenderKit: disposable gloves, paper towel dispenser, wash bottle.
- Still to model: biosafety cabinet, positive-pressure suit with air hose, chemical shower.

## Next steps, in order

1. John plays the level in his own browser (Contact Time > Open the Build in a Browser) and
   reviews the storyboard tab's "First build" section.
2. Karen Braley and Bryan Alexander check the practices, the proposed cast and the numbers marked
   Modelled; correct `NUMBERS` in `model.js` and the tests with what they say.
3. Decide the two open points for John in the storyboard: that the level starts after the work is
   done, and whether a mixing trap belongs at BSL-1.
4. Add what is not in yet: bleach age, the biochemistry lens.
5. Download and import Medical Laboratory PBR, survey it (add a line to `ContactSurvey.Sets`),
   and use its sink, eyewash, waste bin and signs where they are better.
6. Try the build in a D2L page and on a phone, from https://neogio73.github.io/contact-time/.
7. Choose a license with the co-authors before the paper.
8. Storyboard BSL-2 once BSL-1 has been reviewed.

## Rules

- Scope: fictional organisms; containment and decontamination only; no culturing or handling
  steps; concepts, not operating procedures.
- A public repository holds source and the page only. Bought models and textures stay out (see
  `.gitignore`); only compiled builds are published.
- Imports and builds are heavy on the CPU. Run them only when nothing else heavy is running on
  this computer, and ask first.
- Git commits go under John Picione's name.
