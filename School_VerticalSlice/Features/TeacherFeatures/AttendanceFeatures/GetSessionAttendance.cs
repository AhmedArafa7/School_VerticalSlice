using School_VerticalSlice.Infrastructure;
using School_VerticalSlice.Infrastructure.Services;
using School_VerticalSlice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace School_VerticalSlice.Features.TeacherFeatures.AttendanceFeatures
{
    public record SessionAttendanceResponse(
        int StudentId,
        string StudentName,
        bool? Status
    );

    public record GetSessionAttendanceCommand(int sessionId) : IRequest<Result<List<SessionAttendanceResponse>>>;

    public class GetSessionAttendanceHandler : IRequestHandler<GetSessionAttendanceCommand, Result<List<SessionAttendanceResponse>>>
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public GetSessionAttendanceHandler(ApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }
        public async Task<Result<List<SessionAttendanceResponse>>> Handle(GetSessionAttendanceCommand request, CancellationToken cancellationToken)
        {
            var currentUserId = _currentUser.UserId;
            var autherized = await _context.Schedules
                .AsNoTracking()
                .AnyAsync(s => s.Sessions.Any(e=>e.Id == request.sessionId
                                              && e.Teacher.Id == currentUserId));

            if (!autherized)
                return Error.Unauthorized("You are not authorized to access this session's attendance.");
            var today = DateTime.Today.AddDays(-7);
            var schedulesQuery = _context.Students
                .AsNoTracking()
                .Where(a=>a.Class.Schedules.Sessions.Any(s=>s.Id == request.sessionId))
                .Select(s => new SessionAttendanceResponse(
                    StudentId: s.Id,
                    StudentName: s.User.Name,
                    Status: s.Attendances.Where(a=>a.CreatedAt > today).Select(a=>a.IsAttended).FirstOrDefault()
                ));

            var teacherSchedules = await schedulesQuery.ToListAsync(cancellationToken);


            return teacherSchedules;
        }
    }
}

