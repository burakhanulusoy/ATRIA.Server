using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Departments.Commands;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Departments.Handlers;

public class CreateDepartmentCommandHandler(
    IRepository<Department> departmentRepository,
    IRepository<Conversation> conversationRepository,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CreateDepartmentCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        Guid? companyId = currentUser.CompanyId;
        if (companyId is null)
        {
            return BaseResult<Guid>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        // Kat: en üst katın bir üstü. Hiç departman yoksa 1. kat (zemin kat Lobi).
        var departments = await departmentRepository.GetAllAsync();
        int nextFloor = 1;
        if (departments.Count > 0)
        {
            nextFloor = departments.Max(d => d.Floor) + 1;
        }

        Department department = mapper.Map<Department>(request);
        department.CompanyId = companyId.Value;
        department.Floor = nextFloor;
        departmentRepository.Add(department);

        // (YENİ) Departmanın kanalı: "#pazarlama-kati". Departmanla AYNI kayıtta: ya ikisi de oluşur ya hiçbiri.
        conversationRepository.Add(new Conversation
        {
            CompanyId = companyId.Value,
            Type = ConversationType.DepartmentChannel,
            DepartmentId = department.Id,
            Name = ChannelNames.ForDepartment(department.Name),
            Description = ChannelNames.DescriptionForDepartment(department.Name)
        });
        // İşlem kaydı: departman ve kanalıyla aynı SaveChanges'te yazılır
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.DepartmentCreated,
            TargetType = AuditTargetType.Department,
            TargetId = department.Id,
            TargetName = department.Name,
            Details =
            [
                new AuditLogDetail { Label = "Kapasite", Value = AuditValueFormat.People(department.Capacity) },
                new AuditLogDetail { Label = "Kat", Value = $"{department.Floor}. kat" }
            ]
        }, cancellationToken);


        await unitOfWork.SaveChangesAsync(cancellationToken);
        return BaseResult<Guid>.Success(department.Id);
    }
}