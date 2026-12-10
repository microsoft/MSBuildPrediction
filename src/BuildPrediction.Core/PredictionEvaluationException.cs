// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System;

namespace Microsoft.Build.Prediction
{
    /// <summary>
    /// Thrown by <see cref="IPredictionProject.ExpandString"/> and <c>IPredictionProject.EvaluateCondition</c>
    /// when an expression can't be evaluated statically.
    /// </summary>
    [Serializable]
    public sealed class PredictionEvaluationException : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="PredictionEvaluationException"/> class.</summary>
        public PredictionEvaluationException()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="PredictionEvaluationException"/> class.</summary>
        /// <param name="message">The message.</param>
        public PredictionEvaluationException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="PredictionEvaluationException"/> class.</summary>
        /// <param name="message">The message.</param>
        /// <param name="innerException">The exception thrown by the evaluator.</param>
        public PredictionEvaluationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}