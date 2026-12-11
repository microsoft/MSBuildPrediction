// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Microsoft.Build.Prediction
{
    /// <summary>An evaluated item of an <see cref="IPredictionProject"/>.</summary>
    public interface IPredictionItem
    {
        /// <summary>Gets the project the item belongs to.</summary>
        IPredictionProject Project { get; }

        /// <summary>Gets the item type.</summary>
        string ItemType { get; }

        /// <summary>Gets the unescaped evaluated include.</summary>
        string EvaluatedInclude { get; }

        /// <summary>
        /// Gets the unescaped value of a metadatum: direct, from an item definition, or well-known (e.g. FullPath), or the
        /// empty string if it isn't defined.
        /// </summary>
        /// <param name="name">The metadata name.</param>
        /// <returns>The value.</returns>
        string GetMetadataValue(string name);
    }
}