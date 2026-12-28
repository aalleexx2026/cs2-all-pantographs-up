// Copyright (c) 2026 aalleexx2026. Part of All Pantographs Up.
// SPDX-License-Identifier: GPL-3.0-only, with the additional permission in COPYING-EXCEPTION.md
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AllPantographsUp;
using Colossal.Json;
using Colossal.Localization;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Settings;
using Game.Simulation;
using Game.UI.Menu;
using Game.UI.Widgets;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using PF = Game.Prefabs.TrainFlags;
using VF = Game.Vehicles.TrainFlags;

/// <summary>Does what VehicleInitializeSystem does to the flags of a new prefab (its own code is a Burst job).</summary>
public partial class InitializeStandIn : GameSystemBase
{
    public readonly Dictionary<Entity, PF> Flags = new Dictionary<Entity, PF>();
    protected override void OnUpdate()
    {
        foreach (var p in Flags)
        {
            if (!EntityManager.HasComponent<Created>(p.Key)) continue;
            var d = EntityManager.GetComponentData<TrainData>(p.Key);
            d.m_TrainFlags |= p.Value;
            EntityManager.SetComponentData(p.Key, d);
        }
    }
}

public static class PantographTest
{
    const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static EntityManager E;
    static OfflineTrainRig Rig;
    static UpdateSystem Upd;
    static InitializeStandIn Init;
    static PantographSystem Sys;
    static int Failures, Checks;
    static readonly Dictionary<Entity, string> Names = new Dictionary<Entity, string>();

    static void Check(string what, bool ok, string more = "")
    {
        Checks++; if (!ok) Failures++;
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + what + (more == "" ? "" : "  [" + more + "]"));
    }

    static Entity Car(string name, bool pantograph, TrackTypes track, bool mu = true)
    {
        var a = new float2(8.5f, 8.5f); var b = new float2(5f, 5f);
        Entity e = Rig.Prefab(name, false, track, a, b);
        Names[e] = name;
        E.AddComponentData(e, new PrefabData());
        E.AddComponentData(e, new Created());
        if (mu) E.AddComponentData(e, new MultipleUnitTrainData());
        Init.Flags[e] = (pantograph ? PF.Pantograph : 0) | (mu ? PF.MultiUnit : 0);
        return e;
    }
    static Entity Front(string name, bool pantograph, TrackTypes track, bool reversedEnd, params Entity[] cars)
    {
        Entity e = Car(name, pantograph, track);
        E.AddComponentData(e, new TrainEngineData(1, 1));
        var buffer = E.AddBuffer<VehicleCarriageElement>(e);
        foreach (var c in cars) buffer.Add(new VehicleCarriageElement(c, 1, 1, VehicleCarriageDirection.Default));
        if (reversedEnd) buffer.Add(new VehicleCarriageElement(e, 1, 1, VehicleCarriageDirection.Reversed));
        return e;
    }
    /// <summary>One frame of prefab work; afterwards the game's cleanup removes Created.</summary>
    static void Frame()
    {
        Upd.Update(SystemUpdatePhase.PrefabUpdate);
        foreach (Entity e in Names.Keys) if (E.HasComponent<Created>(e)) E.RemoveComponent<Created>(e);
    }
    /// <summary>The game's own TransportTrainTickJob.UpdatePantograph.</summary>
    static void GameDecides(Entity train)
    {
        object job = typeof(OfflineTrainRig).GetMethod("CreateJob", Any).Invoke(Rig, new object[] { typeof(TransportTrainAISystem), "TransportTrainTickJob" });
        job.GetType().GetMethod("UpdatePantograph", Any).Invoke(job, new object[] { E.GetBuffer<LayoutElement>(train) });
    }
    static string Up(Entity train) => string.Concat(Rig.Layout(train).Select(v => (E.GetComponentData<Train>(v).m_Flags & VF.Pantograph) != 0 ? "U" : "-"));
    /// <summary>What the animation gets: written by the game's own TrainMoveSystem job.</summary>
    static string Shown(Entity train) => string.Concat(Rig.Layout(train).Select(v =>
    {
        var frames = E.GetBuffer<TransformFrame>(v, true); int n = 0;
        for (int i = 0; i < frames.Length; i++) if ((frames[i].m_Flags & TransformFlags.Pantograph) != 0) n++;
        return n == frames.Length ? "U" : n == 0 ? "-" : "?";
    }));
    static Entity Make(params Entity[] prefabs) => Rig.CreateTrain(true, Rig.CreateTrack(false, 120f, 120f, 120f), 5f, prefabs);

    public static int Run()
    {
        Type manager = typeof(Game.SceneFlow.GameManager);
        object gm = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(manager);
        manager.GetFields(Any).Single(f => f.FieldType == manager).SetValue(null, gm);
        // Only the text dictionary: the real constructor opens the game's asset database, which needs Windows.
        var loc = (LocalizationManager)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(LocalizationManager));
        var dictionary = new LocalizationDictionary("zh-HANT");
        typeof(LocalizationManager).GetProperty("activeDictionary").SetValue(loc, dictionary);
        manager.GetProperty("localizationManager").SetValue(gm, loc);

        var world = new World("t");
        E = world.EntityManager;
        Rig = new OfflineTrainRig(world);
        Upd = world.GetOrCreateSystemManaged<UpdateSystem>();
        Upd.UpdateAt<VehicleInitializeSystem>(SystemUpdatePhase.PrefabUpdate);
        world.GetExistingSystemManaged<VehicleInitializeSystem>().Enabled = false;
        Mod.RegisterSystem(Upd);
        Init = world.GetOrCreateSystemManaged<InitializeStandIn>();
        Upd.UpdateBefore<InitializeStandIn, VehicleInitializeSystem>(SystemUpdatePhase.PrefabUpdate);
        Sys = world.GetExistingSystemManaged<PantographSystem>();
        Sys.PrefabName = e => Names[e];

        var mod = new Mod();
        var s = new PantographSettings(mod, Sys);
        Sys.RaisesAll = s.RaisesAll;
        int pages = 0;
        Sys.TrainsChanged = () => pages++;
        Check("A new player starts with every train off", s.Enabled && !s.NewTrains && s.Added == "" && s.Removed == ""
            && new[] { "Any train", "E1000PP Real 6car v33-GandC", "EMU3000ED Real 8car-Claude", "EMU900 10car" }.All(name => !s.RaisesAll(new TrainInfo(name))));
        s.Enabled = false; Sys.ApplyAgain();

        var T = TrackTypes.Train;
        Entity ppt = Car("PPT1000", false, T);
        Entity e1000 = Front("E1000PP Game 12car v33-GandC", true, T, true, ppt, ppt, ppt);
        Entity ep1 = Car("Other EP", true, T), em = Car("Other EM", false, T);
        Entity other = Front("OtherEMU", false, T, true, em, ep1, em, ep1);
        Entity single = Front("OnePantographEMU", true, T, false, em, em);
        Entity tramCar = Car("TramCar", true, TrackTypes.Tram);
        Entity tram = Front("TwoPantographTram", true, TrackTypes.Tram, false, tramCar);
        Entity loco = Car("LocoHauled", true, T, mu: false);
        Entity coach = Car("LocoCoach", false, T, mu: false);
        Frame();

        Entity pp = Make(e1000, ppt, ppt, ppt, e1000), emu = Make(other, em, ep1, em, ep1, other), one = Make(single, em, em), tr = Make(tram, tramCar), lh = Make(loco, loco, coach);
        Entity[] all = { pp, emu, one, tr, lh };
        void Decide() { foreach (Entity t in all) GameDecides(t); }
        foreach (Entity t in all) E.AddComponentData(t, new PseudoRandomSeed());
        // The rig drives the train; the flags for the animation come from the game's second movement job.
        void Drive()
        {
            for (uint i = 0; i < 4; i++)
            {
                Rig.DriveStep();
                object job = typeof(OfflineTrainRig).GetMethod("CreateJob", Any).Invoke(Rig, new object[] { typeof(TrainMoveSystem), "UpdateLayoutDataJob" });
                using (var commands = new EntityCommandBuffer(Allocator.TempJob))
                {
                    job.GetType().GetField("m_CommandBuffer", Any).SetValue(job, commands.AsParallelWriter());
                    job.GetType().GetField("m_TransformFrameIndex", Any).SetValue(job, i);
                    job.GetType().GetField("m_DayLightBrightness", Any).SetValue(job, 1f);
                    typeof(OfflineTrainRig).GetMethod("RunOnChunks", Any).Invoke(Rig, new object[] { job, new[] { ComponentType.ReadWrite<LayoutElement>(), ComponentType.ReadWrite<PseudoRandomSeed>() } });
                }
            }
        }

        Decide();
        Check("Off = base game: E1000 one up", Up(pp) == "U----", Up(pp));
        Check("Off = base game: other EMU one up", Up(emu) == "--U---", Up(emu));
        Check("Base game: locomotive hauled, both up", Up(lh) == "UU-", Up(lh));
        Drive();
        Check("Base game: animation input, one up", Shown(pp) == "U----", Shown(pp));

        TrainInfo Train(string name) => Sys.Trains.Single(t => t.Name == name);
        void Apply() { s.Apply(); Frame(); }
        const string PP = "E1000PP Game 12car v33-GandC";
        Check("The list holds only fixed formations with 2+", string.Join(",", Sys.Trains.Select(t => t.Name)) == PP + ",OtherEMU");
        Check("The options page is told once about the trains", pages == 1, pages.ToString());

        s.Enabled = true; Apply();
        Check("On: no train changes until the player chooses one", Up(pp) == "U----" && Up(emu) == "--U---" && !Sys.Trains.Any(s.IsOn), Up(pp) + " " + Up(emu));
        Decide();
        Check("On without a choice: the game's own decision stays the same", Up(pp) == "U----" && Up(emu) == "--U---", Up(pp) + " " + Up(emu));
        s.Choose(Train(PP), true); Apply();
        Check("On: only the chosen train changes", Up(pp) == "U---U" && Up(emu) == "--U---", Up(pp) + " " + Up(emu));
        s.Choose(Train("OtherEMU"), true); Apply();
        Check("On: running trains change at once", Up(pp) == "U---U" && Up(emu) == "--U-U-", Up(pp) + " " + Up(emu));
        Decide();
        Check("On: game's own decision, E1000 all up", Up(pp) == "U---U", Up(pp));
        Check("On: game's own decision, other EMU all up", Up(emu) == "--U-U-", Up(emu));
        Check("On: tram still one up", Up(tr) == "U-", Up(tr));
        Check("On: one-pantograph EMU unchanged", Up(one) == "U--", Up(one));
        Check("On: locomotive hauled unchanged", Up(lh) == "UU-", Up(lh));
        Drive();
        Check("On: animation input, both E1000 up", Shown(pp) == "U---U", Shown(pp));
        Check("On: animation input, other EMU both up", Shown(emu) == "--U-U-", Shown(emu));

        // One train switched off.
        s.Choose(Train("OtherEMU"), false); Apply();
        Check("One train off: back to one at once, the other stays", Up(emu) == "--U---" && Up(pp) == "U---U", Up(emu) + " " + Up(pp));
        Decide(); Drive();
        Check("One train off: game agrees", Up(emu) == "--U---" && Shown(emu) == "--U---" && Shown(pp) == "U---U", Shown(emu) + " " + Shown(pp));
        // The train turns round at a terminus: the game reverses the list of cars.
        var layout = E.GetBuffer<LayoutElement>(emu); var copy = layout.ToNativeArray(Allocator.Temp).ToArray(); layout.Clear(); foreach (var c in copy.Reverse()) layout.Add(c);
        GameDecides(emu);
        Check("Off and turned round: one up at the new front", Up(emu) == "-U----", Up(emu));

        // Main switch: everything off, the choice of trains comes back.
        s.Enabled = false; Apply(); Decide();
        Check("Main switch off: base game for all", Up(pp) == "U----" && Up(emu) == "-U----", Up(pp) + " " + Up(emu));
        Check("Main switch off: every prefab as the game made it", Init.Flags.All(p => E.GetComponentData<TrainData>(p.Key).m_TrainFlags == p.Value));
        Check("Main switch off: the switches keep their positions", s.IsOn(Train(PP)) && !s.IsOn(Train("OtherEMU")));
        s.Enabled = true; Apply(); Decide();
        Check("Main switch on again: same choice as before", Up(pp) == "U---U" && Up(emu) == "-U----", Up(pp) + " " + Up(emu));

        // Save and read the settings with the game's own JSON code.
        s.Choose(Train(PP), false); s.Choose(Train("OtherEMU"), true);
        string json = JSON.Dump(s);
        Console.WriteLine(json);
        var read = new PantographSettings(mod, Sys); object target = read;
        JSON.WriteInto(JSON.Load(json), ref target);
        Check("Settings survive a restart", read.Enabled && !read.NewTrains && !read.IsOn(Train(PP)) && read.IsOn(Train("OtherEMU")));
        Check("Settings file holds only the choices", ((ProxyObject)JSON.Load(json)).Count() == 4 && !json.Contains("AllO") && !json.Contains("Status"));
        target = read = new PantographSettings(mod, Sys);
        JSON.WriteInto(JSON.Load("{ \"Mode\": \"SelectedTrains\", \"Added\": \"OtherEMU\", \"Removed\": \"" + PP + "\" }"), ref target);
        Check("The choices of version 0.1.0 are kept", read.Enabled && !read.NewTrains && !read.IsOn(Train(PP)) && read.IsOn(Train("OtherEMU")));
        read.NewTrains = true;
        Check("A train that was switched off stays off when new trains start on", !read.IsOn(Train(PP)) && read.IsOn(Train("OtherEMU")) && read.IsOn(new TrainInfo("Any train")));

        // Both buttons.
        s.ChooseAll(false); Apply();
        Check("Switch all off", Up(pp) == "U----" && Up(emu) == "-U----" && Sys.Trains.All(t => !s.IsOn(t)), Up(pp) + " " + Up(emu));
        s.Choose(Train("OtherEMU"), true); Apply();
        Check("All off, then one on", Up(pp) == "U----" && Up(emu) == "-U-U--", Up(pp) + " " + Up(emu));
        s.ChooseAll(true); Apply();
        Check("Switch all on", Up(pp) == "U---U" && Up(emu) == "-U-U--" && s.Added == PP + "|OtherEMU" && s.Removed == "", Up(pp) + " " + Up(emu));

        // A parked train has nothing up; changing the choice must not raise it.
        foreach (Entity v in Rig.Layout(pp)) { var t = E.GetComponentData<Train>(v); t.m_Flags &= ~VF.Pantograph; E.SetComponentData(v, t); }
        s.Enabled = false; Apply(); s.Enabled = true; Apply();
        Check("A train without power stays down when the choice changes", Up(pp) == "-----", Up(pp));

        // Prefabs that appear later (asset loaded or edited while the game runs).
        s.Choose(Train("OtherEMU"), false); Apply();
        Entity late = Front("Late EMU", true, T, true, ppt); Frame();
        Entity lateTrain = Make(late, ppt, late); GameDecides(lateTrain);
        Check("A new train follows the base game at first", Up(lateTrain) == "U--", Up(lateTrain));
        Check("The options page is told about the new train", pages == 2 && Sys.Trains.Count == 3, pages.ToString());
        Entity own = Front("EMU900 v2", true, T, true, ppt); Frame();
        Entity ownTrain = Make(own, ppt, own); GameDecides(ownTrain);
        Check("The author's trains get no special treatment", Up(ownTrain) == "U--", Up(ownTrain));
        s.ChangeNewTrains(true); Apply();
        string Position() => string.Join(",", Sys.Trains.Where(s.IsOn).Select(t => t.Name)) + " / +" + s.Added + " -" + s.Removed;
        Check("New trains on: the list does not change", Position() == PP + " / + -EMU900 v2|Late EMU|OtherEMU", Position());
        Entity later = Front("Later EMU", true, T, true, ppt); Frame();
        Entity laterTrain = Make(later, ppt, later); GameDecides(laterTrain);
        Check("New trains on: a new train starts with all up", Up(laterTrain) == "U-U", Up(laterTrain));

        // A short version of OtherEMU that uses the same pantograph car.
        Entity shorter = Front("OtherEMU short", false, T, true, em, ep1, ep1); Frame();
        Check("Trains with a common pantograph car are linked", Train("OtherEMU").Linked.Single() == "OtherEMU short" && Train("OtherEMU short").Linked.Single() == "OtherEMU" && Train(PP).Linked.Count == 0);
        Check("Linked: the player's choice counts more than the start position", !s.IsOn(Train("OtherEMU short")) && !s.IsOn(Train("OtherEMU")));
        s.ChangeNewTrains(false); Apply();
        Check("New trains off again: the list does not change", Position() == PP + ",Later EMU / +" + PP + "|Later EMU -", Position());
        s.Choose(Train("OtherEMU short"), true); Apply(); GameDecides(emu);
        Check("Linked: both switch together", s.IsOn(Train("OtherEMU")) && Up(emu) == "-U-U--", Up(emu));

        int runs = Sys.Runs; Frame(); Frame();
        Check("Nothing runs in ordinary frames", Sys.Runs == runs);

        // Options page, built by the game's own code.
        var ids = s.TextIds(); var texts = Mod.LoadTexts(ids);
        Check("Both languages complete", texts.Count == 2 && texts.Values.All(t => t.Count == ids.Count && ids.Values.All(t.ContainsKey)), string.Join(",", texts.Keys));
        foreach (var t in texts["zh-HANT"]) dictionary.Add(t.Key, t.Value);
        dictionary.Add("Assets.NAME[OtherEMU]", "其他電聯車");
        var page = s.GetPageData(s.id, true).BuildPage();
        page.UpdateVisibility(false); page.UpdateNameAndDescription(false);
        var widgets = page.sections.Single().GetItems(false);
        string Label(IWidget w) => w is ButtonRow row ? "[" + string.Join("] [", row.children.Select(b => Show(b.displayName))) + "]"
            : w is Breadcrumbs ? "----" : (w is ToggleField f ? (f.GetValue() ? "(on)  " : "(off) ") : "") + Show(((INamed)w).displayName);
        string Show(Game.UI.Localization.LocalizedString text) => text.id != null && dictionary.TryGetValue(text.id, out string found) ? found : text.value ?? "MISSING " + text.id;
        foreach (IWidget w in widgets) Console.WriteLine("   | " + Label(w));
        var switches = widgets.OfType<ToggleField>().ToList();
        Check("Page: main switch, new trains, and one switch for each train", switches.Count == 2 + Sys.Trains.Count, switches.Count.ToString());
        Check("Page: both buttons in one row", widgets.OfType<ButtonRow>().Single().children.Length == 2);
        Check("Page: every text exists", widgets.All(w => !Label(w).Contains("MISSING")) && switches.All(w => !Show(w.description).Contains("MISSING")));
        Console.WriteLine("   description: " + Show(switches.Single(w => Show(w.displayName) == "其他電聯車").description));
        Check("Status text", s.Status == "4 款（清單共 6 款）", s.Status);
        s.Enabled = false;
        void Refresh(IEnumerable<IWidget> all) { foreach (IWidget w in all) { w.Update(); Refresh(w.visibleChildren); } }
        Refresh(widgets);
        Check("Page: only the main switch can be used while the mod is off", switches.Count(w => w.isActive) == 1 && widgets.OfType<ButtonRow>().Single().children.All(b => !b.isActive));

        Console.WriteLine(Checks + " checks, " + Failures + " failed");
        return Failures == 0 ? 0 : 1;
    }
}
