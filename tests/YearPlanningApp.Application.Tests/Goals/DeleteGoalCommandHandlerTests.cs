using NSubstitute;
using Shouldly;
using YearPlanningApp.Application.Common.Interfaces;
using YearPlanningApp.Application.Goals;
using YearPlanningApp.Domain.Entities;
using YearPlanningApp.Domain.Enums;
using YearPlanningApp.Domain.Interfaces;

namespace YearPlanningApp.Application.Tests.Goals;

public class DeleteGoalCommandHandlerTests
{
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IGoalRepository _goalRepo = Substitute.For<IGoalRepository>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DeleteGoalCommandHandler _handler;

    public DeleteGoalCommandHandlerTests()
    {
        _currentUser.UserId.Returns(_userId);
        _uow.Goals.Returns(_goalRepo);
        _handler = new DeleteGoalCommandHandler(_uow, _currentUser);
    }

    private Goal BuildGoal() => new()
    {
        Id = Guid.NewGuid(),
        UserId = _userId,
        Year = 2026,
        Title = "Goal",
        GoalType = GoalType.Project,
        Status = GoalStatus.Active,
        LifeArea = LifeArea.CareerWork,
        EnergyLevel = EnergyLevel.Deep,
        AlignedValueNames = "[]",
        Milestones = new List<Milestone>()
    };

    [Fact]
    public async Task Handle_ShouldSoftDeleteGoal_AndReturnSuccess()
    {
        var goal = BuildGoal();
        _goalRepo.GetByIdAsync(goal.Id, Arg.Any<CancellationToken>()).Returns(goal);

        var result = await _handler.Handle(new DeleteGoalCommand(goal.Id), CancellationToken.None);

        result.IsT0.ShouldBeTrue();
        _goalRepo.Received(1).Remove(goal);
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenGoalDoesNotExist()
    {
        _goalRepo.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Goal?)null);

        var result = await _handler.Handle(new DeleteGoalCommand(Guid.NewGuid()), CancellationToken.None);

        result.IsT1.ShouldBeTrue();
        _goalRepo.DidNotReceive().Remove(Arg.Any<Goal>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenGoalBelongsToDifferentUser()
    {
        var goal = BuildGoal();
        goal.UserId = Guid.NewGuid(); // different owner
        _goalRepo.GetByIdAsync(goal.Id, Arg.Any<CancellationToken>()).Returns(goal);

        var result = await _handler.Handle(new DeleteGoalCommand(goal.Id), CancellationToken.None);

        result.IsT1.ShouldBeTrue();
        _goalRepo.DidNotReceive().Remove(Arg.Any<Goal>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
