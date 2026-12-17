namespace ATRIA.Application.Contracts.Infrastructure;

// Yıllık izin defterinin Excel'i, iki sayfa: "Özet" (kişi başına bakiye) ve "İzin kayıtları" (her onaylı yıllık izin).
// Veri PDF ile aynı (LeaveLedgerDocument).
public interface ILeaveLedgerExcelExporter
{
    byte[] Export(LeaveLedgerDocument document);
}