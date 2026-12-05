# Contact Time

Working title; the subtitle is The Chemistry of Containment. A free, browser-based simulation in
which students work up the four biosafety levels, BSL-1 to BSL-4, and decontamination chemistry
computes whether containment holds.

Authors: John Picione (chemistry), Karen Braley and Bryan Alexander (microbiology), Daytona State
College.

## Status

First version for review (December 2026). The first level, a teaching laboratory at BSL-1, can be
played from the first click to the score at the door. The organism is fictional. The numbers
behind the level are first-pass figures: the page lists each one with its unit and its source,
and marks the ones that have no measured value behind them yet.

## Scope

Fictional organisms; containment and decontamination only; no culturing or handling procedures;
concepts, not operating procedures.

## Run it

Online: https://neogio73.github.io/contact-time/

The folder `docs` is the compiled site, which GitHub Pages serves at that address. To run it on
your own computer, serve that folder over HTTP (a page opened straight from the disk cannot load
the lab's files):

- in Unity, choose Contact Time > Open the Build in a Browser, or
- from `docs`, run `python -m http.server 8000` and open `http://localhost:8000/`.

Everything in the room can also be used from the buttons under "Use the room by name", for the
keyboard or a screen reader.

## The rules and their tests

The decontamination rules are plain JavaScript in `Assets/WebGLTemplates/ContactTime/model.js`.
Test them with Node from the project folder:

    node Tools/contact_model_test.js

## Build it

Unity 6000.6.0f1 with the Universal Render Pipeline. The scene is made by code (Contact Time >
Rebuild Scene); the browser build by Contact Time > Build for the Browser.

The room uses bought models that may not be passed on as files, so they are not in this
repository: three sets of Mixall's "Laboratories - Big Pack" from the Unity Asset Store, and a box
of gloves, a paper towel dispenser and a wash bottle from BlenderKit. Without them the scene
builder cannot place those props. The gold outline under the pointer comes from Highlight Plus
(Kronnect, Unity Asset Store), also not included: without it the room works with no outline, and
the two renderer assets under `Assets/Settings` report a missing feature. `HANDOFF.md` says where each one goes and how the project is
laid out.

## License

Not chosen yet. Until one is added, all rights are reserved.
