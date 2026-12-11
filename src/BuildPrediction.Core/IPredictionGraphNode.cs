// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace Microsoft.Build.Prediction
{
    /// <summary>A node of a static project graph: a project configuration and the ones it references.</summary>
    public interface IPredictionGraphNode
    {
        /// <summary>Gets the evaluated project.</summary>
        IPredictionProject Project { get; }

        /// <summary>Gets the nodes this node references.</summary>
        IReadOnlyCollection<IPredictionGraphNode> ProjectReferences { get; }
    }
}