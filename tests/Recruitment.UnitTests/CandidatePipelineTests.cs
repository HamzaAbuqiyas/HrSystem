using Recruitment.Api.Models;

namespace Recruitment.UnitTests;

public class CandidatePipelineTests
{
    private static Candidate At(CandidateStage stage) => new() { Stage = stage };

    [Theory]
    [InlineData(CandidateStage.Applied, CandidateStage.Screening)]
    [InlineData(CandidateStage.Applied, CandidateStage.Interview)]   // skipping a stage is allowed
    [InlineData(CandidateStage.Interview, CandidateStage.Offer)]
    [InlineData(CandidateStage.Offer, CandidateStage.Rejected)]      // rejected from any open stage
    public void Moving_forward_or_rejecting_is_allowed(CandidateStage from, CandidateStage to) =>
        Assert.Null(At(from).CanMoveTo(to));

    [Theory]
    [InlineData(CandidateStage.Interview, CandidateStage.Screening)]
    [InlineData(CandidateStage.Screening, CandidateStage.Applied)]
    public void Moving_backwards_is_refused(CandidateStage from, CandidateStage to) =>
        Assert.NotNull(At(from).CanMoveTo(to));

    [Fact]
    public void Hired_is_only_reachable_through_hire() =>
        Assert.Contains("Hire", At(CandidateStage.Offer).CanMoveTo(CandidateStage.Hired));

    [Theory]
    [InlineData(CandidateStage.Hired)]
    [InlineData(CandidateStage.Rejected)]
    public void A_final_stage_never_changes(CandidateStage final)
    {
        Assert.True(At(final).IsFinal);
        Assert.NotNull(At(final).CanMoveTo(CandidateStage.Rejected));
        Assert.NotNull(At(final).CanMoveTo(CandidateStage.Offer));
    }
}
