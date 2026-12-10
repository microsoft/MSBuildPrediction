// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Build.Execution;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// A <see cref="ProjectTargetInstance"/> as an <see cref="IPredictionTarget"/>.
    /// </summary>
    internal sealed class ProjectTargetInstancePredictionTarget : IPredictionTarget
    {
        private readonly ProjectTargetInstance _target;

        public ProjectTargetInstancePredictionTarget(ProjectTargetInstance target)
        {
            _target = target;
            Tasks = target.Tasks.Select(task => (IPredictionTask)new Task(task)).ToArray();
        }

        public string Name => _target.Name;

        public string FullPath => _target.FullPath;

        public string Condition => _target.Condition;

        public string DependsOnTargets => _target.DependsOnTargets;

        public string BeforeTargets => _target.BeforeTargets;

        public string AfterTargets => _target.AfterTargets;

        public IReadOnlyList<IPredictionTask> Tasks { get; }

        private sealed class Task : IPredictionTask
        {
            private readonly ProjectTaskInstance _task;

            public Task(ProjectTaskInstance task)
            {
                _task = task;
                Parameters = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(task.Parameters, StringComparer.OrdinalIgnoreCase));
            }

            public string Name => _task.Name;

            public string FullPath => _task.Location.File;

            public string Condition => _task.Condition;

            public IReadOnlyDictionary<string, string> Parameters { get; }
        }
    }
}