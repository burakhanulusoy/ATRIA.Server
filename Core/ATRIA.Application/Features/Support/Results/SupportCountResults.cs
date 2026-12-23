namespace ATRIA.Application.Features.Support.Results;

// Menüdeki sayılar
public record SupportUnreadCountResult(int Count);                  // Kendi açtığı taleplerde okunmamış cevap
public record SupportWaitingCountResult(int Waiting, int Urgent);   // Cevap bekleyen, bunların içinde acil olan