using MediatR;
using Samaipata.Application.DTOs;

namespace Samaipata.Application.Commands;

public record LoginCommand(string Email, string Password) : IRequest<LoginResponse>;

public record ChangePasswordWithUserCommand(Guid UserId, string CurrentPassword, string NewPassword) : IRequest<bool>;
