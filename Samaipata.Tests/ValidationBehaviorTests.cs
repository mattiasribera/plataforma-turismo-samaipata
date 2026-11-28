using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;
using Samaipata.Application.Behaviors;
using Samaipata.Application.Handlers;

namespace Samaipata.Tests;

public class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_WithFailingValidator_ThrowsValidationException()
    {
        var validators = new List<IValidator<TestCommand>>
        {
            new FailingValidator<TestCommand>("El nombre es obligatorio")
        };

        var behavior = new ValidationBehavior<TestCommand, Unit>(
            validators, Mock.Of<ILogger<ValidationBehavior<TestCommand, Unit>>>());
        var next = new Mock<RequestHandlerDelegate<Unit>>();

        var act = async () => await behavior.Handle(new TestCommand(), next.Object, CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*El nombre es obligatorio*");

        next.Verify(n => n(), Times.Never);
    }

    [Fact]
    public async Task Handle_WithPassingValidator_CallsNext()
    {
        var validators = Enumerable.Empty<IValidator<TestCommand>>();

        var behavior = new ValidationBehavior<TestCommand, Unit>(
            validators, Mock.Of<ILogger<ValidationBehavior<TestCommand, Unit>>>());
        var next = new Mock<RequestHandlerDelegate<Unit>>();
        next.Setup(n => n()).ReturnsAsync(Unit.Value);

        var result = await behavior.Handle(new TestCommand(), next.Object, CancellationToken.None);

        result.Should().Be(Unit.Value);
        next.Verify(n => n(), Times.Once);
    }

    [Fact]
    public async Task Handle_WithNoValidators_CallsNext()
    {
        var logger = Mock.Of<ILogger<ValidationBehavior<TestCommand, Unit>>>();
        var behavior = new ValidationBehavior<TestCommand, Unit>(
            Enumerable.Empty<IValidator<TestCommand>>(), logger);
        var next = new Mock<RequestHandlerDelegate<Unit>>();
        next.Setup(n => n()).ReturnsAsync(Unit.Value);

        var result = await behavior.Handle(new TestCommand(), next.Object, CancellationToken.None);

        result.Should().Be(Unit.Value);
        next.Verify(n => n(), Times.Once);
    }

    [Fact]
    public async Task Handle_WithMultipleFailures_ThrowsWithAllMessages()
    {
        var validators = new List<IValidator<TestMultiFailCommand>>
        {
            new MultiFailValidator1(),
            new MultiFailValidator2()
        };

        var behavior = new ValidationBehavior<TestMultiFailCommand, Unit>(
            validators, Mock.Of<ILogger<ValidationBehavior<TestMultiFailCommand, Unit>>>());

        var act = async () => await behavior.Handle(new TestMultiFailCommand { Name = "NotEmpty", Value = 5 },
            Mock.Of<RequestHandlerDelegate<Unit>>(), CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Errors.Select(e => e.ErrorMessage).Should().Contain("Error uno");
        ex.Which.Errors.Select(e => e.ErrorMessage).Should().Contain("Error dos");
    }
}

public record TestCommand : IRequest<Unit>;
public record TestMultiFailCommand : IRequest<Unit>
{
    public string Name { get; init; } = "";
    public int Value { get; init; }
}

public class FailingValidator<T> : AbstractValidator<T>
{
    public FailingValidator(string errorMessage)
    {
        RuleFor(x => x!).Must(_ => false).WithMessage(errorMessage);
    }
}

public class PassingValidator<T> : AbstractValidator<T> { }

public class MultiFailValidator1 : AbstractValidator<TestMultiFailCommand>
{
    public MultiFailValidator1()
    {
        RuleFor(x => x.Value).GreaterThan(100).WithMessage("Error uno");
    }
}

public class MultiFailValidator2 : AbstractValidator<TestMultiFailCommand>
{
    public MultiFailValidator2()
    {
        RuleFor(x => x.Value).LessThan(0).WithMessage("Error dos");
    }
}
