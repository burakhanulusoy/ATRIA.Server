namespace ATRIA.Application.Features.Assistant.Models;

// Önceki bir soru ve cevabı, yapay zekâya gittiği hâliyle
public record AssistantExchange(string Question, string Answer);