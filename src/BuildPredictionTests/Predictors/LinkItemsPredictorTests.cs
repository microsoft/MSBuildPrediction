// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Build.Construction;
using Microsoft.Build.Execution;
using Microsoft.Build.Prediction.Predictors;
using Xunit;

namespace Microsoft.Build.Prediction.Tests.Predictors;

public sealed class LinkItemsPredictorTests
{
    [Theory]
    [InlineData(LinkItemsPredictor.LinkItemName)]
    [InlineData(LinkItemsPredictor.LibItemName)]
    [InlineData(LinkItemsPredictor.ImpLibItemName)]
    public void ItemDefinitionGroup(string itemType)
    {
        ProjectRootElement projectRootElement = CreateProjectRootElement(@"src\project.vcxproj");

        ProjectItemDefinitionElement itemDefinition = projectRootElement.AddItemDefinitionGroup().AddItemDefinition(itemType);
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\AdditionalDependency.lib;%(AdditionalDependencies)");
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\AdditionalLibraryDirectory;%(AdditionalLibraryDirectories)");

        projectRootElement.AddItem(itemType, @"..\someLib.lib");

        ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

        var expectedInputFiles = new[]
        {
            new PredictedItem("someLib.lib", nameof(LinkItemsPredictor)),
            new PredictedItem("AdditionalDependency.lib", nameof(LinkItemsPredictor)),
        };
        var expectedInputDirectories = new[]
        {
            new PredictedItem("AdditionalLibraryDirectory", nameof(LinkItemsPredictor)),
        };
        new LinkItemsPredictor()
            .GetProjectPredictions(projectInstance)
            .AssertPredictions(
                projectInstance,
                expectedInputFiles.MakeAbsolute(Directory.GetCurrentDirectory()),
                expectedInputDirectories.MakeAbsolute(Directory.GetCurrentDirectory()),
                null,
                null);
    }

    [Theory]
    [InlineData(LinkItemsPredictor.LinkItemName)]
    [InlineData(LinkItemsPredictor.LibItemName)]
    [InlineData(LinkItemsPredictor.ImpLibItemName)]
    public void OverrideMetadata(string itemType)
    {
        ProjectRootElement projectRootElement = CreateProjectRootElement(@"src\project.vcxproj");

        ProjectItemDefinitionElement itemDefinition = projectRootElement.AddItemDefinitionGroup().AddItemDefinition(itemType);
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\AdditionalDependency.lib;%(AdditionalDependencies)");
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\AdditionalLibraryDirectory;%(AdditionalLibraryDirectories)");

        ProjectItemElement item = projectRootElement.AddItem(itemType, @"..\someLib.lib");
        item.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\ReplacedAdditionalDependency.lib");
        item.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\ReplacedAdditionalLibraryDirectory");

        ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

        var expectedInputFiles = new[]
        {
            new PredictedItem("someLib.lib", nameof(LinkItemsPredictor)),
            new PredictedItem("ReplacedAdditionalDependency.lib", nameof(LinkItemsPredictor)),
        };
        var expectedInputDirectories = new[]
        {
            new PredictedItem("ReplacedAdditionalLibraryDirectory", nameof(LinkItemsPredictor)),
        };
        new LinkItemsPredictor()
            .GetProjectPredictions(projectInstance)
            .AssertPredictions(
                projectInstance,
                expectedInputFiles.MakeAbsolute(Directory.GetCurrentDirectory()),
                expectedInputDirectories.MakeAbsolute(Directory.GetCurrentDirectory()),
                null,
                null);
    }

    [Theory]
    [InlineData(LinkItemsPredictor.LinkItemName)]
    [InlineData(LinkItemsPredictor.LibItemName)]
    [InlineData(LinkItemsPredictor.ImpLibItemName)]
    public void AppendMetadata(string itemType)
    {
        ProjectRootElement projectRootElement = CreateProjectRootElement(@"src\project.vcxproj");

        ProjectItemDefinitionElement itemDefinition = projectRootElement.AddItemDefinitionGroup().AddItemDefinition(itemType);
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\AdditionalDependency.lib;%(AdditionalDependencies)");
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\AdditionalLibraryDirectory;%(AdditionalLibraryDirectories)");

        ProjectItemElement item = projectRootElement.AddItem(itemType, @"..\someLib.lib");
        item.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\AnotherAdditionalDependency.lib;%(AdditionalDependencies)");
        item.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\AnotherAdditionalLibraryDirectory;%(AdditionalLibraryDirectories)");

        ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

        var expectedInputFiles = new[]
        {
            new PredictedItem("someLib.lib", nameof(LinkItemsPredictor)),
            new PredictedItem("AdditionalDependency.lib", nameof(LinkItemsPredictor)),
            new PredictedItem("AnotherAdditionalDependency.lib", nameof(LinkItemsPredictor)),
        };
        var expectedInputDirectories = new[]
        {
            new PredictedItem("AdditionalLibraryDirectory", nameof(LinkItemsPredictor)),
            new PredictedItem("AnotherAdditionalLibraryDirectory", nameof(LinkItemsPredictor)),
        };
        new LinkItemsPredictor()
            .GetProjectPredictions(projectInstance)
            .AssertPredictions(
                projectInstance,
                expectedInputFiles.MakeAbsolute(Directory.GetCurrentDirectory()),
                expectedInputDirectories.MakeAbsolute(Directory.GetCurrentDirectory()),
                null,
                null);
    }

    [Theory]
    [InlineData(LinkItemsPredictor.LinkItemName)]
    [InlineData(LinkItemsPredictor.LibItemName)]
    [InlineData(LinkItemsPredictor.ImpLibItemName)]
    public void DuplicatesAndSpaces(string itemType)
    {
        ProjectRootElement projectRootElement = CreateProjectRootElement(@"src\project.vcxproj");

        ProjectItemDefinitionElement itemDefinition = projectRootElement.AddItemDefinitionGroup().AddItemDefinition(itemType);
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\AdditionalDependency.lib;%(AdditionalDependencies)");
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\AdditionalLibraryDirectory;%(AdditionalLibraryDirectories)");

        ProjectItemElement item = projectRootElement.AddItem(itemType, @"..\someLib.lib");
        item.AddMetadata(
            LinkItemsPredictor.AdditionalDependenciesMetadata,
            $@"%(AdditionalDependencies); ;;%(AdditionalDependencies);..\AnotherAdditionalDependency.lib;{Environment.NewLine}..\AnotherAdditionalDependency.lib;%(AdditionalDependencies)");
        item.AddMetadata(
            LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata,
            $@"%(AdditionalLibraryDirectories); ;;%(AdditionalLibraryDirectories);..\AnotherAdditionalLibraryDirectories;{Environment.NewLine}..\AnotherAdditionalLibraryDirectories;%(AdditionalLibraryDirectories)");

        ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);

        var expectedInputFiles = new[]
        {
            new PredictedItem("someLib.lib", nameof(LinkItemsPredictor)),
            new PredictedItem("AdditionalDependency.lib", nameof(LinkItemsPredictor)),
            new PredictedItem("AnotherAdditionalDependency.lib", nameof(LinkItemsPredictor)),
        };
        var expectedInputDirectories = new[]
        {
            new PredictedItem("AdditionalLibraryDirectory", nameof(LinkItemsPredictor)),
            new PredictedItem("AnotherAdditionalLibraryDirectories", nameof(LinkItemsPredictor)),
        };
        new LinkItemsPredictor()
            .GetProjectPredictions(projectInstance)
            .AssertPredictions(
                projectInstance,
                expectedInputFiles.MakeAbsolute(Directory.GetCurrentDirectory()),
                expectedInputDirectories.MakeAbsolute(Directory.GetCurrentDirectory()),
                null,
                null);
    }

    [Fact]
    public void SkipOtherProjectTypes()
    {
        ProjectRootElement projectRootElement = CreateProjectRootElement(@"src\project.csproj");

        ProjectItemDefinitionElement itemDefinition = projectRootElement.AddItemDefinitionGroup().AddItemDefinition(LinkItemsPredictor.LinkItemName);
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, @"..\AdditionalDependency.lib;%(AdditionalDependencies)");
        itemDefinition.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, @"..\AdditionalLibraryDirectory;%(AdditionalLibraryDirectories)");

        projectRootElement.AddItem(LinkItemsPredictor.LinkItemName, @"..\someLib.lib");

        ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);
        new LinkItemsPredictor()
            .GetProjectPredictions(projectInstance)
            .AssertNoPredictions();
    }

    [Theory]
    [InlineData(true, false, false)] // Application, or DynamicLibrary without GenerateImportLib
    [InlineData(true, false, true)] // DynamicLibrary with GenerateImportLib
    [InlineData(false, true, false)] // StaticLibrary
    [InlineData(false, false, false)] // Utility
    public void OnlyItemTypesConsumedByTheBuild(bool linkCompiled, bool libCompiled, bool impLibCompiled)
    {
        ProjectRootElement projectRootElement = ProjectRootElement.Create(@"src\project.vcxproj");
        projectRootElement.AddProperty(LinkItemsPredictor.LinkCompiledPropertyName, linkCompiled.ToString());
        projectRootElement.AddProperty(LinkItemsPredictor.LibCompiledPropertyName, libCompiled.ToString());
        projectRootElement.AddProperty(LinkItemsPredictor.ImpLibCompiledPropertyName, impLibCompiled.ToString());

        var expectedInputFiles = new List<PredictedItem>();
        var expectedInputDirectories = new List<PredictedItem>();
        AddItemAndExpectations(LinkItemsPredictor.LinkItemName, linkCompiled);
        AddItemAndExpectations(LinkItemsPredictor.LibItemName, libCompiled);
        AddItemAndExpectations(LinkItemsPredictor.ImpLibItemName, impLibCompiled);

        ProjectInstance projectInstance = TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);
        new LinkItemsPredictor()
            .GetProjectPredictions(projectInstance)
            .AssertPredictions(
                projectInstance,
                expectedInputFiles.MakeAbsolute(Directory.GetCurrentDirectory()),
                expectedInputDirectories.MakeAbsolute(Directory.GetCurrentDirectory()),
                null,
                null);

        void AddItemAndExpectations(string itemType, bool isConsumed)
        {
            ProjectItemElement item = projectRootElement.AddItem(itemType, $@"..\{itemType}.lib");
            item.AddMetadata(LinkItemsPredictor.AdditionalDependenciesMetadata, $@"..\{itemType}Dependency.lib");
            item.AddMetadata(LinkItemsPredictor.AdditionalLibraryDirectoriesMetadata, $@"..\{itemType}Directory");

            if (isConsumed)
            {
                expectedInputFiles.Add(new PredictedItem($"{itemType}.lib", nameof(LinkItemsPredictor)));
                expectedInputFiles.Add(new PredictedItem($"{itemType}Dependency.lib", nameof(LinkItemsPredictor)));
                expectedInputDirectories.Add(new PredictedItem($"{itemType}Directory", nameof(LinkItemsPredictor)));
            }
        }
    }

    private static ProjectRootElement CreateProjectRootElement(string path)
    {
        ProjectRootElement projectRootElement = ProjectRootElement.Create(path);
        projectRootElement.AddProperty(LinkItemsPredictor.LinkCompiledPropertyName, "true");
        projectRootElement.AddProperty(LinkItemsPredictor.LibCompiledPropertyName, "true");
        projectRootElement.AddProperty(LinkItemsPredictor.ImpLibCompiledPropertyName, "true");
        return projectRootElement;
    }
}