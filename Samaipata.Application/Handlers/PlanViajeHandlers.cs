using AutoMapper;
using MediatR;
using Samaipata.Application.Commands;
using Samaipata.Application.DTOs;
using Samaipata.Core.Entities;
using Samaipata.Core.Interfaces;

namespace Samaipata.Application.Handlers;

public class GetPlanViajeHandler : IRequestHandler<GetPlanViajeQuery, PlanViajeDto?>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public GetPlanViajeHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<PlanViajeDto?> Handle(GetPlanViajeQuery request, CancellationToken cancellationToken)
    {
        var plan = await _uow.PlanViajes.GetByDeviceTokenWithItemsAsync(request.DeviceToken);
        return plan == null ? null : _mapper.Map<PlanViajeDto>(plan);
    }
}

public class SavePlanViajeHandler : IRequestHandler<SavePlanViajeCommand, PlanViajeDto>
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public SavePlanViajeHandler(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<PlanViajeDto> Handle(SavePlanViajeCommand request, CancellationToken cancellationToken)
    {
        var existing = await _uow.PlanViajes.GetByDeviceTokenWithItemsAsync(request.Dto.DeviceToken);

        if (existing != null)
        {
            existing.Email = request.Dto.Email;
            existing.UpdatedAt = DateTime.UtcNow;

            foreach (var item in existing.Items.Where(i => !i.IsDeleted))
            {
                item.IsDeleted = true;
                item.DeletedAt = DateTime.UtcNow;
            }

            foreach (var itemDto in request.Dto.Items)
            {
                existing.Items.Add(new PlanViajeItem
                {
                    Id = Guid.NewGuid(),
                    PlanViajeId = existing.Id,
                    AtractivoId = itemDto.AtractivoId,
                    Orden = itemDto.Orden,
                    Visitado = itemDto.Visitado,
                    Notas = itemDto.Notas,
                });
            }

            await _uow.SaveChangesAsync(cancellationToken);

            var reloaded = await _uow.PlanViajes.GetByDeviceTokenWithItemsAsync(request.Dto.DeviceToken);
            return _mapper.Map<PlanViajeDto>(reloaded);
        }
        else
        {
            var plan = new PlanViaje
            {
                Id = Guid.NewGuid(),
                DeviceToken = request.Dto.DeviceToken,
                Email = request.Dto.Email,
            };

            foreach (var itemDto in request.Dto.Items)
            {
                plan.Items.Add(new PlanViajeItem
                {
                    Id = Guid.NewGuid(),
                    PlanViajeId = plan.Id,
                    AtractivoId = itemDto.AtractivoId,
                    Orden = itemDto.Orden,
                    Visitado = itemDto.Visitado,
                    Notas = itemDto.Notas,
                });
            }

            await _uow.PlanViajes.AddAsync(plan);
            await _uow.SaveChangesAsync(cancellationToken);

            return _mapper.Map<PlanViajeDto>(plan);
        }
    }
}

public class DeletePlanViajeHandler : IRequestHandler<DeletePlanViajeCommand, bool>
{
    private readonly IUnitOfWork _uow;

    public DeletePlanViajeHandler(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<bool> Handle(DeletePlanViajeCommand request, CancellationToken cancellationToken)
    {
        var plan = await _uow.PlanViajes.GetByDeviceTokenWithItemsAsync(request.DeviceToken);
        if (plan == null) return false;

        plan.IsDeleted = true;
        plan.DeletedAt = DateTime.UtcNow;

        foreach (var item in plan.Items.Where(i => !i.IsDeleted))
        {
            item.IsDeleted = true;
            item.DeletedAt = DateTime.UtcNow;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }
}
