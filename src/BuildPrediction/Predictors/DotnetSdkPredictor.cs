// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Build.Execution;
using Microsoft.Build.FileSystem;

namespace Microsoft.Build.Prediction.Predictors;

/// <summary>
/// Makes predictions based on using Microsoft.NET.Sdk.
/// </summary>
public sealed class DotnetSdkPredictor : IProjectPredictor
{
    internal const string UsingMicrosoftNETSdkPropertyName = "UsingMicrosoftNETSdk";

    // Keyed by file system so that a cached result is never used for a different file system.
    private readonly ConditionalWeakTable<MSBuildFileSystemBase, ConcurrentDictionary<string, bool>> _globalJsonExistenceCaches = new();

    /// <inheritdoc/>
    public void PredictInputsAndOutputs(
        ProjectInstance projectInstance,
        ProjectPredictionReporter predictionReporter)
    {
        var usingMicrosoftNETSdk = projectInstance.GetPropertyValue(UsingMicrosoftNETSdkPropertyName);
        if (!usingMicrosoftNETSdk.Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        MSBuildFileSystemBase fileSystem = predictionReporter.FileSystem;
        ConcurrentDictionary<string, bool> globalJsonExistenceCache = _globalJsonExistenceCaches.GetValue(fileSystem, static _ => new ConcurrentDictionary<string, bool>(PathComparer.Instance));

        // Microsoft.NET.Sdk reads global.json.
        string currentProbeDirectory = projectInstance.Directory;
        while (currentProbeDirectory != null)
        {
            string globalJsonPath = Path.Combine(currentProbeDirectory, "global.json");
            if (!globalJsonExistenceCache.TryGetValue(globalJsonPath, out bool globalJsonPathExists))
            {
                globalJsonPathExists = fileSystem.FileExists(globalJsonPath);
                globalJsonExistenceCache.TryAdd(globalJsonPath, globalJsonPathExists);
            }

            if (globalJsonPathExists)
            {
                predictionReporter.ReportInputFile(globalJsonPath);
                break;
            }

            currentProbeDirectory = Path.GetDirectoryName(currentProbeDirectory);
        }
    }
}