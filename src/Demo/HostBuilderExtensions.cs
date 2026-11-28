// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
using System.Net;
using Micronaire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.SemanticKernel;

namespace Demo;

public static class HostBuilderExtensions
{
    public static IHostApplicationBuilder AddDemo(this IHostApplicationBuilder builder)
    {
        // "AzureOpenAI" (default) or "OpenAI" (also covers local OpenAI-compatible servers via Endpoint)
        var provider = builder.Configuration["ModelProvider"] ?? "AzureOpenAI";

        var kernelBuilder = builder.Services.AddKernel();
        kernelBuilder.Services.ConfigureHttpClientDefaults(c =>
        {
            // Use a standard resiliency policy, augmented to retry on 401 Unauthorized for this example
            c.AddStandardResilienceHandler()
                .Configure(o =>
                {
                    o.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(2);
                    o.Retry.ShouldHandle = args =>
                        ValueTask.FromResult(
                            args.Outcome.Result?.StatusCode is HttpStatusCode.Unauthorized
                                || args.Outcome.Result?.StatusCode is HttpStatusCode.TooManyRequests
                        );
                    o.Retry.MaxRetryAttempts = 2;
                    o.Retry.BackoffType = Polly.DelayBackoffType.Constant;
                    o.Retry.UseJitter = false;
                    o.Retry.Delay = TimeSpan.FromSeconds(40.0);
                });
        });

#pragma warning disable SKEXP0020, CS0612
        kernelBuilder.AddQdrantVectorStore("localhost");
#pragma warning restore SKEXP0020, CS0612

        if (provider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase))
        {
            AddAzureOpenAI(kernelBuilder, builder.Configuration);
        }
        else if (provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
        {
            AddOpenAI(kernelBuilder, builder.Configuration);
        }
        else
        {
            throw new NotSupportedException(
                $"Unsupported ModelProvider '{provider}'. Use 'AzureOpenAI' or 'OpenAI'."
            );
        }

        kernelBuilder.Plugins.AddFromType<Search>();

        builder.Services.AddSingleton<IRagPipeline, RagPipeline>();

        return builder;
    }

    private static void AddAzureOpenAI(IKernelBuilder kernelBuilder, IConfiguration configuration)
    {
        var kernelConfig =
            configuration.GetRequiredSection(nameof(AzureOpenAIConfig)).Get<AzureOpenAIConfig>()
            ?? throw new NullReferenceException($"Missing {nameof(AzureOpenAIConfig)}");

        kernelBuilder.AddAzureOpenAIChatCompletion(
            kernelConfig.ChatModelDeploymentName,
            kernelConfig.Endpoint,
            kernelConfig.ApiKey
        );

#pragma warning disable SKEXP0010
        kernelBuilder.AddAzureOpenAITextEmbeddingGeneration(
            kernelConfig.EmbeddingModelDeploymentName,
            kernelConfig.Endpoint,
            kernelConfig.ApiKey
        );
#pragma warning restore SKEXP0010
    }

    private static void AddOpenAI(IKernelBuilder kernelBuilder, IConfiguration configuration)
    {
        var kernelConfig =
            configuration.GetRequiredSection(nameof(OpenAIConfig)).Get<OpenAIConfig>()
            ?? throw new NullReferenceException($"Missing {nameof(OpenAIConfig)}");

#pragma warning disable SKEXP0010
        if (string.IsNullOrWhiteSpace(kernelConfig.Endpoint))
        {
            kernelBuilder.AddOpenAIChatCompletion(kernelConfig.ChatModelId, kernelConfig.ApiKey);
            kernelBuilder.AddOpenAITextEmbeddingGeneration(
                kernelConfig.EmbeddingModelId,
                kernelConfig.ApiKey
            );
        }
        else
        {
            var endpoint = new Uri(kernelConfig.Endpoint);
            kernelBuilder.AddOpenAIChatCompletion(
                kernelConfig.ChatModelId,
                endpoint,
                kernelConfig.ApiKey
            );
            kernelBuilder.AddOpenAITextEmbeddingGeneration(
                kernelConfig.EmbeddingModelId,
                kernelConfig.ApiKey,
                httpClient: new HttpClient { BaseAddress = endpoint }
            );
        }
#pragma warning restore SKEXP0010
    }
}
