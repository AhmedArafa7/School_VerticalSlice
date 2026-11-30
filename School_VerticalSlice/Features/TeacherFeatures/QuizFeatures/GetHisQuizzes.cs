using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using School_VerticalSlice.Entities;
using School_VerticalSlice.Entities.Enum;
using School_VerticalSlice.Features.StudentFeatures.Quiz;
using School_VerticalSlice.Infrastructure;
using School_VerticalSlice.Infrastructure.Services;
using School_VerticalSlice.Shared;
using System.Globalization;

namespace School_VerticalSlice.Features.TeacherFeatures.QuizFeatures
{
    public record GetHisQuizzesResponce(
        int QuizId,
        string Title,
        Subject? Subject,
        List<int> AccessedClassIds,
        string Starttime,
        string Endtime,
        int Duration
    );

    public record GetHisQuizzesCommand() : IRequest<Result<List<GetHisQuizzesResponce>>>;

    public class GetHisQuizzesHandler : IRequestHandler<GetHisQuizzesCommand, Result<List<GetHisQuizzesResponce>>>
    {
        private readonly ApplicationDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public GetHisQuizzesHandler(ApplicationDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<Result<List<GetHisQuizzesResponce>>> Handle(GetHisQuizzesCommand request, CancellationToken cancellationToken)
        {
            var currentUserId = _currentUser.UserId;

            var quizzes = await _context.Quizzes
                .AsNoTracking()
                .Where(q => q.TeacherId == currentUserId && !q.IsDeleted)
                .Select(q => new
                {
                    q.Id,
                    q.Title,
                    q.Subject,
                    ClassIds = q.Classes.Select(c => c.Id).ToList(),
                    q.Starttime,
                    q.Endtime,
                    q.Duration
                })
                .ToListAsync(cancellationToken);

            if (quizzes == null)
                return Error.NotFound("you don't have any quizzes yet");

            var response = quizzes.Select(q => new GetHisQuizzesResponce(
                QuizId: q.Id,
                Title: q.Title,
                Subject: q.Subject,
                AccessedClassIds: q.ClassIds,
                Starttime: q.Starttime.ToString("dd/MM HH:mm"),
                Endtime: q.Endtime.ToString("dd/MM HH:mm"),
                Duration: q.Duration
            )).ToList();



            return response;

        }

    }

}

