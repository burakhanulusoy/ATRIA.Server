using ATRIA.Application.Base;
using ATRIA.Application.Features.MyProfile.Results;
using MediatR;

namespace ATRIA.Application.Features.MyProfile.Queries;

// GET /api/profile: Profilim sayfasının tamamı (giriş yapan kişinin kendisi)
public record GetMyProfileQuery : IRequest<BaseResult<MyProfileResult>>;