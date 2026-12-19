// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.
using Micronaire.Claims;
using Micronaire.RetrievalClaimEvaluation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;

namespace Micronaire.Tests;

public class RetrievalClaimEvaluatorTests
{
    private readonly RetrievalClaimEvaluator _evaluator = new(
        new ClaimExtractor(NullLogger<ClaimExtractor>.Instance),
        NullLogger<RetrievalClaimEvaluator>.Instance
    );

    [Fact]
    public async Task EvaluateAsync_CountsTwoMatchesInOneContextOnceForPrecision()
    {
        var kernel = new Kernel();
        kernel.Plugins.AddFromFunctions("ExtractorPlugins", [
            KernelFunctionFactory.CreateFromMethod(
                (string claim_1, string claim_2) => (claim_1, claim_2) switch
                {
                    ("Red cube", "Red") => "3",
                    ("Red cube", "Cube") => "5",
                    _ => "2",
                },
                functionName: "ClaimLevelComparison"
            ),
        ]);

        var report = await _evaluator.EvaluateAsync(
            kernel,
            [CreateClaim("Red"), CreateClaim("Cube"), CreateClaim("Large")],
            [CreateClaim("Red cube"), CreateClaim("Blue sphere")]
        );

        Assert.Equal(2.0 / 3, report.ClaimRecall);
        Assert.Equal(0.5, report.ContextPrecision);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task EvaluateAsync_ReturnsZeroWhenEitherSetIsEmpty(
        bool hasGroundTruth, bool hasContext
    )
    {
        var report = await _evaluator.EvaluateAsync(
            new Kernel(),
            hasGroundTruth ? [CreateClaim("Red")] : [],
            hasContext ? [CreateClaim("Red cube")] : []
        );

        Assert.Equal(0.0, report.ClaimRecall);
        Assert.Equal(0.0, report.ContextPrecision);
    }

    private static Claim CreateClaim(string text) => new()
    {
        ExtractedClaim = text,
        ExtractedClaimReferenceSentenceIds = [],
        IsTriplet = false,
        IsProcessed = false,
    };
}
