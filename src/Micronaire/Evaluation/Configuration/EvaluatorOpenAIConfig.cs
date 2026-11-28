// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

namespace Micronaire;

/// <summary>
/// Configuration settings for the OpenAI (or OpenAI-compatible) Evaluator Model.
/// </summary>
sealed class EvaluatorOpenAIConfig
{
    /// <summary>Gets or sets the chat model id.</summary>
    public required string ChatModelId { get; set; }

    /// <summary>Gets or sets the API key.</summary>
    public required string ApiKey { get; set; }

    /// <summary>Gets or sets the optional custom endpoint (e.g. a local OpenAI-compatible server).</summary>
    public string? Endpoint { get; set; }
}
