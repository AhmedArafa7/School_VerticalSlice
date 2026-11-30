using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using School_VerticalSlice.Features.Admin;
using School_VerticalSlice.Infrastructure;
using School_VerticalSlice.Infrastructure.Services;
using School_VerticalSlice.Shared;

namespace School_VerticalSlice.Features.TeacherFeatures.AttendanceFeatures
{

    public record PutSpecificAttendanceCommand(int StudentId, int SessionId, bool status, int week) : IRequest<Result<string>>;

    public class PutSpecificAttendanceValidator : AbstractValidator<PutSpecificAttendanceCommand>
    {
        public PutSpecificAttendanceValidator()
        {
            RuleFor(x => x.StudentId)
                .NotEmpty()
                .WithMessage("StudentID is required.");
            RuleFor(x => x.SessionId)
                .NotEmpty()
                .WithMessage("SessionID is required.");
            RuleFor(x => x.week)
                .NotEmpty()
                .WithMessage("WeekID is required.")
                .InclusiveBetween(1,30)
                .WithMessage("Please enter week between 0 and 30");

        }
    }
    public class PutSpecificAttendanceHandler : IRequestHandler<PutSpecificAttendanceCommand, Result<string>>
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public PutSpecificAttendanceHandler(ApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }
        public async Task<Result<string>> Handle(PutSpecificAttendanceCommand request, CancellationToken cancellationToken)
        {
            var currentUserId = _currentUser.UserId;
            var autherized = await _context.Sessions
                .AsNoTracking()
                .AnyAsync(s => s.Id == request.SessionId
                            && s.TeacherId == currentUserId);
            if (!autherized)
                return Error.Unauthorized("You are not authorized to access this session's attendance."); // look again

            var termStartDate = await _context.AcademicSettings
                .AsNoTracking()
                .Select(a => a.TermStartDate)
                .FirstOrDefaultAsync();

            if (termStartDate == default)
                return Error.Validation("AcademicSettings.MissingTermStartDate", "Term start date is not configured.");

            var startWeek = termStartDate.ToDateTime(TimeOnly.MinValue).AddDays(7 * (request.week - 1));
            var endWeek = startWeek.AddDays(7);
            var status = await _context.Attendances
                .Where(a => a.SessionId == request.SessionId
                         && a.StudentId == request.StudentId
                         && a.CreatedAt >= startWeek
                         && a.CreatedAt < endWeek)
                .FirstOrDefaultAsync();

            if (status == null)
                return Error.NotFound("That attendance is not found");


            if (status?.IsAttended != request.status)
            {
                status.IsAttended = request.status;
            }
            else
            {
                return Error.NotFound("There is nothing changed");
            }

            await _context.SaveChangesAsync();
            return "update done";
        }
    }
}

