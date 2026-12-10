// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Build.Construction;
using Microsoft.Build.Evaluation;
using Microsoft.Build.Graph;
using Microsoft.Build.Prediction.Predictors;
using Xunit;

namespace Microsoft.Build.Prediction.Tests.Predictors
{
    public class ProjectFileAndImportsGraphPredictorTests
    {
        private readonly string _rootDir;

        public ProjectFileAndImportsGraphPredictorTests()
        {
            // Isolate each test into its own folder
            _rootDir = Path.Combine(Directory.GetCurrentDirectory(), nameof(ProjectFileAndImportsGraphPredictorTests), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_rootDir);
        }

        [Fact]
        public void FindItems()
        {
            string projectFile = Path.Combine(_rootDir, @"src\project.csproj");
            ProjectRootElement projectRootElement = ProjectRootElement.Create(projectFile);

            ProjectRootElement dep1 = CreateDependencyProject("dep1");
            ProjectRootElement dep2 = CreateDependencyProject("dep2");
            ProjectRootElement dep3 = CreateDependencyProject("dep3");
            ProjectRootElement dep4 = CreateDependencyProject("dep4");

            // The main project depends on 1 and 2; 2 depends on 3; 3 depends on 1 and 4.
            // This tests both transitivity and deduping.
            projectRootElement.AddItem("ProjectReference", @"..\dep1\dep1.proj");
            projectRootElement.AddItem("ProjectReference", @"..\dep2\dep2.proj");
            dep2.AddItem("ProjectReference", @"..\dep3\dep3.proj");
            dep3.AddItem("ProjectReference", @"..\dep1\dep1.proj");
            dep3.AddItem("ProjectReference", @"..\dep4\dep4.proj");

            projectRootElement.Save();
            dep1.Save();
            dep2.Save();
            dep3.Save();
            dep4.Save();

            var expectedInputFiles = new[]
            {
                new PredictedItem(@"dep1\dep1.proj", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep1\dep1.targets", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep2\dep2.proj", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep2\dep2.targets", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep3\dep3.proj", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep3\dep3.targets", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep4\dep4.proj", nameof(ProjectFileAndImportsGraphPredictor)),
                new PredictedItem(@"dep4\dep4.targets", nameof(ProjectFileAndImportsGraphPredictor)),
            };

            new ProjectFileAndImportsGraphPredictor()
                .GetProjectPredictions(projectFile)
                .AssertPredictions(
                    _rootDir,
                    expectedInputFiles,
                    null,
                    null,
                    null);
        }

        [Fact]
        public void ProjectWithoutReferencesProducesNoPredictions()
        {
            string projectFile = Path.Combine(_rootDir, "project.proj");
            ProjectRootElement.Create(projectFile).Save();

            new ProjectFileAndImportsGraphPredictor()
                .GetProjectPredictions(projectFile)
                .AssertNoPredictions();
        }

        [Fact]
        public void SharedImportsAreReportedOnlyOnce()
        {
            string projectFile = Path.Combine(_rootDir, "project.proj");
            ProjectRootElement projectRootElement = ProjectRootElement.Create(projectFile);
            ProjectRootElement dep1 = CreateDependencyProject("dep1");
            ProjectRootElement dep2 = CreateDependencyProject("dep2");
            string sharedImport = Path.Combine(_rootDir, "shared.targets");
            ProjectRootElement.Create(sharedImport).Save();

            dep1.AddImport(sharedImport);
            dep2.AddImport(sharedImport);
            projectRootElement.AddItem("ProjectReference", dep1.FullPath);
            projectRootElement.AddItem("ProjectReference", dep2.FullPath);
            projectRootElement.Save();
            dep1.Save();
            dep2.Save();

            using var projectCollection = new ProjectCollection();
            var graph = new ProjectGraph(projectFile, null, projectCollection);
            ProjectGraphNode entryPointNode = Assert.Single(graph.EntryPointNodes);
            IPredictionGraphNode entryPoint = graph.ToPredictionGraph().Single(node => node.GetProjectGraphNode() == entryPointNode);
            var collector = new RecordingPredictionCollector(entryPoint.Project);
            var predictionContext = new ProjectPredictionContext(
                collector,
                entryPoint.Project,
                nameof(ProjectFileAndImportsGraphPredictor));

            new ProjectFileAndImportsGraphPredictor().PredictInputsAndOutputs(entryPoint, predictionContext);

            var expectedInputs = new HashSet<string>(StringComparer.Ordinal)
            {
                dep1.FullPath,
                Path.Combine(_rootDir, "dep1", "dep1.targets"),
                dep2.FullPath,
                Path.Combine(_rootDir, "dep2", "dep2.targets"),
                sharedImport,
            };
            Assert.Equal(expectedInputs.Count, collector.InputFiles.Count);
            Assert.True(expectedInputs.SetEquals(collector.InputFiles));
        }

        private ProjectRootElement CreateDependencyProject(string projectName)
        {
            string projectDir = Path.Combine(_rootDir, projectName);
            Directory.CreateDirectory(projectDir);

            string projectFileName = projectName + ".proj";
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(projectDir, projectFileName));

            string importFileName = projectName + ".targets";
            ProjectRootElement importRootElement = ProjectRootElement.Create(Path.Combine(projectDir, importFileName));
            importRootElement.Save();

            projectRootElement.AddImport(importFileName);

            // The caller may modify the returned project, so don't save it yet.
            return projectRootElement;
        }

        private sealed class RecordingPredictionCollector : IProjectPredictionCollector
        {
            private readonly IPredictionProject _projectInstance;

            public RecordingPredictionCollector(IPredictionProject projectInstance)
            {
                _projectInstance = projectInstance;
            }

            internal List<string> InputFiles { get; } = new List<string>();

            public void AddInputFile(string path, IPredictionProject projectInstance, string predictorName)
            {
                Assert.Same(_projectInstance, projectInstance);
                Assert.Equal(nameof(ProjectFileAndImportsGraphPredictor), predictorName);
                InputFiles.Add(path);
            }

            public void AddInputDirectory(string path, IPredictionProject projectInstance, string predictorName)
            {
                throw new InvalidOperationException("Unexpected input directory prediction.");
            }

            public void AddOutputFile(string path, IPredictionProject projectInstance, string predictorName)
            {
                throw new InvalidOperationException("Unexpected output file prediction.");
            }

            public void AddOutputDirectory(string path, IPredictionProject projectInstance, string predictorName)
            {
                throw new InvalidOperationException("Unexpected output directory prediction.");
            }
        }
    }
}