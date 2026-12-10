// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Build.Prediction.Predictors;
using Xunit;

namespace Microsoft.Build.Prediction.Tests
{
    /// <summary>
    /// Predictors run on any evaluator's projects through the abstraction, not just MSBuild's.
    /// </summary>
    public class PredictionProjectAbstractionTests
    {
        private static readonly string RootDir = Path.Combine(Path.GetTempPath(), "PredictionProjectAbstractionTests");

        [Fact]
        public void ProjectPredictorsRunOnAnyEvaluatorsProjects()
        {
            var project = new InMemoryProject(Path.Combine(RootDir, "app", "app.csproj"))
                .WithProperty(OutDirOrOutputPathPredictor.OutDirMacro, @"bin\")
                .WithItem(CompileItemsPredictor.CompileItemName, "Program.cs", ("CopyToOutputDirectory", "PreserveNewest"));

            var executor = new ProjectPredictionExecutor(
                new IProjectPredictor[] { new CompileItemsPredictor(), new OutDirOrOutputPathPredictor() },
                new ProjectPredictionOptions { MaxDegreeOfParallelism = 1 });

            executor.PredictInputsAndOutputs(project)
                .AssertPredictions(
                    project.Directory,
                    new[] { new PredictedItem("Program.cs", nameof(CompileItemsPredictor)) },
                    null,
                    new[] { new PredictedItem(@"bin\Program.cs", nameof(CompileItemsPredictor)) },
                    new[] { new PredictedItem(@"bin\", nameof(OutDirOrOutputPathPredictor)) });
        }

        [Fact]
        public void GraphPredictorsRunOnAnyEvaluatorsGraphs()
        {
            var library = new InMemoryProject(Path.Combine(RootDir, "lib", "lib.csproj"), imports: Path.Combine(RootDir, "Directory.Build.props"));
            var app = new InMemoryProject(Path.Combine(RootDir, "app", "app.csproj"));
            var libraryNode = new InMemoryNode(library);
            var appNode = new InMemoryNode(app, libraryNode);

            var executor = new ProjectGraphPredictionExecutor(
                new IProjectGraphPredictor[] { new ProjectFileAndImportsGraphPredictor() },
                Array.Empty<IProjectPredictor>());

            ProjectGraphPredictions predictions = executor.PredictInputsAndOutputs(new IPredictionGraphNode[] { appNode, libraryNode });
            predictions.PredictionsPerNode[appNode]
                .AssertPredictions(
                    RootDir,
                    new[]
                    {
                        new PredictedItem(@"lib\lib.csproj", nameof(ProjectFileAndImportsGraphPredictor)),
                        new PredictedItem("Directory.Build.props", nameof(ProjectFileAndImportsGraphPredictor)),
                    },
                    null,
                    null,
                    null);
            predictions.PredictionsPerNode[libraryNode].AssertNoPredictions();
        }

        private sealed class InMemoryNode : IPredictionGraphNode
        {
            public InMemoryNode(IPredictionProject project, params IPredictionGraphNode[] projectReferences)
            {
                Project = project;
                ProjectReferences = projectReferences;
            }

            public IPredictionProject Project { get; }

            public IReadOnlyCollection<IPredictionGraphNode> ProjectReferences { get; }
        }

        private sealed class InMemoryProject : IPredictionProject
        {
            private readonly Dictionary<string, string> _properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, List<IPredictionItem>> _items = new Dictionary<string, List<IPredictionItem>>(StringComparer.OrdinalIgnoreCase);

            public InMemoryProject(string fullPath, params string[] imports)
            {
                FullPath = fullPath;
                Directory = Path.GetDirectoryName(fullPath);
                ImportPaths = imports;
            }

            public string FullPath { get; }

            public string Directory { get; }

            public int ItemCount => _items.Values.Sum(items => items.Count);

            public IReadOnlyDictionary<string, IPredictionTarget> Targets { get; } = new Dictionary<string, IPredictionTarget>();

            public IReadOnlyList<string> DefaultTargets { get; } = Array.Empty<string>();

            public IReadOnlyList<string> InitialTargets { get; } = Array.Empty<string>();

            public IReadOnlyList<string> ImportPaths { get; }

            public InMemoryProject WithProperty(string name, string value)
            {
                _properties[name] = value;
                return this;
            }

            public InMemoryProject WithItem(string itemType, string include, params (string Name, string Value)[] metadata)
            {
                if (!_items.TryGetValue(itemType, out List<IPredictionItem> items))
                {
                    _items.Add(itemType, items = new List<IPredictionItem>());
                }

                items.Add(new InMemoryItem(this, itemType, include, metadata.ToDictionary(m => m.Name, m => m.Value, StringComparer.OrdinalIgnoreCase)));
                return this;
            }

            public string GetPropertyValue(string name) => _properties.TryGetValue(name, out string value) ? value : string.Empty;

            public IReadOnlyCollection<IPredictionItem> GetItems(string itemType) => _items.TryGetValue(itemType, out List<IPredictionItem> items) ? items : new List<IPredictionItem>();

            public string ExpandString(string unexpandedValue) => throw new PredictionEvaluationException("Not an evaluator");

            public bool EvaluateCondition(string condition) => throw new PredictionEvaluationException("Not an evaluator");
        }

        private sealed class InMemoryItem : IPredictionItem
        {
            private readonly Dictionary<string, string> _metadata;

            public InMemoryItem(IPredictionProject project, string itemType, string include, Dictionary<string, string> metadata)
            {
                Project = project;
                ItemType = itemType;
                EvaluatedInclude = include;
                _metadata = metadata;
            }

            public IPredictionProject Project { get; }

            public string ItemType { get; }

            public string EvaluatedInclude { get; }

            public string GetMetadataValue(string name) => _metadata.TryGetValue(name, out string value) ? value : string.Empty;
        }
    }
}