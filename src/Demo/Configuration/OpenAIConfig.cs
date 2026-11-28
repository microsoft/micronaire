// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

namespace Demo;

/// <summary>Settings for OpenAI or any OpenAI-compatible server (e.g. Ollama).</summary>
public class OpenAIConfig
{
    public required string ChatModelId { get; set; }
    public required string EmbeddingModelId { get; set; }
    public required string ApiKey { get; set; }

    /// <summary>Optional. Leave empty for api.openai.com. For local models, e.g. http://localhost:11434/v1</summary>
    public string? Endpoint { get; set; }
}
