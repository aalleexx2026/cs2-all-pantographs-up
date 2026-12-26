// Copyright (c) 2026 aalleexx2026. Part of All Pantographs Up.
// SPDX-License-Identifier: GPL-3.0-only, with the additional permission in COPYING-EXCEPTION.md
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Colossal;
using Colossal.IO.AssetDatabase;
using Colossal.Localization;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.Prefabs;
using Game.SceneFlow;
using Newtonsoft.Json;

namespace AllPantographsUp
{
    public sealed class Mod : IMod
    {
        public static readonly ILog Log = LogManager.GetLogger(nameof(AllPantographsUp)).SetShowsErrorsInUI(false);

        private const string kTextPrefix = "Localization.";
        private const string kTextSuffix = ".json";

        private PantographSettings m_Settings;

        public void OnLoad(UpdateSystem updateSystem)
        {
            try
            {
                PantographSystem system = updateSystem.World.GetOrCreateSystemManaged<PantographSystem>();
                m_Settings = new PantographSettings(this, system);
                m_Settings.RegisterInOptionsUI();
                foreach (KeyValuePair<string, Dictionary<string, string>> language in LoadTexts(m_Settings.TextIds()))
                    GameManager.instance.localizationManager.AddSource(language.Key, new MemorySource(language.Value));
                AssetDatabase.global.LoadSettings(nameof(AllPantographsUp), m_Settings, new PantographSettings(this, null));
                system.RaisesAll = m_Settings.RaisesAll;
                system.TrainsChanged = ShowTrains;
                RegisterSystem(updateSystem);
                Log.Info("Version " + typeof(Mod).Assembly.GetName().Version.ToString(3) + (m_Settings.Enabled ? ". On" : ". Off"));
            }
            catch (Exception e)
            {
                Log.Error(e, "The mod could not start; the game is not affected");
            }
        }

        /// <summary>Right after the game has worked out which cars have pantographs and belong to a multiple unit.</summary>
        internal static void RegisterSystem(UpdateSystem updateSystem)
        {
            updateSystem.UpdateAfter<PantographSystem, VehicleInitializeSystem>(SystemUpdatePhase.PrefabUpdate);
        }

        /// <summary>Texts by language. The name of a file in src/Localization is the game's name of the language.</summary>
        internal static Dictionary<string, Dictionary<string, string>> LoadTexts(Dictionary<string, string> ids)
        {
            var languages = new Dictionary<string, Dictionary<string, string>>();
            Assembly assembly = typeof(Mod).Assembly;
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                if (!resource.StartsWith(kTextPrefix, StringComparison.Ordinal) || !resource.EndsWith(kTextSuffix, StringComparison.Ordinal))
                    continue;
                var texts = new Dictionary<string, string>();
                using (var reader = new StreamReader(assembly.GetManifestResourceStream(resource)))
                {
                    foreach (KeyValuePair<string, string> text in JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd()))
                        texts[ids[text.Key]] = text.Value;
                }
                languages[resource.Substring(kTextPrefix.Length, resource.Length - kTextPrefix.Length - kTextSuffix.Length)] = texts;
            }
            return languages;
        }

        /// <summary>The game builds an options page only once, before it knows any train, so the page is registered again.</summary>
        private void ShowTrains()
        {
            try
            {
                m_Settings?.RegisterInOptionsUI();
            }
            catch (Exception e)
            {
                Log.Error(e, "The list of trains in the options could not be updated");
            }
        }

        public void OnDispose()
        {
            m_Settings?.UnregisterInOptionsUI();
            m_Settings = null;
        }
    }
}
