// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.IO;
using Microsoft.Build.Construction;
using Microsoft.Build.Execution;
using Microsoft.Build.Prediction.Predictors;
using Xunit;

namespace Microsoft.Build.Prediction.Tests.Predictors
{
    public class ModuleDefinitionFilePredictorTests
    {
        [Theory]
        [InlineData(true, false, false)] // Application, or DynamicLibrary without GenerateImportLib
        [InlineData(true, false, true)] // DynamicLibrary with GenerateImportLib
        [InlineData(false, true, false)] // StaticLibrary
        [InlineData(false, false, false)] // Utility
        public void FindItems(bool linkCompiled, bool libCompiled, bool impLibCompiled)
        {
            ProjectInstance projectInstance = CreateTestProjectInstance(@"project.vcxproj", linkCompiled, libCompiled, impLibCompiled);
            var expectedInputFiles = new List<PredictedItem>();
            if (linkCompiled)
            {
                expectedInputFiles.Add(new PredictedItem("Link.def", nameof(ModuleDefinitionFilePredictor)));
            }

            if (libCompiled)
            {
                expectedInputFiles.Add(new PredictedItem("Lib.def", nameof(ModuleDefinitionFilePredictor)));
            }

            if (impLibCompiled)
            {
                expectedInputFiles.Add(new PredictedItem("ImpLib.def", nameof(ModuleDefinitionFilePredictor)));
            }

            new ModuleDefinitionFilePredictor()
                .GetProjectPredictions(projectInstance)
                .AssertPredictions(
                    projectInstance,
                    expectedInputFiles.MakeAbsolute(Directory.GetCurrentDirectory()),
                    null,
                    null,
                    null);
        }

        [Fact]
        public void SkipOtherProjectTypes()
        {
            ProjectInstance projectInstance = CreateTestProjectInstance(@"project.csproj", linkCompiled: true, libCompiled: true, impLibCompiled: true);
            new ModuleDefinitionFilePredictor()
                .GetProjectPredictions(projectInstance)
                .AssertNoPredictions();
        }

        private static ProjectInstance CreateTestProjectInstance(string fileName, bool linkCompiled, bool libCompiled, bool impLibCompiled)
        {
            ProjectRootElement projectRootElement = ProjectRootElement.Create(fileName);
            projectRootElement.AddProperty(LinkItemsPredictor.LinkCompiledPropertyName, linkCompiled.ToString());
            projectRootElement.AddProperty(LinkItemsPredictor.LibCompiledPropertyName, libCompiled.ToString());
            projectRootElement.AddProperty(LinkItemsPredictor.ImpLibCompiledPropertyName, impLibCompiled.ToString());

            projectRootElement.AddItemDefinitionGroup()
                .AddItemDefinition(ModuleDefinitionFilePredictor.LinkItemName)
                .AddMetadata(ModuleDefinitionFilePredictor.ModuleDefinitionFileMetadata, @".\Link.def");
            projectRootElement.AddItem(ModuleDefinitionFilePredictor.LinkItemName, "Link.lib");

            projectRootElement.AddItem(ModuleDefinitionFilePredictor.LibItemName, "Lib.lib")
                .AddMetadata(ModuleDefinitionFilePredictor.ModuleDefinitionFileMetadata, @".\Lib.def");

            // Has spaces
            projectRootElement.AddItem(ModuleDefinitionFilePredictor.ImpLibItemName, "ImpLib.lib")
                .AddMetadata(ModuleDefinitionFilePredictor.ModuleDefinitionFileMetadata, @" .\ImpLib.def ");

            return TestHelpers.CreateProjectInstanceFromRootElement(projectRootElement);
        }
    }
}