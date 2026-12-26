// Copyright (c) 2026 aalleexx2026. Part of All Pantographs Up.
// SPDX-License-Identifier: GPL-3.0-only, with the additional permission in COPYING-EXCEPTION.md
using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using PrefabTrainFlags = Game.Prefabs.TrainFlags;
using VehicleTrainFlags = Game.Vehicles.TrainFlags;

namespace AllPantographsUp
{
    /// <summary>
    /// TransportTrainAISystem.UpdatePantograph raises the pantographs of a train from front to rear and stops after the first
    /// car whose prefab has the MultiUnit flag. The game uses that flag for nothing else, so this system clears it on the
    /// chosen cars. Raising, lowering and following the wire stays the game's own work.
    /// </summary>
    public sealed class PantographSystem : GameSystemBase
    {
        private readonly List<TrainInfo> m_Trains = new List<TrainInfo>();
        private readonly HashSet<Entity> m_Raised = new HashSet<Entity>();
        private EntityQuery m_CreatedQuery;
        private EntityQuery m_FrontQuery;
        private EntityQuery m_MultipleUnitQuery;
        private EntityQuery m_VehicleQuery;
        private bool m_Dirty = true;

        internal Func<TrainInfo, bool> RaisesAll = train => false;

        /// <summary>Called when trains were added, removed or renamed.</summary>
        internal Action TrainsChanged = () => { };

        internal Func<Entity, string> PrefabName;

        /// <summary>All multiple units with at least two pantographs, sorted by name.</summary>
        internal IReadOnlyList<TrainInfo> Trains => m_Trains;

        /// <summary>How often the work was done. Stays the same in ordinary frames.</summary>
        internal int Runs { get; private set; }

        internal void ApplyAgain() => m_Dirty = true;

        protected override void OnCreate()
        {
            base.OnCreate();
            PrefabName = World.GetOrCreateSystemManaged<PrefabSystem>().GetPrefabName;
            m_CreatedQuery = GetEntityQuery(
                ComponentType.ReadOnly<Created>(),
                ComponentType.ReadOnly<PrefabData>(),
                ComponentType.ReadOnly<MultipleUnitTrainData>());
            m_FrontQuery = GetEntityQuery(
                ComponentType.ReadOnly<PrefabData>(),
                ComponentType.ReadOnly<TrainData>(),
                ComponentType.ReadOnly<TrainEngineData>(),
                ComponentType.ReadOnly<MultipleUnitTrainData>(),
                ComponentType.ReadOnly<VehicleCarriageElement>());
            m_MultipleUnitQuery = GetEntityQuery(
                ComponentType.ReadOnly<PrefabData>(),
                ComponentType.ReadWrite<TrainData>(),
                ComponentType.ReadOnly<MultipleUnitTrainData>());
            m_VehicleQuery = GetEntityQuery(
                ComponentType.ReadWrite<Train>(),
                ComponentType.ReadOnly<LayoutElement>(),
                ComponentType.Exclude<ParkedTrain>(),
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>());
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            m_Dirty = true;
        }

        protected override void OnUpdate()
        {
            if (!m_Dirty && m_CreatedQuery.IsEmptyIgnoreFilter)
                return;
            m_Dirty = false;
            try
            {
                bool newList = FindTrains();
                int changed = ApplyToPrefabs();
                int refreshed = changed == 0 ? 0 : RefreshTrains();
                Runs++;
                if (changed != 0)
                    Mod.Log.Info($"{m_Trains.Count} multiple units with two or more pantographs, {m_Raised.Count} of their cars set to all up, {changed} cars changed, {refreshed} running trains refreshed");
                if (newList)
                    TrainsChanged();
            }
            catch (Exception e)
            {
                // The game would report the same error again in every frame.
                Enabled = false;
                Mod.Log.Error(e, "Switched off until the game is restarted");
            }
        }

        /// <summary>Lists the trains and the pantograph cars to change. Returns whether the list differs from the last one.</summary>
        private bool FindTrains()
        {
            var cars = new Dictionary<TrainInfo, HashSet<Entity>>();
            using (NativeArray<Entity> fronts = m_FrontQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity front in fronts)
                {
                    if (EntityManager.GetComponentData<TrainData>(front).m_TrackType == TrackTypes.Tram)
                        continue;
                    var withPantograph = new HashSet<Entity>();
                    int pantographs = 0;
                    if (HasPantograph(front))
                    {
                        pantographs = 1;
                        withPantograph.Add(front);
                    }
                    DynamicBuffer<VehicleCarriageElement> carriages = EntityManager.GetBuffer<VehicleCarriageElement>(front, true);
                    for (int i = 0; i < carriages.Length; i++)
                    {
                        if (!HasPantograph(carriages[i].m_Prefab))
                            continue;
                        pantographs += carriages[i].m_Count.y;
                        withPantograph.Add(carriages[i].m_Prefab);
                    }
                    if (pantographs * EntityManager.GetComponentData<TrainEngineData>(front).m_Count.y >= 2)
                        cars.Add(new TrainInfo(PrefabName(front)), withPantograph);
                }
            }
            List<TrainInfo> trains = cars.Keys.OrderBy(train => train.Name, StringComparer.OrdinalIgnoreCase).ToList();
            Link(trains, cars);

            bool changed = !trains.Select(Describe).SequenceEqual(m_Trains.Select(Describe));
            m_Trains.Clear();
            m_Trains.AddRange(trains);
            m_Raised.Clear();
            foreach (TrainInfo train in m_Trains.Where(RaisesAll))
                m_Raised.UnionWith(cars[train]);
            return changed;
        }

        /// <summary>Trains that share a pantograph car, directly or through a third train, are linked to each other.</summary>
        private static void Link(List<TrainInfo> trains, Dictionary<TrainInfo, HashSet<Entity>> cars)
        {
            var groups = new List<(List<TrainInfo> trains, HashSet<Entity> cars)>();
            foreach (TrainInfo train in trains)
            {
                var group = (trains: new List<TrainInfo> { train }, cars: new HashSet<Entity>(cars[train]));
                foreach (var other in groups.Where(other => other.cars.Overlaps(group.cars)).ToList())
                {
                    group.trains.AddRange(other.trains);
                    group.cars.UnionWith(other.cars);
                    groups.Remove(other);
                }
                groups.Add(group);
            }
            foreach (var group in groups)
            {
                foreach (TrainInfo train in group.trains)
                    train.Linked = group.trains.Where(other => other != train).Select(other => other.Name).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
            }
        }

        private static string Describe(TrainInfo train) => train.Name + "|" + string.Join("|", train.Linked);

        private bool HasPantograph(Entity prefab)
        {
            return EntityManager.HasComponent<TrainData>(prefab)
                && (EntityManager.GetComponentData<TrainData>(prefab).m_TrainFlags & PrefabTrainFlags.Pantograph) != 0;
        }

        /// <summary>Returns how many prefabs changed. All others get the game's own value back.</summary>
        private int ApplyToPrefabs()
        {
            int changed = 0;
            using (NativeArray<Entity> prefabs = m_MultipleUnitQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity prefab in prefabs)
                {
                    TrainData data = EntityManager.GetComponentData<TrainData>(prefab);
                    PrefabTrainFlags flags = m_Raised.Contains(prefab)
                        ? data.m_TrainFlags & ~PrefabTrainFlags.MultiUnit
                        : data.m_TrainFlags | PrefabTrainFlags.MultiUnit;
                    if (flags == data.m_TrainFlags)
                        continue;
                    data.m_TrainFlags = flags;
                    EntityManager.SetComponentData(prefab, data);
                    changed++;
                }
            }
            return changed;
        }

        /// <summary>
        /// The game decides again only when a train gets its next path. This makes a changed choice visible at once,
        /// by the game's own rule, and leaves trains alone that have no pantograph up.
        /// </summary>
        private int RefreshTrains()
        {
            int refreshed = 0;
            using (NativeArray<Entity> trains = m_VehicleQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity train in trains)
                {
                    using (NativeArray<LayoutElement> cars = EntityManager.GetBuffer<LayoutElement>(train, true).ToNativeArray(Allocator.Temp))
                    {
                        if (IsPowered(cars) && Refresh(cars))
                            refreshed++;
                    }
                }
            }
            return refreshed;
        }

        private bool IsPowered(NativeArray<LayoutElement> cars)
        {
            foreach (LayoutElement car in cars)
            {
                if (EntityManager.HasComponent<Train>(car.m_Vehicle)
                    && (EntityManager.GetComponentData<Train>(car.m_Vehicle).m_Flags & VehicleTrainFlags.Pantograph) != 0)
                    return true;
            }
            return false;
        }

        private bool Refresh(NativeArray<LayoutElement> cars)
        {
            bool stop = false, changed = false;
            foreach (LayoutElement car in cars)
            {
                if (!EntityManager.HasComponent<Train>(car.m_Vehicle) || !EntityManager.HasComponent<PrefabRef>(car.m_Vehicle))
                    continue;
                Entity prefab = EntityManager.GetComponentData<PrefabRef>(car.m_Vehicle).m_Prefab;
                PrefabTrainFlags type = EntityManager.HasComponent<TrainData>(prefab) ? EntityManager.GetComponentData<TrainData>(prefab).m_TrainFlags : 0;
                bool up = !stop && (type & PrefabTrainFlags.Pantograph) != 0;
                if (up)
                    stop = (type & PrefabTrainFlags.MultiUnit) != 0;
                Train vehicle = EntityManager.GetComponentData<Train>(car.m_Vehicle);
                VehicleTrainFlags flags = up ? vehicle.m_Flags | VehicleTrainFlags.Pantograph : vehicle.m_Flags & ~VehicleTrainFlags.Pantograph;
                if (flags == vehicle.m_Flags)
                    continue;
                vehicle.m_Flags = flags;
                EntityManager.SetComponentData(car.m_Vehicle, vehicle);
                changed = true;
            }
            return changed;
        }
    }
}
