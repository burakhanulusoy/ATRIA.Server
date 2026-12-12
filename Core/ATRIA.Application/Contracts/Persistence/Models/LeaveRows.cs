using ATRIA.Domain.Enums;

namespace ATRIA.Application.Contracts.Persistence.Models;

// "Tüm taleplerim" filtresi. Boş alan = o filtre yok.
public record LeaveListFilter(int? Year, LeaveType? Type, LeaveStatus? Status);

// Bir izin talebi + sahibinin kısa bilgisi (listeler ve takvim için tek satır)
public record LeaveRow(
    Guid Id,
    Guid UserId,
    string FirstName,
    string LastName,
    string Title,
    string? ProfilePhotoPath,
    Guid? DepartmentId,
    string? DepartmentName,
    LeaveType Type,
    DateOnly StartDate,
    DateOnly EndDate,
    HalfDayPart? HalfDay,
    decimal Days,
    string? Reason,
    LeaveStatus Status,
    bool HasDocument,
    DateTime CreatedAt);

// Takvimin bir satırı: izni olsun olmasın ekipteki herkes
public record CalendarPersonRow(
    Guid Id,
    string FirstName,
    string LastName,
    string Title,
    string? ProfilePhotoPath,
    Guid? DepartmentId,
    string? DepartmentName);