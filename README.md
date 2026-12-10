# Microsoft.Build.Prediction
[![NuGet package](https://img.shields.io/nuget/v/Microsoft.Build.Prediction.svg)](https://nuget.org/packages/Microsoft.Build.Prediction)
[![NuGet downloads](https://img.shields.io/nuget/dt/Microsoft.Build.Prediction.svg)](https://nuget.org/packages/Microsoft.Build.Prediction)
[![Build Status](https://dev.azure.com/ms/BuildXL/_apis/build/status/microsoft.MSBuildPrediction-CI?branchName=main)](https://dev.azure.com/ms/BuildXL/_build/latest?definitionId=154&branchName=main)

This library runs predictors against evaluated MSBuild projects to predict file and directory inputs that will be read, and output directories that will be written, by the project.

It comes in two packages:
* `Microsoft.Build.Prediction.Core` contains the predictors and the logic to run them. Predictors see an evaluated project through a small abstraction (`IPredictionProject`, `IPredictionItem`, `IPredictionTarget`, `IPredictionTask`, `IPredictionGraphNode` and `PredictionFileSystem`), so it has no dependency on MSBuild and supports Native AOT. Hosts with their own evaluator implement the abstraction.
* `Microsoft.Build.Prediction` runs the predictors on MSBuild's evaluation: [ProjectInstance](https://docs.microsoft.com/en-us/dotnet/api/microsoft.build.execution.projectinstance)s and `ProjectGraph`s.

Predictors are implementations of the `IProjectPredictor` interface. Execution logic in this library applies the predictors in parallel to a given Project. The library aggregates results from all predictors into a final set of predicted inputs and outputs for a Project.

Input and output predictions produced here can be used, for instance, for Project build caching and sandboxing. Predicted inputs are added to the project file itself and known global files and folders from SDKs and tools to produce a set of files and folders that can be hashed and summarized to produce an inputs hash that can be used to look up the results of previous build executions. The more accurate and complete the predicted set of inputs, the narrower the set of cached output results, and the better the cache performance. Predicted build output directories are used to guide static construction and analysis of build sandboxes.

## Usage
Basic usage:
```cs
List<IProjectPredictor> predictors = new List<IProjectPredictor>();
predictors.AddRange(ProjectPredictors.AllPredictors);
// Add any custom IProjectPredictor implementations

var predictionExecutor = new ProjectPredictionExecutor(predictors);

ProjectInstance projectInstance = /* Create an MSBuild ProjectInstance */;
ProjectPredictions predictions = predictionExecutor.PredictInputsAndOutputs(projectInstance);
```

Providing a custom `IProjectPredictionCollector`:
```cs
IReadOnlyCollection<IProjectPredictor> predictors = ProjectPredictors.AllPredictors;

var predictionExecutor = new ProjectPredictionExecutor(predictors);
var predictionCollector = new CustomProjectPredictionCollector();

ProjectInstance projectInstance = /* Create an MSBuild ProjectInstance */;
predictionExecutor.PredictInputsAndOutputs(projectInstance, predictionCollector);
```

Using alongside MSBuild's `ProjectGraph`:
```cs
string projectFile = /* Your entry project file */;
ProjectCollection projectCollection = ProjectCollection.GlobalProjectCollection;

// Use a shared evaluation context for all projects.
EvaluationContext evaluationContext = EvaluationContext.Create(EvaluationContext.SharingPolicy.Shared);

var projectGraph = new ProjectGraph(
    projectFile,
    projectCollection
    (string projectPath, Dictionary<string, string> globalProperties, ProjectCollection projCollection) =>
    {
        var projectOptions = new ProjectOptions
        {
            GlobalProperties = globalProperties,
            ProjectCollection = projCollection,
            EvaluationContext = evaluationContext,
        };

        return ProjectInstance.FromFile(projectPath, projectOptions);
    });


ProjectInstance[] projectInstances = projectGraph.ProjectNodes.Select(node => node.ProjectInstance).ToArray();

IReadOnlyCollection<IProjectPredictor> predictors = ProjectPredictors.AllPredictors;

// Using single-threaded prediction since we're parallelizing on project instances instead.
var predictionExecutor = new ProjectPredictionExecutor(predictors, new ProjectPredictionOptions { MaxDegreeOfParallelism = 1 });

var predictionCollector = new CustomProjectPredictionCollector();

Parallel.ForEach(
    projectInstances,
    new ParallelOptions() { MaxDegreeOfParallelism = Environment.ProcessorCount },
    project => predictionExecutor.PredictInputsAndOutputs(project, predictionCollector));
```

### File system access
Predictors check for, enumerate, and read files. By default they use the physical file system. To observe or virtualize that access, for example to record every file a prediction depended on, pass a `PredictionFileSystem` in `ProjectPredictionOptions.FileSystem`. With MSBuild, `MSBuildPredictionFileSystem` wraps an `MSBuildFileSystemBase`, such as the one passed to `EvaluationContext.Create`. It must be thread-safe, since predictors run in parallel.

```cs
var options = new ProjectPredictionOptions { FileSystem = new MSBuildPredictionFileSystem(myFileSystem) };
var predictionExecutor = new ProjectGraphPredictionExecutor(ProjectPredictors.AllProjectGraphPredictors, ProjectPredictors.AllProjectPredictors, options);
```

Custom predictors should use `ProjectPredictionContext.FileSystem` rather than `System.IO.File` or `System.IO.Directory` so that they honor this option. MSBuild evaluates conditions with `ProjectInstance.EvaluateCondition` against the physical file system, so when predictors evaluate a target or task condition, the paths its `Exists()` functions check are also checked through this file system (whether or not the condition reaches them). Other file access during MSBuild expansion, such as property functions that read files, isn't reported.

### Running predictors without MSBuild
A host that evaluates projects itself implements `IPredictionProject` (and `IPredictionItem`, `IPredictionTarget` and `IPredictionTask`) over its evaluation, and `IPredictionGraphNode` over its project graph, then runs the same executors:

```cs
IPredictionProject project = /* The host's evaluated project */;
var predictionExecutor = new ProjectPredictionExecutor(ProjectPredictors.AllProjectPredictors);
ProjectPredictions predictions = predictionExecutor.PredictInputsAndOutputs(project);

IReadOnlyCollection<IPredictionGraphNode> graph = /* The host's project graph */;
var graphExecutor = new ProjectGraphPredictionExecutor(ProjectPredictors.AllProjectGraphPredictors, ProjectPredictors.AllProjectPredictors);
ProjectGraphPredictions graphPredictions = graphExecutor.PredictInputsAndOutputs(graph);
```

### Upgrading from 1.x
Predictors, collectors and file systems use the abstraction rather than MSBuild types:
* `IProjectPredictor.PredictInputsAndOutputs` takes an `IPredictionProject`, `IProjectGraphPredictor.PredictInputsAndOutputs` an `IPredictionGraphNode`, and `IProjectPredictionCollector` methods an `IPredictionProject`. With MSBuild, `GetProjectInstance()` and `GetProjectGraphNode()` return the underlying `ProjectInstance` and `ProjectGraphNode`, so a custom predictor or collector can keep its logic.
* `ProjectPredictionOptions.FileSystem` is a `PredictionFileSystem`; wrap an `MSBuildFileSystemBase` in `MSBuildPredictionFileSystem`.
* `ProjectGraphPredictions.PredictionsPerNode` is keyed by `IPredictionGraphNode`; use `GetProjectGraphNode()` to find a node's `ProjectGraphNode`.
* `PredictInputsAndOutputs(ProjectInstance)` and `PredictInputsAndOutputs(ProjectGraph)` are extension methods in the `Microsoft.Build.Prediction` package, so calls to them don't change.

## Design
See [Design](documentation/design.md).

## Contributing
This project welcomes contributions and suggestions.  Most contributions require you to agree to a
Contributor License Agreement (CLA) declaring that you have the right to, and actually do, grant us
the rights to use your contribution. For details, visit https://cla.microsoft.com.

When you submit a pull request, a CLA-bot will automatically determine whether you need to provide
a CLA and decorate the PR appropriately (e.g., label, comment). Simply follow the instructions
provided by the bot. You will only need to do this once across all repos using our CLA.

This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/).
For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or
contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments.
