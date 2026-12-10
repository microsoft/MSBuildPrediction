// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Linq;
using Microsoft.Build.Construction;
using Microsoft.Build.Evaluation;
using Microsoft.Build.Execution;
using Microsoft.Build.Graph;
using Microsoft.Build.Prediction.Predictors;
using Microsoft.Build.Prediction.Predictors.CopyTask;
using Xunit;

namespace Microsoft.Build.Prediction.Tests
{
    /// <summary>
    /// Predictors must access the file system only through the file system they're given. These tests put inputs only in a
    /// <see cref="VirtualFileSystem"/> under a directory which doesn't exist on disk, so they're only predicted when that's the case.
    /// </summary>
    public class PredictorFileSystemTests
    {
        private readonly string _rootDir;

        public PredictorFileSystemTests()
        {
            // Deliberately not created on disk.
            _rootDir = Path.Combine(Directory.GetCurrentDirectory(), nameof(PredictorFileSystemTests), Guid.NewGuid().ToString());
        }

        [Fact]
        public void ProjectPredictionExecutorUsesFileSystemFromOptions()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.vcxproj"));
            projectRootElement.AddItem(ClIncludeItemsPredictor.ClIncludeItemName, "header.h");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem().AddFile(Path.Combine(_rootDir, @"src\header.h"));
            var executor = new ProjectPredictionExecutor(
                new IProjectPredictor[] { new ClIncludeItemsPredictor() },
                new ProjectPredictionOptions { FileSystem = fileSystem.ToPredictionFileSystem() });

            executor.PredictInputsAndOutputs(projectInstance)
                .AssertPredictions(
                    _rootDir,
                    new[] { new PredictedItem(@"src\header.h", nameof(ClIncludeItemsPredictor)) },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void ProjectGraphPredictionExecutorUsesFileSystemFromOptions()
        {
            // The graph itself is evaluated from disk; only the predictors use the virtual file system.
            Directory.CreateDirectory(_rootDir);
            ProjectRootElement applicationProject = ProjectRootElement.Create(Path.Combine(_rootDir, @"app\app.sfproj"));
            applicationProject.AddProperty(DotnetSdkPredictor.UsingMicrosoftNETSdkPropertyName, "true");
            applicationProject.AddProperty(ServiceFabricPackageRootFilesGraphPredictor.ServicePackageRootFolderPropertyName, "PackageRoot");
            applicationProject.AddItem("ProjectReference", @"..\service\service.csproj");
            ProjectRootElement serviceProject = ProjectRootElement.Create(Path.Combine(_rootDir, @"service\service.csproj"));
            applicationProject.Save();
            serviceProject.Save();

            var fileSystem = new VirtualFileSystem()
                .AddFile(Path.Combine(_rootDir, "global.json"), "{}")
                .AddFile(Path.Combine(_rootDir, @"service\PackageRoot\Config\Settings.xml"));
            var executor = new ProjectGraphPredictionExecutor(
                new IProjectGraphPredictor[] { new ServiceFabricPackageRootFilesGraphPredictor() },
                new IProjectPredictor[] { new DotnetSdkPredictor() },
                new ProjectPredictionOptions { FileSystem = fileSystem.ToPredictionFileSystem() });

            var projectGraph = new ProjectGraph(applicationProject.FullPath, new ProjectCollection());
            ProjectGraphNode applicationNode = projectGraph.EntryPointNodes.Single();
            executor.PredictInputsAndOutputs(projectGraph).PredictionsPerNode.Single(pair => pair.Key.GetProjectGraphNode() == applicationNode).Value
                .AssertPredictions(
                    _rootDir,
                    new[]
                    {
                        new PredictedItem("global.json", nameof(DotnetSdkPredictor)),
                        new PredictedItem(@"service\PackageRoot\Config\Settings.xml", nameof(ServiceFabricPackageRootFilesGraphPredictor)),
                    },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void DotnetSdkPredictorDoesNotShareCachedProbesAcrossFileSystems()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddProperty(DotnetSdkPredictor.UsingMicrosoftNETSdkPropertyName, "true");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var predictor = new DotnetSdkPredictor();
            var fileSystemWithGlobalJsonAtRoot = new VirtualFileSystem().AddFile(Path.Combine(_rootDir, "global.json"), "{}");
            var fileSystemWithGlobalJsonInSrc = new VirtualFileSystem().AddFile(Path.Combine(_rootDir, @"src\global.json"), "{}");

            predictor.GetProjectPredictions(projectInstance, fileSystemWithGlobalJsonAtRoot)
                .AssertPredictions(_rootDir, new[] { new PredictedItem("global.json", nameof(DotnetSdkPredictor)) }, null, null, null);
            predictor.GetProjectPredictions(projectInstance, fileSystemWithGlobalJsonInSrc)
                .AssertPredictions(_rootDir, new[] { new PredictedItem(@"src\global.json", nameof(DotnetSdkPredictor)) }, null, null, null);
        }

        [Fact]
        public void ArtifactsSdkPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddProperty(ArtifactsSdkPredictor.UsingMicrosoftArtifactsSdkPropertyName, "true");
            projectRootElement.AddItem(ArtifactsSdkPredictor.ArtifactsItemName, "Artifacts")
                .AddMetadata(ArtifactsSdkPredictor.DestinationFolderMetadata, Path.Combine(_rootDir, "out"));
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem()
                .AddFile(Path.Combine(_rootDir, @"src\Artifacts\1.txt"))
                .AddFile(Path.Combine(_rootDir, @"src\Artifacts\a\2.txt"));

            new ArtifactsSdkPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[]
                    {
                        new PredictedItem(@"src\Artifacts\1.txt", nameof(ArtifactsSdkPredictor)),
                        new PredictedItem(@"src\Artifacts\a\2.txt", nameof(ArtifactsSdkPredictor)),
                    },
                    null,
                    new[]
                    {
                        new PredictedItem(@"out\1.txt", nameof(ArtifactsSdkPredictor)),
                        new PredictedItem(@"out\a\2.txt", nameof(ArtifactsSdkPredictor)),
                    },
                    null);
        }

        [Fact]
        public void AzureCloudServiceWorkerFilesPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"cloud\cloud.ccproj"));
            projectRootElement.AddItem(AzureCloudServiceWorkerFilesPredictor.ProjectReferenceItemName, @"..\worker\worker.csproj");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem().AddFile(Path.Combine(_rootDir, @"worker\app.config"));

            new AzureCloudServiceWorkerFilesPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[] { new PredictedItem(@"worker\app.config", nameof(AzureCloudServiceWorkerFilesPredictor)) },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void CodeAnalysisRuleSetPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddProperty(CodeAnalysisRuleSetPredictor.CodeAnalysisRuleSetPropertyName, "a.ruleset");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem()
                .AddFile(
                    Path.Combine(_rootDir, @"src\a.ruleset"),
                    @"<RuleSet Name=""a"" ToolsVersion=""15.0""><Include Path=""b.ruleset"" Action=""Default"" /><RuleHintPaths><Path>rules.dll</Path></RuleHintPaths></RuleSet>")
                .AddFile(Path.Combine(_rootDir, @"src\b.ruleset"), @"<RuleSet Name=""b"" ToolsVersion=""15.0"" />")
                .AddFile(Path.Combine(_rootDir, @"src\rules.dll"));

            new CodeAnalysisRuleSetPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[]
                    {
                        new PredictedItem(@"src\a.ruleset", nameof(CodeAnalysisRuleSetPredictor)),
                        new PredictedItem(@"src\b.ruleset", nameof(CodeAnalysisRuleSetPredictor)),
                        new PredictedItem(@"src\rules.dll", nameof(CodeAnalysisRuleSetPredictor)),
                    },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void GenerateRuntimeConfigurationFilesPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddProperty(GenerateRuntimeConfigurationFilesPredictor.GenerateRuntimeConfigurationFilesPropertyName, "true");
            projectRootElement.AddProperty(GenerateRuntimeConfigurationFilesPredictor.UserRuntimeConfigPropertyName, "runtimeconfig.template.json");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem().AddFile(Path.Combine(_rootDir, @"src\runtimeconfig.template.json"));

            new GenerateRuntimeConfigurationFilesPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[] { new PredictedItem(@"src\runtimeconfig.template.json", nameof(GenerateRuntimeConfigurationFilesPredictor)) },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void ReferenceItemsPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddProperty(ReferenceItemsPredictor.AllowedReferenceRelatedFileExtensionsPropertyName, ".pdb");
            projectRootElement.AddItem(ReferenceItemsPredictor.ReferenceItemName, "CheckedInAssembly.dll");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem()
                .AddFile(Path.Combine(_rootDir, @"src\CheckedInAssembly.dll"))
                .AddFile(Path.Combine(_rootDir, @"src\CheckedInAssembly.pdb"));

            new ReferenceItemsPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[]
                    {
                        new PredictedItem(@"src\CheckedInAssembly.dll", nameof(ReferenceItemsPredictor)),
                        new PredictedItem(@"src\CheckedInAssembly.pdb", nameof(ReferenceItemsPredictor)),
                    },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void ServiceFabricServiceManifestPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"app\app.sfproj"));
            projectRootElement.AddProperty(ServiceFabricServiceManifestPredictor.ApplicationPackageRootFolderPropertyName, "ApplicationPackageRoot");
            projectRootElement.AddProperty(ServiceFabricServiceManifestPredictor.ServicePackageRootFolderPropertyName, "PackageRoot");
            projectRootElement.AddProperty(ServiceFabricServiceManifestPredictor.UpdateServiceFabricApplicationManifestEnabledPropertyName, "true");
            projectRootElement.AddItem(ServiceFabricServiceManifestPredictor.ProjectReferenceItemName, @"..\service\service.csproj");
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem().AddFile(Path.Combine(_rootDir, @"app\ApplicationPackageRoot\Extra\ServiceManifest.xml"));

            new ServiceFabricServiceManifestPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[]
                    {
                        new PredictedItem(@"service\PackageRoot\ServiceManifest.xml", nameof(ServiceFabricServiceManifestPredictor)),
                        new PredictedItem(@"app\ApplicationPackageRoot\Extra\ServiceManifest.xml", nameof(ServiceFabricServiceManifestPredictor)),
                    },
                    null,
                    null,
                    null);
        }

        [Fact]
        public void StyleCopPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddProperty(StyleCopPredictor.StyleCopOverrideSettingsFilePropertyName, "Override.StyleCop");
            projectRootElement.AddItem(StyleCopPredictor.StyleCopAdditionalAddinPathsItemName, "addins");
            projectRootElement.AddTarget(StyleCopPredictor.StyleCopTargetName);
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem()
                .AddFile(Path.Combine(_rootDir, @"src\Override.StyleCop"), "<StyleCopSettings />")
                .AddFile(Path.Combine(_rootDir, @"src\addins\addin.dll"));

            new StyleCopPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[] { new PredictedItem(@"src\Override.StyleCop", nameof(StyleCopPredictor)) },
                    new[] { new PredictedItem(@"src\addins", nameof(StyleCopPredictor)) },
                    null,
                    null);
        }

        [Fact]
        public void CopyTaskPredictorReportsConditionExistsChecksToFileSystem()
        {
            // MSBuild evaluates target and task conditions against the disk, where none of these paths exist.
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.DefaultTargets = "Build";
            projectRootElement.AddProperty("MarkerDir", "markers");
            ProjectTargetElement build = projectRootElement.AddTarget("Build");
            build.Condition = "!Exists('build.marker')";
            build.DependsOnTargets = "Prepare";
            ProjectTaskElement copy = build.AddTask("Copy");
            copy.SetParameter("SourceFiles", "a.txt");
            copy.SetParameter("DestinationFolder", "out");
            copy.Condition = "!Exists('out\\a.txt')";
            projectRootElement.AddTarget("Prepare").Condition = "Exists($(MarkerDir))";
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem();
            new CopyTaskPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[] { new PredictedItem(@"src\a.txt", nameof(CopyTaskPredictor)) },
                    null,
                    null,
                    new[] { new PredictedItem(@"src\out", nameof(CopyTaskPredictor)) });

            Assert.Equal(
                new[] { @"src\build.marker", @"src\markers", @"src\out\a.txt" }.Select(p => Path.Combine(_rootDir, p)),
                fileSystem.FileOrDirectoryExistsChecks.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.OrdinalIgnoreCase));
        }

        [Fact]
        public void TsConfigPredictorUsesFileSystem()
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(Path.Combine(_rootDir, @"src\project.csproj"));
            projectRootElement.AddItem(TsConfigPredictor.ContentItemName, TsConfigPredictor.TsConfigFileName);
            ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

            var fileSystem = new VirtualFileSystem()
                .AddFile(Path.Combine(_rootDir, @"src\tsconfig.json"), @"{ ""include"": [ ""**/*.ts"" ] }")
                .AddFile(Path.Combine(_rootDir, @"src\a.ts"))
                .AddFile(Path.Combine(_rootDir, @"src\lib\b.ts"))
                .AddFile(Path.Combine(_rootDir, @"src\lib\c.js"));

            new TsConfigPredictor()
                .GetProjectPredictions(projectInstance, fileSystem)
                .AssertPredictions(
                    _rootDir,
                    new[]
                    {
                        new PredictedItem(@"src\a.ts", nameof(TsConfigPredictor)),
                        new PredictedItem(@"src\lib\b.ts", nameof(TsConfigPredictor)),
                    },
                    null,
                    null,
                    null);
        }
    }
}