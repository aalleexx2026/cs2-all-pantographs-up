// Copyright (c) 2026 aalleexx2026. Part of All Pantographs Up.
// SPDX-License-Identifier: GPL-3.0-only, with the additional permission in COPYING-EXCEPTION.md
using System;
using System.Collections.Generic;

namespace AllPantographsUp
{
    /// <summary>A fixed formation with two or more pantographs.</summary>
    internal sealed class TrainInfo
    {
        public TrainInfo(string name)
        {
            Name = name;
        }

        /// <summary>Name of the prefab of the front car.</summary>
        public string Name { get; }

        /// <summary>
        /// Other trains that use one of the same pantograph cars. The game keeps the rule per car, so they can only change together.
        /// </summary>
        public IReadOnlyList<string> Linked { get; internal set; } = Array.Empty<string>();
    }
}
