namespace ATRIA.Application.Features.MyProfile.Results;

// 10 yeni yedek kod; SADECE bu cevapta görünür. "Kaydettim" denince BatchId geri gönderilir.
public record NewBackupCodesResult(Guid BatchId, IReadOnlyList<string> Codes);