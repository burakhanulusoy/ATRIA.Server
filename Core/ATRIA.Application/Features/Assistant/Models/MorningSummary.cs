namespace ATRIA.Application.Features.Assistant.Models;

// Bir kişiye gidecek sabah özeti
public record MorningSummary(Guid UserId, AssistantContent Content);