using System.Collections.Generic;
using UnityEngine;

namespace ContactTime.EditorTools
{
    /// <summary>
    /// The BSL-1 room of the storyboard: the end of a session at an open teaching bench. Along the
    /// back wall, left to right: the door, the hand-washing sink, the bench with its reagent shelf,
    /// and the waste bins (ContactRoom.cs says where). What answers to a click, by the name the page
    /// knows it by:
    ///   the bench:  worktop, tray, timer
    ///   the shelf:  ethanol70, ethanol95, bleach, water, cylinder, quat, peroxide, detergent
    ///   the sink:   tap, soap, towels, gloves
    ///   the waste:  heatbin (the red bin, for heat treatment), trash (the other three)
    ///   the door:   door
    /// The furniture and bottles are Mixall's. The paper towel dispenser, the box of gloves and the
    /// wash bottle are BlenderKit models and the soap dispenser was modelled for this room; all four
    /// come from Blender/contact_time_props.blend. The labels are cells of the label sheet.
    /// </summary>
    public static partial class ContactSceneBuilder
    {
        /// <summary>The Blender models come in with their fronts to the wall, so they are turned half way round.</summary>
        const float ModelTurn = 180f;

        static void BuildBsl1Room(Transform root, List<Spot> spots, ContactManager lab)
        {
            Material wall = Lit("Wall", new Color(0.90f, 0.91f, 0.89f), 0f, 0.2f);
            Material floor = Lit("Floor", new Color(0.62f, 0.64f, 0.66f), 0f, 0.35f);
            Material skirting = Lit("Skirting", new Color(0.50f, 0.52f, 0.54f), 0f, 0.3f);
            Material steel = Lit("Steel", new Color(0.78f, 0.79f, 0.80f), 0.9f, 0.65f);
            Material residue = Lit("Residue", new Color(0.78f, 0.69f, 0.48f), 0f, 0.15f);
            Material labels = Textured("Labels", LabelSheet, 0.1f, 2048);
            labels.SetFloat("_Cull", 0f);       // drawn from both sides
            Material zone = Lit("Pointer Zone", Color.white, 0f, 0f);
            // a wet surface is darker and glossier than a dry one, so the films are dark and almost clear
            Material sheen = Wet("Wet Sheen", new Color(0.20f, 0.25f, 0.32f, 0.10f));
            Material puddle = Wet("Wet Puddle", new Color(0.18f, 0.24f, 0.33f, 0.24f));
            Material trayLiquid = Wet("Wet Tray", new Color(0.24f, 0.34f, 0.46f, 0.42f));

            // ---- The room: a back wall, a floor and a skirting board -----------------------------
            Transform room = Node("Room", root, Vector3.zero).transform;
            float cx = (ContactRoom.WallLeftX + ContactRoom.WallRightX) * 0.5f, w = ContactRoom.WallRightX - ContactRoom.WallLeftX;
            Box("Wall", room, new Vector3(cx, ContactRoom.FloorY + ContactRoom.WallHeight * 0.5f, ContactRoom.WallZ + 0.1f), new Vector3(w, ContactRoom.WallHeight, 0.2f), wall, false);
            Box("Floor", room, new Vector3(cx, ContactRoom.FloorY - 0.1f, ContactRoom.WallZ - 30f), new Vector3(w, 0.2f, 60.4f), floor, false);
            Box("Skirting", room, new Vector3(cx, ContactRoom.FloorY + 0.5f, ContactRoom.WallZ - 0.08f), new Vector3(w, 1.0f, 0.16f), skirting, false);

            // ---- The door, with the exit sign over it -------------------------------------------
            Transform doorway = Node("Doorway", root, Vector3.zero).transform;
            PlaceMixallHeight("Laboratory - interior/door", "Door", doorway, new Vector3(ContactRoom.DoorX, ContactRoom.FloorY, ContactRoom.WallZ - 0.7f) / Cm, 90f, 207f, 1024);
            PlaceMixallHeight("Laboratory - interior/exit", "Exit Sign", doorway, new Vector3(ContactRoom.DoorX, ContactRoom.FloorY + 21.6f, ContactRoom.WallZ - 0.45f) / Cm, 180f, 16f, 256);
            AddSpot(doorway.gameObject, "door", spots);

            // ---- The hand-washing sink ----------------------------------------------------------
            Transform sink = Node("Sink", root, Vector3.zero).transform;
            PlaceMixallHeight("Big_laboratory/table_1_4", "Hand Sink", sink, new Vector3(ContactRoom.SinkX, ContactRoom.FloorY, ContactRoom.SinkZ) / Cm, 0f, 95f, 512);
            AddZone("Tap Zone", sink, new Vector3(ContactRoom.SinkX, 0.9f, ContactRoom.SinkZ + 0.2f), new Vector3(5.6f, 2.0f, 3.6f), "tap", zone, spots);
            Transform soap = PlaceModelHeight("SoapDispenser", "Soap Dispenser", sink, ContactRoom.SoapAt / Cm, ModelTurn, 19.1f);
            Dress(soap, new Dictionary<string, Material>
            {
                { "Soap Body", Lit("Soap Body", new Color(0.93f, 0.93f, 0.92f), 0f, 0.6f) },
                { "Soap Window", Lit("Soap Window", new Color(0.20f, 0.48f, 0.86f), 0f, 0.8f) },
                { "Soap Grey", Lit("Soap Grey", new Color(0.62f, 0.64f, 0.67f), 0f, 0.55f) },
            });
            AddSpot(soap.gameObject, "soap", spots);

            Transform towels = PlaceModelHeight("TowelDispenser", "Paper Towels", sink, ContactRoom.TowelsAt / Cm, ModelTurn, 42.4f);
            Dress(towels, new Dictionary<string, Material>
            {
                { "Dispenser_Plexiglass", Lit("Towel Plexiglass", new Color(0.10f, 0.11f, 0.12f), 0f, 0.85f) },
                { "Paper_Towel", Lit("Paper Towel", new Color(0.96f, 0.96f, 0.94f), 0f, 0.05f) },
                { "Paper_Towel_Core", Lit("Towel Core", new Color(0.62f, 0.50f, 0.36f), 0f, 0.1f) },
                { "Dispenser_Plastic_Gray", Lit("Towel Plastic", new Color(0.55f, 0.56f, 0.58f), 0f, 0.4f) },
            });
            AddSpot(towels.gameObject, "towels", spots);

            Box("Glove Shelf", sink, ContactRoom.GlovesAt + new Vector3(0f, -0.075f, 0f), new Vector3(3.8f, 0.15f, 1.6f), steel);
            Transform gloves = PlaceModelHeight("GloveBox", "Box of Gloves", sink, ContactRoom.GlovesAt / Cm, ModelTurn, 15.5f);
            Dress(gloves, new Dictionary<string, Material> { { "disposable_gloves", Textured("Glove Box", ModelDir + "/Textures/glove_box_basecolor.jpg", 0.25f, 1024) } });
            AddSpot(gloves.gameObject, "gloves", spots);

            // ---- The bench: two units side by side, turned so that their shelves are at the wall --
            Transform bench = Node("Bench", root, Vector3.zero).transform;
            float half = ContactRoom.BenchUnitLength * 0.5f;
            for (int i = 0; i < 2; i++)
                PlaceMixallHeight("Laboratory - interior/lab_table_2", "Bench Unit " + (i + 1), bench,
                    new Vector3(ContactRoom.BenchX + (i == 0 ? -half : half), ContactRoom.FloorY, ContactRoom.BenchZ) / Cm, 90f, 162f, 1024);
            float worktopDepth = ContactRoom.WorktopBackZ - ContactRoom.WorktopFrontZ - 2.8f;      // in front of the shelf's uprights
            AddZone("Worktop Zone", bench, new Vector3(ContactRoom.BenchX, -0.1f, ContactRoom.WorktopFrontZ + worktopDepth * 0.5f),
                new Vector3(ContactRoom.BenchUnitLength * 2f - 0.6f, 0.3f, worktopDepth), "worktop", zone, spots);

            // the dried residue: a few pale patches, there until the page says the worktop is clean
            Transform residueGroup = Node("Residue", bench, ContactRoom.ResidueAt).transform;
            float[,] patches = { { 0f, 0f, 2.2f }, { 2.6f, 0.9f, 1.3f }, { -2.4f, 0.8f, 1.0f }, { 1.5f, -1.3f, 0.8f }, { -1.3f, -1.1f, 0.6f } };
            for (int i = 0; i < patches.GetLength(0); i++)
                Disc("Patch " + (i + 1), residueGroup, new Vector3(patches[i, 0], 0.008f, patches[i, 1]), patches[i, 2], 0.016f, residue);
            lab.residue = residueGroup.gameObject;

            // the stainless-steel tray: 30 cm by 20 cm, with a rim 2.5 cm high
            Transform tray = Node("Steel Tray", bench, ContactRoom.TrayAt).transform;
            Box("Base", tray, new Vector3(0f, 0.04f, 0f), new Vector3(3.0f, 0.08f, 2.0f), steel);
            Box("Rim Front", tray, new Vector3(0f, 0.125f, -0.96f), new Vector3(3.0f, 0.25f, 0.08f), steel);
            Box("Rim Back", tray, new Vector3(0f, 0.125f, 0.96f), new Vector3(3.0f, 0.25f, 0.08f), steel);
            Box("Rim Left", tray, new Vector3(-1.46f, 0.125f, 0f), new Vector3(0.08f, 0.25f, 2.0f), steel);
            Box("Rim Right", tray, new Vector3(1.46f, 0.125f, 0f), new Vector3(0.08f, 0.25f, 2.0f), steel);
            AddSpot(tray.gameObject, "tray", spots);

            // what the page switches on while a surface is wet: a sheen over the worktop with puddles on it,
            // and a film inside the tray. Not part of any spot, so they change nothing about what a click finds.
            Transform films = Node("Wet Films", bench, Vector3.zero).transform;
            float filmWidth = ContactRoom.BenchUnitLength * 2f - 1.6f, filmDepth = 4.4f;
            Transform worktopFilm = Node("Worktop Film", films, new Vector3(ContactRoom.BenchX, ContactRoom.WorktopY, ContactRoom.WorktopFrontZ + 0.3f + filmDepth * 0.5f)).transform;
            Box("Sheen", worktopFilm, new Vector3(0f, 0.006f, 0f), new Vector3(filmWidth, 0.008f, filmDepth), sheen, false);
            // puddles on a loose grid, so that they sit side by side instead of piling up
            var scatter = new System.Random(11);
            const int across = 13, deep = 3;
            for (int ix = 0; ix < across; ix++)
                for (int iz = 0; iz < deep; iz++)
                {
                    float px = ((ix + 0.5f) / across - 0.5f) * filmWidth + ((float)scatter.NextDouble() - 0.5f) * 0.6f;
                    float pz = ((iz + 0.5f) / deep - 0.5f) * filmDepth + ((float)scatter.NextDouble() - 0.5f) * 0.4f;
                    float sx = 0.9f + (float)scatter.NextDouble() * 1.0f, sz = 0.6f + (float)scatter.NextDouble() * 0.6f;
                    GameObject drop = Disc("Puddle " + (ix * deep + iz + 1), worktopFilm, new Vector3(px, 0.013f, pz), 1f, 0.006f, puddle);
                    drop.transform.localScale = new Vector3(sx, 0.003f, sz);
                }
            worktopFilm.gameObject.SetActive(false);
            lab.worktopFilm = worktopFilm.gameObject;

            Transform trayFilm = Node("Tray Film", films, ContactRoom.TrayAt).transform;
            Box("Film", trayFilm, new Vector3(0f, 0.09f, 0f), new Vector3(2.84f, 0.012f, 1.84f), trayLiquid, false);
            trayFilm.gameObject.SetActive(false);
            lab.trayFilm = trayFilm.gameObject;

            PlaceMixallHeight("Laboratory - interior/chair_2", "Stool", bench, ContactRoom.StoolAt / Cm, 0f, 58f, 512);

            // the timer: a sand glass, three times life size so that it reads from the bench view
            Transform timer = PlaceMixallHeight("Big_laboratory/hourglass_3", "Timer", bench, ContactRoom.TimerAt / Cm, 0f, 30f, 256);
            AddSpot(timer.gameObject, "timer", spots);

            // ---- The reagent shelf: seven things on the lower shelf, clear of the uprights in the middle
            // prefab, name, the page's name for it, height in cm, x on the shelf, its cell of the label sheet (-1: no label)
            string[,] bottles =
            {
                { "Big_laboratory/bottles_1_5", "Ethanol 70%", "ethanol70", "24", "-12.6", "0" },
                { "Big_laboratory/bottles_1_2", "Ethanol 95%", "ethanol95", "24", "-8.6", "1" },
                { "Big_laboratory/s_bottles_2_1", "Bleach", "bleach", "26", "-4.8", "2" },
                { "Laboratory - interior/flask_4", "Measuring Cylinder", "cylinder", "26", "2.8", "-1" },
                { "Big_laboratory/bottles_1_3", "Quaternary Ammonium Spray", "quat", "22", "6.2", "3" },
                { "Big_laboratory/s_bottles_1_1", "Hydrogen Peroxide", "peroxide", "20", "9.6", "4" },
                { "Big_laboratory/bottles_1_1", "Detergent", "detergent", "24", "13.0", "5" },
            };
            Transform shelf = Node("Shelf", root, Vector3.zero).transform;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < bottles.GetLength(0); i++)
            {
                var at = new Vector3(ContactRoom.BenchX + float.Parse(bottles[i, 4], c), ContactRoom.ShelfY, ContactRoom.ShelfZ);
                Transform bottle = PlaceMixallHeight(bottles[i, 0], bottles[i, 1], shelf, at / Cm, 0f, float.Parse(bottles[i, 3], c), 256);
                AddSpot(bottle.gameObject, bottles[i, 2], spots);
                int cell = int.Parse(bottles[i, 5], c);
                if (cell >= 0) LabelBottle(bottle, cell, labels);
            }
            // the wash bottle of water, beside the measuring cylinder, for making up the bleach
            Transform water = PlaceModelHeight("WashBottle", "Water", shelf, new Vector3(ContactRoom.BenchX - 1.7f, ContactRoom.ShelfY, ContactRoom.ShelfZ) / Cm, ModelTurn, 23.6f);
            Dress(water, new Dictionary<string, Material> { { "Wash Bottle", Textured("Wash Bottle", ModelDir + "/Textures/wash_bottle_basecolor.jpg", 0.4f, 512) } });
            AddSpot(water.gameObject, "water", spots);

            // ---- The waste: four bins in one model, so each bin gets its own box to click ----------
            Transform waste = Node("Waste", root, Vector3.zero).transform;
            PlaceMixallHeight("Big_laboratory/trashcan", "Bins", waste, new Vector3(ContactRoom.WasteX, ContactRoom.FloorY, ContactRoom.WasteZ) / Cm, 0f, 86f, 512);
            string[] bins = { "trash", "trash", "trash", "heatbin" };       // left to right as the room is seen
            for (int i = 0; i < 4; i++)
                AddZone("Bin Zone " + (i + 1), waste, new Vector3(ContactRoom.WasteX + (i - 1.5f) * ContactRoom.BinSpacing, ContactRoom.FloorY + 4.3f, ContactRoom.WasteZ),
                    new Vector3(4.4f, 8.6f, 3.7f), bins[i], zone, spots);
            // the red bin's own label, over its recycling symbol
            Label("Heat Bin Label", waste, new Vector3(ContactRoom.WasteX + 1.5f * ContactRoom.BinSpacing, ContactRoom.FloorY + 2.75f, ContactRoom.WasteZ - ContactRoom.BinRadius - 0.03f),
                2.0f, 2.0f, ContactRoom.BinRadius + 0.03f, 6, labels);
        }
    }
}
