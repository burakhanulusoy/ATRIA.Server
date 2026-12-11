using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Kişisel bilgileri günceller. Hem taslakta ("Taslak olarak kaydet") hem de hesap açıldıktan sonra
// ("Bilgileri düzenle") kullanılır.
public record UpdatePersonalInfoCommand(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string? NationalId,
    DateOnly? BirthDate,
    string? Address,
    string? EmergencyContactName,
    EmergencyContactRelation? EmergencyContactRelation,
    string? EmergencyContactPhone) : IRequest<BaseResult<bool>>, IPersonalInfoCommand;