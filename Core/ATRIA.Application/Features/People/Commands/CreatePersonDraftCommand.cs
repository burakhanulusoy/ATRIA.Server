using ATRIA.Application.Base;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.People.Commands;

// Yeni kişiyi TASLAK olarak oluşturur. Dönüş: yeni kişinin Id'si.
// Angular sihirbazın sonraki sayfalarında (fotoğraf, iş bilgileri, belgeler) bu Id ile devam eder.
public record CreatePersonDraftCommand(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string? NationalId,
    DateOnly? BirthDate,
    string? Address,
    string? EmergencyContactName,
    EmergencyContactRelation? EmergencyContactRelation,
    string? EmergencyContactPhone) : IRequest<BaseResult<Guid>>, IPersonalInfoCommand;