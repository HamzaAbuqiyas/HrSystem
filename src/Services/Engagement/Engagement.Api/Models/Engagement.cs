namespace Engagement.Api.Models;

public enum AnnouncementCategory { General, Policy, Event, Celebration }

public class Announcement
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public AnnouncementCategory Category { get; set; }
    public bool Pinned { get; set; }
    public string Author { get; set; } = string.Empty;
    public DateTime PublishedAtUtc { get; set; }
}

// eNPS: "How likely are you to recommend us as an employer?" 0-10.   Rating: a 1-5 scale question.
public enum SurveyKind { ENps, Rating }

public class Survey
{
    public Guid Id { get; set; }
    public string Question { get; set; } = string.Empty;
    public SurveyKind Kind { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateOnly ClosesOn { get; set; }
    public bool Closed { get; set; }

    public int MinScore => Kind == SurveyKind.ENps ? 0 : 1;
    public int MaxScore => Kind == SurveyKind.ENps ? 10 : 5;
}

// ANONYMITY by design: WHO answered and WHAT was answered live in two tables with NO link between them
// (no employee id on the answer, no timestamp on either, random ids). Nobody can join them back, not even a DB admin.
public class SurveyResponse
{
    public Guid Id { get; set; }
    public Guid SurveyId { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }
}

public class SurveyParticipation   // only used to stop someone answering twice
{
    public Guid SurveyId { get; set; }
    public Guid EmployeeId { get; set; }
}
