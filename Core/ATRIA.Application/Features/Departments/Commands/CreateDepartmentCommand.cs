using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Departments.Commands;

// Yeni departman. Kat numarası İSTENMEZ: en üst katın bir üstüne otomatik eklenir
// (tasarımda "Yeni kat, yeni departman"; ofis haritasında yeni departman en üstte görünür).
public record CreateDepartmentCommand(string Name, int Capacity) : IRequest<BaseResult<Guid>>;