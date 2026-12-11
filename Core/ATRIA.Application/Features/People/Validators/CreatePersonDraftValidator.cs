using ATRIA.Application.Features.People.Commands;

namespace ATRIA.Application.Features.People.Validators;

// Bütün kurallar ortak sınıftan geliyor; oluşturmaya özel ek kural yok.
public class CreatePersonDraftValidator : PersonalInfoValidator<CreatePersonDraftCommand>
{
}