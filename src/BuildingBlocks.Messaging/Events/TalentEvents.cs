namespace BuildingBlocks.Messaging.Events;

// Published by Development when a course is assigned to someone (email + bell).
public record TrainingAssignedIntegrationEvent(Guid EnrollmentId, Guid EmployeeId, string CourseTitle, bool Mandatory, DateOnly? DueDate) : IntegrationEvent;

// Published by Onboarding when every task of a checklist is done.
public record ChecklistCompletedIntegrationEvent(Guid ChecklistId, Guid EmployeeId, string EmployeeName, string Kind) : IntegrationEvent;

// Published by Engagement when HR posts an announcement.
public record AnnouncementPublishedIntegrationEvent(Guid AnnouncementId, string Title, string Category) : IntegrationEvent;
