// Copyright (c) 2026 aalleexx2026. Part of All Pantographs Up.
// SPDX-License-Identifier: GPL-3.0-only, with the additional permission in COPYING-EXCEPTION.md
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Colossal.IO.AssetDatabase;
using Colossal.Json;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using Game.UI.Localization;
using Game.UI.Menu;

namespace AllPantographsUp
{
    /// <summary>
    /// The mod's page in the game's options: a main switch and one switch for each train. Kept in the game's settings folder,
    /// never in a save.
    /// </summary>
    [FileLocation("ModsSettings/" + nameof(AllPantographsUp) + "/" + nameof(AllPantographsUp))]
    [SettingsUIGroupOrder(kMod, kTrains)]
    [SettingsUIShowGroupName(kTrains)]
    public sealed class PantographSettings : ModSetting
    {
        private const string kMod = "Mod";
        private const string kTrains = "Trains";
        private const string kStatusId = nameof(AllPantographsUp) + ".Status";
        private const string kNoTrainsId = nameof(AllPantographsUp) + ".NoTrains";
        private const string kTrainDescriptionId = nameof(AllPantographsUp) + ".TrainDescription";
        private const string kLinkedId = nameof(AllPantographsUp) + ".Linked";
        // Not allowed in the name of a prefab's file, so no name contains it.
        private const char kSeparator = '|';

        /// <summary>The author's trains are switched on at first. Only the start of the name counts, so that a new version of a train with a new name works at once.</summary>
        private static readonly string[] kAuthorsTrains = { "E1000", "EMU3000", "EMU900" };

        private readonly PantographSystem m_System;
        private readonly SortedSet<string> m_On = new SortedSet<string>(StringComparer.Ordinal);
        private readonly SortedSet<string> m_Off = new SortedSet<string>(StringComparer.Ordinal);

        public PantographSettings(IMod mod, PantographSystem system) : base(mod)
        {
            m_System = system;
            SetDefaults();
        }

        /// <summary>Off: every train follows the base game, and the choices below are kept for later.</summary>
        [SettingsUISection(kMod)]
        public bool Enabled { get; set; }

        /// <summary>Shown as text.</summary>
        [SettingsUISection(kMod)]
        public string Status => Trains.Count == 0
            ? Text(kNoTrainsId, "-")
            : string.Format(CultureInfo.InvariantCulture, Text(kStatusId, "{0} / {1}"), Trains.Count(RaisesAll), Trains.Count);

        /// <summary>The position of a switch that the player has not touched, except for the author's trains.</summary>
        [SettingsUISection(kMod)]
        [SettingsUISetter(typeof(PantographSettings), nameof(ChangeNewTrains))]
        [SettingsUIDisableByCondition(typeof(PantographSettings), nameof(IsOff))]
        public bool NewTrains { get; set; }

        [SettingsUISection(kTrains)]
        [SettingsUIButton]
        [SettingsUIButtonGroup(nameof(AllPantographsUp))]
        [SettingsUIDisableByCondition(typeof(PantographSettings), nameof(HasNoChoice))]
        public bool AllOn
        {
            set
            {
                ChooseAll(true);
                ApplyAndSave();
            }
        }

        [SettingsUISection(kTrains)]
        [SettingsUIButton]
        [SettingsUIButtonGroup(nameof(AllPantographsUp))]
        [SettingsUIDisableByCondition(typeof(PantographSettings), nameof(HasNoChoice))]
        public bool AllOff
        {
            set
            {
                ChooseAll(false);
                ApplyAndSave();
            }
        }

        /// <summary>Names of the trains that the player switched on. Version 0.1.0 used the same two names, so its choices are kept.</summary>
        [SettingsUIHidden]
        public string Added
        {
            get => string.Join(kSeparator.ToString(), m_On);
            set => Read(m_On, value);
        }

        /// <summary>Names of the trains that the player switched off.</summary>
        [SettingsUIHidden]
        public string Removed
        {
            get => string.Join(kSeparator.ToString(), m_Off);
            set => Read(m_Off, value);
        }

        private IReadOnlyList<TrainInfo> Trains => m_System?.Trains ?? Array.Empty<TrainInfo>();

        public override void SetDefaults()
        {
            Enabled = true;
            NewTrains = false;
            Added = string.Empty;
            Removed = string.Empty;
        }

        public override void Apply()
        {
            base.Apply();
            m_System?.ApplyAgain();
        }

        internal bool RaisesAll(TrainInfo train) => Enabled && IsOn(train);

        /// <summary>The position of the train's switch, also while the mod is off.</summary>
        internal bool IsOn(TrainInfo train)
        {
            return Together(train).Any(m_On.Contains) || (StartsOn(train) && !Together(train).Any(m_Off.Contains));
        }

        private bool StartsOn(TrainInfo train)
        {
            return NewTrains || Together(train).Any(name => kAuthorsTrains.Any(start => name.StartsWith(start, StringComparison.OrdinalIgnoreCase)));
        }

        internal void Choose(TrainInfo train, bool on)
        {
            m_On.ExceptWith(Together(train));
            m_Off.ExceptWith(Together(train));
            if (on != StartsOn(train))
                (on ? m_On : m_Off).UnionWith(Together(train));
        }

        internal void ChooseAll(bool on)
        {
            foreach (TrainInfo train in Trains)
                Choose(train, on);
        }

        /// <summary>Called by the game before NewTrains changes. The trains that are already in the list keep their position.</summary>
        internal void ChangeNewTrains(bool value)
        {
            List<TrainInfo> on = Trains.Where(IsOn).ToList();
            NewTrains = value;
            foreach (TrainInfo train in Trains)
                Choose(train, on.Contains(train));
        }

        private static IEnumerable<string> Together(TrainInfo train) => train.Linked.Prepend(train.Name);

        private static void Read(SortedSet<string> names, string list)
        {
            names.Clear();
            names.UnionWith((list ?? string.Empty).Split(new[] { kSeparator }, StringSplitOptions.RemoveEmptyEntries));
        }

        public bool IsOff() => !Enabled;

        public bool HasNoChoice() => !Enabled || Trains.Count == 0;

        /// <summary>The page with one more switch for each train. The game asks again whenever the page is registered.</summary>
        public override AutomaticSettings.SettingPageData GetPageData(string id, bool addPrefix)
        {
            AutomaticSettings.SettingPageData page = base.GetPageData(id, addPrefix);
            foreach (TrainInfo train in Trains.OrderBy(train => DisplayName(train.Name), StringComparer.CurrentCultureIgnoreCase))
                page[SettingsUISectionAttribute.kGeneral].AddItem(TrainSwitch(train, page.prefix));
            return page;
        }

        private AutomaticSettings.SettingItemData TrainSwitch(TrainInfo train, string prefix)
        {
            var property = new AutomaticSettings.ManualProperty(typeof(PantographSettings), typeof(bool), "Train." + train.Name)
            {
                canRead = true,
                canWrite = true,
                getter = settings => IsOn(train),
                setter = (settings, value) => Choose(train, (bool)value),
            };
            return new AutomaticSettings.SettingItemData(AutomaticSettings.WidgetType.BoolToggle, this, property, prefix)
            {
                simpleGroup = kTrains,
                advancedGroup = kTrains,
                displayName = LocalizedString.IdWithFallback(NameId(train.Name), train.Name),
                descriptionAction = () => LocalizedString.Value(Description(train)),
                disableAction = IsOff,
            };
        }

        private static string Description(TrainInfo train)
        {
            string text = Text(kTrainDescriptionId, "{0}").Replace("{0}", train.Name);
            return train.Linked.Count == 0
                ? text
                : text + Text(kLinkedId, " + {0}").Replace("{0}", string.Join(", ", train.Linked.Select(DisplayName)));
        }

        private static string NameId(string train) => "Assets.NAME[" + train + "]";

        private static string DisplayName(string train) => Text(NameId(train), train);

        /// <summary>The game's IDs of the texts in src/Localization.</summary>
        internal Dictionary<string, string> TextIds()
        {
            return new Dictionary<string, string>
            {
                { "Title", GetSettingsLocaleID() },
                { "Enabled", GetOptionLabelLocaleID(nameof(Enabled)) },
                { "EnabledDescription", GetOptionDescLocaleID(nameof(Enabled)) },
                { "Status", GetOptionLabelLocaleID(nameof(Status)) },
                { "StatusDescription", GetOptionDescLocaleID(nameof(Status)) },
                { "StatusValue", kStatusId },
                { "NoTrains", kNoTrainsId },
                { "NewTrains", GetOptionLabelLocaleID(nameof(NewTrains)) },
                { "NewTrainsDescription", GetOptionDescLocaleID(nameof(NewTrains)) },
                { "Trains", GetOptionGroupLocaleID(kTrains) },
                { "AllOn", GetOptionLabelLocaleID(nameof(AllOn)) },
                { "AllOnDescription", GetOptionDescLocaleID(nameof(AllOn)) },
                { "AllOff", GetOptionLabelLocaleID(nameof(AllOff)) },
                { "AllOffDescription", GetOptionDescLocaleID(nameof(AllOff)) },
                { "TrainDescription", kTrainDescriptionId },
                { "Linked", kLinkedId },
            };
        }

        private static string Text(string id, string fallback)
        {
            return GameManager.instance.localizationManager.activeDictionary.TryGetValue(id, out string text) ? text : fallback;
        }
    }
}
